"""Opt-in Development demonstration through the owning HTTP APIs.

Keeps exact credentials private and never writes an owner database directly.
The run retains its synthetic data and does not reset or delete existing data.
"""
from datetime import datetime, timedelta, timezone
from pathlib import Path
import base64
import json
import os
import re
import secrets
import time
import urllib.request
import uuid

from verify_phase4 import Browser, SECURITY


def checked(client, verb, path, body=None, token=None, expected=200):
    status, data = client.send(verb, path, body, token)
    if status != expected:
        raise RuntimeError(f"{verb} {path}: expected {expected}, received {status}")
    return data


def development_browser():
    target = os.environ.get("EDUAPPLY_DEMO_TARGET", "native")
    if target == "native":
        return Browser()
    if target == "compose":
        return Browser("frontend", port=8443, timeout=60)
    raise SystemExit("The demonstration target must be native or compose.")


class Actor:
    def __init__(self, account, register=None):
        self.client = development_browser()
        self.client.token()
        if register:
            checked(self.client, "POST", "/api/auth/register", register, expected=201)
        accepted = checked(self.client, "POST", "/api/auth/login", account)
        self.token = accepted["accessToken"]
        self.expires = datetime.fromisoformat(accepted["expiresUtc"])

    def current(self):
        if datetime.now(timezone.utc) + timedelta(seconds=15) >= self.expires:
            self.client.token()
            accepted = checked(self.client, "POST", "/api/auth/refresh")
            self.token = accepted["accessToken"]
            self.expires = datetime.fromisoformat(accepted["expiresUtc"])
        return self.token

    def send(self, verb, path, body=None, expected=200):
        return checked(self.client, verb, path, body, self.current(), expected)


def account(email):
    return {"email": email, "password": secrets.token_hex(18) + "!aA1"}


def demo_state():
    key = os.environ.get("EDUAPPLY_DEMO_KEY", "compose-v1" if os.environ.get("EDUAPPLY_DEMO_TARGET") == "compose" else "native-v1")
    if not re.fullmatch(r"[a-z0-9][a-z0-9-]{0,20}", key):
        raise SystemExit("Use an alphanumeric demonstration key with optional hyphens.")
    return key, SECURITY / f"phase14-demo-{key}.json"


def wait_for(instant):
    while (delay := (instant - datetime.now(timezone.utc)).total_seconds()) > 0:
        time.sleep(min(delay + 0.1, 8))


def stage(admin, campaign, name, sequence, start, offsets):
    keys = ("applicationsOpenUtc", "applicationsCloseUtc", "reviewOpenUtc", "correctionDeadlineUtc",
            "reviewCloseUtc", "rankingAvailableUtc", "publicationNotBeforeUtc")
    return admin.send("POST", "/api/admin/stages", {
        "campaignId": campaign, "name": name, "sequence": sequence,
        **{key: (start + timedelta(seconds=value)).isoformat() for key, value in zip(keys, offsets, strict=True)},
    }, 201)


def upload(actor, path, version):
    boundary = "EduApply" + secrets.token_hex(16)
    image = base64.b64decode("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAIAAACQd1PeAAAADElEQVR4nGNQKYsAAAG0APPBAtnpAAAAAElFTkSuQmCC")
    parts = [
        f'--{boundary}\r\nContent-Disposition: form-data; name="rowVersion"\r\n\r\n{version}',
        f'--{boundary}\r\nContent-Disposition: form-data; name="category"\r\n\r\nEducationCertificate',
        f'--{boundary}\r\nContent-Disposition: form-data; name="file"; filename="demo.png"\r\n'
        'Content-Type: image/png\r\n\r\n',
    ]
    payload = "\r\n".join(parts).encode() + image + f'\r\n--{boundary}--\r\n'.encode()
    request = urllib.request.Request(actor.client.origin + path + "/documents", method="POST",
        data=payload, headers={"Authorization": "Bearer " + actor.current(),
        "Content-Type": "multipart/form-data; boundary=" + boundary})
    with actor.client.opener.open(request, timeout=actor.client.timeout) as response:
        return json.load(response)


