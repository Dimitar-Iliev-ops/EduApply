"""Check existing rows in the isolated Compose project without changing the owner databases."""
from verify_phase14_sql import sql

CHECKS = {
    "identity": {
        "accounts without a basic profile": """
            SELECT COUNT(*) FROM AspNetUsers u
            WHERE NOT EXISTS (SELECT 1 FROM UserProfiles p WHERE p.UserId = u.Id)
            """,
        "memberships outside the three canonical roles": """
            SELECT COUNT(*) FROM AspNetUserRoles ur JOIN AspNetRoles r ON r.Id = ur.RoleId
            WHERE r.Name NOT IN ('Candidate', 'CommissionMember', 'Administrator')
            """,
    },
    "admission": {
        "duplicate candidate/campaign pairs": """
            SELECT COUNT(*) FROM (
                SELECT CandidateProfileId, CampaignId FROM Applications
                GROUP BY CandidateProfileId, CampaignId HAVING COUNT(*) > 1
            ) bad
            """,
        "noncontiguous or repeated preferences": """
            SELECT COUNT(*) FROM (
                SELECT ApplicationId FROM ApplicationPreferences GROUP BY ApplicationId
                HAVING MIN(Position) <> 1 OR MAX(Position) <> COUNT(*)
                    OR COUNT(DISTINCT ClassId) <> COUNT(*) OR COUNT(DISTINCT Position) <> COUNT(*)
            ) bad
            """,
        "cross-campaign preferences": """
            SELECT COUNT(*) FROM ApplicationPreferences p
            JOIN Applications a ON a.Id = p.ApplicationId
            JOIN SchoolClasses c ON c.Id = p.ClassId
            WHERE a.CampaignId <> c.CampaignId OR p.CampaignId <> a.CampaignId
            """,
        "exam results outside configured scales": """
            SELECT COUNT(*) FROM ExamResults e JOIN ExamSubjects s ON s.Id = e.SubjectId
            WHERE e.Score < s.MinimumScore OR e.Score > s.MaximumScore
            """,
        "invalid class capacity": """
            SELECT COUNT(*) FROM SchoolClasses WHERE Capacity NOT BETWEEN 1 AND 1000
            """,
    },
    "ranking": {
        "published runs without preserved input": """
            SELECT COUNT(*) FROM RankingRuns r WHERE r.Status = 'Published'
            AND NOT EXISTS (SELECT 1 FROM InputSnapshots s WHERE s.RunId = r.Id)
            """,
        "overfilled class snapshots": """
            SELECT COUNT(*) FROM RankingClassSnapshots c
            WHERE c.AvailableCapacity < (
                SELECT COUNT(*) FROM RankingResults r WHERE r.RunId = c.RunId AND r.ClassId = c.ClassId
            )
            """,
        "assigned preferences with missing, ineligible or inconsistent scores": """
            SELECT COUNT(*) FROM RankingResults r WHERE r.ClassId IS NOT NULL AND NOT EXISTS (
                SELECT 1 FROM CalculatedScores s
                WHERE s.RunId = r.RunId AND s.ApplicationId = r.ApplicationId AND s.ClassId = r.ClassId
                AND s.IsEligible = 1 AND s.PreferencePosition = r.PreferencePosition
            )
            """,
    },
}


def main():
    failures = 0
    for owner, checks in CHECKS.items():
        statements = " UNION ALL ".join(
            f"SELECT {index} AS CheckId, ({query}) AS Violations"
            for index, query in enumerate(checks.values())
        )
        output = sql(owner, f"SET NOCOUNT ON; SELECT CONCAT(CheckId, '|', Violations) FROM ({statements}) checks ORDER BY CheckId;")
        counts = dict(tuple(map(int, row.split("|"))) for row in output.splitlines())
        for index, description in enumerate(checks):
            count = counts[index]
            failures += count
            print(f"{owner}: {description}: {count}")
    if failures:
        raise SystemExit("Data integrity violations were detected.")


if __name__ == "__main__":
    main()
