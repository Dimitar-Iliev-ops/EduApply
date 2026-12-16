"""Read-only schema and topology checks for the isolated Phase 14 Compose project."""
import json
import subprocess

PROJECT = "eduapply-phase14"


def docker(*command):
    return subprocess.check_output(["docker", *command], text=True)


def sql(owner, query):
    # sqlcmd consumes SQLCMDPASSWORD inside the existing database container.
    # Neither the connection password nor the container environment is printed.
    script = 'export SQLCMDPASSWORD="$MSSQL_SA_PASSWORD"; exec /opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -C -b -l 60 -h -1 -W -d "$1" -Q "$2"'
    database = owner.title() + "Db"
    return docker("compose", "-p", PROJECT, "exec", "-T", owner + "-db", "bash", "-c", script, "sql-check", database, query).strip()


def main():
    query = """SET NOCOUNT ON;
SELECT CONCAT(
    (SELECT COUNT(*) FROM sys.tables), '|',
    (SELECT COUNT(*) FROM sys.key_constraints WHERE type='PK'), '|',
    (SELECT COUNT(*) FROM sys.foreign_keys), '|',
    (SELECT COUNT(*) FROM sys.foreign_keys WHERE delete_referential_action<>0), '|',
    (SELECT COUNT(*) FROM sys.indexes WHERE object_id IN (SELECT object_id FROM sys.tables) AND is_unique=1 AND is_primary_key=0), '|',
    (SELECT COUNT(*) FROM sys.columns WHERE object_id IN (SELECT object_id FROM sys.tables) AND system_type_id=189), '|',
    (SELECT COUNT(*) FROM sys.columns WHERE object_id IN (SELECT object_id FROM sys.tables) AND is_nullable=0), '|',
    (SELECT COUNT(*) FROM dbo.__EFMigrationsHistory));"""
    for owner, migrations in {"identity": 2, "admission": 6, "ranking": 2}.items():
        tables, pks, fks, cascades, unique, versions, required, applied = map(int, sql(owner, query).split("|"))
        assert tables > 1 and pks == tables and fks > 0 and cascades == 0 and unique > 0 and required > 0
        assert applied == migrations
        if owner != "identity":
            assert versions > 0
        database = docker("inspect", "--format", "{{json .NetworkSettings.Networks}}", f"{PROJECT}-{owner}-db-1")
        api = docker("inspect", "--format", "{{json .NetworkSettings.Networks}}", f"{PROJECT}-{owner}-api-1")
        expected = f"{PROJECT}_{owner}-db-network"
        assert set(json.loads(database)) == {expected}
        assert set(json.loads(api)) == {expected, f"{PROJECT}_services-network"}
        effective = sql(owner, f"""SET NOCOUNT ON;
EXECUTE AS USER = 'eduapply_{owner}';
SELECT CONCAT(HAS_PERMS_BY_NAME(DB_NAME(), 'DATABASE', 'CREATE TABLE'), '|',
    HAS_PERMS_BY_NAME('dbo.__EFMigrationsHistory', 'OBJECT', 'SELECT'), '|',
    HAS_PERMS_BY_NAME('dbo.__EFMigrationsHistory', 'OBJECT', 'INSERT'), '|',
    HAS_PERMS_BY_NAME('dbo.__EFMigrationsHistory', 'OBJECT', 'UPDATE'), '|',
    HAS_PERMS_BY_NAME('dbo.__EFMigrationsHistory', 'OBJECT', 'DELETE'));
REVERT;""")
        assert effective == "0|1|0|0|0", (owner, effective)
        print(f"{owner.title()}Db: {tables} tables, {pks} PKs, {fks} restricted FKs, {unique} unique indexes, "
              f"{versions} rowversions, {required} required columns, {applied} EF migrations. "
              "Runtime principal cannot create tables or write migration history.")
    exams = sql("admission", "SET NOCOUNT ON; SELECT CONCAT(precision, ',', scale) FROM sys.columns WHERE object_id=OBJECT_ID('dbo.ExamResults') AND name='Score';")
    scores = sql("ranking", "SET NOCOUNT ON; SELECT CONCAT(precision, ',', scale) FROM sys.columns WHERE object_id=OBJECT_ID('dbo.CalculatedScores') AND name='Score';")
    assert exams == "10,4" and scores == "18,4", (exams, scores)
    print("Stored score precision: Admission ExamResults.Score (10,4), Ranking CalculatedScores.Score (18,4). Private SQL network ownership verified from running containers.")


if __name__ == "__main__":
    main()
