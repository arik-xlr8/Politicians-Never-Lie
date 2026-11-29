param([string]$PlayerPath = 'Logs/Task6/CleanProject/Builds/UIHeaderButtonPolishVerification/PoliticiansNeverLie.exe')
$ErrorActionPreference = 'Stop'
$player = (Resolve-Path -LiteralPath $PlayerPath).Path
$folder = Join-Path (Get-Location).Path ('Logs/UIHeaderButtonPolish/render/' + [Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $folder -Force | Out-Null
$room = 'I-' + [Guid]::NewGuid().ToString('N').Substring(0,12)
$peers=@()
try {
 foreach ($role in @('host','client')) {
  $args = @('-force-d3d11','-screen-fullscreen','0','-screen-width',$(if ($role -eq 'host') {'1920'} else {'1366'}),
   '-screen-height',$(if ($role -eq 'host') {'1080'} else {'768'}),'-rallyNoMicrophone','-phaseHBackgroundRole',$role,
   '-phaseHBackgroundRoom',$room,'-phaseHBackgroundOutput',('"'+$folder+'"'),'-logFile',('"'+(Join-Path $folder ($role+'-player.log'))+'"'))
  $peers += Start-Process -FilePath $player -ArgumentList $args -WindowStyle Normal -PassThru
  if ($role -eq 'host') {
   $limit=(Get-Date).AddSeconds(40)
   do {
    Start-Sleep -Seconds 1
    if ($peers[0].HasExited -or (Get-Date) -gt $limit) { throw 'Host connection failed' }
    $log=Join-Path $folder 'host-player.log'
   } until ((Test-Path $log) -and (Select-String -LiteralPath $log -Pattern 'Photon connection successful!' -Quiet))
  }
 }
 Write-Output "Pre-game rendering evidence: $folder"
 $limit=(Get-Date).AddSeconds(110)
 do {
  Start-Sleep -Seconds 1
  foreach ($role in @('host','client')) {
   $path=Join-Path $folder ($role+'-result.txt')
   if ((Test-Path $path) -and (Select-String -LiteralPath $path -Pattern '^FAIL ' -Quiet)) { Get-Content $path; throw "$role failed" }
  }
  if ((Get-Date) -gt $limit) { throw 'Pre-game capture deadline' }
 } until ($peers[0].HasExited -and $peers[1].HasExited)
 foreach ($role in @('host','client')) {
  $path=Join-Path $folder ($role+'-result.txt')
  if (!(Select-String -LiteralPath $path -Pattern '^PASS pre-game continuous' -Quiet)) { throw "$role did not finish" }
  Get-Content $path
 }
} finally { foreach ($peer in $peers) { if (!$peer.HasExited) { Stop-Process -Id $peer.Id } } }
