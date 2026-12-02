$ErrorActionPreference = 'Stop'

$projectRoot = Split-Path -Parent $PSScriptRoot
$serverPath = Join-Path $PSScriptRoot 'local_bot_server.py'

if (-not (Test-Path -LiteralPath $serverPath)) {
    throw "Servidor local não encontrado: $serverPath"
}

Set-Location -LiteralPath $projectRoot

$pythonLauncher = Get-Command py -ErrorAction SilentlyContinue
if ($pythonLauncher) {
    & $pythonLauncher.Source -3.13 $serverPath
    exit $LASTEXITCODE
}

$python = Get-Command python -ErrorAction SilentlyContinue
if (-not $python) {
    throw 'Python não foi encontrado. Instale Python 3.13 ou adicione py/python ao PATH.'
}

& $python.Source $serverPath
exit $LASTEXITCODE
