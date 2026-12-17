"""Check isolated Compose restart persistence using a completed synthetic demo."""
import hashlib
import json
import os
import subprocess
import time
import urllib.error
import urllib.request

from seed_phase14_demo import Actor, demo_state, development_browser


def document_hash(actor, path):
    request = urllib.request.Request(actor.client.origin + path, headers={"Authorization": "Bearer " + actor.current()})
    with actor.client.opener.open(request, timeout=actor.client.timeout) as result:
        assert result.headers["X-Content-Type-Options"] == "nosniff"
        assert "no-store" in result.headers["Cache-Control"]
        return hashlib.sha256(result.read()).hexdigest()


def ready():
    deadline = time.monotonic() + 180
    while time.monotonic() < deadline:
        try:
            with urllib.request.urlopen("http://127.0.0.1:8081/health/ready", timeout=5) as response:
                if response.status == 200 and development_browser().send("GET", "/health")[0] == 200:
                    return
        except (urllib.error.URLError, TimeoutError, OSError):
            pass
        time.sleep(3)
    raise RuntimeError("The isolated gateway did not regain readiness.")


def observe(candidate):
    actor = Actor(candidate["candidates"][0])
    path = "/api/applications/" + str(candidate["applicationId"])
    app = actor.send("GET", path)
    assert app["application"]["status"] == "Approved"
    history = actor.send("GET", path + "/history")
    reviews = actor.send("GET", path + "/reviews")
    assert history[-1]["toStatus"] == "Approved" and reviews[-1]["decision"] == "Approved"
    # The protected document identifier is available in both the current and submitted snapshots.
    document = path + "/documents/" + candidate["documentId"] + "?preview=true"
    result = actor.send("GET", "/api/rankings/me?campaignId=" + str(candidate["campaignId"]))
    assert result["totalCount"] == 1 and result["items"][0]["runId"] == candidate["runId"]
    assert development_browser().send("GET", document)[0] == 401
    assert development_browser().send("GET", "/internal/v1/candidate-profiles/unknown")[0] == 404
    return (app["application"]["rowVersion"], app["application"]["registrationNumber"], history, reviews, result, document_hash(actor, document))


def main():
    if os.environ.get("EDUAPPLY_DEMO_TARGET") != "compose" or os.environ.get("EDUAPPLY_RESTART_QA_COMPOSE") != "1":
        raise SystemExit("Set EDUAPPLY_DEMO_TARGET=compose and EDUAPPLY_RESTART_QA_COMPOSE=1 for the isolated restart check.")
    _, state = demo_state()
    record = json.loads(state.read_text(encoding="utf-8"))
    if "runId" not in record:
        raise SystemExit("Complete the development demonstration before running the restart check.")
    ready()
    before = observe(record)
    services = ["identity-db", "admission-db", "ranking-db", "identity-api", "admission-api", "ranking-api", "api-gateway", "frontend"]
    subprocess.run(["docker", "compose", "-p", "eduapply-phase14", "restart", *services], check=True, timeout=180)
    ready()
    after = observe(record)
    assert before == after
    print("Compose restart preserved user login, application version and registration, both histories, published result, and exact private file bytes.")


if __name__ == "__main__":
    main()
