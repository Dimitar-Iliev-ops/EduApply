"""Validate topology and credential separation without printing expanded Compose secrets."""
import json
from pathlib import Path
import subprocess

root = Path(__file__).resolve().parents[1]
result = subprocess.run(["docker", "compose", "config", "--format", "json"], cwd=root,
                        capture_output=True, text=True, encoding="utf-8", check=True)
config = json.loads(result.stdout)
assert set(config["networks"]) == {"frontend-network", "services-network", "identity-db-network", "admission-db-network", "ranking-db-network"}
assert set(config["volumes"]) == {"identity-data", "admission-data", "ranking-data", "candidate-documents", "identity-keys"}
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
for name in ["admission-api", "ranking-api", "api-gateway"]:
    assert "Signing__PrivateKeyBase64" not in config["services"][name]["environment"], "Private signing key escaped Identity"
    assert config["services"][name]["environment"]["InternalApis__SessionValidation__BaseAddress"].startswith("https://")
assert config["services"]["identity-api"]["environment"]["Signing__PrivateKeyBase64"]
assert config["services"]["identity-api"]["environment"]["InternalApis__Admission__BaseAddress"].startswith("https://")
for owner in ["identity", "admission", "ranking"]:
    assert config["services"]["api-gateway"]["environment"]["ReverseProxy__Clusters__"+owner+"__Destinations__service__Address"].startswith("https://")
print("PASS Compose: five networks/volumes, three SQL owners and migration gates; scoped internal HTTPS and Identity-only signing key; no public SQL ports/API migration credentials. Runtime remains unverified.")
