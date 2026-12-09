# Generates only local infrastructure credentials; never displays or overwrites them.
$ErrorActionPreference = 'Stop'
$taskRoot = Split-Path $PSScriptRoot -Parent
$taskEnvironment = Join-Path $taskRoot '.env'
if (Test-Path -LiteralPath $taskEnvironment) {
    Write-Output 'Existing local .env preserved. Edit it privately if configuration changes are required.'
    return
}
git -C $taskRoot check-ignore --quiet .env
if ($LASTEXITCODE -ne 0) { throw '.env must be ignored before generating credentials.' }
$taskLines = @('# Local development credentials. Do not commit or paste this file.')
foreach ($taskOwner in @('IDENTITY','ADMISSION','RANKING')) {
    foreach ($taskRole in @('SA','APP')) {
        $taskRandom = [byte[]]::new(24)
        [System.Security.Cryptography.RandomNumberGenerator]::Fill($taskRandom)
        $taskPassword = [Convert]::ToHexString($taskRandom) + 'aA1'
        $taskLines += "${taskOwner}_${taskRole}_PASSWORD=$taskPassword"
    }
}
$taskLines += @('ASPNETCORE_ENVIRONMENT=Development','FRONTEND_PORT=8080','GATEWAY_PORT=8081','GATEWAY_ALLOWED_HOSTS=localhost;127.0.0.1')
[System.IO.File]::WriteAllLines($taskEnvironment, $taskLines, [System.Text.UTF8Encoding]::new($false))
Write-Output 'Created ignored local .env with six unique generated credentials. Values were not displayed.'
