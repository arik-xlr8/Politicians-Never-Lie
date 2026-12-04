param([string]$Mode='campaign')
$ErrorActionPreference='Stop'
$base='D:\PNL_Distribution\Phase5D_Unified'
$folder=Join-Path "$base/Verification" ('campaign-'+$Mode+'-'+[Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $folder | Out-Null
$room='Rev-'+[Guid]::NewGuid().ToString('N').Substring(0,10)
$peers=@()
$env:PNL_AI_URL='http://127.0.0.1:25172'
$env:PNL_STT_URL='http://127.0.0.1:28765'
try {
 foreach($role in @('host','client')) {
  $a=@('-force-d3d11','-screen-fullscreen','0','-screen-width',$(if($role -eq 'host'){'1920'}else{'1366'}),'-screen-height',$(if($role -eq 'host'){'1080'}else{'768'}),'-rallyNoMicrophone','-task7Role',$role,'-task7Mode',$Mode,'-task7Session',$room,'-task7Signals',$folder,'-task7Output',"$folder/$role-result.txt",'-logFile',"$folder/$role-player.log")
  $peers+=Start-Process "$base/Staging/ProbePackage/PoliticiansNeverLie.exe" -ArgumentList $a -WindowStyle Hidden -PassThru
  if($role -eq 'host') {
   $end=[DateTime]::UtcNow.AddSeconds(45)
   do {Start-Sleep -Milliseconds 250; if($peers[0].HasExited -or [DateTime]::UtcNow -gt $end){throw 'Host connection failed'}}
   until((Test-Path "$folder/host-player.log") -and (Select-String -LiteralPath "$folder/host-player.log" -Pattern 'Photon connection successful!' -Quiet))
  }
 }
 $end=[DateTime]::UtcNow.AddSeconds(620)
 do {
  Start-Sleep -Milliseconds 500
  foreach($role in @('host','client')) { if((Test-Path "$folder/$role-result.txt") -and (Select-String -LiteralPath "$folder/$role-result.txt" -Pattern '^FAIL ' -Quiet)){Get-Content "$folder/$role-result.txt" -Tail 15;throw "$role failed"} }
  if([DateTime]::UtcNow -gt $end){throw 'Fixture deadline'}
 } until($peers[0].HasExited -and $peers[1].HasExited)
 foreach($role in @('host','client')) { Get-Content "$folder/$role-result.txt" -Tail 8; if(!(Select-String -LiteralPath "$folder/$role-result.txt" -Pattern $(if($Mode -eq 'campaign'){'^PASS THREE_CITY_SIX_SPEECH_FULL_MATCH'}else{'^PASS '}) -Quiet)){throw "$role missing completion"} }
 Write-Output 'PASS accelerated campaign; controlled scores, actual Fusion peers; no physical microphone/real LLM claim.'
} finally { foreach($p in $peers){if(!$p.HasExited){Stop-Process -Id $p.Id}}; Write-Output "EVIDENCE $folder" }
