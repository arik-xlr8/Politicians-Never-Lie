$ErrorActionPreference = 'Stop'
$manifest = @()
Add-Type -Path 'C:/Program Files/Unity/Hub/Editor/6000.3.9f1/Editor/Data/Managed/Unity.Cecil.dll'
$binaryResults = @()
foreach ($name in @('FinalPerformanceDevelopment','FinalPerformanceRelease')) {
    $source = (Resolve-Path -LiteralPath (Join-Path 'Logs/Task6/CleanProject/Builds' $name)).Path
    $target = Join-Path (Join-Path $PWD 'Builds') $name
    if (Test-Path -LiteralPath $target) { throw "Refusing to overwrite build: $target" }
    $count = 0; [long]$bytes = 0
    foreach ($file in Get-ChildItem -LiteralPath $source -Recurse -File) {
        $relative = $file.FullName.Substring($source.Length + 1)
        if ($relative -match 'DoNotShip') { continue }
        $destination = Join-Path $target $relative
        New-Item -ItemType Directory -Path ([IO.Path]::GetDirectoryName($destination)) -Force | Out-Null
        Copy-Item -LiteralPath $file.FullName -Destination $destination
        if ((Get-FileHash -LiteralPath $destination).Hash -ne (Get-FileHash -LiteralPath $file.FullName).Hash) { throw "Copy mismatch: $relative" }
        $count++; $bytes += $file.Length
    }
    $dll = Join-Path $target 'PoliticiansNeverLie_Data/Managed/Assembly-CSharp.dll'
    $assembly = [Mono.Cecil.AssemblyDefinition]::ReadAssembly($dll)
    try {
        $types = $assembly.MainModule.Types
        if ($types | Where-Object { $_.Name -match 'SmokeProbe|Checks$|RallyFinalVisualUXBuild' }) { throw 'Test type shipped' }; if ($types.Methods | Where-Object { $_.Name -like 'Profiled*' }) { throw 'Profiling wrapper shipped' }
        foreach($required in @('RallyCrowdModels','RallyImportedCrowd','RallyVisualDressing','ElectionRoomPresentation','ElectionTelevisionState','FinaleBalconyPresentation','FinaleShotPresentation','PoliticianAvatarPresentation','PoliticianMotion','PoliticianMotionData','PresentationAudio','WarehouseFallPresentation')) { if(!($types | Where-Object Name -eq $required)) { throw "Missing visual type $required" } }
        foreach($legacy in @('CommanderClient','SpeechEvaluationClient')) {
            $hasGui = [bool](($types | Where-Object Name -eq $legacy).Methods | Where-Object Name -eq 'OnGUI')
            if ($hasGui -ne ($name -eq 'FinalPerformanceDevelopment')) { throw "Legacy test GUI configuration mismatch: $legacy" }
        }
        $launcher = $types | Where-Object Name -eq 'FusionLauncher'
        $setupDiagnostics = [bool]($launcher.Fields | Where-Object Name -eq 'pregameDiagnostics')
        if ($setupDiagnostics -ne ($name -eq 'FinalPerformanceDevelopment')) { throw 'Setup diagnostic gate mismatch' }
        if ($name -eq 'FinalPerformanceRelease') {
            foreach($methodName in @('DrawDebugPanel','DrawPregameDiagnostics','DrawSetupDiagnosticOverlay')) {
                $method = $launcher.Methods | Where-Object Name -eq $methodName
                if ($method.Body.Instructions | Where-Object { $_.OpCode.Name -in @('ldstr','call','callvirt') }) { throw "Release debug body is not empty: $methodName" }
            }
        }
        $version = ($types | Where-Object Name -eq 'RallyBuildInfo').Fields | Where-Object Name -eq 'Version'
        $ai = ($types | Where-Object Name -eq 'AIManager').Fields | Where-Object Name -eq 'CriticalTimeoutSeconds'
        $electionConstant = ($types | Where-Object Name -eq 'MatchController').Fields | Where-Object Name -eq 'ElectionCountingSeconds'
        $phoneConstant = ($types | Where-Object Name -eq 'MatchController').Fields | Where-Object Name -eq 'PhoneSpendingSeconds'
        $runoffConstant = ($types | Where-Object Name -eq 'MatchController').Fields | Where-Object Name -eq 'RunoffSpeechSeconds'
        $balconyConstant = ($types | Where-Object Name -eq 'MatchController').Fields | Where-Object Name -eq 'BalconySpeechSeconds'
        if ($balconyConstant.Constant -ne 60) { throw 'Balcony duration mismatch' }
        foreach($required in @('RallyWarehouse','WarehouseRules')) { if(!($types | Where-Object Name -eq $required)) { throw "Missing warehouse type $required" } }
        $warehouseConstants = ($types | Where-Object Name -eq 'MatchController').Fields
        if(($warehouseConstants | Where-Object Name -eq 'WarehouseInteractionSeconds').Constant -ne 30 -or ($warehouseConstants | Where-Object Name -eq 'WarehouseActionSeconds').Constant -ne 6) { throw 'Warehouse timing mismatch' }
        if (!($types | Where-Object Name -eq 'BalconyVoice')) { throw 'Balcony audio missing' }
        if ($runoffConstant.Constant -ne 30) { throw 'Runoff duration mismatch' }
        if ($phoneConstant.Constant -ne 15) { throw 'Phone duration mismatch' }
        if ($electionConstant.Constant -ne 30) { throw 'Election count duration mismatch' }
        $review = ($types | Where-Object Name -eq 'MatchController').Fields | Where-Object Name -eq 'RoleTransitionSeconds'
        $diagnostics = [bool]($types | Where-Object Name -eq 'RallyFrameDiagnostics')
        if ($version.Constant -ne 'FinalPerformance.1' -or $ai.Constant -ne 120 -or $review.Constant -ne 30) { throw 'Version/timing mismatch' }
        if ($diagnostics -ne ($name -eq 'FinalPerformanceDevelopment')) { throw 'Diagnostics configuration mismatch' }
        $binaryResults += "PASS $name version=$($version.Constant); no probes or editor checks; AI=120 seconds; review=30 seconds; election=30 seconds; phone=15 seconds; runoff=30 seconds; balcony=60 seconds; warehouse=30/6 seconds; development diagnostics=$diagnostics"
    } finally { $assembly.Dispose() }
    $manifest += [pscustomobject]@{Build=$name;Files=$count;Bytes=$bytes;AssemblySHA256=(Get-FileHash -LiteralPath $dll).Hash.ToLowerInvariant();Path=$target}
}
$binaryResults | Set-Content -Encoding UTF8 'Logs/FinalPerformance/clean-binary-checks.txt'
$manifest | ConvertTo-Json | Set-Content -Encoding UTF8 'Logs/FinalPerformance/build-artifacts.json'
$binaryResults
$manifest | Format-Table Build,Files,Bytes,AssemblySHA256 -AutoSize
