param(
    [string]$PlayerPath = 'Temp/Task1Validation/Project/Builds/Task5/PoliticiansNeverLie.exe',
    [ValidateSet('real', 'short', 'timeout', 'readiness')][string]$Mode = 'real',
    [string]$OutputDirectory = 'Logs/Task5/network',
    [string]$BackendUrl = 'http://127.0.0.1:5166',
    [switch]$Rendered
)
$ErrorActionPreference = 'Stop'
$player = (Resolve-Path -LiteralPath $PlayerPath).Path
$runRoot = Join-Path (Join-Path (Get-Location).Path $OutputDirectory) ([Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $runRoot -Force | Out-Null
$room = 'Task5-' + [Guid]::NewGuid().ToString('N').Substring(0, 12)
$previousUrl = $env:PNL_AI_URL
$env:PNL_AI_URL = $BackendUrl
$peers = @()
try {
    Write-Output "Task 5 $Mode logs: $runRoot"
    foreach ($role in @('host', 'client')) {
        $arguments = @('-batchmode', '-nographics', '-rallyNoMicrophone', '-task5Role', $role, '-task5Session', $room,
            '-task5Mode', $Mode, '-task5Signals', ('"' + $runRoot + '"'), '-task5Output', ('"' + (Join-Path $runRoot "$role-results.txt") + '"'),
            '-logFile', ('"' + (Join-Path $runRoot "$role-player.log") + '"'))
        if ($Rendered) { $arguments = @($arguments | Where-Object { $_ -notin @('-batchmode', '-nographics') }) + @('-screen-fullscreen', '0', '-screen-width', '1280', '-screen-height', '720') }
        $peers += Start-Process $player -ArgumentList $arguments -WindowStyle Hidden -PassThru
        if ($role -eq 'host') {
            $connectionDeadline = (Get-Date).AddSeconds(45)
            do {
                Start-Sleep -Seconds 1
                if ($peers[0].HasExited -or (Get-Date) -gt $connectionDeadline) { throw 'Host failed to connect.' }
                $connected = (Test-Path -LiteralPath (Join-Path $runRoot 'host-player.log')) -and
                    (Select-String -LiteralPath (Join-Path $runRoot 'host-player.log') -Pattern 'Photon connection successful!' -Quiet)
            } until ($connected)
        }
    }
    $deadline = (Get-Date).AddSeconds(610)
    do {
        Start-Sleep -Seconds 1
        foreach ($role in @('host', 'client')) {
            $result = Join-Path $runRoot "$role-results.txt"
            if ((Test-Path -LiteralPath $result) -and (Select-String -LiteralPath $result -Pattern '^FAIL ' -Quiet)) { throw "$role failed. Inspect $result" }
        }
        if ((Get-Date) -gt $deadline) { throw 'Test deadline exceeded.' }
    } until ($peers[0].HasExited -and $peers[1].HasExited)
    foreach ($role in @('host', 'client')) {
        $result = Get-Content -LiteralPath (Join-Path $runRoot "$role-results.txt")
        $result
        if (-not ($result -match '^PASS ')) { throw "$role did not pass." }
    }
} finally {
    $env:PNL_AI_URL = $previousUrl
    foreach ($peer in $peers) { if (-not $peer.HasExited) { Stop-Process -Id $peer.Id } }
}
