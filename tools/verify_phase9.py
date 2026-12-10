"""Real TLS/YARP/three SQL owners: approval, frozen ranking, review, publication and own outcome.
Run after build and Initialize-RankingSecurity.ps1 with native preview hosts stopped.
Retains only synthetic development evidence; no clock override or secret values are printed.
"""
import secrets
import uuid
import time
import verify_phase7 as review

candidate_flow=review.candidate_flow
native=candidate_flow.native
configuration={}


def configure(browser,admin,campaign,school,program,exam,grade,create):
    bg=create('subjects',{'code':'BG'+secrets.token_hex(6).upper(),'name':'Synthetic Bulgarian tie exam','minimumScore':0,'maximumScore':100,'resultType':'ExamScore'})
    status,classes=browser.send('GET','/api/admin/classes?campaignId='+str(campaign['id']),access=admin)
    assert status==200 and len(classes['items'])==2
    configuration.update({'math':exam['id'],'bg':bg['id'],'grade':grade['id'],'classes':[x['id'] for x in classes['items']]})
    return []


def ranking_flow(browser,candidate,access,admin,app,campaign,stage,pdf):
    review.review_flow(browser,candidate,access,admin,app,campaign,stage,pdf)
    # Real boundary waits may consume the short access-token lifetime; exercise normal cookie/CSRF refresh.
    browser.token();candidate.token()
    status,session=browser.send('POST','/api/auth/refresh')
    assert status==200,('Admin refresh after ranking gate',status)
    admin=session['accessToken']
    status,session=candidate.send('POST','/api/auth/refresh')
    assert status==200,('Candidate refresh after ranking gate',status)
    access=session['accessToken']
    request={'campaignId':campaign['id'],'stageId':stage['id'],'requestId':str(uuid.uuid4()),'tieBreak':{'mathematicsSubjectId':configuration['math'],'bulgarianSubjectId':configuration['bg'],'gradeSubjects':[{'classId':x,'subjectId':configuration['grade']} for x in configuration['classes']]}}
    status,ready=browser.send('POST','/api/rankings/validate',request,admin)
    assert status==200 and ready['isReady'] and ready['eligibleCandidateCount']==1
    status,first=browser.send('POST','/api/rankings/execute',request,admin)
    assert status==200 and first['status']=='Completed' and first['version']==1
    status,retry=browser.send('POST','/api/rankings/execute',request,admin)
    assert status==200 and retry['id']==first['id']
    root='/api/rankings/'+first['id']
    status,details=browser.send('GET',root,access=admin)
    assert status==200 and details['sourceHash']==ready['sourceHash'] and details['preservedInput']['candidates'][0]['submissionRevision']==2
    assert details['preservedInput']['tiePolicy']['missingOptional']=='RankBelowPresent'
    status,results=browser.send('GET',root+'/results',access=admin)
    assert status==200 and results['totalCount']==1 and results['items'][0]['scores'][0]['score']==90.87
    status,statistics=browser.send('GET',root+'/statistics',access=admin)
    assert status==200 and statistics['assignedCount']==1 and statistics['unassignedCount']==0 and statistics['availablePlaces']==52
    assert sum(x['assignedCount'] for x in statistics['classes'])==1
    assert candidate.send('GET',root+'/results',access=access)[0]==403
    status,mine=candidate.send('GET','/api/rankings/me',access=access)
    assert status==200 and mine['totalCount']==0
    assert candidate.send('POST','/api/rankings/execute',request,access)[0]==403
    request['requestId']=str(uuid.uuid4())
    status,second=browser.send('POST','/api/rankings/execute',request,admin)
    assert status==200 and second['status']=='Completed' and second['version']==2
    review.wait_until(stage['publicationNotBeforeUtc'],'publication')
    browser.token();candidate.token()
    status,session=browser.send('POST','/api/auth/refresh')
    assert status==200,('Admin refresh at publication',status)
    admin=session['accessToken']
    status,session=candidate.send('POST','/api/auth/refresh')
    assert status==200,('Candidate refresh at publication',status)
    access=session['accessToken']
    assert browser.send('POST',root+'/publish',{'rowVersion':first['rowVersion']},admin)[0]==409
    status,published=browser.send('POST','/api/rankings/'+second['id']+'/publish',{'rowVersion':second['rowVersion']},admin)
    assert status==200 and published['status']=='Published'
    status,mine=candidate.send('GET','/api/rankings/me',access=access)
    assert status==200 and mine['totalCount']==1 and mine['items'][0]['result']['applicationId']==app['application']['id']
    assert mine['items'][0]['runId']==second['id'] and mine['items'][0]['result']['reason']=='Assigned'
    request['requestId']=str(uuid.uuid4())
    assert browser.send('POST','/api/rankings/execute',request,admin)[0]==409
    status,history=browser.send('GET','/api/rankings?campaignId='+str(campaign['id']),access=admin)
    assert status==200 and history['totalCount']==2
    native.stop('ranking');native.start('ranking')
    for _ in range(20):
        try:
            if candidate.send('GET','/api/rankings/me',access=access)[0]==200: break
        except (native.urllib.error.URLError,TimeoutError,ConnectionError): pass
        time.sleep(0.5)
    else: raise AssertionError('Ranking restart readiness failed')
    status,retained=candidate.send('GET','/api/rankings/me',access=access)
    assert status==200 and retained==mine
    status,schema=candidate.send('GET','/docs/ranking/openapi.json')
    assert status==200 and schema['paths']['/api/rankings/execute']['post']['security']==[{'Bearer':[]}]
    assert candidate.send('GET','/internal/v1/ranking-inputs/'+ready['sourceSnapshotId'],access=native.settings('ranking')['InternalApis__Snapshots__BearerToken'])[0]==404
    print('PASS native three-owner ranking: real approval -> frozen snapshot -> exact per-class scores -> idempotent/versioned execution -> statistics/history -> authorized atomic publication -> own published outcome; Ranking restart retained every result.',flush=True)


if __name__=='__main__':
    candidate_flow.main(review_phase=True,review_callback=ranking_flow,configuration_callback=configure)
