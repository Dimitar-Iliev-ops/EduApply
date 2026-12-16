"""Verify native HTTPS authentication against the three development-owned LocalDB databases.
Requires Initialize-Security.ps1 and a validated Debug build. Prints statuses only, never credentials/tokens.
Synthetic candidate accounts remain in the development databases as persistence evidence. Stage 1 is untouched.
"""
from pathlib import Path
import http.cookiejar
import json
import os
import secrets
import socket
import ssl
import subprocess
import time
import urllib.error
import urllib.request

ROOT = Path(__file__).resolve().parents[1]
SECURITY = ROOT / '.local' / 'security'
DOTNET = ROOT / '.tools' / 'dotnet' / 'dotnet.exe'
PORTS = {'identity': (5211, 7211), 'admission': (5201, 7201), 'ranking': (5203, 7203), 'gateway': (5210, 7210)}
PROCESSES = {}
LOGS = []

def settings(owner):
    env = {k: v for k, v in os.environ.items() if not k.startswith(('Authentication__', 'Signing__', 'InternalApis__', 'InternalAuthentication__', 'Kestrel__', 'DataProtection__', 'DevelopmentAccounts__', 'PasswordReset__'))}
    for line in (SECURITY / (owner + '.env')).read_text(encoding='utf-8').splitlines():
        if line and not line.startswith('#'):
            key, value = line.split('=', 1)
            env[key] = value
    env['ASPNETCORE_ENVIRONMENT'] = 'Development'
    env['DOTNET_ROOT'] = str(DOTNET.parent)
    env['Kestrel__Endpoints__Http__Url'] = 'http://127.0.0.1:' + str(PORTS[owner][0])
    env['Kestrel__Endpoints__Https__Url'] = 'https://127.0.0.1:' + str(PORTS[owner][1])
    env['Kestrel__Certificates__Default__Path'] = str(SECURITY / owner / 'tls.pfx')
    if owner != 'gateway':
        connection = r'Server=(localdb)\MSSQLLocalDB;Database=' + owner.title() + 'Db;Integrated Security=true;TrustServerCertificate=True;Connect Timeout=5'
        env['Database__ConnectionString'] = connection
        env['Migration__ConnectionString'] = connection
    if owner == 'identity':
        env['DataProtection__KeyDirectory'] = str(SECURITY / 'dataprotection')
        env['DataProtection__CertificatePath'] = str(SECURITY / owner / 'tls.pfx')
    for client in ('Admission', 'Identity', 'SessionValidation', 'Ranking', 'Snapshots'):
        key = 'InternalApis__' + client + '__BaseAddress'
        if key in env:
            target = 'admission' if client in ('Admission','Snapshots') else 'ranking' if client == 'Ranking' else 'identity'
            env[key] = 'https://127.0.0.1:' + str(PORTS[target][1]) + '/'
    if owner == 'gateway':
        for target in ('identity', 'admission', 'ranking'):
            env['ReverseProxy__Clusters__' + target + '__Destinations__service__Address'] = 'https://127.0.0.1:' + str(PORTS[target][1]) + '/'
    return env

def assembly(owner):
    project = ROOT / 'src' / 'gateway' / 'EduApply.Gateway' if owner == 'gateway' else ROOT / 'src' / 'services' / owner.title() / ('EduApply.' + owner.title() + '.API')
    name = 'EduApply.Gateway' if owner == 'gateway' else 'EduApply.' + owner.title() + '.API'
    return project / 'bin' / 'Debug' / 'net10.0' / (name + '.dll')

def start(owner):
    log = open(ROOT / '.local' / ('phase04-native-' + owner + '.log'), 'ab')
    LOGS.append(log)
    PROCESSES[owner] = subprocess.Popen([str(DOTNET), str(assembly(owner))], env=settings(owner), cwd=assembly(owner).parents[3], stdout=log, stderr=log, creationflags=subprocess.CREATE_NO_WINDOW if os.name == 'nt' else 0)

def stop(owner):
    process = PROCESSES.pop(owner, None)
    if process:
        process.terminate()
        try: process.wait(timeout=10)
        except subprocess.TimeoutExpired: process.kill(); process.wait(timeout=5)

