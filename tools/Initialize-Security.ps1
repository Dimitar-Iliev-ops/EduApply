# Creates development-only credentials/certificates without displaying or overwriting them.
# Run with PowerShell 7. Secrets stay in ignored .local/security and never enter a Docker build context.
$ErrorActionPreference = 'Stop'
$taskRoot = Split-Path $PSScriptRoot -Parent
$taskDirectory = Join-Path $taskRoot '.local/security'
$taskMarker = Join-Path $taskDirectory 'initialized'
if (Test-Path -LiteralPath $taskMarker) { Write-Output 'Existing development security material preserved.'; & (Join-Path $PSScriptRoot 'Initialize-ReviewSecurity.ps1'); & (Join-Path $PSScriptRoot 'Initialize-ScoringSecurity.ps1')
    & (Join-Path $PSScriptRoot 'Initialize-RankingSecurity.ps1'); return }
if (Test-Path -LiteralPath $taskDirectory) { throw 'Partial security directory exists. Inspect it privately; no material was overwritten.' }
git -C $taskRoot check-ignore --quiet .local/security/probe
if ($LASTEXITCODE -ne 0) { throw 'Security material must be ignored.' }
New-Item -ItemType Directory -Path $taskDirectory | Out-Null
if ($IsWindows) {
    $taskAcl = Get-Acl -LiteralPath $taskDirectory
    $taskAcl.SetAccessRuleProtection($true, $false)
    $taskUser = [System.Security.Principal.WindowsIdentity]::GetCurrent().Name
    $taskAcl.AddAccessRule([System.Security.AccessControl.FileSystemAccessRule]::new($taskUser, 'FullControl', 'ContainerInherit,ObjectInherit', 'None', 'Allow'))
    $taskAcl.AddAccessRule([System.Security.AccessControl.FileSystemAccessRule]::new('SYSTEM', 'FullControl', 'ContainerInherit,ObjectInherit', 'None', 'Allow'))
    Set-Acl -LiteralPath $taskDirectory -AclObject $taskAcl
} else { throw 'This local helper currently supports Windows ACLs only; provision owner-readable container secrets separately on Linux.' }
function New-TaskSecret { [Convert]::ToHexString([System.Security.Cryptography.RandomNumberGenerator]::GetBytes(32)) }
function Get-TaskHash([string]$Value) { [Convert]::ToHexString([System.Security.Cryptography.SHA256]::HashData([System.Text.Encoding]::UTF8.GetBytes($Value))) }
function Write-TaskEnvironment([string]$Name, [System.Collections.IDictionary]$Values) {
    $taskLines = @('# Private generated development settings. Never commit or print.')
    foreach ($taskEntry in $Values.GetEnumerator()) { $taskLines += "$($taskEntry.Key)=$($taskEntry.Value)" }
    [System.IO.File]::WriteAllLines((Join-Path $taskDirectory "$Name.env"), $taskLines, [System.Text.UTF8Encoding]::new($false))
}
$taskSigning = [System.Security.Cryptography.RSA]::Create(3072)
try {
    $taskPublic = [Convert]::ToBase64String($taskSigning.ExportSubjectPublicKeyInfo())
    $taskPrivate = [Convert]::ToBase64String($taskSigning.ExportPkcs8PrivateKey())
} finally { $taskSigning.Dispose() }
$taskCertificates = @{}
foreach ($taskOwner in @('identity','admission','ranking','gateway','frontend')) {
    $taskOwnerDirectory = Join-Path $taskDirectory $taskOwner
    New-Item -ItemType Directory -Path $taskOwnerDirectory | Out-Null
    $taskKey = [System.Security.Cryptography.RSA]::Create(3072)
    try {
        $taskRequest = [System.Security.Cryptography.X509Certificates.CertificateRequest]::new("CN=$taskOwner-api", $taskKey, [System.Security.Cryptography.HashAlgorithmName]::SHA256, [System.Security.Cryptography.RSASignaturePadding]::Pkcs1)
        $taskSan = [System.Security.Cryptography.X509Certificates.SubjectAlternativeNameBuilder]::new()
        $taskSan.AddDnsName('localhost'); $taskSan.AddDnsName("$taskOwner-api"); $taskSan.AddDnsName($taskOwner)
        if ($taskOwner -eq 'gateway') { $taskSan.AddDnsName('api-gateway') }
        $taskSan.AddIpAddress([System.Net.IPAddress]::Loopback)
        $taskRequest.CertificateExtensions.Add($taskSan.Build())
        $taskRequest.CertificateExtensions.Add([System.Security.Cryptography.X509Certificates.X509BasicConstraintsExtension]::new($false,$false,0,$true))
        $taskCertificate = $taskRequest.CreateSelfSigned([DateTimeOffset]::UtcNow.AddMinutes(-5), [DateTimeOffset]::UtcNow.AddDays(90))
        try {
            $taskPassword = New-TaskSecret
            [System.IO.File]::WriteAllBytes((Join-Path $taskOwnerDirectory 'tls.pfx'), $taskCertificate.Export([System.Security.Cryptography.X509Certificates.X509ContentType]::Pfx, $taskPassword))
            [System.IO.File]::WriteAllText((Join-Path $taskOwnerDirectory 'tls.crt'), $taskCertificate.ExportCertificatePem())
            if ($taskOwner -eq 'frontend') { [System.IO.File]::WriteAllText((Join-Path $taskOwnerDirectory 'tls.key'), $taskKey.ExportPkcs8PrivateKeyPem()) }
            $taskCertificates[$taskOwner] = @{ Password=$taskPassword }
            $taskCertificates[$taskOwner].Pin = [Convert]::ToHexString([System.Security.Cryptography.SHA256]::HashData($taskCertificate.RawData))
        } finally { $taskCertificate.Dispose() }
    } finally { $taskKey.Dispose() }
}
$taskProfile = New-TaskSecret
$taskSessions = @{ gateway=(New-TaskSecret); admission=(New-TaskSecret); ranking=(New-TaskSecret) }
foreach ($taskOwner in @('identity','admission','ranking','gateway')) {
    $taskValues = [ordered]@{
        Authentication__Issuer='EduApply.Identity'
        Authentication__Audience='EduApply.Api'
        Authentication__PublicKeyBase64=$taskPublic
        Kestrel__Endpoints__Https__Url='https://+:8443'
        Kestrel__Endpoints__Http__Url='http://+:8080'
        Kestrel__Certificates__Default__Path='/run/security/tls.pfx'
        Kestrel__Certificates__Default__Password=$taskCertificates[$taskOwner].Password
    }
    if ($taskOwner -eq 'identity') {
        $taskValues['Signing__PrivateKeyBase64']=$taskPrivate
        $taskValues['InternalApis__Admission__BaseAddress']='https://admission-api:8443/'
        $taskValues['InternalApis__Admission__BearerToken']=$taskProfile
        $taskValues['InternalApis__Admission__ServerCertificateSha256']=$taskCertificates.admission.Pin
        $taskValues['DataProtection__KeyDirectory']='/var/lib/eduapply/keys'
        $taskValues['DataProtection__CertificatePath']='/run/security/tls.pfx'
        $taskValues['DataProtection__CertificatePassword']=$taskCertificates.identity.Password
        $taskIndex=0
        foreach ($taskCaller in @('gateway','admission','ranking')) {
            $taskValues["InternalAuthentication__Credentials__${taskIndex}__ClientId"]=$taskCaller
            $taskValues["InternalAuthentication__Credentials__${taskIndex}__Sha256"]=(Get-TaskHash $taskSessions[$taskCaller])
            $taskValues["InternalAuthentication__Credentials__${taskIndex}__Scopes__0"]='identity.sessions.read'
            if ($taskCaller -eq 'admission') { $taskValues["InternalAuthentication__Credentials__${taskIndex}__Scopes__1"]='identity.users.lookup' }
            $taskIndex++
        }
    } else {
        $taskValues['InternalApis__SessionValidation__BaseAddress']='https://identity-api:8443/'
        $taskValues['InternalApis__SessionValidation__BearerToken']=$taskSessions[$taskOwner]
        $taskValues['InternalApis__SessionValidation__ServerCertificateSha256']=$taskCertificates.identity.Pin
    }
    if ($taskOwner -eq 'admission') {
        $taskValues['InternalApis__Identity__BaseAddress']='https://identity-api:8443/'
        $taskValues['InternalApis__Identity__BearerToken']=$taskSessions.admission
        $taskValues['InternalApis__Identity__ServerCertificateSha256']=$taskCertificates.identity.Pin
        $taskValues['InternalAuthentication__Credentials__0__ClientId']='identity'
        $taskValues['InternalAuthentication__Credentials__0__Sha256']=(Get-TaskHash $taskProfile)
        $taskValues['InternalAuthentication__Credentials__0__Scopes__0']='admission.profiles.provision'
    }
    if ($taskOwner -eq 'gateway') {
        foreach ($taskDestination in @('identity','admission','ranking')) {
            $taskValues["ReverseProxy__Clusters__${taskDestination}__Destinations__service__Address"]="https://${taskDestination}-api:8443/"
            $taskValues["GatewayTls__${taskDestination}__CertificateSha256"]=$taskCertificates[$taskDestination].Pin
        }
    }
    Write-TaskEnvironment $taskOwner $taskValues
}
[System.IO.File]::WriteAllText($taskMarker, 'Development only; renew before certificate expiry. Preserve the Identity encryption certificate when rotating TLS certificates.')
Write-Output 'Created ignored RSA signing credentials, scoped internal credentials and development TLS certificates. No secret values were displayed.'

& (Join-Path $PSScriptRoot 'Initialize-ReviewSecurity.ps1')

& (Join-Path $PSScriptRoot 'Initialize-ScoringSecurity.ps1')
& (Join-Path $PSScriptRoot 'Initialize-RankingSecurity.ps1')
