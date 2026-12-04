param([string]$Mode='timeout')
$ErrorActionPreference='Stop'
$base='D:\PNL_Distribution\Phase5B_SpeechTiming'
$folder=Join-Path "$base/evidence" ('ready-invalidation-'+$Mode+'-'+[Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $folder | Out-Null
$room='Rev-'+[Guid]::NewGuid().ToString('N').Substring(0,10)
$peers=@()
try {
 foreach($role in @('host','client')) {
  $a=@('-batchmode','-force-d3d11','-screen-fullscreen','0','-screen-width','1366','-screen-height','768','-rallyNoMicrophone','-task5Role',$role,'-phase2Failure',$Mode,'-task5Session',$room,'-task5Signals',$folder,'-task5Output',"$folder/$role-result.txt",'-logFile',"$folder/$role-player.log")
  $peers+=Start-Process "$base/Probe/PoliticiansNeverLie.exe" -ArgumentList $a -WindowStyle Hidden -PassThru
  if($role -eq 'host') {
   $end=[DateTime]::UtcNow.AddSeconds(45)
   do {Start-Sleep -Milliseconds 250; if($peers[0].HasExited -or [DateTime]::UtcNow -gt $end){throw 'Host connection failed'}}
   until((Test-Path "$folder/host-player.log") -and (Select-String -LiteralPath "$folder/host-player.log" -Pattern 'Photon connection successful!' -Quiet))
  }
 }
 $end=[DateTime]::UtcNow.AddSeconds(370)
 do {
  Start-Sleep -Milliseconds 500
  foreach($role in @('host','client')) { if((Test-Path "$folder/$role-result.txt") -and (Select-String -LiteralPath "$folder/$role-result.txt" -Pattern '^FAIL ' -Quiet)){Get-Content "$folder/$role-result.txt" -Tail 15;throw "$role failed"} }
  if([DateTime]::UtcNow -gt $end){throw 'Fixture deadline'}
 } until($peers[0].HasExited -and $peers[1].HasExited)
 foreach($role in @('host','client')) { Get-Content "$folder/$role-result.txt" -Tail 8; if(!(Select-String -LiteralPath "$folder/$role-result.txt" -Pattern '^PASS ' -Quiet)){throw "$role missing completion"} }
 Write-Output 'PASS simulated deadline/service failure; controlled scores, actual Fusion peers; no physical microphone/real LLM claim.'
} finally { foreach($p in $peers){if(!$p.HasExited){Stop-Process -Id $p.Id}}; Write-Output "EVIDENCE $folder" }
