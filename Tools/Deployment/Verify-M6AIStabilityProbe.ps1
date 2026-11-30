$ErrorActionPreference='Stop'
Add-Type -Path 'C:/Program Files/Unity/Hub/Editor/6000.3.9f1/Editor/Data/Managed/Unity.Cecil.dll'
function Methods($path) {
 $assembly=[Mono.Cecil.AssemblyDefinition]::ReadAssembly($path);$map=@{}
 function Visit($t) {
  foreach($m in $t.Methods){$map[$m.FullName]=if($m.HasBody){($m.Body.Instructions|ForEach-Object {$_.ToString()}) -join "`n"}else{''}}
  foreach($n in $t.NestedTypes){Visit $n}
 }
 foreach($t in $assembly.MainModule.Types){Visit $t};$assembly.Dispose();return $map
}
$root='D:/PNL_Distribution/M6AIStabilityFix'
$clean=Methods "$root/Development/PoliticiansNeverLie_Data/Managed/Assembly-CSharp.dll"
$probe=Methods "$root/evidence/packaging/Probe/PoliticiansNeverLie_Data/Managed/Assembly-CSharp.dll"
$changed=@($clean.Keys|Where-Object {!$probe.ContainsKey($_) -or $probe[$_] -cne $clean[$_]})
$added=@($probe.Keys|Where-Object {!$clean.ContainsKey($_)})
$unexpected=@($changed|Where-Object {$_ -notmatch '^UnitySourceGeneratedAssemblyMonoScriptTypes_v1/MonoScriptData UnitySourceGeneratedAssemblyMonoScriptTypes_v1::Get'})
if($unexpected.Count -or @($added|Where-Object {$_ -notmatch 'M6AIStabilitySmokeProbe'}).Count){throw 'Probe changed production logic'}
@{result='PASS';unchangedCleanMethods=($clean.Count-$changed.Count);addedProbeMethods=$added.Count;registryOnlyChanges=$changed;gameplayChanges=0}|ConvertTo-Json|Set-Content "$root/evidence/packaging/probe-isolation.json"
'PASS probe isolation: '+($clean.Count-$changed.Count)+' identical methods; one Unity-generated script registry change; additions are fixture-only.'
