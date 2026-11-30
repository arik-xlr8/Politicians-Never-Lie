$ErrorActionPreference='Stop'
Add-Type -Path 'C:/Program Files/Unity/Hub/Editor/6000.3.9f1/Editor/Data/Managed/Unity.Cecil.dll'
function Methods($assembly) {
 $map=@{}
 function Visit($t) {
  foreach($m in $t.Methods){$map[$m.FullName]=if($m.HasBody){($m.Body.Instructions|ForEach-Object {$_.ToString()}) -join "`n"}else{''}}
  foreach($n in $t.NestedTypes){Visit $n}
 }
 foreach($t in $assembly.MainModule.Types){Visit $t}; return $map
}
$root='D:/PNL_Distribution/M6AIStabilityFix'
$old=[Mono.Cecil.AssemblyDefinition]::ReadAssembly('D:/PNL_Distribution/M6/Host/PoliticiansNeverLie_Data/Managed/Assembly-CSharp.dll')
$baseline=Methods $old
$results=@()
foreach($configuration in @('Development','Release')) {
 $path="$root/$configuration/PoliticiansNeverLie_Data/Managed/Assembly-CSharp.dll"
 $a=[Mono.Cecil.AssemblyDefinition]::ReadAssembly($path)
 $types=@($a.MainModule.Types)
 if(@($types|Where-Object {$_.Name -match 'SmokeProbe|DiagnosticBuild'}).Count){throw 'Temporary driver shipped'}
 $launcher=$types|Where-Object Name -eq FusionLauncher
 $start=$launcher.Methods|Where-Object Name -eq Start
 $calls=@($start.Body.Instructions|Where-Object {$_.Operand -and $_.Operand.ToString() -match 'Application::set_targetFrameRate'})
 if($calls.Count -ne 1 -or $calls[0].Previous.Operand -ne 60){throw 'Production FPS cap not compiled'}
 $ai=$types|Where-Object Name -eq AIManager
 if(($ai.Fields|Where-Object Name -eq MaxEvaluationRecords).Constant -ne 14 -or ($ai.Fields|Where-Object Name -eq CriticalTimeoutSeconds).Constant -ne 120){throw 'AI capacity/deadline mismatch'}
 $methods=Methods $a
 $changed=@();$removed=@();$unexpected=@()
 if($configuration -eq 'Release') {
  $changed=@($methods.Keys|Where-Object {!$baseline.ContainsKey($_) -or $methods[$_] -cne $baseline[$_]})
  $removed=@($baseline.Keys|Where-Object {!$methods.ContainsKey($_)})
  $unexpected=@($changed|Where-Object {$_ -ne 'System.Void FusionLauncher::Start()' -and $_ -notmatch 'AIManager[/:]'})
  $unexpectedRemoved=@($removed|Where-Object {$_ -notmatch 'AIManager/<|AIManager::<'})
  if($unexpectedRemoved.Count -or $unexpected.Count){throw ('Unexpected changes: '+($unexpected -join ',')+' removed='+($removed -join ','))}
 }
 $results+=@{configuration=$configuration;sha256=(Get-FileHash $path).Hash;fps=60;maxRecords=14;deadline=120;methods=$methods.Count;changed=$changed;removed=$removed;temporaryDrivers=0}
 $a.Dispose()
}
$old.Dispose()
$results|ConvertTo-Json -Depth 8|Set-Content "$root/evidence/compiled-preservation.json"
$results|ConvertTo-Json -Depth 8