def main():
    if os.environ.get("EDUAPPLY_DEMO_ENABLE") != "1":
        print("Demonstration disabled. Set EDUAPPLY_DEMO_ENABLE=1 to opt in.")
        return
    key, state = demo_state()
    # Fixed loopback endpoint, trusted development certificate and Development-only OpenAPI.
    probe = development_browser()
    checked(probe, "GET", "/api/v1/admission/campaigns?pageSize=1")
    checked(probe, "GET", "/docs/admission/openapi.json")
    fixture = Path(os.environ.get("EDUAPPLY_DEMO_ADMIN_FILE", str(SECURITY / "phase06-smoke-admin.json")))
    admin_account = json.loads(fixture.read_text(encoding="utf-8"))
    if state.exists():
        record = json.loads(state.read_text(encoding="utf-8"))
        if record.get("runId"):
            admin = Actor(admin_account)
            details = admin.send("GET", "/api/rankings/" + record["runId"])
            if details["run"]["status"] != "Published":
                raise RuntimeError("The recorded demonstration ranking is no longer published.")
            print("Demonstration already exists; no changes made.")
            return
        raise SystemExit("An interrupted demonstration is recorded. Inspect its development data or choose another demo key.")

    reviewer_account = account(f"eduapply-{key}-reviewer@example.test")
    candidate_accounts = [account(f"eduapply-{key}-{index + 1}@example.test") for index in range(7)]
    record = {"reviewer": reviewer_account, "candidates": candidate_accounts}
    with state.open("x", encoding="utf-8") as target:
        json.dump(record, target)
    admin = Actor(admin_account)
    admin.send("POST", "/api/admin/users/commission", {
        **reviewer_account, "firstName": "Демо", "lastName": "Рецензент",
    }, 201)
    reviewer = Actor(reviewer_account)
    people = []
    for index, value in enumerate(candidate_accounts):
        if index in (3, 6):
            print("Waiting for the development Identity rate-limit window.", flush=True)
            time.sleep(61)
        people.append(Actor(value, {**value, "confirmPassword": value["password"], "firstName": "Демо", "lastName": f"Кандидат {index + 1}"}))
    print("Seven fictional Candidate accounts are ready.", flush=True)

    def make(kind, payload):
        return admin.send("POST", "/api/admin/" + kind, payload, 201)

    tag = "DEMO-" + secrets.token_hex(3).upper()
    campaign = make("campaigns", {"name": "Демонстрационен прием " + key, "academicYearStart": datetime.now().year + 1})
    schools = [make("schools", {"name": "Демо училище " + str(number), "code": tag + str(number), "city": "София"})
               for number in (1, 2)]
    programs = [make("programs", {"name": name, "code": tag, "schoolId": school["id"]})
                for name, school in zip(("Математика и технологии", "Езици"), schools, strict=True)]
    math, bulgarian, grade = [
        make("subjects", {"name": name, "code": tag + short, "minimumScore": minimum,
                          "maximumScore": maximum, "resultType": category})
        for name, short, minimum, maximum, category in (
            ("Демо математика", "M", 0, 100, "ExamScore"), ("Демо български език", "B", 0, 100, "ExamScore"),
            ("Демо оценка", "G", 2, 6, "Grade"))
    ]
    formulas = [make("formulas", {"name": name, "strategyKey": strategy, "maximumScore": maximum,
        "components": [{"subjectId": item["id"], "coefficient": weight} for item, weight in terms]})
        for name, strategy, maximum, terms in (
            ("Демо претеглени изпити", "WeightedExams", 100, [(math, 1)]),
            ("Демо езиков резултат", "NormalizedWeightedExams", 100, [(bulgarian, 1)]),
            ("Демо изпит и диплома", "ExamAndGrade", 106, [(math, 1), (grade, 6)]),
        )]
    rooms = [make("classes", {"campaignId": campaign["id"], "schoolId": schools[index % 2]["id"],
        "programId": programs[index % 2]["id"], "code": tag + str(index), "name": "Демо паралелка " + str(index + 1),
        "capacity": index + 1, "scoreFormulaId": formula["id"]}) for index, formula in enumerate(formulas)]
    start = datetime.now(timezone.utc) + timedelta(seconds=20)
    review_after = 180
    ranking_after = 265
    offsets = (0, review_after, review_after, ranking_after - 20, ranking_after, ranking_after, ranking_after)
    first = stage(admin, campaign["id"], "Демонстрационен първи етап", 1, start, offsets)
    stage(admin, campaign["id"], "Демонстрационен втори етап", 2, start + timedelta(days=1), offsets)
    admin.send("POST", f'/api/admin/campaigns/{campaign["id"]}/activate', {"rowVersion": campaign["rowVersion"]})
    apps = []
    for index, actor in enumerate(people):
        profile = actor.send("GET", "/api/candidates/me")
        actor.send("PUT", "/api/candidates/me", {"rowVersion": profile["rowVersion"], "dateOfBirth": "2012-01-15",
            "city": "София", "addressLine": "Синтетичен адрес"})
        app = actor.send("POST", "/api/applications", {"campaignId": campaign["id"], "stageId": first["id"]}, 201)
        path = f'/api/applications/{app["application"]["id"]}'
        if index < 6:
            # First cohort: two equal scores, a later stronger applicant and a low ranked applicant.
            marks = [(80, 90), (80, 90), (96, 65), (35, 40), (60, 75), (70, 50)]
            results = [{"subjectId": s["id"], "score": value} for s, value in zip(
                (math, bulgarian, grade), (*marks[index], 5), strict=True)]
            second_choice = rooms[2] if index == 2 else rooms[1]
            for suffix, payload in (("", {"previousSchoolName": "Демо основно училище"}),
                                    ("/exam-results", {"results": results}),
                                    ("/preferences", {"classIds": [rooms[0]["id"], second_choice["id"]]})):
                app = actor.send("PUT", path + suffix, {**payload, "rowVersion": app["application"]["rowVersion"]})
            app = upload(actor, path, app["application"]["rowVersion"])
        apps.append((path, app))
    print("Sample applications saved. Waiting for the real admission and review boundaries.", flush=True)
    wait_for(start)
    submitted = [actor.send("POST", path + "/submit", {"rowVersion": app["application"]["rowVersion"],
                  "requestId": str(uuid.uuid4())}) for actor, (path, app) in zip(people[:6], apps[:6], strict=True)]
    wait_for(start + timedelta(seconds=review_after))
    for index, entry in enumerate(submitted[:5]):
        path = f'/api/commission/applications/{entry["application"]["id"]}'
        claimed = reviewer.send("POST", path + "/start-review", {"rowVersion": entry["application"]["rowVersion"]})
        reviewer.send("POST", path + ("/approve" if index < 4 else "/return"), {
            "rowVersion": claimed["application"]["rowVersion"], "reviewRowVersion": claimed["reviews"][-1]["rowVersion"],
            "comment": "Проверено демо заявление." if index < 4 else "Моля, проверете данните за предишното училище.",
        })
    wait_for(start + timedelta(seconds=ranking_after))
    command = {"campaignId": campaign["id"], "stageId": first["id"], "requestId": str(uuid.uuid4()), "tieBreak": {
        "mathematicsSubjectId": math["id"], "bulgarianSubjectId": bulgarian["id"],
        "gradeSubjects": [{"classId": room["id"], "subjectId": grade["id"]} for room in rooms],
    }}
    readiness = admin.send("POST", "/api/rankings/validate", command)
    assert readiness["isReady"] and readiness["eligibleCandidateCount"] == 4
    run = admin.send("POST", "/api/rankings/execute", command)
    stats = admin.send("GET", f'/api/rankings/{run["id"]}/statistics')
    assert stats["assignedCount"] == 3 and stats["unassignedCount"] == 1
    published = admin.send("POST", f'/api/rankings/{run["id"]}/publish', {"rowVersion": run["rowVersion"]})
    assert published["status"] == "Published"
    record["runId"] = run["id"]
    record["campaignId"] = campaign["id"]
    record["applicationId"] = apps[0][1]["application"]["id"]
    record["documentId"] = apps[0][1]["documents"][0]["id"]
    state.write_text(json.dumps(record), encoding="utf-8")
    print("Development demo ready: 2 stages, 3 strategies, 7 candidates, 4 approved, 3 assigned, 1 unassigned.")


if __name__ == "__main__":
    main()
