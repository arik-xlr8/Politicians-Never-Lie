param([string]$Mode = 'manual', [switch]$Headless, [switch]$Baseline, [switch]$HiddenRendered, [string]$PlayerPath, [string]$OutputRoot)
$ErrorActionPreference = 'Stop'
$buildName = if($Baseline){'VisualPhase3Baseline'}else{'WarehouseFallVerification2'}
$player = (Resolve-Path -LiteralPath $(if($PlayerPath){$PlayerPath}else{'Logs/Task6/CleanProject/Builds/'+$buildName+'/PoliticiansNeverLie.exe'})).Path
$folder = Join-Path $(if($OutputRoot){$OutputRoot}else{Join-Path $PWD 'Logs/WarehouseFall/finale'}) ( $(if($Baseline){'baseline-'}else{'integrated-'}) + $Mode + '-' + [Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $folder -Force | Out-Null
$room = 'FUX-' + [Guid]::NewGuid().ToString('N').Substring(0,12)
$peers = @()
try {
 Write-Output "WAREHOUSE FIXTURE: $folder"
 foreach ($role in @('host','client')) {
  $arguments = @('-force-d3d11','-screen-fullscreen','0','-screen-width',$(if($role -eq 'host'){'1920'}else{'1366'}),'-screen-height',$(if($role -eq 'host'){'1080'}else{'768'}),'-rallyNoMicrophone','-finaleArt',$(if($Baseline){'baseline'}else{'integrated'}),'-warehouseRole',$role,'-warehouseRoom',$room,'-warehouseMode',$Mode,'-warehouseOutput',('"'+$folder+'"'),'-logFile',('"'+(Join-Path $folder ($role+'-player.log'))+'"'))
  if ($Headless) { $arguments += @('-batchmode','-nographics') }
  $peers += Start-Process -FilePath $player -ArgumentList $arguments -WindowStyle $(if($Headless -or $HiddenRendered){'Hidden'}else{'Normal'}) -PassThru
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
 if (!(Select-String -LiteralPath (Join-Path $folder 'host-result.txt') -Pattern $(if($Mode -eq 'disconnect'){'^PASS Disconnect cancels'}else{'^PASS Warehouse multiplayer complete'}) -Quiet)) { throw 'No host completion' }
 if (!(Select-String -LiteralPath (Join-Path $folder 'client-result.txt') -Pattern $(if($Mode -eq 'disconnect'){'^PASS Client clean shutdown'}else{'^PASS Warehouse multiplayer complete'}) -Quiet)) { throw 'No client completion' }
 Write-Output 'PASS FinalVisualUX multiplayer fixture'
} finally { foreach($peer in $peers) { if(!$peer.HasExited) { Stop-Process -Id $peer.Id } } }

