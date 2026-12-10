param([Parameter(Mandatory)][ValidateSet('identity','admission','ranking','gateway')][string]$Service)
# Dot-source this helper in a dedicated shell for the selected native service.
$ErrorActionPreference='Stop'
$taskRoot=Split-Path $PSScriptRoot -Parent
$taskDirectory=Join-Path $taskRoot '.local/security'
$taskFile=Join-Path $taskDirectory "$Service.env"
if (!(Test-Path -LiteralPath (Join-Path $taskDirectory 'initialized'))) { throw 'Run tools/Initialize-Security.ps1 first.' }
# Remove only this application's authentication variables, so a preceding Identity shell cannot leak its signing key to another owner.
Get-ChildItem Env: | Where-Object { $_.Name -match '^(Authentication|Signing|InternalApis|InternalAuthentication|Kestrel|DataProtection|GatewayTls|DevelopmentAccounts)__' } | ForEach-Object { [Environment]::SetEnvironmentVariable($_.Name, $null, 'Process') }
foreach ($taskLine in [System.IO.File]::ReadAllLines($taskFile)) {
    if ($taskLine.StartsWith('#') -or !$taskLine.Contains('=')) { continue }
    $taskPair=$taskLine.Split('=',2)
    [Environment]::SetEnvironmentVariable($taskPair[0],$taskPair[1],'Process')
}
$taskPorts=@{identity=5211;admission=5201;ranking=5203;gateway=5210}
$taskTlsPorts=@{identity=7211;admission=7201;ranking=7203;gateway=7210}
$env:ASPNETCORE_ENVIRONMENT='Development'
$env:Kestrel__Endpoints__Http__Url="http://127.0.0.1:$($taskPorts[$Service])"
$env:Kestrel__Endpoints__Https__Url="https://127.0.0.1:$($taskTlsPorts[$Service])"
$env:Kestrel__Certificates__Default__Path=Join-Path $taskDirectory "$Service/tls.pfx"
foreach ($taskClient in @('Admission','Identity','SessionValidation','Ranking','Snapshots')) {
    $taskName="InternalApis__${taskClient}__BaseAddress"
    if ([Environment]::GetEnvironmentVariable($taskName)) {
        $taskTarget=if ($taskClient -in @('Admission','Snapshots')) {'admission'} elseif ($taskClient -eq 'Ranking') {'ranking'} else {'identity'}
        [Environment]::SetEnvironmentVariable($taskName,"https://127.0.0.1:$($taskTlsPorts[$taskTarget])/",'Process')
    }
}
if ($Service -eq 'identity') {
    $env:DataProtection__KeyDirectory=Join-Path $taskDirectory 'dataprotection'
    $env:DataProtection__CertificatePath=$env:Kestrel__Certificates__Default__Path
    $env:PasswordReset__DevelopmentOutbox=Join-Path $taskDirectory 'reset-outbox'
}
if ($Service -eq 'admission') { $env:Documents__RootPath=Join-Path $taskDirectory 'candidate-documents' }
if ($Service -eq 'gateway') {
    foreach ($taskTarget in @('identity','admission','ranking')) {
        [Environment]::SetEnvironmentVariable("ReverseProxy__Clusters__${taskTarget}__Destinations__service__Address","https://127.0.0.1:$($taskTlsPorts[$taskTarget])/",'Process')
    }
} else {
    $taskCatalog=(Get-Culture).TextInfo.ToTitleCase($Service)+'Db'
    $env:Database__ConnectionString="Server=(localdb)\MSSQLLocalDB;Database=$taskCatalog;Integrated Security=true;TrustServerCertificate=True;Connect Timeout=5"
    $env:Migration__ConnectionString=$env:Database__ConnectionString
}
Write-Output "Loaded private development configuration for $Service. Values were not displayed."
