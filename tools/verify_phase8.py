"""Real TLS/YARP/Admission SQL/Ranking Strategy verification, reusing the Candidate driver.
Run after a Debug build and Initialize-ScoringSecurity.ps1 with native ports idle.
Preserves prior data, retains synthetic examples, never prints credentials or sends personal data to Ranking.
"""
import copy
import secrets
import verify_phase6 as candidate_flow

native = candidate_flow.native
configuration = {}


def configure(browser, admin, campaign, school, program, exam, grade, create):
    formula_body = {'name': 'Strategy verification '+secrets.token_hex(6), 'strategyKey': 'ExamAndGrade', 'maximumScore': 240,
        'components': [{'subjectId': exam['id'], 'coefficient': 2}, {'subjectId': grade['id'], 'coefficient': 40}]}
    formula = create('formulas', formula_body)
    new_class = create('classes', {'campaignId': campaign['id'], 'schoolId': school['id'], 'programId': program['id'],
        'code': 'SCORE'+secrets.token_hex(6).upper(), 'name': 'Strategy verification class', 'capacity': 26, 'scoreFormulaId': formula['id']})
    configuration.update({'formula': formula, 'class': new_class, 'body': formula_body, 'exam': exam, 'grade': grade})
    return [new_class]


def score_flow(admin_browser, candidate, access, admin, app, campaign, stage, pdf):
    path = '/api/applications/'+str(app['application']['id'])+'/score-preview'
    status, preview = candidate.send('GET', path, access=access)
    assert status == 200 and len(preview['classes']) == 3 and preview['inputSource'] == 'Submitted'
    scores = {c['classId']: c['calculation'] for c in preview['classes']}
    mixed = scores[configuration['class']['id']]
    assert mixed['isValid'] and mixed['totalScore'] == 207.75 and mixed['formulaVersion'] == 1 and mixed['policyVersion'] == 'FinalOnly-v1'
    assert any(v['totalScore'] == 90.87 for v in scores.values())
    exam, grade = configuration['exam']['id'], configuration['grade']['id']
    examples = [
        ({'name': 'Raw unsaved', 'strategyKey': 'WeightedExams', 'maximumScore': 106, 'components': [{'subjectId': exam, 'coefficient': 1}, {'subjectId': grade, 'coefficient': 1}]}, [{'subjectId': exam, 'score': 85.1234}, {'subjectId': grade, 'score': 5.75}], 90.87),
        ({'name': 'Normalized unsaved', 'strategyKey': 'NormalizedWeightedExams', 'maximumScore': 100, 'components': [{'subjectId': exam, 'coefficient': 1}, {'subjectId': grade, 'coefficient': 1}]}, [{'subjectId': exam, 'score': 85.1234}, {'subjectId': grade, 'score': 5.75}], 89.44),
        (configuration['body'], [{'subjectId': exam, 'score': 85.1234}, {'subjectId': grade, 'score': 5.75}], 207.75),
        ({'name': 'Specialized unsaved', 'strategyKey': 'SpecializedProgram', 'maximumScore': 200, 'entranceSubjectId': exam, 'minimumEntranceScore': 50, 'components': [{'subjectId': exam, 'coefficient': 2}]}, [{'subjectId': exam, 'score': 85.1234}], 170.25)
    ]
    for formula, results, total in examples:
        status, example = admin_browser.send('POST', '/api/admin/formulas/preview', {'formula': formula, 'version': 7, 'results': results}, admin)
        assert status == 200 and example['isValid'] and example['totalScore'] == total and example['formulaVersion'] == 7 and example['formulaId'] is None, ('Unsaved strategy', formula['strategyKey'], status)
        assert example['components'] and example['humanReadableFormula']
    status, available = admin_browser.send('GET', '/api/admin/formulas/strategies', access=admin)
    assert status == 200 and len(available) == 4
    updated = copy.deepcopy(configuration['body'])
    updated.update({'name': 'Strategy version two', 'maximumScore': 140, 'rowVersion': configuration['formula']['rowVersion']})
    updated['components'][0]['coefficient'] = 1
    status, version = admin_browser.send('PUT', '/api/admin/formulas/'+str(configuration['formula']['id']), updated, admin)
    assert status == 200 and version['version'] == 2
    status, pinned = candidate.send('GET', path+'?classId='+str(configuration['class']['id']), access=access)
    assert status == 200 and pinned['classes'][0]['calculation']['formulaVersion'] == 1 and pinned['classes'][0]['calculation']['totalScore'] == 207.75
    password = secrets.token_hex(24)+'!aA1'
    account = {'firstName': 'Synthetic', 'lastName': 'ScoringReviewer', 'email': 'score-review-'+secrets.token_hex(8)+'@example.test', 'password': password}
    assert admin_browser.send('POST', '/api/admin/users/commission', account, admin)[0] == 201
    member = native.Browser(); member.token()
    status, session = member.send('POST', '/api/auth/login', {'email': account['email'], 'password': password})
    assert status == 200
    status, reviewed = member.send('GET', '/api/commission/applications/'+str(app['application']['id'])+'/score-preview', access=session['accessToken'])
    assert status == 200 and reviewed['classes'] == preview['classes'] and reviewed['submissionRevision'] == 1
    assert candidate.send('POST', '/api/admin/formulas/preview', {}, access)[0] == 403
    stranger = native.Browser(); stranger.token()
    identity = {'firstName': 'Synthetic', 'lastName': 'OtherCandidate', 'email': 'other-score-'+secrets.token_hex(8)+'@example.test', 'password': password, 'confirmPassword': password}
    assert stranger.send('POST', '/api/auth/register', identity)[0] == 201
    status, session = stranger.send('POST', '/api/auth/login', {'email': identity['email'], 'password': password})
    assert status == 200 and stranger.send('GET', path, access=session['accessToken'])[0] == 404
    direct = native.Browser('ranking')
    assert direct.send('GET', '/internal/v1/score-strategies')[0] == 401
    assert direct.send('GET', '/internal/v1/score-strategies', access=access)[0] == 401
    service_key = native.settings('admission')['InternalApis__Ranking__BearerToken']
    assert direct.send('GET', '/internal/v1/score-strategies', access=service_key)[0] == 200
    assert candidate.send('GET', '/internal/v1/score-strategies', access=service_key)[0] == 404
    status, schema = candidate.send('GET', '/docs/admission/openapi.json')
    assert status == 200 and '/api/admin/formulas/preview' in schema['paths'] and '/api/applications/{id}/score-preview' in schema['paths']
    assert schema['paths']['/api/commission/applications/{id}/score-preview']['get']['security'] == [{'Bearer': []}]
    print('PASS native TLS/YARP/SQL/Ranking: all four genuine strategies, unsaved admin examples, selected-class Candidate and frozen Commission previews, exact totals/breakdowns, immutable formula versions, scoped internal calls, cross-owner/role denial and Swagger.', flush=True)


if __name__ == '__main__':
    candidate_flow.main(review_callback=score_flow, configuration_callback=configure)
