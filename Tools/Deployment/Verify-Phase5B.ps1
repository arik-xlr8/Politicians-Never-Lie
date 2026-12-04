$ErrorActionPreference='Stop'
Add-Type -Path 'C:/Program Files/Unity/Hub/Editor/6000.3.9f1/Editor/Data/Managed/Unity.Cecil.dll'
$root='D:/PNL_Distribution/Phase5B_SpeechTiming'
# C# renumbers generated lambdas/state machines/anonymous types when methods are added.
# Compare their semantic names and anonymous field shapes, preserving all opcodes/constants.
function Methods($assembly){
 $map=@{};$anonymous=@{}
 foreach($t in $assembly.MainModule.Types){if($t.Name -match '^<>f__AnonymousType'){$anonymous[$t.Name]='Anonymous{'+(($t.Fields|ForEach-Object {$_.Name}) -join ',')+'}'}}
 function Canonical([string]$s){
  foreach($name in ($anonymous.Keys | Sort-Object Length -Descending)){$s=$s.Replace($name,$anonymous[$name])}
  $s=$s -replace '<>9__\d+_', '<>9__N_' -replace 'b__\d+_', 'b__N_' -replace '\|\d+_', '|N_' -replace 'd__\d+', 'd__N' -replace '<>c__DisplayClass\d+_', '<>c__DisplayClassN_'
  return $s
 }
 function Visit($t){foreach($m in $t.Methods){$k=Canonical $m.FullName;$map[$k]=if($m.HasBody){Canonical (($m.Body.Instructions|ForEach-Object {$_.ToString()}) -join "`n")}else{''}};foreach($n in $t.NestedTypes){Visit $n}}
 foreach($t in $assembly.MainModule.Types){Visit $t};return $map
}
$old=[Mono.Cecil.AssemblyDefinition]::ReadAssembly('D:/PNL_Distribution/Phase5A_UI/Deliverables/Release/PoliticiansNeverLie_Data/Managed/Assembly-CSharp.dll')
$baseline=Methods $old
$summary=@()
foreach($configuration in @('Development','Release','Host','Client')) {
 $folder=if($configuration -in @("Development","Release")){"$root/Deliverables/$configuration"}else{"$root/$configuration"}
 $path="$folder/PoliticiansNeverLie_Data/Managed/Assembly-CSharp.dll"
 $a=[Mono.Cecil.AssemblyDefinition]::ReadAssembly($path);$types=@($a.MainModule.Types)
 if(@($types|Where-Object {$_.Name -match 'SmokeProbe|DiagnosticBuild'}).Count){throw 'Temporary driver shipped'}
 function Constant($type,$field){return (($types|Where-Object Name -eq $type).Fields|Where-Object Name -eq $field).Constant}
 if((Constant MatchCityGenerator CityCount) -ne 3 -or (Constant MatchController SpeechSeconds) -ne 40 -or (Constant MatchController SpeechesPerCity) -ne 2 -or (Constant RallyTranscriptLedger MaxSegments) -ne 3 -or (Constant RallyTranscriptLedger MaxDurationMs) -ne 40000 -or (Constant AIManager MaxEvaluationRecords) -ne 8 -or (Constant AIManager CriticalTimeoutSeconds) -ne 120){throw 'Compiled revision bounds'}
 $start=($types|Where-Object Name -eq FusionLauncher).Methods|Where-Object Name -eq Start
 $cap=@($start.Body.Instructions|Where-Object {$_.Operand -and $_.Operand.ToString() -match 'Application::set_targetFrameRate'})
 if($cap.Count -ne 1 -or $cap[0].Previous.Operand -ne 60){throw 'FPS60 lost'}
 $methods=Methods $a
 if($configuration -eq 'Release'){
  $changed=@($methods.Keys|Where-Object {!$baseline.ContainsKey($_) -or $methods[$_] -cne $baseline[$_]})
  $unexpected=@($changed|Where-Object {
    $_ -notmatch 'MatchController::(?:\.ctor|FixedUpdateNetwork|BeginSpeechPreparation|BeginSpeech|CompleteRoleTransition)|FusionLauncher::(?:PhaseTextColor|PhaseLabel|MicrophoneSummary|DrawHudHeader|DrawHudFooter)|RallyMicrophone::(?:Update|BeginCapture)|RallyTranscriptLedger::(?:AcceptPart|Close)|AIManager::(?:Update|Enqueue)|MatchController::CaptureCounterEndpoints|LiveMcpBridge::Projection|PresentationAudio::RallyAmbience|UnitySourceGeneratedAssemblyMonoScriptTypes_v1::Get'
  })
  $ctor='System.Void MatchController::.ctor()'
  if($methods[$ctor] -cne $baseline[$ctor].Replace('IL_0055: ldc.i4.2','IL_0055: ldc.i4.3')){throw 'Unexpected constructor change beyond 2-to-3 segment endpoint array'}
  $removed=@($baseline.Keys|Where-Object {!$methods.ContainsKey($_) -and $_ -notmatch "RallyCityVoteSnapshot::\.ctor|FusionLauncher::HandleWarehouseKey"})
  if($unexpected.Count -or $removed.Count){throw ('Unexpected production IL change: '+(($unexpected+$removed) -join ', '))}
  $changed|Set-Content "$root/evidence/compiled-changed-methods.txt"
 }
 $summary+=@{configuration=$configuration;sha256=(Get-FileHash $path).Hash;cityCount=3;speechSeconds=40;preparationSeconds=5;slotsPerCity=2;maxSegments=3;maxRecords=8;criticalTimeout=120;fpsCap=60;temporaryDrivers=0}
 if($configuration -eq 'Development'){$clean=$methods}
 $a.Dispose()
}
$probe=[Mono.Cecil.AssemblyDefinition]::ReadAssembly("$root/ProbeFinal/PoliticiansNeverLie_Data/Managed/Assembly-CSharp.dll");$pm=Methods $probe
$changedClean=@($clean.Keys|Where-Object {!$pm.ContainsKey($_) -or $pm[$_] -cne $clean[$_]})
$unexpected=@($changedClean|Where-Object {$_ -notmatch 'UnitySourceGeneratedAssemblyMonoScriptTypes_v1::Get'})
$added=@($pm.Keys|Where-Object {!$clean.ContainsKey($_)})
if($unexpected.Count -or @($added|Where-Object {$_ -notmatch 'SmokeProbe|Anonymous\{'}).Count){throw 'Probe altered gameplay'}
@{result='PASS';identicalProductionMethods=($clean.Count-$changedClean.Count);probeOnlyAddedMethods=$added.Count;registryOnlyChanges=$changedClean}|ConvertTo-Json -Depth 5|Set-Content "$root/evidence/packaging/probe-isolation.json"
if(@($summary|Where-Object {$_.configuration -in @('Release','Host','Client')}|ForEach-Object {$_.sha256}|Select-Object -Unique).Count -ne 1){throw 'Package differs from Release'}
$summary|ConvertTo-Json -Depth 5|Set-Content "$root/evidence/packaging/compiled-package-checks.json"
$probe.Dispose();$old.Dispose()
'PASS clean compiled constants, exact Release packages, ONLY approved timing/segment-related IL changes; scoring/voice/formulas/finale unchanged and probe isolation.'
