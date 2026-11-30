# Focused headless lifecycle only; reuses verified M3 probe, no new game build.
param([string]$Build='D:\PNL_Distribution\M3\Probe4',[switch]$Lifecycle=$true,[string]$Template=(Join-Path $PWD 'Logs/M3/multiplayer-f52753883ea1444eab11d880f0a81247/pending-0.json'))
$ErrorActionPreference='Stop'
$folder=Join-Path $PWD ('Logs\M4\multiplayer-'+[Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $folder -Force | Out-Null
$room='M3-'+[Guid]::NewGuid().ToString('N').Substring(0,10)
$peers=@();$backend=$null
$priorKey=$env:PNL_MCP_HOST_KEY;$priorAI=$env:PNL_AI_URL;$priorEvent=$env:Logging__EventLog__LogLevel__Default
$env:Logging__EventLog__LogLevel__Default='None'
try {
 if(Get-NetTCPConnection -LocalPort 5166 -State Listen -ErrorAction SilentlyContinue){throw 'Port 5166 already in use; preserve the existing service and stop this fixture.'}
 $bytes=New-Object byte[] 32;$rng=[Security.Cryptography.RandomNumberGenerator]::Create();$rng.GetBytes($bytes);$rng.Dispose()
 $env:PNL_MCP_HOST_KEY=([BitConverter]::ToString($bytes)).Replace('-','')
 $env:PNL_AI_URL='http://127.0.0.1:1' # scoring disabled; optional ActionPlan calls use real Ollama
 $dll=Join-Path $PWD 'Backend\PoliticalAI\bin\Debug\net9.0\PoliticalAI.dll'
 $backend=Start-Process -FilePath dotnet -ArgumentList ('"'+$dll+'"') -WorkingDirectory (Join-Path $PWD 'Backend\PoliticalAI') -RedirectStandardOutput (Join-Path $folder 'backend.log') -RedirectStandardError (Join-Path $folder 'backend-error.log') -WindowStyle Hidden -PassThru
 $ready=$false;$deadline=[DateTime]::UtcNow.AddSeconds(15)
 while(!$ready -and [DateTime]::UtcNow -lt $deadline){if($backend.HasExited){throw 'Backend exited'};try{$ready=(Invoke-RestMethod http://127.0.0.1:5166 -TimeoutSec 1).status -eq 'online'}catch{};Start-Sleep -Milliseconds 100}
 if(!$ready){throw 'Backend not ready'}
 Write-Output "M3 FIXTURE: $folder"
 foreach($role in 'host','client'){
  if($role -eq 'client'){$env:PNL_MCP_HOST_KEY=$null}
  $args=@('-batchmode','-nographics','-force-d3d11','-screen-fullscreen','0','-screen-width',$(if($role -eq 'host'){'1920'}else{'1366'}),'-screen-height',$(if($role -eq 'host'){'1080'}else{'768'}),'-rallyNoMicrophone','-m3Role',$role,'-m3Room',$room,'-m3Folder',('"'+$folder+'"'),'-logFile',('"'+(Join-Path $folder ($role+'-player.log'))+'"'))
  if($Lifecycle){$args+=@('-m3Lifecycle','1','-m3Template',('"'+$Template+'"'))}
  $peers+=Start-Process -FilePath (Join-Path $Build 'PoliticiansNeverLie.exe') -ArgumentList $args -WindowStyle Hidden -PassThru
  if($role -eq 'host'){
   $end=[DateTime]::UtcNow.AddSeconds(35)
   do{Start-Sleep -Milliseconds 250;if($peers[0].HasExited -or [DateTime]::UtcNow -gt $end){throw 'Host failed'}}until((Test-Path (Join-Path $folder 'host-player.log')) -and (Select-String -LiteralPath (Join-Path $folder 'host-player.log') -Pattern 'Photon connection successful!' -Quiet))
  }
 }
 $end=[DateTime]::UtcNow.AddSeconds(360)
 do{
  Start-Sleep -Milliseconds 500
  foreach($role in 'host','client'){$log=Join-Path $folder ($role+'-result.txt');if((Test-Path $log) -and (Select-String -LiteralPath $log -Pattern '^FAIL ' -Quiet)){Get-Content $log;throw "$role failed"}}
  if([DateTime]::UtcNow -gt $end){throw 'Fixture timeout'}
 }until($peers[0].HasExited -and $peers[1].HasExited)
 foreach($role in 'host','client'){$log=Join-Path $folder ($role+'-result.txt');Get-Content $log;if(!(Select-String -LiteralPath $log -Pattern '^PASS COMPLETE' -Quiet)){throw 'Completion missing'}}
 if(Select-String -LiteralPath (Join-Path $folder 'backend.log') -Pattern '/api/speech/' -Quiet){throw 'Unexpected evaluation/inference request'}
} finally {
 foreach($p in $peers){if(!$p.HasExited){Stop-Process -Id $p.Id}}
 if($backend -and !$backend.HasExited){Stop-Process -Id $backend.Id}
 $env:PNL_MCP_HOST_KEY=$priorKey;$env:PNL_AI_URL=$priorAI;$env:Logging__EventLog__LogLevel__Default=$priorEvent
}
