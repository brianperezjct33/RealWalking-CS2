param(
    [Parameter(Mandatory=$true)][string]$CandidateRoot,
    [string]$BaselineRef = '263edf3'
)
$ErrorActionPreference='Stop'
$projectRoot=Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$package=Join-Path $CandidateRoot 'LocalMods\CS2RealWalkingG1Bridge'
$gameManaged=[Environment]::GetEnvironmentVariable('CSII_MANAGEDPATH','User')
if(-not(Test-Path -LiteralPath (Join-Path $gameManaged 'Game.dll'))) { throw 'Game managed path unavailable' }
Add-Type -Path (Join-Path $gameManaged 'Colossal.Mono.Cecil.dll')
$changed=@('src/Bootstrap/RWFpcAdapter.cs','FPCSource/CameraInput.cs','FPCSource/Systems/FirstPersonCameraSystem.cs')
$checked=0
foreach($folder in @('src','FPCSource')) {
    foreach($file in Get-ChildItem -LiteralPath (Join-Path $projectRoot $folder) -Recurse -Filter '*.cs' -File) {
        $relative=$file.FullName.Substring($projectRoot.Length+1).Replace('\','/')
        if($relative -in $changed) { continue }
        $baselineSpec = "${BaselineRef}:$relative"
        $original=@(git -C $projectRoot show $baselineSpec)
        if($LASTEXITCODE -ne 0) { throw "Cannot read baseline: $baselineSpec" }
        $expected=[string]::Join("`n",$original).TrimEnd()
        $actual=[IO.File]::ReadAllText($file.FullName).Replace("`r`n","`n").TrimEnd()
        if($expected -cne $actual) { throw "Protected gameplay source changed: $relative" }
        $checked++
    }
}
Write-Output "PASS: $checked protected C# files match baseline $BaselineRef"
foreach($file in Get-ChildItem -LiteralPath (Join-Path $projectRoot 'src'),(Join-Path $projectRoot 'FPCSource') -Recurse -Filter '*.cs' -File) {
    if([IO.File]::ReadAllText($file.FullName) -match 'RW_PERF_DIAGNOSTICS|RWPerformanceDiagnostics') { throw 'Local performance instrumentation remains in active runtime source' }
}
$assembly=[Colossal.Mono.Cecil.AssemblyDefinition]::ReadAssembly((Join-Path $package 'CS2RealWalkingG1Bridge.dll'))
try {
    if($assembly.Name.Name -ne 'CS2RealWalkingG1Bridge' -or $assembly.Name.Version.ToString() -ne '0.10.14.0') { throw 'Unexpected assembly identity/version' }
    if($assembly.MainModule.Types.FullName -match 'RWPerformanceDiagnostics') { throw 'Diagnostic type in Release' }
    $adapter=$assembly.MainModule.Types|Where-Object{$_.FullName -eq 'CS2RealWalkingG1Bridge.ExistingFpcAdapter'}
    $method=$adapter.Methods|Where-Object{$_.Name -eq 'TryGetFreeCamera'}
    $finds=@($method.Body.Instructions|Where-Object{$_.Operand -match 'FindObjectOfType'})
    if($finds.Count -ne 1 -or -not ($method.Body.Instructions.Operand -match 'get_ExistingController')) { throw 'Owner/fallback adapter contract missing' }
    $input=$assembly.MainModule.Types|Where-Object{$_.FullName -eq 'FirstPersonCameraContinued.CameraInput'}
    $enable=$input.Methods|Where-Object{$_.Name -eq 'Enable'}
    $strings=@($enable.Body.Instructions|Where-Object{$_.OpCode.Name -eq 'ldstr'}|ForEach-Object{$_.Operand})
    foreach($name in @('Speed 1','Speed 2','Speed 3','Pause Simulation','Resume Simulation')) {
        if($name -notin $strings) { throw "Missing native shortcut exemption: $name" }
    }
    foreach($resource in @('rw_l10n.en-US.csv','l10n.en-US.csv')) {
        if(-not ($assembly.MainModule.Resources.Name -like "*$resource")) { throw "Missing localization resource $resource" }
    }
    $metadata=[Text.Encoding]::Unicode.GetString([IO.File]::ReadAllBytes((Join-Path $package 'CS2RealWalkingG1Bridge.dll')))
    if($metadata -match '\[RW-PERF\]|ROUND2-L1|RW_MousePause') { throw 'Experimental diagnostic payload in Release' }
    Write-Output 'PASS: Release identity, localization, native shortcut exemptions, owner/fallback IL and diagnostic exclusion'
} finally { $assembly.Dispose() }
foreach($name in @('0Harmony.dll','CS2RealWalkingG1Bridge.dll','CS2RealWalkingG1Bridge.pdb','CS2RealWalkingG1Bridge_win_x86_64.dll','CS2RealWalkingG1Bridge_win_x86_64.pdb','CS2RealWalkingG1Bridge_linux_x86_64.so','CS2RealWalkingG1Bridge_mac_x86_64.bundle')) {
    $file=Get-Item -LiteralPath (Join-Path $package $name)
    if($file.Length -eq 0) { throw "Empty package file $name" }
}
[xml]$meta=Get-Content -LiteralPath (Join-Path $projectRoot 'Properties\PublishConfiguration.xml') -Raw
if($meta.Publish.ModId.Value -ne '165310' -or $meta.Publish.ModVersion.Value -ne '0.10.14' -or $null -ne $meta.Publish.Dependency) { throw 'Incorrect publishing metadata' }
Write-Output 'PASS: complete official post-processed files, Harmony dependency and existing-listing metadata'
