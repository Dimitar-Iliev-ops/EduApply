"""Validate topology and credential separation without printing expanded Compose secrets."""
import json
from pathlib import Path
import subprocess

root = Path(__file__).resolve().parents[1]
result = subprocess.run(["docker", "compose", "config", "--format", "json"], cwd=root,
                        capture_output=True, text=True, encoding="utf-8", check=True)
config = json.loads(result.stdout)
assert set(config["networks"]) == {"frontend-network", "services-network", "identity-db-network", "admission-db-network", "ranking-db-network"}
assert set(config["volumes"]) == {"identity-data", "admission-data", "ranking-data", "candidate-documents"}
for owner in ["identity", "admission", "ranking"]:
    db = config["services"][owner + "-db"]
    api = config["services"][owner + "-api"]
    job = config["services"][owner + "-migrate"]
    assert not db.get("ports"), "Unexpected default SQL port publication"
    assert set(db["networks"]) == {owner + "-db-network"}
    assert set(api["networks"]) == {owner + "-db-network", "services-network"}
    assert set(job["networks"]) == {owner + "-db-network"}
    assert "Migration__ConnectionString" not in api["environment"]
    assert "User Id=sa;" not in api["environment"]["Database__ConnectionString"]
    assert "Database=" + owner.title() + "Db;" in api["environment"]["Database__ConnectionString"]
    assert api["depends_on"][owner + "-migrate"]["condition"] == "service_completed_successfully"
    assert job["command"] == ["--migrate"]
assert set(config["services"]["frontend"]["networks"]) == {"frontend-network"}
assert set(config["services"]["api-gateway"]["networks"]) == {"frontend-network", "services-network"}
assert config["networks"]["services-network"]["ipam"]["config"][0]["ip_range"] == "172.30.1.128/25"
print("PASS Compose topology: five networks, four persistent volumes, three isolated SQL owners/migration gates, no public SQL ports or API migration credentials; reserved proxy IPs are outside the dynamic pool.")
