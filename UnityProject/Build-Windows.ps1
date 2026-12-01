# Run from the extracted Unity source package or from the repository checkout.
# Requires a locally activated Unity 6.3 LTS installation and Windows support.
param([string]$UnityEditor="", [switch]$Launch)
$ErrorActionPreference="Stop"
$project=$PSScriptRoot
$version=(Get-Content (Join-Path $project "ProjectSettings\ProjectVersion.txt") | Select-String '^m_EditorVersion:\s*(.+)$').Matches[0].Groups[1].Value.Trim()
if (!$UnityEditor) {
    $UnityEditor=Join-Path $env:ProgramFiles "Unity\Hub\Editor\$version\Editor\Unity.exe"
}
if (!(Test-Path -LiteralPath $UnityEditor -PathType Leaf)) {
    throw "Install Unity $version in Hub (Windows Build Support Mono), or provide -UnityEditor 'C:\path\Unity.exe'."
}
if (!(Test-Path (Join-Path $project "Assets\Resources\Models\hull_scout.obj"))) {
    $export=Join-Path $project "Tools\export_models.py"
    if (!(Test-Path (Join-Path (Split-Path $project -Parent) "art\hauler470.py"))) {
        throw "Asset package incomplete. Download the complete OVERSTACK-Unity-project artifact, not only the UnityProject source directory."
    }
    & python $export
    if ($LASTEXITCODE -ne 0) { throw "Asset export failed." }
}
$logs=Join-Path $project "Logs"
New-Item -ItemType Directory -Force $logs | Out-Null
$log=Join-Path $logs "windows-build.log"
if (Test-Path $log) { Remove-Item -LiteralPath $log }
$arguments=@("-batchmode","-nographics","-quit","-projectPath",('"{0}"' -f $project),"-buildTarget","Win64","-executeMethod","ProjectBootstrap.BuildWindows","-logFile",('"{0}"' -f $log))
Write-Host "Building OVERSTACK with Unity $version. Log: $log"
$process=Start-Process -FilePath $UnityEditor -ArgumentList $arguments -Wait -PassThru
$exe=Join-Path $project "Builds\Windows\OVERSTACK.exe"
if ($process.ExitCode -ne 0 -or !(Test-Path $exe) -or !(Test-Path $log) -or !(Select-String -Quiet -Path $log -Pattern "OVERSTACK_WINDOWS_BUILD_OK")) {
    if (Test-Path $log) { Get-Content $log -Tail 40 }
    throw "Unity did not confirm a successful current build. Check $log. Close any open Editor for this project and confirm local license activation."
}
Write-Host "Native player: $exe"
if ($Launch) { Start-Process -FilePath $exe -WorkingDirectory (Split-Path $exe -Parent) }
