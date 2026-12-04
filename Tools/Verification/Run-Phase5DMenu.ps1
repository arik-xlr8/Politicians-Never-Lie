$ErrorActionPreference='Stop';$r='D:\PNL_Distribution\Phase5D_Unified';$folder="$r\Verification\TerminalLifecycle2";New-Item -ItemType Directory -Path $folder -Force|Out-Null
$fixture=Start-Process 'C:\Python312\python.exe' -ArgumentList @("`"$r\Source\Tools\Verification\M6AIStabilityFixture.py`"","`"$folder\controlled-requests.jsonl`"") -WindowStyle Hidden -PassThru
$before=$env:PNL_AI_URL;$peers=@();$room='PNL5D-Lifecycle-'+[Guid]::NewGuid().ToString('N').Substring(0,8)
try{
 $env:PNL_AI_URL='http://127.0.0.1:25172'
 foreach($role in @('host','client')){
  $args=@('-screen-fullscreen','0','-screen-width','1366','-screen-height','768','-rallyNoMicrophone','-menuRole',$role,'-menuOutput',$folder,'-menuRoom',$room,'-logFile',"$folder\$role-player.log")
  $peers+=Start-Process "$r\Staging\LifecycleProbePackage\PoliticiansNeverLie.exe" -ArgumentList $args -WindowStyle Hidden -PassThru
  if($role -eq 'host'){$end=[DateTime]::UtcNow.AddSeconds(50);while(!(Test-Path "$folder\host-player.log") -or !(Select-String "$folder\host-player.log" -Pattern 'Photon connection successful!' -Quiet)){if($peers[0].HasExited -or [DateTime]::UtcNow -gt $end){throw 'Host failed'};Start-Sleep -Milliseconds 250}}
 }
 $end=[DateTime]::UtcNow.AddSeconds(115)
 while(!$peers[0].HasExited -or !$peers[1].HasExited){foreach($role in @('host','client')){if((Test-Path "$folder\$role-result.txt") -and (Select-String "$folder\$role-result.txt" -Pattern '^FAIL' -Quiet)){throw "$role failed"}};if([DateTime]::UtcNow -gt $end){throw 'deadline'};Start-Sleep -Milliseconds 250}
 foreach($role in @('host','client')){Get-Content "$folder\$role-result.txt";if(!(Select-String "$folder\$role-result.txt" -Pattern '^PASS FRESH_TWO_PLAYER_SESSION' -Quiet)){throw 'missing completion'}}
 'PASS terminal WIN menu and rematch, real Fusion/services, seeded results, no API/mic'
}finally{foreach($p in $peers){if(!$p.HasExited){Stop-Process -Id $p.Id}};if(!$fixture.HasExited){Stop-Process -Id $fixture.Id};$env:PNL_AI_URL=$before}
