param([string]$Release='D:\PNL_Distribution\M1\Release')
$ErrorActionPreference='Stop'
Add-Type -Path 'C:/Program Files/Unity/Hub/Editor/6000.3.9f1/Editor/Data/Managed/Unity.Cecil.dll'
$dll=Join-Path $Release 'PoliticiansNeverLie_Data/Managed/Assembly-CSharp.dll'
$assembly=[Mono.Cecil.AssemblyDefinition]::ReadAssembly($dll)
try {
 $types=$assembly.MainModule.Types
 if($types | Where-Object Name -Match 'SmokeProbe|Checks$'){throw 'Temporary driver/editor check shipped'}
 foreach($name in 'LiveMcpBridge','MatchController','RallyVoice','RallyMicrophone','BalconyVoice','PresentationAudio','WarehouseFallPresentation'){
  if(!($types | Where-Object Name -eq $name)){throw "Required type missing: $name"}
 }
 if((($types | Where-Object Name -eq 'AIManager').Fields | Where-Object Name -eq 'CriticalTimeoutSeconds').Constant -ne 120){throw 'AI deadline changed'}
 $fields=($types | Where-Object Name -eq 'MatchController').Fields
 $times=@{RoleTransitionSeconds=30;SpeechSeconds=60;SpeechesPerCity=6;CityReadyCountdownSeconds=3;ElectionCountingSeconds=30;PhoneSpendingSeconds=15;RunoffSpeechSeconds=30;BalconySpeechSeconds=60;WarehouseInteractionSeconds=30;WarehouseActionSeconds=6}
 foreach($name in $times.Keys){if(($fields | Where-Object Name -eq $name).Constant -ne $times[$name]){throw "Timing/count changed: $name"}}
 if((($types | Where-Object Name -eq 'RallyAudienceState').Fields | Where-Object Name -eq 'CounterRadius').Constant -ne 6){throw 'NPC influence radius changed'}
 foreach($name in 'DrawDebugPanel','DrawPregameDiagnostics','DrawSetupDiagnosticOverlay'){
  $method=($types | Where-Object Name -eq 'FusionLauncher').Methods | Where-Object Name -eq $name
  if($method.Body.Instructions | Where-Object {$_.OpCode.Name -in 'ldstr','call','callvirt'}){throw "Release diagnostics visible: $name"}
 }
}finally{$assembly.Dispose()}
$backend=[Mono.Cecil.AssemblyDefinition]::ReadAssembly((Join-Path $PWD 'Backend/PoliticalAI/bin/Debug/net9.0/PoliticalAI.dll'))
try{if($backend.MainModule.Types | Where-Object Name -Match 'LegacyMock|Tests$'){throw 'Mock/test type in production backend'}}finally{$backend.Dispose()}
$rows=@("PASS clean Release: M1 + preserved voice/finale types; no temporary drivers/profilers/editor checks.","PASS gameplay constants: AI120/review30/speech60/six slots/Ready3/count30/phone15/runoff30/balcony60/warehouse30+6/NPC radius6.","PASS Release diagnostics compiled out; backend contains no LegacyMock/test classes.",('SHA256 Assembly-CSharp.dll: '+(Get-FileHash -LiteralPath $dll -Algorithm SHA256).Hash))
$rows | Set-Content -LiteralPath Logs/M1/clean-binary-checks.txt
$rows
