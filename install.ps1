param(
    # The VSIX to install. Defaults to SsmsAutoExpand.vsix next to this script (a downloaded
    # release); in a clone of the repository it builds one with build.ps1 instead.
    [string]$VsixPath
)
$ErrorActionPreference = 'Stop'

if (-not $VsixPath) {
    if (Test-Path "$PSScriptRoot\SsmsAutoExpand.vsix") { $VsixPath = "$PSScriptRoot\SsmsAutoExpand.vsix" }
    elseif (Test-Path "$PSScriptRoot\build.ps1") { $VsixPath = & "$PSScriptRoot\build.ps1" | Select-Object -Last 1 }
    else { throw "No SsmsAutoExpand.vsix next to $PSCommandPath" }
}
$VsixPath = (Resolve-Path $VsixPath).Path

$vswhere = "${env:ProgramFiles(x86)}\Microsoft Visual Studio\Installer\vswhere.exe"
if (-not (Test-Path $vswhere)) { throw 'SSMS 22 not found' }
$ssms = & $vswhere -products Microsoft.VisualStudio.Product.Ssms -version '[22.0,23.0)' -format json | ConvertFrom-Json | Select-Object -First 1
if (-not $ssms) { throw 'SSMS 22 not found' }

$running = Get-Process ssms -ErrorAction SilentlyContinue
if ($running) {
    $answer = Read-Host 'SSMS 22 is running and must be closed. Close it now? (y/n)'
    if ($answer -ne 'y') { throw 'Install cancelled: close SSMS and run again.' }
    $running | ForEach-Object { $null = $_.CloseMainWindow() }
    $running | Wait-Process -Timeout 30
}

$installer = Join-Path $ssms.installationPath 'Common7\IDE\VSIXInstaller.exe'
$identity = 'SsmsAutoExpand.d3af4aa2-a2b7-4bb9-9590-3c19220a0bd9'
Start-Process $installer -ArgumentList '/quiet', "/instanceIds:$($ssms.instanceId)", "/uninstall:$identity" -Wait | Out-Null
$install = Start-Process $installer -ArgumentList '/quiet', "/instanceIds:$($ssms.instanceId)", "`"$VsixPath`"" -Wait -PassThru
if ($install.ExitCode -ne 0) { throw "VSIXInstaller exited with $($install.ExitCode); see $env:TEMP\dd_VSIXInstaller_*.log" }

'Installed into SSMS 22. Start SSMS and open View > Output > "SSMS AutoExpand".'
