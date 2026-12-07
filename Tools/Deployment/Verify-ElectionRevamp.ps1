$ErrorActionPreference='Stop'
Add-Type -Path 'C:/Program Files/Unity/Hub/Editor/6000.3.9f1/Editor/Data/Managed/Unity.Cecil.dll'
$root='D:/PNL_Distribution/ElectionRevamp'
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

$old=[Mono.Cecil.AssemblyDefinition]::ReadAssembly('D:/PNL_Distribution/Phase5D_Unified/Windows/Game/PoliticiansNeverLie_Data/Managed/Assembly-CSharp.dll');$baseline=Methods $old
$results=@();$win=$null
foreach($platform in @('Windows','macOS')){
 $path=if($platform -eq 'Windows'){"$root/Windows/Game/PoliticiansNeverLie_Data/Managed/Assembly-CSharp.dll"}else{"$root/macOS/Game/PoliticiansNeverLie.app/Contents/Resources/Data/Managed/Assembly-CSharp.dll"}
 $a=[Mono.Cecil.AssemblyDefinition]::ReadAssembly($path);$methods=Methods $a
 $changes=@($methods.Keys|Where-Object {!$baseline.ContainsKey($_)-or $methods[$_] -cne $baseline[$_]})
 $allowed='LocalDeployment|MatchController|RallyPlayerSpawner|PhoneSpendingLedger|SecretaryOpportunity|SecretaryCallView|SecretaryAdviceKind|ElectionCountPlan|RallyCityVoteSnapshot|EarlyElectionVotes|LiveMcpBridge|FusionLauncher|Anonymous\{[^}]*<preparationId>i__Field|UnitySourceGeneratedAssemblyMonoScriptTypes_v1::Get'
 $unexpected=@($changes|Where-Object {$_ -notmatch $allowed});$removed=@($baseline.Keys|Where-Object {!$methods.ContainsKey($_)-and $_ -notmatch $allowed})
 if($unexpected.Count -or $removed.Count){($unexpected+$removed)|Set-Content "$root/Verification/unexpected-il.txt";throw 'Unexpected production method changes'}
 if(@($a.MainModule.Types|Where-Object Name -match 'SmokeProbe|DiagnosticBuild').Count){throw 'Driver shipped'}
 $changes|Set-Content "$root/Verification/$platform-changed-methods.txt"
 if($win){$different=@($methods.Keys|Where-Object {!$win.ContainsKey($_)-or $methods[$_] -cne $win[$_]});if(@($different|Where-Object {$_ -notmatch 'LocalDeployment|UnitySourceGeneratedAssemblyMonoScriptTypes_v1::Get'}).Count){throw 'Cross-platform gameplay IL differs'}}else{$win=$methods}
 $results+=@{platform=$platform;sha256=(Get-FileHash $path).Hash;methods=$methods.Count;changes=$changes.Count;temporaryDrivers=0;result='PASS'};$a.Dispose()
}
$results|ConvertTo-Json -Depth 5|Set-Content "$root/Verification/compiled-preservation.json"
$old.Dispose();'PASS compiled unchanged methods outside approved ElectionRevamp type scope; changed-method inventory requires review; Windows/macOS gameplay methods identical; no test drivers'
