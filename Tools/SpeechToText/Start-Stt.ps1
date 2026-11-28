param([int]$Port = 8765, [switch]$Install)
$ErrorActionPreference = 'Stop'
$projectRoot = (Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '../..')).Path
$python = Join-Path $projectRoot 'Temp/Task4/venv/Scripts/python.exe'
if ($Install) {
    if (-not (Test-Path -LiteralPath $python)) { python -m venv (Join-Path $projectRoot 'Temp/Task4/venv') }
    & $python -m pip install -r (Join-Path $PSScriptRoot 'requirements.txt')
    if ($LASTEXITCODE -ne 0) { throw 'STT dependency installation failed.' }
}
if (-not (Test-Path -LiteralPath $python)) { throw 'Run this script with -Install once on each Windows computer.' }
$arguments = @((Join-Path $PSScriptRoot 'server.py'), '--port', $Port)
if ($Install) { $arguments += '--download' }
& $python @arguments
exit $LASTEXITCODE
