param([string]$Root='D:\PNL_Distribution\M5.1')
$ErrorActionPreference='Stop'
Add-Type -Path 'C:/Program Files/Unity/Hub/Editor/6000.3.9f1/Editor/Data/Managed/Unity.Cecil.dll'
$rows=@()
foreach($kind in 'Development','Host') {
 $path=Join-Path $Root ($kind+'/PoliticiansNeverLie_Data/Managed/Assembly-CSharp.dll')
 $assembly=[Mono.Cecil.AssemblyDefinition]::ReadAssembly($path)
 try {
  $types=$assembly.MainModule.Types
  if($types | Where-Object Name -Match 'SmokeProbe|Checks$'){throw 'Temporary test driver/editor checks shipped'}
  $launcher=$types|Where-Object Name -eq 'FusionLauncher'
  $match=$types|Where-Object Name -eq 'MatchController'
  foreach($method in 'DrawAssistant','AssistantError','DrawPhonePlan','DrawPhonePlanReview') {if(!($launcher.Methods|Where-Object Name -eq $method)){throw "Missing Release UI: $method"}}
  foreach($method in 'AskAssistant','RPC_AskAssistant','RPC_AssistantReply','CancelAssistant','RPC_RequestPhonePlan','RPC_DecideActionPlan','TryAuthorizedPhonePurchase'){if(!($match.Methods|Where-Object Name -eq $method)){throw "Missing gateway: $method"}}
  foreach($name in 'RallyVoice','RallyMicrophone','BalconyVoice','LiveMcpBridge','WarehouseFallPresentation'){if(!($types|Where-Object Name -eq $name)){throw "Missing preserved system $name"}}
  if((($types|Where-Object Name -eq 'AIManager').Fields|Where-Object Name -eq 'CriticalTimeoutSeconds').Constant -ne 120){throw 'Critical deadline changed'}
  $times=@{RoleTransitionSeconds=30;SpeechSeconds=90;SpeechesPerCity=2;CityReadyCountdownSeconds=3;ElectionCountingSeconds=30;PhoneSpendingSeconds=15;RunoffSpeechSeconds=30;BalconySpeechSeconds=60;WarehouseInteractionSeconds=30;WarehouseActionSeconds=6}
  foreach($name in $times.Keys){if(($match.Fields|Where-Object Name -eq $name).Constant -ne $times[$name]){throw "Gameplay changed: $name"}}
  if($kind -eq 'Host') {
   foreach($name in 'DrawDebugPanel','DrawPregameDiagnostics','DrawSetupDiagnosticOverlay'){
    $m=$launcher.Methods|Where-Object Name -eq $name
    if($m.Body.Instructions|Where-Object {$_.OpCode.Name -in 'ldstr','call','callvirt'}){throw 'Release debug UI present'}
   }
  }
 } finally {$assembly.Dispose()}
 $rows+="PASS ${kind}: normal assistant UI/gateway; preserved voice/finale; M5 timing changes only; no temporary drivers."
 $rows+=('SHA256 '+$kind+' '+(Get-FileHash -LiteralPath $path).Hash)
}
$configuration=Get-Content (Join-Path $Root 'Host/Runtime/PoliticalAI/appsettings.json') -Raw -Encoding UTF8|ConvertFrom-Json
if(!$configuration.KnowledgeRetrieval.ApprovedPublicRules -or $configuration.KnowledgeRetrieval.Documents.Count -ne 16){throw 'Wrong public corpus'}
if(Get-ChildItem (Join-Path $Root Host/Runtime/PoliticalAI) -Directory -Recurse|Where-Object Name -in 'TestData','Fixtures','Tests'){throw 'Test corpus shipped in backend'}
if((Get-ChildItem (Join-Path $Root 'Host/Runtime/PoliticalAI/KnowledgeBase/Approved') -File).Count -ne 16){throw 'Unexpected corpus files'}
$rows+='PASS published backend: 16 approved documents only; no TestData/adversarial fixtures.'
$baseline=Get-Content Logs/M1/voice-source-preservation.json -Raw -Encoding UTF8|ConvertFrom-Json
foreach($p in $baseline.expected.PSObject.Properties){if($p.Name -like '*RallyMicrophone.cs'){continue};if((Get-FileHash -LiteralPath $p.Name).Hash.ToLowerInvariant() -ne $p.Value){throw ('VoiceFix source changed: '+$p.Name)}}
$rows+='PASS all unmodified VoiceFix source/evidence hashes (RallyMicrophone only extended to 90 seconds) match the M1 baseline.'
foreach($item in (Get-Content Logs/M1/preserved-builds.json -Raw -Encoding UTF8|ConvertFrom-Json)){if((Get-FileHash -LiteralPath $item.Path).Hash -ne $item.SHA256){throw 'Previous build changed'}}
if((Get-FileHash 'D:/PNL_Distribution/M1/Release/PoliticiansNeverLie_Data/Managed/Assembly-CSharp.dll').Hash -ne '6E2562E28A0547D6012A7482BA8BA78D62B6005DD83DDCB945D8B229D0499ACB'){throw 'M1 build changed'}
if((Get-FileHash 'D:/PNL_Distribution/M2/Release/PoliticiansNeverLie_Data/Managed/Assembly-CSharp.dll').Hash -ne 'B57B2E50AAAF3F532AD09931CAAEABE37D1DD23360BE86A71571C0BF645464BD'){throw 'M2 Release changed'}
if((Get-FileHash 'D:/PNL_Distribution/M2/Development/PoliticiansNeverLie_Data/Managed/Assembly-CSharp.dll').Hash -ne '5EFD36CEFA1550DAA474B275E86E703D4206C9129D8F6041E6A0C4E8B79AC566'){throw 'M2 Development changed'}
$rows+='PASS prior M2, M1, VoiceFix and One-Click Host/Client assemblies preserved.'
$rows|Set-Content Logs/M6/clean-artifacts.txt
$rows
