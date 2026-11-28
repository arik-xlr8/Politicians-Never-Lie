param(
    [string]$PlayerPath = 'Temp/Task1Validation/Project/Builds/Task3/PoliticiansNeverLie.exe',
    [string]$OutputDirectory = 'Logs/Task3/network',
    [switch]$NoBypass,
    [switch]$TranscriptFixtures,
    [switch]$SilencePipeline,
    [switch]$ServiceUnavailable,
    [switch]$QuickSpeeches
)
$ErrorActionPreference = 'Stop'
$player = (Resolve-Path -LiteralPath $PlayerPath).Path
New-Item -ItemType Directory -Force -Path $OutputDirectory | Out-Null
$logRoot = (Resolve-Path -LiteralPath $OutputDirectory).Path
$runRoot = Join-Path $logRoot ([Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $runRoot | Out-Null
$room = 'Task3-' + [Guid]::NewGuid().ToString('N').Substring(0, 12)
$processes = @()
$previousEndpoint = $env:PNL_STT_URL
if ($ServiceUnavailable) { $env:PNL_STT_URL = 'http://127.0.0.1:1' }
function Start-Peer([string]$role) {
    $arguments = @('-batchmode', '-nographics', '-rallyNoMicrophone', '-task3Role', $role,
        '-task3Session', $room, '-task3Output', ('"' + (Join-Path $runRoot "$role-results.txt") + '"'),
        '-task3Signals', ('"' + $runRoot + '"'), '-logFile', ('"' + (Join-Path $runRoot "$role-player.log") + '"'))
    if ($NoBypass) { $arguments += '-task3NoBypass' }
    if ($TranscriptFixtures) { $arguments += '-task4Transcripts' }
    if ($SilencePipeline) { $arguments += '-task4Pipeline' }
    if ($ServiceUnavailable) { $arguments += '-task4ServiceFailure' }
    if ($QuickSpeeches) { $arguments += '-task7QuickSpeeches' }
    Start-Process -FilePath $player -ArgumentList $arguments -WindowStyle Hidden -PassThru
}
try {
    Write-Output "Photon test logs: $runRoot"
    $hostPeer = Start-Peer 'host'
    $processes += $hostPeer
    $connectionDeadline = (Get-Date).AddSeconds(45)
    do {
        Start-Sleep -Seconds 1
        if ($hostPeer.HasExited) { throw 'Host exited before connection.' }
        $hostLog = Join-Path $runRoot 'host-player.log'
        $connected = (Test-Path -LiteralPath $hostLog) -and
            (Select-String -LiteralPath $hostLog -Pattern 'Photon connection successful!' -Quiet)
        if ((Get-Date) -gt $connectionDeadline) { throw 'Host connection timed out.' }
    } until ($connected)
    $clientPeer = Start-Peer 'client'
    $processes += $clientPeer
    $testDeadline = (Get-Date).AddSeconds(310)
    do {
        Start-Sleep -Seconds 1
        if ((Get-Date) -gt $testDeadline) { throw 'Photon verification timed out.' }
    } until ($hostPeer.HasExited -and $clientPeer.HasExited)
    foreach ($role in @('host', 'client')) {
        $result = Get-Content -LiteralPath (Join-Path $runRoot "$role-results.txt")
        Write-Output "$role results:"
        Write-Output $result
        if (-not ($result -match '^PASS ') -or ($result -match '^FAIL ')) { throw "$role verification failed." }
    }
} finally {
    $env:PNL_STT_URL = $previousEndpoint
    foreach ($peer in $processes) {
        if (-not $peer.HasExited) { Stop-Process -Id $peer.Id }
    }
}
