"""Real HTTPS/YARP/SQL commission lifecycle, using real short UTC windows, never a production clock override.
Reuses Phase 06 candidate verification. About 4 minutes includes real deadline waits.
Requires Debug build, Initialize-Security.ps1 and idle native ports. Retains synthetic dev data/private documents.
"""
from datetime import datetime, timezone
import json
import secrets
import time
import urllib.request
import uuid
import verify_phase6 as candidate_flow

native = candidate_flow.native


def wait_until(value, purpose):
    target = datetime.fromisoformat(value)
    while True:
        remaining = (target-datetime.now(timezone.utc)).total_seconds()
        if remaining <= 0:
            break
        print('Waiting for real '+purpose+' UTC boundary ('+str(round(remaining))+' seconds).', flush=True)
        time.sleep(min(15, remaining+0.05))


def review_flow(admin_browser, candidate, access, admin, app, campaign, stage, pdf):
    password = secrets.token_hex(24)+'!aA1'
    account = {'firstName': 'Synthetic', 'lastName': 'Reviewer', 'email': 'review-'+secrets.token_hex(8)+'@example.test', 'password': password}
    status, _ = admin_browser.send('POST', '/api/admin/users/commission', account, admin)
    assert status == 201, ('Create commission account', status)
    member = native.Browser()
    member.token()
    status, session = member.send('POST', '/api/auth/login', {'email': account['email'], 'password': password})
    assert status == 200
    token = session['accessToken']
    path = '/api/commission/applications/'+str(app['application']['id'])
    own = '/api/applications/'+str(app['application']['id'])
    status, queue = member.send('GET', '/api/commission/applications?campaignId='+str(campaign['id']), access=token)
    assert status == 200 and queue['totalCount'] == 1
    assert candidate.send('GET', path, access=access)[0] == 403
    assert admin_browser.send('GET', path, access=admin)[0] == 403
    status, schema = member.send('GET', '/docs/admission/openapi.json')
    assert status == 200
    for suffix in ('', '/start-review', '/approve', '/return', '/reviews', '/documents/{documentId}'):
        assert '/api/commission/applications/{id}'+suffix in schema['paths']
    wait_until(stage['reviewOpenUtc'], 'review opening')
    status, detail = member.send('POST', path+'/start-review', {'rowVersion': app['application']['rowVersion']}, token)
    assert status == 200 and detail['application']['status'] == 'UnderReview', ('Start review', status)
    document = detail['submission']['payload']['documents'][0]['id']
    request = urllib.request.Request(member.origin+path+'/documents/'+document+'?preview=true', headers={'Authorization': 'Bearer '+token})
    with member.opener.open(request, timeout=15) as response:
        assert response.read() == pdf and response.headers['X-Content-Type-Options'] == 'nosniff'

    def decision(value, comment=None):
        return {'rowVersion': value['application']['rowVersion'], 'reviewRowVersion': value['reviews'][-1]['rowVersion'], 'comment': comment}

    assert member.send('POST', path+'/return', decision(detail, ' '), token)[0] == 400
    status, returned = member.send('POST', path+'/return', decision(detail, 'Please correct the previous school name.'), token)
    assert status == 200 and returned['application']['status'] == 'ReturnedForCorrection'
    status, history = candidate.send('GET', own+'/reviews', access=access)
    assert status == 200 and history[0]['comment'] == 'Please correct the previous school name.'
    status, corrected = candidate.send('PUT', own, {'rowVersion': returned['application']['rowVersion'], 'previousSchoolName': 'Corrected synthetic school'}, access)
    assert status == 200
    status, old = member.send('GET', path, access=token)
    assert status == 200 and old['submission']['payload']['previousSchoolName'] == 'Synthetic verification school'
    status, submitted = candidate.send('POST', own+'/resubmit', {'rowVersion': corrected['application']['rowVersion'], 'requestId': str(uuid.uuid4())}, access)
    assert status == 200 and submitted['application']['submissionRevision'] == 2
    status, second = member.send('POST', path+'/start-review', {'rowVersion': submitted['application']['rowVersion']}, token)
    assert status == 200
    status, approved = member.send('POST', path+'/approve', decision(second, 'Submitted evidence checked.'), token)
    assert status == 200 and approved['application']['status'] == 'Approved' and len(approved['reviews']) == 2
    assert member.send('POST', path+'/approve', decision(second), token)[0] == 409
    assert candidate.send('PUT', own, {'rowVersion': approved['application']['rowVersion'], 'previousSchoolName': 'Forbidden'}, access)[0] == 409
    status, counts = member.send('GET', '/api/commission/dashboard?campaignId='+str(campaign['id']), access=token)
    assert status == 200 and counts['totalSubmittedApplications'] == 1 and counts['approvedApplications'] == 1 and counts['pendingReviews'] == 0
    direct = native.Browser('admission')
    ranking_credential = native.settings('ranking')['InternalApis__Admission__BearerToken']
    eligibility = '/internal/v1/ranking-eligibility?campaignId='+str(campaign['id'])+'&stageId='+str(stage['id'])
    assert direct.send('GET', eligibility)[0] == 401
    assert direct.send('GET', eligibility, access=native.settings('identity')['InternalApis__Admission__BearerToken'])[0] == 403
    assert member.send('GET', eligibility, access=ranking_credential)[0] == 404
    print('PASS native commission: real queue/document inspection/start/return/comment/correction/resubmit/approval/history/concurrency denial/dashboard/roles/OpenAPI.', flush=True)
    wait_until(stage['rankingAvailableUtc'], 'ranking availability')
    status, result = direct.send('GET', eligibility, access=ranking_credential)
    assert status == 200 and result['totalCount'] == 1 and not result['isSnapshot']
    assert result['items'][0]['applicationId'] == app['application']['id'] and result['items'][0]['submissionRevision'] == 2
    assert 'personalInformation' not in json.dumps(result) and 'email' not in json.dumps(result)
    print('PASS native scoped internal eligibility: approved revision only, real UTC ranking gate, no personal/security payload, public internal-route denial.', flush=True)


if __name__ == '__main__':
    candidate_flow.main(review_phase=True, review_callback=review_flow)
