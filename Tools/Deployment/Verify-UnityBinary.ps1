param([string]$Distribution='D:\PNL_Distribution')
$ErrorActionPreference='Stop'
Add-Type -Path 'C:/Program Files/Unity/Hub/Editor/6000.3.9f1/Editor/Data/Managed/Unity.Cecil.dll'
$dll=Join-Path $Distribution 'Host/PoliticiansNeverLie_Data/Managed/Assembly-CSharp.dll'
$assembly=[Mono.Cecil.AssemblyDefinition]::ReadAssembly($dll)
try {
    $types=$assembly.MainModule.Types
    if($types | Where-Object Name -Match 'SmokeProbe|Checks$'){throw 'Temporary driver/editor test in Release'}
    if($types.Methods | Where-Object Name -Like 'Profiled*'){throw 'Temporary profiler in Release'}
    foreach($name in 'LocalDeployment','MatchController','BalconyVoice','PresentationAudio','WarehouseFallPresentation','RallyImportedCrowd','ElectionTelevisionState'){
        if(!($types | Where-Object Name -eq $name)){throw "Missing production type: $name"}
    }
    $version=($types | Where-Object Name -eq 'RallyBuildInfo').Fields | Where-Object Name -eq 'Version'
    if($version.Constant -ne 'OneClick.1'){throw 'Wrong version'}
    $ai=($types | Where-Object Name -eq 'AIManager').Fields | Where-Object Name -eq 'CriticalTimeoutSeconds'
    if($ai.Constant -ne 120){throw 'AI timeout changed'}
    $match=($types | Where-Object Name -eq 'MatchController').Fields
    $durations=@{RoleTransitionSeconds=30;ElectionCountingSeconds=30;PhoneSpendingSeconds=15;RunoffSpeechSeconds=30;BalconySpeechSeconds=60;WarehouseInteractionSeconds=30;WarehouseActionSeconds=6}
    foreach($name in $durations.Keys){if(($match | Where-Object Name -eq $name).Constant -ne $durations[$name]){throw "Timing changed: $name"}}
    $launcher=$types | Where-Object Name -eq 'FusionLauncher'
    foreach($methodName in 'DrawDebugPanel','DrawPregameDiagnostics','DrawSetupDiagnosticOverlay'){
        $method=$launcher.Methods | Where-Object Name -eq $methodName
        if($method.Body.Instructions | Where-Object {$_.OpCode.Name -in 'ldstr','call','callvirt'}){throw "Visible Release debug body: $methodName"}
    }
    $messages=@('PASS clean OneClick.1 Release binary; no temporary drivers/editor checks/profile wrappers','PASS existing gameplay timing constants: AI120/review30/count30/phone15/runoff30/balcony60/warehouse30+6','PASS audio, voice, crowd, TV, fall and match systems retained','PASS Release diagnostics remain compiled out')
    $messages | Set-Content -LiteralPath (Join-Path $Distribution 'evidence/unity-binary-checks.txt')
    $messages
} finally {$assembly.Dispose()}
