param([string]$Build='FinalPerformanceBaseline',[int]$Width=1920,[int]$Height=1080,[string]$Rendered='host',[switch]$OllamaLoad,[switch]$Diagnostic)
$ErrorActionPreference='Stop'
$exe=(Resolve-Path -LiteralPath ('Logs/Task6/CleanProject/Builds/'+$Build+'/PoliticiansNeverLie.exe')).Path
$folder=Join-Path $PWD ('Logs/FinalPerformance/'+$Build+'-'+$Rendered+'-'+$Width+'-'+[Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $folder -Force | Out-Null
$room='Perf-'+[Guid]::NewGuid().ToString('N').Substring(0,12)
$peers=@()
$loadProcess=$null
try{
 Write-Output "PROFILE $folder"
 if($OllamaLoad){$loadProcess=Start-Process -FilePath 'C:/Python312/python.exe' -ArgumentList @('Tools/Verification/Performance-OllamaLoad.py','--folder',('"'+$folder+'"'),'--output',('"'+$folder+'/ollama-load.json"')) -WindowStyle Hidden -PassThru}
 foreach($role in @('host','client')){
  $args=@('-force-d3d11','-screen-fullscreen','0','-screen-width',$Width,'-screen-height',$Height,'-rallyNoMicrophone','-perfRole',$role,'-perfOutput',('"'+$folder+'"'),'-perfRoom',$room,'-logFile',('"'+$folder+'/'+$role+'-player.log"'))
  if($Diagnostic){$args+=@('-perfDiagnostic','yes')}
  if($role -ne $Rendered){$args+=@('-batchmode','-nographics')}
  $peers+=Start-Process -FilePath $exe -ArgumentList $args -WindowStyle $(if($role -eq $Rendered){'Normal'}else{'Hidden'}) -PassThru
 }
 $deadline=(Get-Date).AddSeconds(440)
 do{
  Start-Sleep -Seconds 1
  foreach($role in @('host','client')){ $file=Join-Path $folder ($role+'-profile.jsonl');if((Test-Path -LiteralPath $file) -and (Select-String -LiteralPath $file -Pattern '"kind":"FAIL"' -Quiet)){Get-Content -LiteralPath $file -Tail 2;throw "$role profile failed"}}
  if((Get-Date)-gt $deadline){throw 'Profile deadline'}
 }until($peers[0].HasExited -and $peers[1].HasExited)
 foreach($role in @('host','client')){if(!(Select-String -LiteralPath (Join-Path $folder ($role+'-profile.jsonl')) -Pattern '"kind":"PASS"' -Quiet)){throw "$role incomplete"}}
 'PASS profile complete'
}finally{if($loadProcess -and !$loadProcess.HasExited){Stop-Process -Id $loadProcess.Id};foreach($peer in $peers){if(!$peer.HasExited){Stop-Process -Id $peer.Id}}}
