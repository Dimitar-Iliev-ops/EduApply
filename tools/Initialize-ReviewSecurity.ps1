# Add one narrowly scoped Ranking -> Admission credential; never print or replace existing credentials.
$ErrorActionPreference='Stop'
$taskDirectory=Join-Path (Split-Path $PSScriptRoot -Parent) '.local/security'
if (!(Test-Path -LiteralPath (Join-Path $taskDirectory 'initialized'))) {throw 'Initialize base security first.'}
$taskAdmissionPath=Join-Path $taskDirectory 'admission.env'
$taskRankingPath=Join-Path $taskDirectory 'ranking.env'
$taskAdmissionText=[IO.File]::ReadAllText($taskAdmissionPath)
$taskRankingText=[IO.File]::ReadAllText($taskRankingPath)
function Read-ReviewValues([string]$text) {
    $values=@{}
    foreach($line in $text.Split("`n")) {if($line -and !$line.StartsWith('#') -and $line.Contains('=')) {$pair=$line.TrimEnd("`r").Split('=',2);$values[$pair[0]]=$pair[1]}}
    return $values
}
$taskAdmission=Read-ReviewValues $taskAdmissionText
$taskRanking=Read-ReviewValues $taskRankingText
$taskScopeKey=$taskAdmission.Keys | Where-Object {$_ -match '^InternalAuthentication__Credentials__\d+__Scopes__\d+$' -and $taskAdmission[$_] -eq 'admission.eligibility.read'}
if ($taskScopeKey) {
    $taskPrefix=$taskScopeKey -replace '__Scopes__\d+$',''
    $taskToken=$taskRanking['InternalApis__Admission__BearerToken']
    if (!$taskToken -or $taskAdmission["${taskPrefix}__ClientId"] -ne 'ranking' -or $taskAdmission["${taskPrefix}__Sha256"] -ne [Convert]::ToHexString([Security.Cryptography.SHA256]::HashData([Text.Encoding]::UTF8.GetBytes($taskToken)))) {throw 'Existing eligibility configuration is partial or inconsistent; inspect privately. No values were overwritten.'}
    Write-Output 'Existing matching review eligibility credential preserved.'
    return
}
if ($taskRanking.Keys | Where-Object {$_ -like 'InternalApis__Admission__*'}) {throw 'Custom/partial Admission client configuration exists. No values were overwritten.'}
$taskIndex=0
while ($taskAdmission.ContainsKey("InternalAuthentication__Credentials__${taskIndex}__ClientId")) {$taskIndex++}
$taskToken=[Convert]::ToHexString([Security.Cryptography.RandomNumberGenerator]::GetBytes(32))
$taskHash=[Convert]::ToHexString([Security.Cryptography.SHA256]::HashData([Text.Encoding]::UTF8.GetBytes($taskToken)))
$taskCertificate=[Security.Cryptography.X509Certificates.X509CertificateLoader]::LoadCertificateFromFile((Join-Path $taskDirectory 'admission/tls.crt'))
try {$taskPin=[Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($taskCertificate.RawData))} finally {$taskCertificate.Dispose()}
$taskAdmissionAppend=@("InternalAuthentication__Credentials__${taskIndex}__ClientId=ranking","InternalAuthentication__Credentials__${taskIndex}__Sha256=$taskHash","InternalAuthentication__Credentials__${taskIndex}__Scopes__0=admission.eligibility.read")
$taskRankingAppend=@('InternalApis__Admission__BaseAddress=https://admission-api:8443/',"InternalApis__Admission__BearerToken=$taskToken","InternalApis__Admission__ServerCertificateSha256=$taskPin")
try {
    [IO.File]::WriteAllText($taskAdmissionPath,$taskAdmissionText.TrimEnd()+"`n"+($taskAdmissionAppend -join "`n")+"`n",[Text.UTF8Encoding]::new($false))
    [IO.File]::WriteAllText($taskRankingPath,$taskRankingText.TrimEnd()+"`n"+($taskRankingAppend -join "`n")+"`n",[Text.UTF8Encoding]::new($false))
} catch {
    [IO.File]::WriteAllText($taskAdmissionPath,$taskAdmissionText,[Text.UTF8Encoding]::new($false))
    [IO.File]::WriteAllText($taskRankingPath,$taskRankingText,[Text.UTF8Encoding]::new($false))
    throw 'Review credential update failed; original configuration restored. Inspect privately.'
}
Write-Output 'Added scoped Ranking eligibility credentials to private owner files; existing signing/session/provisioning material preserved. No secret values displayed.'
