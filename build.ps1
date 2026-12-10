$ErrorActionPreference = 'Stop'

# Builds the VSIX in Release and puts the release files in artifacts\:
#   SsmsAutoExpand.vsix
#   SsmsAutoExpand-<version>.zip  (the VSIX plus install.ps1 and uninstall.ps1)
# Returns the path of the VSIX.

$vswhere = "${env:ProgramFiles(x86)}\Microsoft Visual Studio\Installer\vswhere.exe"
$msbuild = & $vswhere -latest -products * -requires Microsoft.Component.MSBuild -find 'MSBuild\**\Bin\MSBuild.exe' | Select-Object -First 1
if (-not $msbuild) { throw 'MSBuild from Visual Studio not found' }

$project = "$PSScriptRoot\src\SsmsAutoExpand"
& $msbuild "$project\SsmsAutoExpand.csproj" /restore /p:Configuration=Release /v:minimal /nologo | Out-Host
if ($LASTEXITCODE -ne 0) { throw 'Build failed' }

$vsix = Get-ChildItem "$project\bin\Release" -Recurse -Filter SsmsAutoExpand.vsix | Select-Object -First 1
if (-not $vsix) { throw 'Build produced no SsmsAutoExpand.vsix' }
$version = (Get-Content "$project\obj\gitversion.json" -Raw | ConvertFrom-Json).SemVer

$artifacts = "$PSScriptRoot\artifacts"
Remove-Item $artifacts -Recurse -Force -ErrorAction SilentlyContinue
$null = New-Item $artifacts -ItemType Directory
Copy-Item $vsix.FullName $artifacts
Compress-Archive -DestinationPath "$artifacts\SsmsAutoExpand-$version.zip" -Path `
    "$artifacts\SsmsAutoExpand.vsix", "$PSScriptRoot\install.ps1", "$PSScriptRoot\uninstall.ps1"

Write-Host "Built version $version into $artifacts"
"$artifacts\SsmsAutoExpand.vsix"
