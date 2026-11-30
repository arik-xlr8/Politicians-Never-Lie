$ErrorActionPreference='Stop'
$base='D:\PNL_Distribution\M6AIStabilityFix'
$folder=Join-Path "$base/evidence" ('queue-'+[Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory $folder | Out-Null
$peers=@(); $server=$null; $room='M6AI-'+[Guid]::NewGuid().ToString('N').Substring(0,10)
$env:PNL_AI_URL='http://127.0.0.1:25172'
try {
 $python=(Get-Command python).Source
 $server=Start-Process $python -ArgumentList @("$base/Source/Tools/Verification/M6AIStabilityFixture.py","$folder/requests.jsonl") -WindowStyle Hidden -PassThru
 foreach($role in @('host','client')) {
  $a=@('-batchmode','-nographics','-rallyNoMicrophone','-aiDiagRole',$role,'-aiDiagRoom',$room,'-aiDiagFolder',$folder,'-logFile',"$folder/$role-player.log")
  $peers+=Start-Process "$base/Verification/PoliticiansNeverLie.exe" -ArgumentList $a -WindowStyle Hidden -PassThru
  if($role -eq 'host') {
   $end=[DateTime]::UtcNow.AddSeconds(40)
   do {Start-Sleep -Milliseconds 250; if($peers[0].HasExited -or [DateTime]::UtcNow -gt $end){throw 'Host connection failed'}}
   until((Test-Path "$folder/host-player.log") -and (Select-String -LiteralPath "$folder/host-player.log" -Pattern 'Photon connection successful!' -Quiet))
  }
 }
 $end=[DateTime]::UtcNow.AddSeconds(230)
 do {Start-Sleep -Milliseconds 500;if([DateTime]::UtcNow -gt $end){throw 'Fixture deadline'}} until($peers[0].HasExited -and $peers[1].HasExited)
 foreach($role in @('host','client')) {
  Get-Content "$folder/$role-result.txt" -Tail 5
  if(!(Select-String -LiteralPath "$folder/$role-result.txt" -Pattern 'PASS full 90s dual-stream slot outcome=Valid' -Quiet)){throw "$role did not pass"}
 }
 $requests=@(Get-Content "$folder/requests.jsonl" | ForEach-Object {$_|ConvertFrom-Json})
 if($requests.Count -ne 14 -or @($requests|Where-Object final).Count -ne 2 -or @($requests.requestId|Select-Object -Unique).Count -ne 14){throw 'Expected 14 distinct requests and two finals'}
 Write-Output 'PASS 12 segment evaluations plus two finals; both peers Valid; no physical microphone or real LLM.'
} finally {
 foreach($p in $peers){if(!$p.HasExited){Stop-Process -Id $p.Id}}
 if($server -and !$server.HasExited){Stop-Process -Id $server.Id}
 Write-Output "EVIDENCE $folder"
}
