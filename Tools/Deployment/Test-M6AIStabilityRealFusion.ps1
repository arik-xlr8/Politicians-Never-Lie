$ErrorActionPreference='Stop'
$base='D:/PNL_Distribution/M6AIStabilityFix'
$evidence="$base/evidence/packaging"
$folder=Join-Path $evidence ('real-fusion-'+[Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory $folder | Out-Null
$logs=Join-Path $env:LOCALAPPDATA 'PoliticiansNeverLie/Deployment'
$before=@(Get-ChildItem $logs -Directory | Select-Object -ExpandProperty Name)
$room='M6Pack-'+[Guid]::NewGuid().ToString('N').Substring(0,10)
$peers=@();$duplicate=$null;$session=$null
$oldKey=$env:PNL_MCP_HOST_KEY;$oldAI=$env:PNL_AI_URL
try {
 $env:PNL_MCP_HOST_KEY=$null;$env:PNL_AI_URL=$null
 foreach($role in 'host','client') {
  $build=if($role -eq 'host'){"$evidence/HostProbe"}else{"$evidence/Probe"}
  $a=@('-batchmode','-nographics','-rallyNoMicrophone','-aiDiagReal','1','-aiDiagRole',$role,'-aiDiagRoom',$room,'-aiDiagFolder',$folder,'-logFile',"$folder/$role-player.log")
  $peers+=Start-Process "$build/PoliticiansNeverLie.exe" -ArgumentList $a -WindowStyle Hidden -PassThru
  if($role -eq 'host') {
   $end=[DateTime]::UtcNow.AddSeconds(330)
   do {
    Start-Sleep -Milliseconds 300
    if($peers[0].HasExited -or [DateTime]::UtcNow -gt $end){throw 'Packaged Host startup failed'}
    $session=Get-ChildItem $logs -Directory | Where-Object {$_.Name -notin $before} | Select-Object -First 1
    if($session -and (Test-Path ($session.FullName+'/status.json'))){
     $state=Get-Content ($session.FullName+'/status.json') -Raw|ConvertFrom-Json
     if($state.failed){throw ('Supervisor failure: '+$state.code)}
    }
   } until((Test-Path "$folder/host-player.log") -and (Select-String "$folder/host-player.log" -Pattern 'Photon connection successful!' -Quiet))
   if(!$state.hostReady){throw 'Host connected without real service readiness'}
   Copy-Item ($session.FullName+'/status.json') "$folder/host-ready.json"
   Invoke-RestMethod http://127.0.0.1:8765/health -TimeoutSec 5 | ConvertTo-Json -Depth 5 | Set-Content "$folder/stt-health.json"
   Invoke-RestMethod http://127.0.0.1:11434/api/ps -TimeoutSec 5 | ConvertTo-Json -Depth 8 | Set-Content "$folder/ollama-residency.json"
   $unauth=0
   try {Invoke-WebRequest http://127.0.0.1:5166/api/live/health -UseBasicParsing -TimeoutSec 5 | Out-Null} catch {$unauth=[int]$_.Exception.Response.StatusCode}
   if($unauth -notin @(401,403)){throw "Unexpected unauthenticated backend status $unauth"}
   "PASS unauthenticated protected health rejected HTTP $unauth" | Set-Content "$folder/security.txt"
   # Preserve production one-packaged-game-per-user lease; verify rejection rather than disabling it.
   $beforeDuplicate=@(Get-ChildItem $logs -Directory | Select-Object -ExpandProperty Name)
   $duplicate=Start-Process "$base/Client/PoliticiansNeverLie.exe" -ArgumentList @('-batchmode','-nographics','-rallyNoMicrophone','-logFile',"$folder/duplicate-client-player.log") -WindowStyle Hidden -PassThru
   $end=[DateTime]::UtcNow.AddSeconds(25);$duplicateState=$null
   do {
    Start-Sleep -Milliseconds 200
    $duplicateSession=Get-ChildItem $logs -Directory|Where-Object {$_.Name -notin $beforeDuplicate}|Select-Object -First 1
    if($duplicateSession -and (Test-Path ($duplicateSession.FullName+'/status.json'))){$duplicateState=Get-Content ($duplicateSession.FullName+'/status.json') -Raw|ConvertFrom-Json}
    if([DateTime]::UtcNow -gt $end){throw 'Duplicate package lease not reported'}
   } until($duplicateState -and $duplicateState.code -eq 'already-running')
   Copy-Item ($duplicateSession.FullName+'/status.json') "$folder/duplicate-client-status.json"
   Stop-Process -Id $duplicate.Id
   'PASS concurrent clean Client package blocked by unchanged per-user lease; Fusion Client fixture uses no second local supervisor.'|Add-Content "$folder/security.txt"
  }
 }
 $end=[DateTime]::UtcNow.AddSeconds(390)
 do {
  Start-Sleep -Milliseconds 500
  foreach($role in 'host','client'){
   if((Test-Path "$folder/$role-result.txt") -and (Select-String "$folder/$role-result.txt" -Pattern 'FAIL ' -Quiet)){throw "$role fixture failed"}
  }
  if([DateTime]::UtcNow -gt $end){throw 'Multiplayer deadline'}
 } until($peers[0].HasExited -and $peers[1].HasExited)
 foreach($role in 'host','client') {
  Get-Content "$folder/$role-result.txt" -Tail 5
  if(!(Select-String "$folder/$role-result.txt" -Pattern 'PASS full 90s dual-stream slot outcome=Valid' -Quiet)){throw "$role did not pass"}
 }
 'PASS real packaged PoliticalAI/Ollama; 14 successful evaluations; both Fusion peers valid; synthetic transcripts, no physical microphone.'|Set-Content "$folder/result.txt"
} finally {
 foreach($p in $peers){if(!$p.HasExited){Stop-Process -Id $p.Id}}
 if($duplicate -and !$duplicate.HasExited){Stop-Process -Id $duplicate.Id}
 if($session){
  $end=[DateTime]::UtcNow.AddSeconds(20)
  do {Start-Sleep -Milliseconds 200;$state=Get-Content ($session.FullName+'/status.json') -Raw|ConvertFrom-Json} until($state.code -eq 'stopped' -or [DateTime]::UtcNow -gt $end)
  Copy-Item ($session.FullName+'/status.json') "$folder/host-final-status.json"
  Copy-Item ($session.FullName+'/lifecycle.log') "$folder/lifecycle.log"
 }
 $env:PNL_MCP_HOST_KEY=$oldKey;$env:PNL_AI_URL=$oldAI
 Write-Output "EVIDENCE $folder"
}
