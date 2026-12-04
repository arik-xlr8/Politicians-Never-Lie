param([string]$Build='D:\PNL_Distribution\Phase3_Audio\Probe',[string]$Output='D:\PNL_Distribution\Phase3_Audio\evidence')
$ErrorActionPreference='Stop'
$folder=Join-Path $Output ('multiplayer-'+[Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $folder -Force | Out-Null
$room='Voice-'+[Guid]::NewGuid().ToString('N').Substring(0,10)
$peers=@();$stt=$null
try {
 $script=Join-Path $PWD 'Tools/Verification/Voice-SttFixture.py'
 $stt=Start-Process -FilePath 'C:\Python312\python.exe' -ArgumentList @('-I','-B',('"'+$script+'"'),('"'+(Join-Path $folder 'stt-capture-measurements.jsonl')+'"')) -RedirectStandardError (Join-Path $folder 'stt-fixture-error.txt') -WindowStyle Hidden -PassThru
 $ready=$false;$deadline=[DateTime]::UtcNow.AddSeconds(10)
 while(!$ready -and [DateTime]::UtcNow -lt $deadline){if($stt.HasExited){throw 'STT fixture exited'};try{$ready=(Invoke-RestMethod http://127.0.0.1:28769/health -TimeoutSec 1).ready}catch{};Start-Sleep -Milliseconds 100}
 if(!$ready){throw 'Controlled STT fixture did not become ready'}
 $env:PNL_STT_URL='http://127.0.0.1:28769'
 Write-Output "VOICE FIXTURE: $folder"
 foreach($role in 'host','client'){
  $args=@('-batchmode','-force-d3d11','-screen-fullscreen','0','-screen-width',$(if($role -eq 'host'){'1920'}else{'1366'}),'-screen-height',$(if($role -eq 'host'){'1080'}else{'768'}),'-rallyNoMicrophone','-voiceRole',$role,'-voiceRoom',$room,'-voiceFolder',('"'+$folder+'"'),'-logFile',('"'+(Join-Path $folder ($role+'-player.log'))+'"'))
  $peers+=Start-Process -FilePath (Join-Path $Build 'PoliticiansNeverLie.exe') -ArgumentList $args -WindowStyle Hidden -PassThru
  if($role -eq 'host'){
   $end=[DateTime]::UtcNow.AddSeconds(35)
   do{Start-Sleep -Milliseconds 250;if($peers[0].HasExited -or [DateTime]::UtcNow -gt $end){throw 'Host failed'}}until((Test-Path (Join-Path $folder 'host-player.log')) -and (Select-String -LiteralPath (Join-Path $folder 'host-player.log') -Pattern 'Photon connection successful!' -Quiet))
  }
 }
 $end=[DateTime]::UtcNow.AddSeconds(165)
 do{
  Start-Sleep -Milliseconds 500
  foreach($role in 'host','client'){$log=Join-Path $folder ($role+'-result.txt');if((Test-Path $log) -and (Select-String -LiteralPath $log -Pattern '^FAIL ' -Quiet)){Get-Content $log;throw "$role failed"}}
  if([DateTime]::UtcNow -gt $end){throw 'Fixture timeout'}
 }until($peers[0].HasExited -and $peers[1].HasExited)
 foreach($role in 'host','client'){$log=Join-Path $folder ($role+'-result.txt');Get-Content $log;if(!(Select-String -LiteralPath $log -Pattern '^PASS Fresh two-peer lobby' -Quiet)){throw 'Completion missing'}}
} finally {foreach($p in $peers){if(!$p.HasExited){Stop-Process -Id $p.Id}};if($stt -and !$stt.HasExited){Stop-Process -Id $stt.Id}}
