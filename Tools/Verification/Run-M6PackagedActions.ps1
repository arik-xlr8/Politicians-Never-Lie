param([string]$HostBuild='D:/PNL_Distribution/M6/Verification/HostProbe',[string]$ClientBuild='D:/PNL_Distribution/M6/Verification/Probe')
$ErrorActionPreference='Stop'
$folder=Join-Path $PWD ('Logs/M6/actions-'+[Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $folder -Force | Out-Null
$room='M6-'+[Guid]::NewGuid().ToString('N').Substring(0,10)
$peers=@();$oldKey=$env:PNL_MCP_HOST_KEY;$oldAI=$env:PNL_AI_URL
try {
 if(Get-NetTCPConnection -LocalPort 5166 -State Listen -ErrorAction SilentlyContinue){throw 'Preserve existing backend; fixture requires free 5166.'}
 $env:PNL_MCP_HOST_KEY=$null;$env:PNL_AI_URL='http://127.0.0.1:1'
 foreach($role in 'host','client') {
  $build=if($role -eq 'host'){$HostBuild}else{$ClientBuild}
  $arguments=@('-force-d3d11','-screen-fullscreen','0','-screen-width',$(if($role -eq 'host'){'1920'}else{'1366'}),'-screen-height',$(if($role -eq 'host'){'1080'}else{'768'}),'-rallyNoMicrophone','-m3Role',$role,'-m3Room',$room,'-m3Folder',('"'+$folder+'"'),'-logFile',('"'+(Join-Path $folder ($role+'-player.log'))+'"'))
  $peers+=Start-Process -FilePath (Join-Path $build 'PoliticiansNeverLie.exe') -ArgumentList $arguments -PassThru
  if($role -eq 'host'){
   $until=[DateTime]::UtcNow.AddSeconds(320)
   do {Start-Sleep -Milliseconds 300;if($peers[0].HasExited -or [DateTime]::UtcNow -gt $until){throw 'Packaged Host failed startup'}}until((Test-Path (Join-Path $folder 'host-player.log')) -and (Select-String -LiteralPath (Join-Path $folder 'host-player.log') -Pattern 'Photon connection successful!' -Quiet))
  }
 }
 Write-Output "M6 actual packaged Host bootstrap + bare fixture Client (one-PC mutex restriction): $folder"
 $until=[DateTime]::UtcNow.AddSeconds(360)
 do {
  Start-Sleep -Milliseconds 500
  foreach($role in 'host','client') { $p=Join-Path $folder ($role+'-result.txt');if((Test-Path $p) -and (Select-String -LiteralPath $p -Pattern '^FAIL ' -Quiet)){Get-Content $p;throw "$role failed"} }
  if([DateTime]::UtcNow -gt $until){throw 'M6 action deadline'}
 }until($peers[0].HasExited -and $peers[1].HasExited)
 foreach($role in 'host','client') {$p=Join-Path $folder ($role+'-result.txt');Get-Content $p;if(!(Select-String -LiteralPath $p -Pattern '^PASS COMPLETE' -Quiet)){throw 'Incomplete fixture'}}
} finally {
 foreach($p in $peers){if(!$p.HasExited){Stop-Process -Id $p.Id}}
 $env:PNL_MCP_HOST_KEY=$oldKey;$env:PNL_AI_URL=$oldAI
}
