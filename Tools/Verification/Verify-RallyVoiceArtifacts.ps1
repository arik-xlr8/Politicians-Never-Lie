param([string]$BuildRoot='D:\PNL_Distribution\VoiceFix')
$ErrorActionPreference='Stop'
Add-Type -Path 'C:/Program Files/Unity/Hub/Editor/6000.3.9f1/Editor/Data/Managed/Unity.Cecil.dll'
$results=@()
foreach($flavor in 'Development','Release') {
    $folder=Join-Path $BuildRoot $flavor
    $dll=Join-Path $folder 'PoliticiansNeverLie_Data/Managed/Assembly-CSharp.dll'
    $assembly=[Mono.Cecil.AssemblyDefinition]::ReadAssembly($dll)
    try {
        $types=$assembly.MainModule.Types
        if($types | Where-Object Name -Match 'SmokeProbe|Checks$'){throw 'Temporary driver/editor test in build'}
        if($types.Methods | Where-Object Name -Like 'Profiled*'){throw 'Temporary profiler in build'}
        foreach($name in 'RallyVoice','RallyVoiceBuffer','RallyVoiceCodec','RallyMicrophone','BalconyVoice','PresentationAudio','MatchController','WarehouseFallPresentation','LocalDeployment'){
            if(!($types | Where-Object Name -eq $name)){throw "Missing type: $name"}
        }
        if((($types | Where-Object Name -eq 'RallyBuildInfo').Fields | Where-Object Name -eq 'Version').Constant -ne 'VoiceFix.1'){throw 'Wrong build version'}
        if((($types | Where-Object Name -eq 'AIManager').Fields | Where-Object Name -eq 'CriticalTimeoutSeconds').Constant -ne 120){throw 'AI timeout changed'}
        $fields=($types | Where-Object Name -eq 'MatchController').Fields
        $times=@{RoleTransitionSeconds=30;ElectionCountingSeconds=30;PhoneSpendingSeconds=15;RunoffSpeechSeconds=30;BalconySpeechSeconds=60;WarehouseInteractionSeconds=30;WarehouseActionSeconds=6}
        foreach($name in $times.Keys){if(($fields | Where-Object Name -eq $name).Constant -ne $times[$name]){throw "Timing changed: $name"}}
        if((($types | Where-Object Name -eq 'RallyAudienceState').Fields | Where-Object Name -eq 'CounterRadius').Constant -ne 6){throw 'NPC counter influence radius changed'}
        if($flavor -eq 'Release'){
            $launcher=$types | Where-Object Name -eq 'FusionLauncher'
            foreach($name in 'DrawDebugPanel','DrawPregameDiagnostics','DrawSetupDiagnosticOverlay'){
                $method=$launcher.Methods | Where-Object Name -eq $name
                if($method.Body.Instructions | Where-Object {$_.OpCode.Name -in 'ldstr','call','callvirt'}){throw "Visible Release debug: $name"}
            }
        }
        $hash=(Get-FileHash -LiteralPath $dll -Algorithm SHA256).Hash
        $results+="PASS $flavor VoiceFix.1: clean production types; no test drivers/profilers; AI120/review30/count30/phone15/runoff30/balcony60/warehouse30+6; NPC radius 6m; SHA256=$hash"
    } finally {$assembly.Dispose()}
}
$results+='PASS Release diagnostics compiled out; prior gameplay constants retained in both binaries.'
$results | Set-Content -LiteralPath (Join-Path $BuildRoot 'evidence/clean-binary-checks.txt')
$results
