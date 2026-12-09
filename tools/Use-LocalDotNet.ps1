# Dot-source this file to use the optional, ignored repository-local SDK.
$taskSdkRoot = Join-Path (Split-Path $PSScriptRoot -Parent) '.tools/dotnet'
if (Test-Path -LiteralPath (Join-Path $taskSdkRoot 'dotnet.exe')) {
    $env:DOTNET_ROOT = $taskSdkRoot
    $env:PATH = "$taskSdkRoot;$env:PATH"
}
dotnet --version
if ($LASTEXITCODE -ne 0) { throw 'Install the SDK required by global.json before continuing.' }
