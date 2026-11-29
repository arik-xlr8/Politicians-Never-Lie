param(
    [string]$PlayerPath = 'Logs/Task6/CleanProject/Builds/Task7_5PhaseDVerification/PoliticiansNeverLie.exe',
    [ValidateSet('gates','disconnect-wait','disconnect-countdown')][string]$Mode = 'gates',
    [string]$OutputDirectory = 'Logs/Task7_5PhaseD/network',
    [switch]$VisibleCapture
)
$ErrorActionPreference = 'Stop'
$player = (Resolve-Path -LiteralPath $PlayerPath).Path
$runRoot = Join-Path (Join-Path (Get-Location).Path $OutputDirectory) ([Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $runRoot -Force | Out-Null
$room = 'ReadyGate-' + [Guid]::NewGuid().ToString('N').Substring(0,12)
$peers = @()
try {
    Write-Output "Task 7.5 Phase D $Mode evidence: $runRoot"
    foreach ($role in @('host','client')) {
        $arguments = @('-force-d3d11','-screen-fullscreen','0','-screen-width',$(if ($role -eq 'host') { '1920' } else { '1366' }),'-screen-height',$(if ($role -eq 'host') { '1080' } else { '768' }),'-rallyNoMicrophone','-cityReadyRole',$role,'-cityReadySession',$room,
            '-cityReadyMode',$Mode,'-cityReadyCaptureDelay','-cityReadySignals',('"' + $runRoot + '"'),'-cityReadyOutput',('"' + (Join-Path $runRoot "$role-results.txt") + '"'),
            '-logFile',('"' + (Join-Path $runRoot "$role-player.log") + '"'))
        $peers += Start-Process -FilePath $player -ArgumentList $arguments -WindowStyle $(if ($VisibleCapture) { 'Normal' } else { 'Hidden' }) -PassThru
        if ($role -eq 'host') {
            $deadline = (Get-Date).AddSeconds(45)
            do {
                Start-Sleep -Seconds 1
                if ($peers[0].HasExited -or (Get-Date) -gt $deadline) { throw 'Host connection failed.' }
                $connected = (Test-Path (Join-Path $runRoot 'host-player.log')) -and
                    (Select-String -LiteralPath (Join-Path $runRoot 'host-player.log') -Pattern 'Photon connection successful!' -Quiet)
            } until ($connected)
        }
    }
    $deadline = (Get-Date).AddSeconds(380)
    do {
        Start-Sleep -Seconds 1
        foreach ($role in @('host','client')) {
            $result = Join-Path $runRoot "$role-results.txt"
            if ((Test-Path $result) -and (Select-String -LiteralPath $result -Pattern '^FAIL ' -Quiet)) { throw "$role failed: $result" }
        }
        if ((Get-Date) -gt $deadline) { throw 'Campaign smoke deadline.' }
    } until ($peers[0].HasExited -and $peers[1].HasExited)
    foreach ($role in @('host','client')) {
        $lines = Get-Content -LiteralPath (Join-Path $runRoot "$role-results.txt")
        if (!($lines -match '^PASS ')) { throw "$role did not pass." }
        $lines | Select-Object -Last 5
    }
    $hostCities = (Select-String -LiteralPath (Join-Path $runRoot 'host-results.txt') -Pattern '^CITY_ORDER ').Line
    $clientCities = (Select-String -LiteralPath (Join-Path $runRoot 'client-results.txt') -Pattern '^CITY_ORDER ').Line
    if ($hostCities -ne $clientCities) { throw 'Peer city order/distributions differ.' }
    foreach ($role in @('host','client')) {
        $hud = Get-Content -LiteralPath (Join-Path $runRoot "$role-hud.txt")
        if ($hud -match '^FAIL ' -or !($hud -match '^PASS owner-targeted')) { throw "$role HUD failure" }
    }
    'PASS identical city order and distributions on both peers.'
} finally {
    foreach ($peer in $peers) { if (!$peer.HasExited) { Stop-Process -Id $peer.Id } }
}

