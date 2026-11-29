param([string]$PlayerPath = 'Logs/Task6/CleanProject/Builds/Task7_5PhaseHVerification/PoliticiansNeverLie.exe')
$ErrorActionPreference = 'Stop'
$player = (Resolve-Path -LiteralPath $PlayerPath).Path
foreach ($size in @(@(1920,1080),@(1366,768))) {
    $folder = Join-Path (Get-Location).Path ('Logs/Task7_5PhaseH/loading-final/' + $size[0] + 'x' + $size[1])
    New-Item -ItemType Directory -Path $folder -Force | Out-Null
    $arguments = @('-force-d3d11','-screen-fullscreen','0','-screen-width',$size[0],'-screen-height',$size[1],'-rallyNoMicrophone',
        '-task5Role','host','-task5Session',('PhaseH-' + [Guid]::NewGuid().ToString('N').Substring(0,12)),
        '-task5Signals',('"' + $folder + '"'),'-task5Output',('"' + (Join-Path $folder 'result.txt') + '"'),
        '-phaseHLoadingOnly','yes','-logFile',('"' + (Join-Path $folder 'player.log') + '"'))
    $peer = Start-Process -FilePath $player -ArgumentList $arguments -WindowStyle Normal -PassThru
    try {
        $limit = (Get-Date).AddSeconds(45)
        do { Start-Sleep -Seconds 1; if ((Get-Date) -gt $limit) { throw 'Loading capture deadline' } } until ($peer.HasExited)
        if (!(Select-String -LiteralPath (Join-Path $folder 'result.txt') -Pattern '^PASS Phase H loading-only captures complete' -Quiet)) { throw 'Loading capture failed' }
        Get-Content -LiteralPath (Join-Path $folder 'result.txt')
    } finally { if (!$peer.HasExited) { Stop-Process -Id $peer.Id } }
}
