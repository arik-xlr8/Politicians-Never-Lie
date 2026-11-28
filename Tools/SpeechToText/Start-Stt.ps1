param([int]$Port = 8765, [switch]$Install, [string]$PythonPath)
$ErrorActionPreference = 'Stop'
$projectRoot = (Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '../..')).Path
$python = Join-Path $projectRoot 'Temp/Task4/venv/Scripts/python.exe'
if ($Install) {
    if (-not (Test-Path -LiteralPath $python)) {
        $bootstrapArgs = @()
        if ($PythonPath) { $bootstrap = $PythonPath }
        elseif (Get-Command py -ErrorAction SilentlyContinue) { $bootstrap = 'py'; $bootstrapArgs = @('-3.12') }
        else { $bootstrap = 'python' }
        & $bootstrap @bootstrapArgs -c 'import sys; sys.exit(0 if sys.version_info[:2] == (3,12) else 1)'
        if ($LASTEXITCODE -ne 0) { throw 'Python 3.12 is required. Install it or pass -PythonPath with its python.exe path.' }
        & $bootstrap @bootstrapArgs -m venv (Join-Path $projectRoot 'Temp/Task4/venv')
        if ($LASTEXITCODE -ne 0) { throw 'STT Python 3.12 environment creation failed.' }
    }
}
if (-not (Test-Path -LiteralPath $python)) { throw 'Run this script with -Install once on each Windows computer.' }
& $python -c 'import sys; sys.exit(0 if sys.version_info[:2] == (3,12) else 1)'
if ($LASTEXITCODE -ne 0) { throw 'The existing STT environment must use Python 3.12; it was not modified.' }
if ($Install) {
    & $python -m pip install -r (Join-Path $PSScriptRoot 'requirements.txt')
    if ($LASTEXITCODE -ne 0) { throw 'STT dependency installation failed.' }
}
$arguments = @((Join-Path $PSScriptRoot 'server.py'), '--port', $Port)
if ($Install) { $arguments += '--download' }
& $python @arguments
exit $LASTEXITCODE
