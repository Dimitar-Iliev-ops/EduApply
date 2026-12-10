"""Real HTTPS/YARP/SQL Phase 05 verification. No tokens/credentials are printed.
Requires Initialize-Security.ps1 and a validated Debug build; preserves Stage 1.
Synthetic configuration and an optional random-password local smoke admin remain in development databases.
"""
from datetime import datetime, timedelta, timezone
import json
import os
from pathlib import Path
import secrets
import socket
import subprocess
import time
import urllib.error
import verify_phase4 as native

def main():
    for ports in native.PORTS.values():
        for port in ports:
            with socket.socket() as probe:
                probe.settimeout(0.2)
                assert probe.connect_ex(('127.0.0.1', port)) != 0, 'A required development port is already in use.'
    credentials = native.SECURITY / 'phase05-smoke-admin.json'
    if credentials.exists():
        account = json.loads(credentials.read_text(encoding='utf-8'))
    else:
        account = {'email': 'phase05-' + secrets.token_hex(8) + '@example.test', 'password': secrets.token_hex(32) + '!aA1'}
        # Inherits the private security directory's Windows ACLs; never committed or served.
        with credentials.open('x', encoding='utf-8') as output: json.dump(account, output)
    try:
        for owner in ('identity', 'admission', 'ranking'):
            env = native.settings(owner)
            if owner == 'identity':
                env['DevelopmentAccounts__Administrator__Email'] = account['email']
                env['DevelopmentAccounts__Administrator__Password'] = account['password']
            result = subprocess.run([str(native.DOTNET), str(native.assembly(owner)), '--migrate'], env=env,
                cwd=native.assembly(owner).parents[3], capture_output=True, timeout=60,
                creationflags=subprocess.CREATE_NO_WINDOW if os.name == 'nt' else 0)
            assert result.returncode == 0, ('Owning migration failed', owner)
            print(owner + ': migrations/initialization exit 0', flush=True)
        for owner in native.PORTS: native.start(owner)
        browser = native.Browser()
        for _ in range(10):
            try:
                if browser.send('GET', '/health/ready')[0] == 200: break
            except (urllib.error.URLError, TimeoutError, ConnectionError): pass
            time.sleep(0.5)
        else: raise AssertionError('Native readiness did not reach 200.')
        browser.token()
        status, session = browser.send('POST', '/api/auth/login', account)
        assert status == 200, ('Admin login', status)
        access = session['accessToken']
        tag = secrets.token_hex(6).upper()
        def create(resource, body):
            status, value = browser.send('POST', '/api/admin/' + resource, body, access)
            assert status == 201, ('Create', resource, status)
            return value
        campaign = create('campaigns', {'name': 'Verification ' + tag, 'academicYearStart': 2027, 'admissionInformation': 'Synthetic development verification configuration'})
        school = create('schools', {'code': tag, 'name': 'Verification school ' + tag, 'city': 'Sofia'})
        program = create('programs', {'schoolId': school['id'], 'code': tag, 'name': 'Verification program ' + tag, 'specialty': 'Programming', 'studyProfile': 'STEM'})
        subject = create('subjects', {'code': tag, 'name': 'Verification subject ' + tag, 'minimumScore': 0, 'maximumScore': 100, 'resultType': 'ExamScore'})
        formula = create('formulas', {'name': 'Verification formula ' + tag, 'strategyKey': 'WeightedExams', 'maximumScore': 100, 'components': [{'subjectId': subject['id'], 'coefficient': 1}]})
        school_class = create('classes', {'campaignId': campaign['id'], 'schoolId': school['id'], 'programId': program['id'], 'code': tag, 'name': 'Verification class ' + tag, 'capacity': 26, 'scoreFormulaId': formula['id']})
        opening = datetime.now(timezone.utc) + timedelta(days=1)
        stage = {'campaignId': campaign['id'], 'name': 'Verification stage', 'sequence': 1}
        for field, days in [('applicationsOpenUtc', 0), ('applicationsCloseUtc', 1), ('reviewOpenUtc', 1), ('correctionDeadlineUtc', 2), ('reviewCloseUtc', 3), ('rankingAvailableUtc', 4), ('publicationNotBeforeUtc', 5)]:
            stage[field] = (opening + timedelta(days=days)).isoformat()
        create('stages', stage)
        assert browser.send('GET', '/api/v1/admission/campaigns/' + str(campaign['id']))[0] == 404
        assert browser.send('POST', '/api/admin/campaigns/' + str(campaign['id']) + '/activate', {'rowVersion': campaign['rowVersion']}, access)[0] == 200
        for resource, value in [('campaigns', campaign), ('schools', school), ('programs', program), ('classes', school_class), ('subjects', subject), ('formulas', formula)]:
            assert browser.send('GET', '/api/v1/admission/' + resource + '/' + str(value['id']))[0] == 200
        for resource in ('campaigns', 'stages', 'schools', 'programs', 'classes', 'subjects', 'formulas'):
            assert browser.send('GET', '/api/admin/' + resource, access=access)[0] == 200
            assert browser.send('GET', '/api/admin/' + resource)[0] == 401
        class_update = {'campaignId': campaign['id'], 'schoolId': school['id'], 'programId': program['id'], 'code': tag, 'name': 'Invalid historical edit', 'capacity': 1, 'scoreFormulaId': formula['id'], 'rowVersion': school_class['rowVersion']}
        assert browser.send('PUT', '/api/admin/classes/' + str(school_class['id']), class_update, access)[0] == 409
        version_update = {'name': 'Verification formula v2 ' + tag, 'strategyKey': 'NormalizedWeightedExams', 'maximumScore': 100, 'components': [{'subjectId': subject['id'], 'coefficient': 0.5}], 'rowVersion': formula['rowVersion']}
        code, version = browser.send('PUT', '/api/admin/formulas/' + str(formula['id']), version_update, access)
        assert code == 200 and version['version'] == 2
        assert browser.send('GET', '/api/v1/admission/formulas/' + str(version['id']))[0] == 404
        status, schema = browser.send('GET', '/docs/admission/openapi.json')
        assert status == 200
        assert all('/api/admin/' + resource in schema['paths'] for resource in ('campaigns','stages','schools','programs','classes','subjects','formulas'))
        assert browser.send('GET', '/internal/v1/candidate-profiles/unknown')[0] == 404
        print('PASS native TLS/YARP: seven admin resources, public activation filtering, immutable class history, formula versions, Swagger and internal denial.', flush=True)
    finally:
        for owner in list(native.PROCESSES): native.stop(owner)
        for log in native.LOGS: log.close()
        print('Stopped only verification-owned native processes. Synthetic development data retained; Stage 1 unchanged.', flush=True)

if __name__ == '__main__': main()
