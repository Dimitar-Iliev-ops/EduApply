"""Run actual Phase 02 hosts and the existing Stage 1 smoke checks; no schema/seed writes.

Run after building the solution and installing frontend dependencies. Existing LocalDB,
Stage 1 demo accounts/User Secrets, Node and the global.json SDK are prerequisites.
Only processes created by this tool are stopped. Logs go to ignored .local/phase02.
"""
from pathlib import Path
import json
import os
import shutil
import socket
import ssl
import subprocess
import time
import urllib.error
import urllib.request

ROOT = Path(__file__).resolve().parents[1]
SERVICES = [
    ("web", "src/EduApply.Web", "EduApply.Web", 7143, "https://localhost:7143/"),
    ("identity", "src/services/Identity/EduApply.Identity.API", "EduApply.Identity.API", 5211, "http://127.0.0.1:5211/health/live"),
    ("admission", "src/services/Admission/EduApply.Admission.API", "EduApply.Admission.API", 5201, "http://127.0.0.1:5201/health/live"),
    ("ranking", "src/services/Ranking/EduApply.Ranking.API", "EduApply.Ranking.API", 5203, "http://127.0.0.1:5203/health/live"),
    ("gateway", "src/gateway/EduApply.Gateway", "EduApply.Gateway", 5210, "http://127.0.0.1:5210/health/live"),
]


def get(url):
    # Bypass certificate verification only for the existing localhost HTTPS fixture.
    context = ssl._create_unverified_context() if url.startswith("https://localhost:7143/") else None
    try:
        response = urllib.request.urlopen(url, context=context, timeout=3)
    except urllib.error.HTTPError as error:
        response = error
    with response:
        return response.status, response.read()


def main():
    for port in [entry[3] for entry in SERVICES] + [5173]:
        with socket.socket() as connection:
            if connection.connect_ex(("127.0.0.1", port)) == 0:
                raise RuntimeError(f"Port {port} is already in use; no processes were started.")
    sdk = ROOT / ".tools/dotnet/dotnet.exe"
    dotnet = str(sdk) if sdk.is_file() else shutil.which("dotnet")
    if not dotnet:
        raise RuntimeError("The required .NET SDK is unavailable.")
    logs = ROOT / ".local/phase02"
    logs.mkdir(parents=True, exist_ok=True)
    environment = os.environ.copy()
    environment.update(ASPNETCORE_ENVIRONMENT="Development", DOTNET_ENVIRONMENT="Development", PYTHONIOENCODING="utf-8")
    # The new services must not inherit the legacy host's database configuration.
    environment.pop("Database__ConnectionString", None)
    processes, streams = [], []
    flags = subprocess.CREATE_NO_WINDOW if os.name == "nt" else 0
    try:
        for name, folder, assembly, port, _ in SERVICES:
            stream = (logs / f"{name}.log").open("w", encoding="utf-8")
            streams.append(stream)
            origin = f"https://localhost:{port}" if name == "web" else f"http://127.0.0.1:{port}"
            service_environment = environment.copy()
            if name == "web":
                service_environment["ConnectionStrings__DefaultConnection"] = (
                    r"Server=(localdb)\MSSQLLocalDB;Database=EduApplyStage1;Trusted_Connection=True;TrustServerCertificate=True")
            processes.append(subprocess.Popen(
                [dotnet, str(ROOT / folder / "bin/Debug/net10.0" / f"{assembly}.dll"), "--urls", origin],
                cwd=ROOT / folder, env=service_environment, stdout=stream, stderr=subprocess.STDOUT, creationflags=flags))
        stream = (logs / "vite.log").open("w", encoding="utf-8")
        streams.append(stream)
        processes.append(subprocess.Popen(
            ["node", str(ROOT / "src/frontend/node_modules/vite/bin/vite.js"), "--host", "127.0.0.1"],
            cwd=ROOT / "src/frontend", env=environment, stdout=stream, stderr=subprocess.STDOUT, creationflags=flags))
        for url in [entry[4] for entry in SERVICES] + ["http://127.0.0.1:5173/"]:
            deadline = time.monotonic() + 15
            while True:
                try:
                    status, _ = get(url)
                    if status == 200:
                        break
                except (OSError, urllib.error.URLError):
                    pass
                if time.monotonic() >= deadline:
                    raise RuntimeError(f"Host did not become live: {url}; inspect ignored local logs.")
                time.sleep(0.2)
            print(f"PASS live: {url}")
        for _, _, _, port, _ in SERVICES[1:]:
            assert get(f"http://127.0.0.1:{port}/health/ready")[0] == 503
            # Admission now owns an authenticated POST producer; GET has no matching method.
            # Public gateway and non-owner hosts still exclude the internal path entirely.
            assert get(f"http://127.0.0.1:{port}/internal/v1/ranking-inputs")[0] == (405 if port == 5201 else 404)
            assert get(f"http://127.0.0.1:{port}/openapi/v1.json")[0] == 200
        for path in ["/api/catalog/health", "/api/applications/health", "/api/ranking/health", "/api/catalog/campaigns"]:
            status, body = get("http://127.0.0.1:5173" + path)
            assert status == 200
            payload = json.loads(body)
            if path.endswith("/campaigns"):
                assert payload[0]["isDemo"] is True and len(payload[0]["programs"]) == 2
            else:
                assert payload["status"] == "ok"
            print(f"PASS frontend compatibility: {path}")
        result = subprocess.run([shutil.which("python") or "python", str(ROOT / "tools/verify_stage1.py")],
                                cwd=ROOT, env=environment, check=False, timeout=45)
        if result.returncode:
            raise RuntimeError(f"Stage 1 smoke checks failed with exit {result.returncode}.")
        print("PASS Phase 02: all hosts, readiness distinctions, private-route exclusion, OpenAPI and legacy smoke.")
    finally:
        for process in reversed(processes):
            if process.poll() is None:
                process.terminate()
        for process in processes:
            try:
                process.wait(timeout=5)
            except subprocess.TimeoutExpired:
                process.kill()
                process.wait()
        for stream in streams:
            stream.close()


if __name__ == "__main__":
    main()
