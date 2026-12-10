$ErrorActionPreference = 'Stop'

$vswhere = "${env:ProgramFiles(x86)}\Microsoft Visual Studio\Installer\vswhere.exe"
$ssms = & $vswhere -products Microsoft.VisualStudio.Product.Ssms -version '[22.0,23.0)' -format json | ConvertFrom-Json | Select-Object -First 1
if (-not $ssms) { throw 'SSMS 22 not found' }
if (Get-Process ssms -ErrorAction SilentlyContinue) { throw 'Close SSMS 22 first.' }

$installer = Join-Path $ssms.installationPath 'Common7\IDE\VSIXInstaller.exe'
$uninstall = Start-Process $installer -ArgumentList '/quiet', "/instanceIds:$($ssms.instanceId)", '/uninstall:SsmsAutoExpand.d3af4aa2-a2b7-4bb9-9590-3c19220a0bd9' -Wait -PassThru
if ($uninstall.ExitCode -ne 0) { throw "VSIXInstaller exited with $($uninstall.ExitCode); see $env:TEMP\dd_VSIXInstaller_*.log" }

'Removed from SSMS 22.'
