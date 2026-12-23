<#
Builds the MSIX package into artifacts/msix. The package is not signed: Microsoft Store signs it after upload.
To try it locally, turn on Developer Mode and register the unpacked layout:
  Add-AppxPackage -Register artifacts\msix\layout\AppxManifest.xml
#>
param(
    [Parameter(Mandatory)]
    [ValidatePattern('\A[0-9]+\.[0-9]+\.[0-9]+\z')] # Store packages have no prerelease versions.
    [string] $Version
)

$ErrorActionPreference = 'Stop'
function Assert-Ok($what) { if ($LASTEXITCODE) { throw "$what failed with exit code $LASTEXITCODE." } }

$root = Resolve-Path "$PSScriptRoot/../.."
$output = "$root/artifacts/msix"
$layout = "$output/layout"
$package = "$output/BatteryMonitor-$Version-x64.msix"

$sdk = Get-ChildItem "${env:ProgramFiles(x86)}/Windows Kits/10/bin/10.*/x64/makeappx.exe" |
    Sort-Object { [version]$_.Directory.Parent.Name } | Select-Object -Last 1 -ExpandProperty DirectoryName
if (-not $sdk) { throw 'Windows SDK is not installed: makeappx.exe not found.' }

# The Native AOT linker step looks for vswhere.exe in PATH.
$env:PATH = "${env:ProgramFiles(x86)}\Microsoft Visual Studio\Installer;$env:PATH"
dotnet publish "$root/src/BatteryMonitor.App" -c Release -r win-x64 "-p:Version=$Version" -o "$output/publish" --nologo
Assert-Ok 'Publish'

# -Force: registering the layout leaves a hidden folder in it.
if (Test-Path $layout) { Remove-Item $layout -Recurse -Force }
New-Item -ItemType Directory $layout | Out-Null
Copy-Item "$output/publish/*" $layout -Include *.exe, *.dll
Copy-Item "$PSScriptRoot/Assets", "$root/licenses" $layout -Recurse
Copy-Item "$root/LICENSE" "$layout/LICENSE.txt"

$manifest = [xml](Get-Content "$PSScriptRoot/AppxManifest.xml" -Raw)
$manifest.Package.Identity.Version = "$Version.0" # The Store reserves the fourth number.
$manifest.Save("$layout/AppxManifest.xml")

# The resource index lets Windows pick a logo by size and scale.
& "$sdk/makepri.exe" createconfig /cf "$output/priconfig.xml" /dq en-US /o | Out-Null
Assert-Ok 'makepri createconfig'
# By default other scales go to separate files for a bundle, which a single package would ignore.
$config = [xml](Get-Content "$output/priconfig.xml" -Raw)
[void]$config.resources.RemoveChild($config.resources.packaging)
$config.Save("$output/priconfig.xml")
& "$sdk/makepri.exe" new /pr $layout /cf "$output/priconfig.xml" /mn "$layout/AppxManifest.xml" /of "$layout/resources.pri" /o | Out-Null
Assert-Ok 'makepri new'

& "$sdk/makeappx.exe" pack /d $layout /p $package /o | Out-Null
Assert-Ok 'makeappx pack'
"Created $package"