class Browser:
    def __init__(self, owner='gateway', port=None, timeout=15):
        context = ssl.create_default_context(cafile=str(SECURITY / owner / 'tls.crt'))
        self.opener = urllib.request.build_opener(urllib.request.HTTPSHandler(context=context), urllib.request.HTTPCookieProcessor(http.cookiejar.CookieJar()))
        self.origin = 'https://localhost:' + str(port if port is not None else PORTS[owner][1])
        self.timeout = timeout
        self.csrf = None
    def send(self, method, path, body=None, access=None):
        headers = {}
        if self.csrf: headers['X-CSRF-TOKEN'] = self.csrf
        if access: headers['Authorization'] = 'Bearer ' + access
        data = None if body is None else json.dumps(body).encode()
        if data: headers['Content-Type'] = 'application/json'
        request = urllib.request.Request(self.origin + path, data=data, headers=headers, method=method)
        try:
            with self.opener.open(request, timeout=self.timeout) as response:
                payload = response.read()
                return response.status, json.loads(payload) if payload and 'json' in response.headers.get('Content-Type','') else None
        except urllib.error.HTTPError as error:
            return error.code, None
    def token(self):
        code, result = self.send('GET', '/api/auth/csrf')
        assert code == 200, ('csrf', code)
        self.csrf = result['requestToken']

def main():
    assert (SECURITY / 'initialized').exists(), 'Initialize local security first.'
    for owner, ports in PORTS.items():
        for port in ports:
            with socket.socket() as probe:
                probe.settimeout(0.2)
                assert probe.connect_ex(('127.0.0.1', port)) != 0, 'A required development port is already in use.'
    try:
        for owner in ('identity', 'admission', 'ranking'):
            result = subprocess.run([str(DOTNET), str(assembly(owner)), '--migrate'], env=settings(owner), cwd=assembly(owner).parents[3], capture_output=True, timeout=60, creationflags=subprocess.CREATE_NO_WINDOW if os.name == 'nt' else 0)
            assert result.returncode == 0, ('development migration failed', owner)
            print(owner + ': development migrations applied, exit 0')
        for owner in PORTS: start(owner)
        browser = Browser()
        for _ in range(6):
            try:
                if browser.send('GET', '/health/ready')[0] == 200: break
            except (urllib.error.URLError, TimeoutError, ConnectionError): pass
            time.sleep(0.5)
        else: raise AssertionError('Native service readiness timed out; inspect ignored logs privately.')
        print('HTTPS gateway and three SQL-backed owners ready: 200')
        browser.token()
        email = 'native-' + secrets.token_hex(8) + '@example.test'
        password = secrets.token_hex(24) + '!aA1'
        assert browser.send('POST', '/api/auth/register', {'firstName': 'Synthetic', 'lastName': 'NativeTest', 'email': email, 'password': password, 'confirmPassword': password})[0] == 201
        code, result = browser.send('POST', '/api/auth/login', {'email': email, 'password': password})
        assert code == 200 and result['user']['roles'] == ['Candidate']
        access = result['accessToken']
        assert browser.send('GET', '/api/auth/me', access=access)[0] == 200
        assert browser.send('GET', '/api/admin/users', access=access)[0] == 403
        assert browser.send('GET', '/internal/v1/identities/unknown')[0] == 404
        assert Browser('admission').send('PUT', '/internal/v1/candidate-profiles/unknown', {'fullName': 'Untrusted'})[0] == 401
        print('Native TLS registration/login/me/candidate permissions/internal denial passed')
        stop('identity'); start('identity')
        direct = Browser('identity')
        for _ in range(6):
            try:
                if direct.send('GET', '/health/ready')[0] == 200: break
            except (urllib.error.URLError, TimeoutError, ConnectionError): pass
            time.sleep(0.5)
        else: raise AssertionError('Identity restart failed.')
        code, rotated = browser.send('POST', '/api/auth/refresh')
        assert code == 200, ('refresh after restart', code)
        assert browser.send('GET', '/api/auth/me', access=rotated['accessToken'])[0] == 200
        assert browser.send('POST', '/api/auth/logout')[0] == 204
        assert browser.send('GET', '/api/auth/me', access=rotated['accessToken'])[0] == 401
        print('Identity restart retained account/session/encrypted Data Protection keys; refresh/logout/live revocation passed')
    finally:
        for owner in list(PROCESSES): stop(owner)
        for log in LOGS: log.close()
        print('Stopped all verification-owned native processes. No Stage 1 database was changed.')

if __name__ == '__main__': main()
