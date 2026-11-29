param([string]$Mode = 'baseline', [switch]$Headless)
$ErrorActionPreference = 'Stop'
$player = (Resolve-Path -LiteralPath $(if($Mode -eq 'baseline'){'Logs/Task6/CleanProject/Builds/VisualPhase1BaselineVerification/PoliticiansNeverLie.exe'}else{'Logs/Task6/CleanProject/Builds/VisualPhase1Verification/PoliticiansNeverLie.exe'})).Path
$folder = Join-Path $PWD ('Logs/VisualPhase1/network/' + $Mode + '-' + [Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $folder -Force | Out-Null
$env:PNL_AI_URL='http://127.0.0.1:5167'
$room = 'V1-' + [Guid]::NewGuid().ToString('N').Substring(0,12)
$peers = @()
try {
 Write-Output "VISUAL FIXTURE: $folder"
 foreach ($role in @('host','client')) {
  $arguments = @('-force-d3d11','-screen-fullscreen','0','-screen-width',$(if($role -eq 'host'){'1920'}else{'1366'}),'-screen-height',$(if($role -eq 'host'){'1080'}else{'768'}),'-rallyNoMicrophone','-visualRole',$role,'-visualRoom',$room,'-visualMode',$Mode,'-visualOutput',('"'+$folder+'"'),'-logFile',('"'+(Join-Path $folder ($role+'-player.log'))+'"'))
  if ($Headless) { $arguments += @('-batchmode','-nographics') }
  $peers += Start-Process -FilePath $player -ArgumentList $arguments -WindowStyle $(if($Headless){'Hidden'}else{'Normal'}) -PassThru
  if ($role -eq 'host') {
   $deadline = (Get-Date).AddSeconds(40)
   do {
    Start-Sleep -Seconds 1
    if ($peers[0].HasExited -or (Get-Date) -gt $deadline) { throw 'Host connection failed' }
    $log = Join-Path $folder 'host-player.log'
   } until ((Test-Path -LiteralPath $log) -and (Select-String -LiteralPath $log -Pattern 'Photon connection successful!' -Quiet))
  }
 }
 $deadline = (Get-Date).AddSeconds(140)
 do {
  Start-Sleep -Seconds 1
  foreach($role in @('host','client')) {
   $log=Join-Path $folder ($role+'-result.txt')
   if ((Test-Path -LiteralPath $log) -and (Select-String -LiteralPath $log -Pattern '^FAIL ' -Quiet)) { Get-Content -LiteralPath $log; throw "$role failed" }
  }
  if ((Get-Date) -gt $deadline) { throw 'Fixture deadline' }
 } until ($peers[0].HasExited -and $peers[1].HasExited)
 foreach($role in @('host','client')) { Get-Content -LiteralPath (Join-Path $folder ($role+'-result.txt')) }
 if (!(Select-String -LiteralPath (Join-Path $folder 'host-result.txt') -Pattern '^PASS Visual scope complete' -Quiet)) { throw 'No host completion' }
 if (!(Select-String -LiteralPath (Join-Path $folder 'client-result.txt') -Pattern '^PASS Visual scope complete' -Quiet)) { throw 'No client completion' }
 Write-Output 'PASS visual multiplayer fixture'
} finally { foreach($peer in $peers) { if(!$peer.HasExited) { Stop-Process -Id $peer.Id } } }
