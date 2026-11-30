$ErrorActionPreference='Stop'
Add-Type -Path 'C:/Program Files/Unity/Hub/Editor/6000.3.9f1/Editor/Data/Managed/Unity.Cecil.dll'
$root='D:/PNL_Distribution/M6AIStabilityFix';$results=@()
$release=Get-FileHash "$root/Release/PoliticiansNeverLie_Data/Managed/Assembly-CSharp.dll"
foreach($role in 'Host','Client'){
 $file="$root/$role/PoliticiansNeverLie_Data/Managed/Assembly-CSharp.dll"
 $hash=Get-FileHash $file
 if($hash.Hash -ne $release.Hash){throw 'Package differs from verified Release'}
 $a=[Mono.Cecil.AssemblyDefinition]::ReadAssembly($file)
 $types=@($a.MainModule.Types)
 if(@($types|Where-Object {$_.Name -match 'SmokeProbe|DiagnosticBuild'}).Count){throw 'Temporary driver in package'}
 $start=($types|Where-Object Name -eq FusionLauncher).Methods|Where-Object Name -eq Start
 $caps=@($start.Body.Instructions|Where-Object {$_.Operand -and $_.Operand.ToString() -match 'Application::set_targetFrameRate'})
 if($caps.Count -ne 1 -or $caps[0].Previous.Operand -ne 60){throw 'Missing compiled 60 FPS cap'}
 $ai=$types|Where-Object Name -eq AIManager
 if(($ai.Fields|Where-Object Name -eq MaxEvaluationRecords).Constant -ne 14 -or ($ai.Fields|Where-Object Name -eq CriticalTimeoutSeconds).Constant -ne 120){throw 'Wrong queue capacity/deadline'}
 $enqueue=$ai.Methods|Where-Object Name -eq Enqueue
 if(!($enqueue.Body.Instructions|Where-Object {$_.Operand -eq 14 -and $_.OpCode.Name -eq 'ldc.i4.s'})){throw 'Enqueue does not compile to bound 14'}
 $results+=@{role=$role;sha256=$hash.Hash;fps=60;recordCapacity=14;criticalDeadline=120;temporaryDrivers=0;matchesVerifiedRelease=$true}
 $a.Dispose()
}
$results|ConvertTo-Json -Depth 5|Set-Content "$root/evidence/packaging/compiled-package-checks.json"
'PASS both portable packages: exact verified Release; production FPS60, records14, deadline120; no temporary driver types.'
