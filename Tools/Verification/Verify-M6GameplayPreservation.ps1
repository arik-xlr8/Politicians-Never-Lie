$ErrorActionPreference='Stop'
Add-Type -Path 'C:/Program Files/Unity/Hub/Editor/6000.3.9f1/Editor/Data/Managed/Unity.Cecil.dll'
function Methods($path) {
 $a=[Mono.Cecil.AssemblyDefinition]::ReadAssembly($path);$map=@{}
 function Visit($t) {
  foreach($m in $t.Methods) {
   $body=if($m.HasBody){($m.Body.Instructions | ForEach-Object { $_.ToString() }) -join "`n"}else{''}
   $map[$m.FullName]=$body
  }
  foreach($n in $t.NestedTypes){Visit $n}
 }
 foreach($t in $a.MainModule.Types){Visit $t};$a.Dispose();return $map
}
$old=Methods 'D:/PNL_Distribution/M5.1/Release/PoliticiansNeverLie_Data/Managed/Assembly-CSharp.dll'
$new=Methods 'D:/PNL_Distribution/M6/Host/PoliticiansNeverLie_Data/Managed/Assembly-CSharp.dll'
$changed=@($new.Keys | Where-Object {!$old.ContainsKey($_) -or $new[$_] -cne $old[$_]})
$removed=@($old.Keys | Where-Object {!$new.ContainsKey($_)})
if($removed.Count -gt 0 -or $changed.Count -ne 1 -or $changed[0] -ne 'System.Void LocalDeployment::StartSupervisor()'){throw ('Unexpected gameplay IL change: '+($changed -join ',')+' removed='+($removed -join ','))}
$result=@{m5Methods=$old.Count;m6Methods=$new.Count;changed=$changed;removed=$removed;result='PASS: every other runtime method IL matches verified M5 Release'}
$result|ConvertTo-Json -Depth 5|Set-Content Logs/M6/gameplay-preservation.json
$result|ConvertTo-Json -Depth 5
