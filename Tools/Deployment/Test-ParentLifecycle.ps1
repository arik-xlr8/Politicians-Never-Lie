param([string]$Distribution='D:\PNL_Distribution')
$ErrorActionPreference='Stop'
$parentExe=Join-Path $Distribution 'staging/Tests/Deployment.Tests.exe'
$helper=Join-Path $Distribution 'Client/Runtime/Supervisor/PNL.ServiceHost.exe'
$output=Join-Path $Distribution 'evidence/parent-lifecycle.txt'
function Start-TestParent { Start-Process -FilePath $parentExe -ArgumentList 'grandchild' -WindowStyle Hidden -PassThru }
function Start-Helper($parent) {
    $token=[Guid]::NewGuid().ToString('N')
    $dir=Join-Path $env:LOCALAPPDATA "PoliticiansNeverLie/Deployment/$token"
    New-Item -ItemType Directory -Path $dir | Out-Null
    '{"revision":1,"host":false}' | Set-Content -LiteralPath (Join-Path $dir 'request.json') -Encoding UTF8
    $p=Start-Process -FilePath $helper -ArgumentList @($parent.Id,$parent.StartTime.ToUniversalTime().Ticks,$token) -WorkingDirectory $dir -WindowStyle Hidden -PassThru
    return @{Process=$p;Directory=$dir}
}
function Wait-State($entry,$code) {
    $until=[DateTime]::UtcNow.AddSeconds(20)
    while([DateTime]::UtcNow -lt $until) {
        $path=Join-Path $entry.Directory 'status.json'
        if((Test-Path -LiteralPath $path) -and ((Get-Content -LiteralPath $path -Raw) -match $code)){return}
        Start-Sleep -Milliseconds 100
    }
    throw "Missing state: $code"
}
$parent=$null;$first=$null;$duplicate=$null;$second=$null
try {
    $parent=Start-TestParent
    $first=Start-Helper $parent
    Wait-State $first 'ready-client'
    $duplicate=Start-Helper $parent
    if(!$duplicate.Process.WaitForExit(10000) -or $duplicate.Process.ExitCode -ne 3){throw 'Duplicate lease not rejected'}
    Wait-State $duplicate 'already-running'
    Stop-Process -Id $parent.Id
    if(!$first.Process.WaitForExit(10000) -or $first.Process.ExitCode -ne 0){throw 'Parent death did not stop helper'}
    $parent=Start-TestParent
    $second=Start-Helper $parent
    Wait-State $second 'ready-client'
    'stop' | Set-Content -LiteralPath (Join-Path $second.Directory 'stop')
    if(!$second.Process.WaitForExit(10000) -or $second.Process.ExitCode -ne 0){throw 'Restart/normal stop failed'}
    @('PASS packaged supervisor accepts exact parent start identity','PASS duplicate session rejected without starting children','PASS parent process termination stops supervisor','PASS lease released; new session reaches ready-client','PASS explicit stop cleanly exits restarted supervisor') | Set-Content -LiteralPath $output
    Get-Content -LiteralPath $output
} finally {
    foreach($entry in @($first,$duplicate,$second)){if($entry -and !$entry.Process.HasExited){Stop-Process -Id $entry.Process.Id}}
    if($parent -and !$parent.HasExited){Stop-Process -Id $parent.Id}
}
