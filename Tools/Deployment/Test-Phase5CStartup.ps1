param([string]$Distribution='D:/PNL_Distribution/Phase5C_SecretaryCall')
$ErrorActionPreference='Stop'
$folder=Join-Path $Distribution 'evidence/packaging/clean-startup'
New-Item -ItemType Directory -Force $folder | Out-Null
$priorPath=$env:PATH;$key=$env:PNL_MCP_HOST_KEY;$oldAI=$env:PNL_AI_URL;$exe=$null
$logs=Join-Path $env:LOCALAPPDATA 'PoliticiansNeverLie/Deployment'
try {
 $env:PNL_MCP_HOST_KEY=$null;$env:PNL_AI_URL=$null;$env:PATH=$env:SystemRoot+'/System32'
 foreach($role in 'Host','Client') {
  $before=@(Get-ChildItem $logs -Directory -ErrorAction SilentlyContinue | Select-Object -ExpandProperty Name)
  $package=Join-Path $Distribution $role
  if($role -eq 'Client') {
   $unicode=Join-Path $folder 'Çığ İpek Türkçe Client'
   if(!(Test-Path $unicode)){New-Item -ItemType Junction -Path $unicode -Target $package | Out-Null}
   $package=$unicode
  }
  $exe=Start-Process -FilePath ($package+'/PoliticiansNeverLie.exe') -ArgumentList @('-batchmode','-nographics','-rallyNoMicrophone','-logFile',('"'+(Join-Path $folder ($role+'-player.log'))+'"')) -WindowStyle Hidden -PassThru
  $until=[DateTime]::UtcNow.AddSeconds(100);$session=$null;$state=$null
  do {
   Start-Sleep -Milliseconds 250
   $session=Get-ChildItem $logs -Directory | Where-Object {$_.Name -notin $before} | Select-Object -First 1
   if($session -and (Test-Path ($session.FullName+'/status.json'))){$state=Get-Content ($session.FullName+'/status.json') -Raw | ConvertFrom-Json}
   if($exe.HasExited -or [DateTime]::UtcNow -gt $until -or ($state -and $state.failed)){throw "Clean $role startup failed"}
  } until($state.sttReady)
  Copy-Item ($session.FullName+'/status.json') (Join-Path $folder ($role+'-status.json'))
  $health=Invoke-RestMethod http://127.0.0.1:8765/health -TimeoutSec 5
  if(!$health.ready -or $health.engine -ne 'faster-whisper' -or $health.model -ne 'small' -or $health.language -ne 'tr' -or $health.compute -ne 'cpu/int8'){throw 'Wrong STT health'}
  $health|ConvertTo-Json|Set-Content (Join-Path $folder ($role+'-stt-health.json'))
  Stop-Process -Id $exe.Id
  $until=[DateTime]::UtcNow.AddSeconds(20)
  do {Start-Sleep -Milliseconds 250;$state=Get-Content ($session.FullName+'/status.json') -Raw|ConvertFrom-Json;if([DateTime]::UtcNow -gt $until){throw 'Helper did not exit'}} until($state.code -eq 'stopped')
  Copy-Item ($session.FullName+'/lifecycle.log') (Join-Path $folder ($role+'-lifecycle.log'))
  "PASS $role untouched clean Release: restricted PATH, no inherited Host key, STT health confirmed; forced parent-exit cleanup. Session $($session.Name)" | Add-Content ($folder+'/results.txt')
 }
 'PASS Client startup through Turkish/space path. Junction exists only under evidence. This startup check does not execute Host OpenAI inference; all new Secretary offers are deterministic and perform no API inference.' | Add-Content ($folder+'/results.txt')
 Get-Content ($folder+'/results.txt')
} finally {if($exe -and !$exe.HasExited){Stop-Process -Id $exe.Id};$env:PATH=$priorPath;$env:PNL_MCP_HOST_KEY=$key;$env:PNL_AI_URL=$oldAI}
