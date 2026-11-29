param(
    [string]$PlayerPath = 'Logs/Task6/CleanProject/Builds/FinalVisualUXVerification/PoliticiansNeverLie.exe',
    [string]$OutputDirectory = 'Logs/FinalVisualUX/campaign',
    [switch]$VisibleCapture,
    [switch]$Quick
)
$ErrorActionPreference = 'Stop'
$player = (Resolve-Path -LiteralPath $PlayerPath).Path
$runRoot = Join-Path (Join-Path (Get-Location).Path $OutputDirectory) ([Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $runRoot -Force | Out-Null
$room = 'PhaseG-' + [Guid]::NewGuid().ToString('N').Substring(0, 12)
$peers = @()
$server = $null
try {
    $serverScript = (Resolve-Path -LiteralPath Tools/Verification/PhaseGEvaluationFixture.py).Path
    $server = Start-Process -FilePath 'C:\Python312\python.exe' -ArgumentList @(('"' + $serverScript + '"'),'--output',('"' + (Join-Path $runRoot 'http-requests.jsonl') + '"')) -WindowStyle Hidden -PassThru
    Write-Output "PHASE G CONTROLLED FIXTURE: $runRoot"
    foreach ($role in @('host','client')) {
        $arguments = @('-force-d3d11','-screen-fullscreen','0','-screen-width',$(if ($role -eq 'host') { '1920' } else { '1366' }),
            '-screen-height',$(if ($role -eq 'host') { '1080' } else { '768' }),'-rallyNoMicrophone','-task5Role',$role,'-task5Session',$room,
            '-task5Signals',('"' + $runRoot + '"'),'-task5Output',('"' + (Join-Path $runRoot "$role-results.txt") + '"'),
            '-logFile',('"' + (Join-Path $runRoot "$role-player.log") + '"'))
        if ($Quick) { $arguments += @('-uxQuick','yes') }
        if (!$VisibleCapture) { $arguments += @('-batchmode','-nographics') }
        $peers += Start-Process -FilePath $player -ArgumentList $arguments -WindowStyle $(if ($VisibleCapture) { 'Normal' } else { 'Hidden' }) -PassThru
        if ($role -eq 'host') {
            $deadline = (Get-Date).AddSeconds(45)
            do {
                Start-Sleep -Seconds 1
                if ($peers[0].HasExited -or $server.HasExited -or (Get-Date) -gt $deadline) { throw 'Fixture startup failed.' }
                $connected = (Test-Path (Join-Path $runRoot 'host-player.log')) -and (Select-String -LiteralPath (Join-Path $runRoot 'host-player.log') -Pattern 'Photon connection successful!' -Quiet)
            } until ($connected)
        }
    }
    $deadline = (Get-Date).AddSeconds(320)
    do {
        Start-Sleep -Seconds 1
        foreach ($role in @('host','client')) {
            $result = Join-Path $runRoot "$role-results.txt"
            if ((Test-Path $result) -and (Select-String -LiteralPath $result -Pattern '^FAIL ' -Quiet)) { throw "$role failed: $result" }
        }
        if ((Get-Date) -gt $deadline) { throw 'Phase G fixture deadline.' }
    } until ($peers[0].HasExited -and $peers[1].HasExited)
    foreach ($role in @('host','client')) {
        $lines = Get-Content -LiteralPath (Join-Path $runRoot "$role-results.txt")
        if (!($lines -match $(if($Quick){'^PASS Final notebook'}else{'^PASS viewing prior city'}))) { throw "$role did not finish history checks" }
        $lines | Select-Object -Last 5
    }
    'PASS both peers completed Phase G focused fixture.'
} finally {
    foreach ($peer in $peers) { if (!$peer.HasExited) { Stop-Process -Id $peer.Id } }
    if ($server -and !$server.HasExited) { Stop-Process -Id $server.Id }
}
