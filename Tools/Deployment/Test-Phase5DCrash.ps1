$ErrorActionPreference='Stop'
$r='D:\PNL_Distribution\Phase5D_Unified';$game="$r\Windows\Game";$evidence="$r\Verification\CrashLifecycle";New-Item -ItemType Directory -Path $evidence -Force|Out-Null
function Until($test,$seconds=40){$end=[DateTime]::UtcNow.AddSeconds($seconds);while(!(& $test)){if([DateTime]::UtcNow -gt $end){throw 'lifecycle deadline'};Start-Sleep -Milliseconds 200}}
$oldKey=$env:PNL_MCP_HOST_KEY
try{
 $env:PNL_MCP_HOST_KEY=[Guid]::NewGuid().ToString('N')+[Guid]::NewGuid().ToString('N')
 foreach($mode in @('parent-crash','supervisor-crash')){
  if(@(Get-NetTCPConnection -State Listen -ErrorAction SilentlyContinue|Where-Object LocalPort -in @(8765,5166)).Count){throw 'test ports occupied'}
  $parent=$null;$helper=$null;$ids=@();$session=Join-Path $evidence ([Guid]::NewGuid().ToString('N'));New-Item -ItemType Directory -Path $session|Out-Null
  try{
   $parent=Start-Process powershell.exe -ArgumentList @('-NoProfile','-Command','"Start-Sleep -Seconds 180"') -WindowStyle Hidden -PassThru
   $args=@($parent.Id.ToString(),$parent.StartTime.ToUniversalTime().Ticks.ToString(),(Split-Path $session -Leaf),"`"$session`"")
   @{revision=1;host=$true;active=$true}|ConvertTo-Json|Set-Content "$session\request.json" -Encoding ASCII
   $helper=Start-Process "$game\Runtime\Services\PNL.ServiceHost.exe" -ArgumentList $args -WindowStyle Hidden -PassThru
   Until {if(Test-Path "$session\status.json"){try{(Get-Content "$session\status.json" -Raw|ConvertFrom-Json).code -eq 'ready-host'}catch{$false}}else{$false}} 60
   $ids=@(Get-Content "$session\lifecycle.log"|Where-Object {$_ -match 'owned .+ pid=(\d+)'}|ForEach-Object {[int]([regex]::Match($_,'pid=(\d+)').Groups[1].Value)})
   if($mode -eq 'supervisor-crash'){
    $backendLine=Get-Content "$session\lifecycle.log"|Where-Object {$_ -match 'owned PoliticalAI pid='}|Select-Object -Last 1
    $backendId=[int]([regex]::Match($backendLine,'pid=(\d+)').Groups[1].Value);Stop-Process -Id $backendId
    Until {try{(Get-Content "$session\status.json" -Raw|ConvertFrom-Json).code -eq 'service-lost'}catch{$false}} 15
    @{revision=2;host=$true;active=$true}|ConvertTo-Json|Set-Content "$session\request.json" -Encoding ASCII
    Until {try{(Get-Content "$session\status.json" -Raw|ConvertFrom-Json).code -eq 'ready-host'}catch{$false}} 60
    $ids=@(Get-Content "$session\lifecycle.log"|Where-Object {$_ -match 'owned .+ pid=(\d+)'}|ForEach-Object {[int]([regex]::Match($_,'pid=(\d+)').Groups[1].Value)})
    Stop-Process -Id $helper.Id
   }else{Stop-Process -Id $parent.Id}
   Until {(@($ids|Where-Object {Get-Process -Id $_ -ErrorAction SilentlyContinue}).Count -eq 0) -and !(Get-Process -Id $helper.Id -ErrorAction SilentlyContinue)} 15
   if(@(Get-NetTCPConnection -State Listen -ErrorAction SilentlyContinue|Where-Object LocalPort -in @(8765,5166)).Count){throw 'orphan listener'}
   "PASS $mode : owned children gone, ports released, no inference"|Tee-Object -FilePath "$evidence\results.txt" -Append
  }finally{foreach($p in @($helper,$parent)){if($p -and !$p.HasExited){Stop-Process -Id $p.Id -ErrorAction SilentlyContinue}}}
 }
}finally{$env:PNL_MCP_HOST_KEY=$oldKey}
