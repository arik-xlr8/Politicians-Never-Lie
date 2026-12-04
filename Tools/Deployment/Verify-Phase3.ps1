$ErrorActionPreference='Stop'
Add-Type -Path 'C:/Program Files/Unity/Hub/Editor/6000.3.9f1/Editor/Data/Managed/Unity.Cecil.dll'
$root='D:/PNL_Distribution/Phase3_Audio'
function Methods($assembly){$map=@{};function Visit($t){foreach($m in $t.Methods){$map[$m.FullName]=if($m.HasBody){($m.Body.Instructions|ForEach-Object {$_.ToString()}) -join "`n"}else{''}};foreach($n in $t.NestedTypes){Visit $n}};foreach($t in $assembly.MainModule.Types){Visit $t};return $map}
$old=[Mono.Cecil.AssemblyDefinition]::ReadAssembly('D:/PNL_Distribution/Phase2_ReadyFlow/Release/PoliticiansNeverLie_Data/Managed/Assembly-CSharp.dll')
$baseline=Methods $old
$summary=@()
foreach($configuration in @('Development','Release','Host','Client')) {
 $path="$root/$configuration/PoliticiansNeverLie_Data/Managed/Assembly-CSharp.dll"
 $a=[Mono.Cecil.AssemblyDefinition]::ReadAssembly($path);$types=@($a.MainModule.Types)
 if(@($types|Where-Object {$_.Name -match 'SmokeProbe|DiagnosticBuild'}).Count){throw 'Temporary driver shipped'}
 function Constant($type,$field){return (($types|Where-Object Name -eq $type).Fields|Where-Object Name -eq $field).Constant}
 if((Constant MatchCityGenerator CityCount) -ne 3 -or (Constant MatchController SpeechSeconds) -ne 30 -or (Constant MatchController SpeechesPerCity) -ne 2 -or (Constant RallyTranscriptLedger MaxSegments) -ne 2 -or (Constant RallyTranscriptLedger MaxDurationMs) -ne 30000 -or (Constant AIManager MaxEvaluationRecords) -ne 6 -or (Constant AIManager CriticalTimeoutSeconds) -ne 120){throw 'Compiled revision bounds'}
 $start=($types|Where-Object Name -eq FusionLauncher).Methods|Where-Object Name -eq Start
 $cap=@($start.Body.Instructions|Where-Object {$_.Operand -and $_.Operand.ToString() -match 'Application::set_targetFrameRate'})
 if($cap.Count -ne 1 -or $cap[0].Previous.Operand -ne 60){throw 'FPS60 lost'}
 $methods=Methods $a
 if($configuration -eq 'Release'){
  $changed=@($methods.Keys|Where-Object {!$baseline.ContainsKey($_) -or $methods[$_] -cne $baseline[$_]})
  $allowed=@('DistanceGain','Cutoff','HighCutoff','MixBlend','EnsurePlayback','UpdatePlayback','StopVoice','.ctor')
  $unexpected=@($changed|Where-Object {
    $name=$_;!($name -match ' RallyVoice::([^\(]+)\(' -and $Matches[1] -in $allowed) -and $name -notmatch 'UnitySourceGeneratedAssemblyMonoScriptTypes_v1::Get'
  })
  $removed=@($baseline.Keys|Where-Object {!$methods.ContainsKey($_)})
  if($unexpected.Count -or $removed.Count){throw ('Unexpected production IL change: '+(($unexpected+$removed) -join ', '))}
  $changed|Set-Content "$root/evidence/compiled-changed-methods.txt"
 }
 $summary+=@{configuration=$configuration;sha256=(Get-FileHash $path).Hash;cityCount=3;speechSeconds=30;slotsPerCity=2;maxSegments=2;maxRecords=6;criticalTimeout=120;fpsCap=60;temporaryDrivers=0}
 if($configuration -eq 'Development'){$clean=$methods}
 $a.Dispose()
}
$probe=[Mono.Cecil.AssemblyDefinition]::ReadAssembly("$root/Probe/PoliticiansNeverLie_Data/Managed/Assembly-CSharp.dll");$pm=Methods $probe
$changedClean=@($clean.Keys|Where-Object {!$pm.ContainsKey($_) -or $pm[$_] -cne $clean[$_]})
$unexpected=@($changedClean|Where-Object {$_ -notmatch 'UnitySourceGeneratedAssemblyMonoScriptTypes_v1::Get'})
$added=@($pm.Keys|Where-Object {!$clean.ContainsKey($_)})
if($unexpected.Count -or @($added|Where-Object {$_ -notmatch 'SmokeProbe|<>f__AnonymousType'}).Count){throw 'Probe altered gameplay'}
@{result='PASS';identicalProductionMethods=($clean.Count-$changedClean.Count);probeOnlyAddedMethods=$added.Count;registryOnlyChanges=$changedClean}|ConvertTo-Json -Depth 5|Set-Content "$root/evidence/packaging/probe-isolation.json"
if(@($summary|Where-Object {$_.configuration -in @('Release','Host','Client')}|ForEach-Object {$_.sha256}|Select-Object -Unique).Count -ne 1){throw 'Package differs from Release'}
$summary|ConvertTo-Json -Depth 5|Set-Content "$root/evidence/packaging/compiled-package-checks.json"
$probe.Dispose();$old.Dispose()
'PASS clean compiled constants, exact Release packages, ONLY RallyVoice presentation IL changes and probe isolation.'
