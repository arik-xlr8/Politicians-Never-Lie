param([string]$Mode='accept',[string]$Build='Staging/ProbePackage')
$ErrorActionPreference='Stop'
$base='D:\PNL_Distribution\Phase5D_Unified'
$folder=Join-Path "$base/Verification" ('secretary-'+$Mode+'-'+[Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $folder | Out-Null
$room='Sec-'+[Guid]::NewGuid().ToString('N').Substring(0,10)
$peers=@()
$env:PNL_AI_URL='http://127.0.0.1:25172'
$env:PNL_STT_URL='http://127.0.0.1:28765'
try {
 foreach($role in @('host','client')) {
  $a=@('-force-d3d11','-screen-fullscreen','0','-screen-width',$(if($role -eq 'host'){'1920'}else{'1366'}),'-screen-height',$(if($role -eq 'host'){'1080'}else{'768'}),'-rallyNoMicrophone','-secretaryRole',$role,'-secretaryMode',$Mode,'-secretaryRoom',$room,'-secretaryOutput',$folder,'-logFile',"$folder/$role-player.log")
  $peers+=Start-Process "$base/$Build/PoliticiansNeverLie.exe" -ArgumentList $a -PassThru
  if($role -eq 'host') {
   $end=[DateTime]::UtcNow.AddSeconds(45)
   do {Start-Sleep -Milliseconds 250; if($peers[0].HasExited -or [DateTime]::UtcNow -gt $end){throw 'Host connection failed'}}
   until((Test-Path "$folder/host-player.log") -and (Select-String -LiteralPath "$folder/host-player.log" -Pattern 'Photon connection successful!' -Quiet))
  }
 }
 $end=[DateTime]::UtcNow.AddSeconds(110)
 do {
  Start-Sleep -Milliseconds 500
  foreach($role in @('host','client')) { if((Test-Path "$folder/$role-result.txt") -and (Select-String -LiteralPath "$folder/$role-result.txt" -Pattern '^FAIL ' -Quiet)){Get-Content "$folder/$role-result.txt" -Tail 12;throw "$role failed"} }
  if([DateTime]::UtcNow -gt $end){throw 'Fixture deadline'}
 } until($peers[0].HasExited -and $peers[1].HasExited)
 foreach($role in @('host','client')) { Get-Content "$folder/$role-result.txt" -Tail 10; if(!(Select-String -LiteralPath "$folder/$role-result.txt" -Pattern '^PASS (SECRETARY_|DISCONNECT_|NO_OPPORTUNITY)' -Quiet)){throw "$role missing completion"} }
 Write-Output "PASS Phase5C $Mode; real Fusion peers, deterministic fixtures; no physical microphone or paid API"
} finally { foreach($p in $peers){if(!$p.HasExited){Stop-Process -Id $p.Id}}; Write-Output "EVIDENCE $folder" }
