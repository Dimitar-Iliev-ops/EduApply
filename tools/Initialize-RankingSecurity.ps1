# Add one narrowly scoped Ranking -> Admission credential; never print or replace existing credentials.
$ErrorActionPreference='Stop'
$taskDirectory=Join-Path (Split-Path $PSScriptRoot -Parent) '.local/security'
if (!(Test-Path -LiteralPath (Join-Path $taskDirectory 'initialized'))) {throw 'Initialize base security first.'}
$taskRecipientPath=Join-Path $taskDirectory 'admission.env'
$taskCallerPath=Join-Path $taskDirectory 'ranking.env'
$taskRecipientText=[IO.File]::ReadAllText($taskRecipientPath)
$taskCallerText=[IO.File]::ReadAllText($taskCallerPath)
function Read-RankingSnapshotValues([string]$text) {
    $values=@{}
    foreach($line in $text.Split("`n")) {if($line -and !$line.StartsWith('#') -and $line.Contains('=')) {$pair=$line.TrimEnd("`r").Split('=',2);$values[$pair[0]]=$pair[1]}}
    return $values
}
$taskRecipient=Read-RankingSnapshotValues $taskRecipientText
$taskCaller=Read-RankingSnapshotValues $taskCallerText
$taskScopeKey=$taskRecipient.Keys | Where-Object {$_ -match '^InternalAuthentication__Credentials__\d+__Scopes__\d+$' -and $taskRecipient[$_] -eq 'admission.ranking.snapshot'}
if ($taskScopeKey) {
    $taskPrefix=$taskScopeKey -replace '__Scopes__\d+$',''
    $taskToken=$taskCaller['InternalApis__Snapshots__BearerToken']
    if (!$taskToken -or $taskRecipient["${taskPrefix}__ClientId"] -ne 'ranking' -or $taskRecipient["${taskPrefix}__Sha256"] -ne [Convert]::ToHexString([Security.Cryptography.SHA256]::HashData([Text.Encoding]::UTF8.GetBytes($taskToken)))) {throw 'Existing ranking snapshot configuration is partial or inconsistent; inspect privately. No values were overwritten.'}
    Write-Output 'Existing matching ranking snapshot credential preserved.'
    return
}
if ($taskCaller.Keys | Where-Object {$_ -like 'InternalApis__Snapshots__*'}) {throw 'Custom/partial Ranking client configuration exists. No values were overwritten.'}
$taskIndex=0
while ($taskRecipient.ContainsKey("InternalAuthentication__Credentials__${taskIndex}__ClientId")) {$taskIndex++}
$taskToken=[Convert]::ToHexString([Security.Cryptography.RandomNumberGenerator]::GetBytes(32))
$taskHash=[Convert]::ToHexString([Security.Cryptography.SHA256]::HashData([Text.Encoding]::UTF8.GetBytes($taskToken)))
$taskCertificate=[Security.Cryptography.X509Certificates.X509CertificateLoader]::LoadCertificateFromFile((Join-Path $taskDirectory 'admission/tls.crt'))
try {$taskPin=[Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($taskCertificate.RawData))} finally {$taskCertificate.Dispose()}
$taskRecipientAppend=@("InternalAuthentication__Credentials__${taskIndex}__ClientId=ranking","InternalAuthentication__Credentials__${taskIndex}__Sha256=$taskHash","InternalAuthentication__Credentials__${taskIndex}__Scopes__0=admission.ranking.snapshot")
$taskCallerAppend=@('InternalApis__Snapshots__BaseAddress=https://admission-api:8443/',"InternalApis__Snapshots__BearerToken=$taskToken","InternalApis__Snapshots__ServerCertificateSha256=$taskPin")
try {
    [IO.File]::WriteAllText($taskRecipientPath,$taskRecipientText.TrimEnd()+"`n"+($taskRecipientAppend -join "`n")+"`n",[Text.UTF8Encoding]::new($false))
    [IO.File]::WriteAllText($taskCallerPath,$taskCallerText.TrimEnd()+"`n"+($taskCallerAppend -join "`n")+"`n",[Text.UTF8Encoding]::new($false))
} catch {
    [IO.File]::WriteAllText($taskRecipientPath,$taskRecipientText,[Text.UTF8Encoding]::new($false))
    [IO.File]::WriteAllText($taskCallerPath,$taskCallerText,[Text.UTF8Encoding]::new($false))
    throw 'RankingSnapshot credential update failed; original configuration restored. Inspect privately.'
}
Write-Output 'Added scoped Ranking snapshot credentials to private owner files; existing signing/session/provisioning material preserved. No secret values displayed.'
