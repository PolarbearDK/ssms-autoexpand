$ErrorActionPreference = 'Stop'

$vswhere = "${env:ProgramFiles(x86)}\Microsoft Visual Studio\Installer\vswhere.exe"
$msbuild = & $vswhere -latest -products * -requires Microsoft.Component.MSBuild -find 'MSBuild\**\Bin\MSBuild.exe' | Select-Object -First 1
$ssms = & $vswhere -products Microsoft.VisualStudio.Product.Ssms -version '[22.0,23.0)' -format json | ConvertFrom-Json | Select-Object -First 1
if (-not $msbuild) { throw 'MSBuild from Visual Studio not found' }
if (-not $ssms) { throw 'SSMS 22 not found' }

& $msbuild "$PSScriptRoot\src\SsmsAutoExpand\SsmsAutoExpand.csproj" /restore /p:Configuration=Release /v:minimal /nologo
if ($LASTEXITCODE -ne 0) { throw 'Build failed' }
$vsix = Get-ChildItem "$PSScriptRoot\src\SsmsAutoExpand\bin\Release" -Recurse -Filter SsmsAutoExpand.vsix | Select-Object -First 1
if (-not $vsix) { throw 'Build produced no SsmsAutoExpand.vsix' }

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
$install = Start-Process $installer -ArgumentList '/quiet', "/instanceIds:$($ssms.instanceId)", "`"$($vsix.FullName)`"" -Wait -PassThru
if ($install.ExitCode -ne 0) { throw "VSIXInstaller exited with $($install.ExitCode); see $env:TEMP\dd_VSIXInstaller_*.log" }

'Installed into SSMS 22. Start SSMS and open View > Output > "SSMS AutoExpand".'
