"""Real Phase 06 TLS/YARP/SQL/file verification; consumes private dev credentials without printing them.
Run after a Debug solution build and Initialize-Security.ps1. Synthetic development rows/files remain.
Stops only processes started by this tool. Never modifies the Stage 1 source database.
"""
from datetime import datetime, timedelta, timezone
import json
import os
import secrets
import socket
import subprocess
import time
import urllib.error
import urllib.request
import uuid
import verify_phase4 as native

base_settings = native.settings


def settings(owner):
    env = base_settings(owner)
    if owner == 'admission':
        env['Documents__RootPath'] = str(native.SECURITY / 'candidate-documents')
    return env


native.settings = settings


def main(review_phase=False, review_callback=None, configuration_callback=None):
    for ports in native.PORTS.values():
        for port in ports:
            with socket.socket() as probe:
                probe.settimeout(0.2)
                assert probe.connect_ex(('127.0.0.1', port)) != 0, 'A required development port is already in use.'
    credentials = native.SECURITY / 'phase06-smoke-admin.json'
    if credentials.exists():
        account = json.loads(credentials.read_text(encoding='utf-8'))
    else:
        account = {'email': 'phase06-' + secrets.token_hex(8) + '@example.test', 'password': secrets.token_hex(32) + '!aA1'}
        with credentials.open('x', encoding='utf-8') as output:
            json.dump(account, output)
    try:
        for owner in ('identity', 'admission', 'ranking'):
            env = settings(owner)
            if owner == 'identity':
                env['DevelopmentAccounts__Administrator__Email'] = account['email']
                env['DevelopmentAccounts__Administrator__Password'] = account['password']
            result = subprocess.run([str(native.DOTNET), str(native.assembly(owner)), '--migrate'], env=env,
                cwd=native.assembly(owner).parents[3], capture_output=True, timeout=60,
                creationflags=subprocess.CREATE_NO_WINDOW if os.name == 'nt' else 0)
            assert result.returncode == 0, ('Owning migration failed', owner)
            print(owner + ': migrations/initialization exit 0', flush=True)
        for owner in native.PORTS:
            native.start(owner)
        browser = native.Browser()
        for _ in range(20):
            try:
                if browser.send('GET', '/health/ready')[0] == 200:
                    break
            except (urllib.error.URLError, TimeoutError, ConnectionError):
                pass
            time.sleep(0.5)
        else:
            raise AssertionError('Native readiness did not reach 200.')
        browser.token()
        status, session = browser.send('POST', '/api/auth/login', account)
        assert status == 200, ('Admin login', status)
        admin = session['accessToken']
        tag = secrets.token_hex(6).upper()

        def create(resource, body):
            code, value = browser.send('POST', '/api/admin/' + resource, body, admin)
            assert code == 201, ('Create configuration', resource, code)
            return value

        campaign = create('campaigns', {'name': 'Candidate verification ' + tag, 'academicYearStart': 2027})
        school = create('schools', {'code': tag, 'name': 'Verification school ' + tag, 'city': 'Sofia'})
        program = create('programs', {'schoolId': school['id'], 'code': tag, 'name': 'Verification program ' + tag})
        exam = create('subjects', {'code': tag+'E', 'name': 'Verification exam', 'minimumScore': 0, 'maximumScore': 100, 'resultType': 'ExamScore'})
        grade = create('subjects', {'code': tag+'G', 'name': 'Verification grade', 'minimumScore': 2, 'maximumScore': 6, 'resultType': 'Grade'})
        formula = create('formulas', {'name': 'Verification formula '+tag, 'strategyKey': 'WeightedExams', 'maximumScore': 106,
            'components': [{'subjectId': exam['id'], 'coefficient': 1}, {'subjectId': grade['id'], 'coefficient': 1}]})
        classes = [create('classes', {'campaignId': campaign['id'], 'schoolId': school['id'], 'programId': program['id'], 'code': tag+str(n),
            'name': 'Verification class '+str(n), 'capacity': 26, 'scoreFormulaId': formula['id']}) for n in (1, 2)]
        if configuration_callback:
            classes.extend(configuration_callback(browser, admin, campaign, school, program, exam, grade, create))
        opening = datetime.now(timezone.utc) + timedelta(seconds=15)
        body = {'campaignId': campaign['id'], 'name': 'Verification stage', 'sequence': 1}
        for field, days in [('applicationsOpenUtc', 0), ('applicationsCloseUtc', 1), ('reviewOpenUtc', 1), ('correctionDeadlineUtc', 2), ('reviewCloseUtc', 3), ('rankingAvailableUtc', 4), ('publicationNotBeforeUtc', 5)]:
            body[field] = (opening + timedelta(days=days)).isoformat()
        if review_phase:
            for field, seconds in [('applicationsOpenUtc', 0), ('applicationsCloseUtc', 90), ('reviewOpenUtc', 90), ('correctionDeadlineUtc', 210), ('reviewCloseUtc', 240), ('rankingAvailableUtc', 240), ('publicationNotBeforeUtc', 270)]:
                body[field] = (opening + timedelta(seconds=seconds)).isoformat()
        stage = create('stages', body)
        assert browser.send('POST', '/api/admin/campaigns/'+str(campaign['id'])+'/activate', {'rowVersion': campaign['rowVersion']}, admin)[0] == 200
        candidate = native.Browser()
        candidate.token()
        password = secrets.token_hex(24)+'!aA1'
        registration = {'firstName': 'Synthetic', 'lastName': 'Candidate', 'email': 'candidate-'+tag+'@example.test', 'password': password, 'confirmPassword': password}
        assert candidate.send('POST', '/api/auth/register', registration)[0] == 201
        status, session = candidate.send('POST', '/api/auth/login', {'email': registration['email'], 'password': password})
        assert status == 200
        access = session['accessToken']
        status, profile = candidate.send('GET', '/api/candidates/me', access=access)
        assert status == 200
        assert candidate.send('PUT', '/api/candidates/me', {'dateOfBirth': '2012-01-15', 'city': 'Sofia', 'addressLine': 'Synthetic verification address', 'rowVersion': profile['rowVersion']}, access)[0] == 200
        status, app = candidate.send('POST', '/api/applications', {'campaignId': campaign['id'], 'stageId': stage['id']}, access)
        assert status == 201, ('Draft', status)
        path = '/api/applications/'+str(app['application']['id'])

        def edit(suffix, payload):
            nonlocal app
            payload['rowVersion'] = app['application']['rowVersion']
            status, app = candidate.send('PUT', path+suffix, payload, access)
            assert status == 200, ('Candidate edit', suffix, status)

        edit('', {'previousSchoolName': 'Synthetic verification school'})
        edit('/exam-results', {'results': [{'subjectId': exam['id'], 'score': 85.1234}, {'subjectId': grade['id'], 'score': 5.75}]})
        edit('/preferences', {'classIds': [c['id'] for c in classes]})
        edit('/preferences', {'classIds': [c['id'] for c in reversed(classes)]})
        boundary = 'EduApply'+secrets.token_hex(16)
        pdf = b'%PDF-1.7\nSynthetic private native fixture\n%%EOF\n'
        fields = {'rowVersion': app['application']['rowVersion'], 'category': 'EducationCertificate'}
        parts = [f'--{boundary}\r\nContent-Disposition: form-data; name="{key}"\r\n\r\n{value}\r\n'.encode() for key,value in fields.items()]
        parts.append(f'--{boundary}\r\nContent-Disposition: form-data; name="file"; filename="certificate.pdf"\r\nContent-Type: application/pdf\r\n\r\n'.encode()+pdf+b'\r\n')
        parts.append(f'--{boundary}--\r\n'.encode())
        request = urllib.request.Request(candidate.origin+path+'/documents', data=b''.join(parts), method='POST',
            headers={'Authorization': 'Bearer '+access, 'Content-Type': 'multipart/form-data; boundary='+boundary})
        with candidate.opener.open(request, timeout=15) as response:
            assert response.status == 200
            app = json.load(response)
        document_path = path+'/documents/'+app['documents'][0]['id']
        assert native.Browser().send('GET', document_path)[0] == 401
        request = urllib.request.Request(candidate.origin+document_path+'?preview=true', headers={'Authorization': 'Bearer '+access})
        with candidate.opener.open(request, timeout=15) as response:
            assert response.read() == pdf and response.headers['X-Content-Type-Options'] == 'nosniff'
            assert response.headers['Content-Disposition'].startswith('inline')
        status, schema = candidate.send('GET', '/docs/admission/openapi.json')
        assert status == 200
        for suffix in ('', '/exam-results', '/preferences', '/documents', '/history', '/validation', '/submit', '/resubmit'):
            assert '/api/applications/{id}'+suffix in schema['paths'], ('OpenAPI', suffix)
        assert 'multipart/form-data' in schema['paths']['/api/applications/{id}/documents']['post']['requestBody']['content']
        wait = (opening-datetime.now(timezone.utc)).total_seconds()
        if wait > 0:
            time.sleep(wait+0.05)
        status, validation = candidate.send('GET', path+'/validation', access=access)
        assert status == 200 and validation['canSubmitNow'] and validation['isComplete']
        command = {'rowVersion': app['application']['rowVersion'], 'requestId': str(uuid.uuid4())}
        status, submitted = candidate.send('POST', path+'/submit', command, access)
        assert status == 200 and submitted['application']['status'] == 'Submitted', ('Submit', status)
        status, replay = candidate.send('POST', path+'/submit', command, access)
        assert status == 200 and replay['application']['rowVersion'] == submitted['application']['rowVersion']
        assert candidate.send('PUT', path, {'rowVersion': submitted['application']['rowVersion'], 'previousSchoolName': 'Forbidden change'}, access)[0] == 409
        native.stop('admission'); native.start('admission')
        for _ in range(20):
            try:
                if native.Browser('admission').send('GET', '/health/ready')[0] == 200:
                    break
            except (urllib.error.URLError, TimeoutError, ConnectionError):
                pass
            time.sleep(0.5)
        else:
            raise AssertionError('Admission restart failed.')
        status, persisted = candidate.send('GET', path, access=access)
        assert status == 200 and persisted['lastSubmission']['revision'] == 1
        assert persisted['application']['registrationNumber'] == submitted['application']['registrationNumber']
        with candidate.opener.open(request, timeout=15) as response:
            assert response.read() == pdf
        print('PASS native TLS/YARP/SQL: registration/profile/draft/results/grade/reorder/private multipart upload/preview/validation/submit/replay/immutability/OpenAPI.', flush=True)
        print('PASS Admission restart retained SQL submission, registration number, snapshot and protected document bytes.', flush=True)
        if review_callback:
            review_callback(browser, candidate, access, admin, persisted, campaign, stage, pdf)
    finally:
        for owner in list(native.PROCESSES):
            native.stop(owner)
        for log in native.LOGS:
            log.close()
        print('Stopped only verification-owned native processes. Synthetic data retained; Stage 1 unchanged.', flush=True)


if __name__ == '__main__':
    main()
