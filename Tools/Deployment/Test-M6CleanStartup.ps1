$ErrorActionPreference='Stop'
$root='D:/PNL_Distribution/M6'
$folder=Join-Path $root 'Verification/CleanStartup'
New-Item -ItemType Directory -Force $folder | Out-Null
$priorPath=$env:PATH;$key=$env:PNL_MCP_HOST_KEY;$exe=$null
try {
 $env:PNL_MCP_HOST_KEY=$null;$env:PATH=$env:SystemRoot+'/System32'
 foreach($role in 'Host','Client') {
  $before=@(Get-ChildItem ($env:LOCALAPPDATA+'/PoliticiansNeverLie/Deployment') -Directory | Select-Object -ExpandProperty Name)
  $package=Join-Path $root $role
  if($role -eq 'Client'){
   $unicode=Join-Path $folder 'Çığ İpek Türkçe Client'
   if(!(Test-Path $unicode)){New-Item -ItemType Junction -Path $unicode -Target $package | Out-Null}
   $package=$unicode
  }
  $exe=Start-Process -FilePath ($package+'/PoliticiansNeverLie.exe') -ArgumentList @('-batchmode','-nographics','-rallyNoMicrophone','-logFile',('"'+(Join-Path $folder ($role+'-player.log'))+'"')) -WindowStyle Hidden -PassThru
  $until=[DateTime]::UtcNow.AddSeconds(100);$session=$null;$state=$null
  do {
   Start-Sleep -Milliseconds 250
   $session=Get-ChildItem ($env:LOCALAPPDATA+'/PoliticiansNeverLie/Deployment') -Directory | Where-Object {$_.Name -notin $before} | Select-Object -First 1
   if($session -and (Test-Path ($session.FullName+'/status.json'))){$state=Get-Content ($session.FullName+'/status.json') -Raw | ConvertFrom-Json}
   if($exe.HasExited -or [DateTime]::UtcNow -gt $until -or ($state -and $state.failed)){throw "Clean $role startup failed"}
  }until($state.sttReady)
  Copy-Item ($session.FullName+'/status.json') (Join-Path $folder ($role+'-status.json'))
  Stop-Process -Id $exe.Id
  $until=[DateTime]::UtcNow.AddSeconds(15)
  do {Start-Sleep -Milliseconds 250;$state=Get-Content ($session.FullName+'/status.json') -Raw|ConvertFrom-Json;if([DateTime]::UtcNow -gt $until){throw 'Helper did not exit'}}until($state.code -eq 'stopped')
  Copy-Item ($session.FullName+'/lifecycle.log') (Join-Path $folder ($role+'-lifecycle.log'))
  "PASS clean $role Release menu bootstrap, restricted PATH, no inherited Host key, STT ready, parent-exit cleanup" | Add-Content ($folder+'/results.txt')
 }
 'PASS Client package launched through Turkish/space path; junction belongs only to verification, not deliverable' | Add-Content ($folder+'/results.txt')
 Get-Content ($folder+'/results.txt')
} finally {if($exe -and !$exe.HasExited){Stop-Process -Id $exe.Id};$env:PATH=$priorPath;$env:PNL_MCP_HOST_KEY=$key}
