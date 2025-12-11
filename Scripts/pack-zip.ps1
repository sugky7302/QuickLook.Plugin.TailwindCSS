param(
	[switch] $Build
)

# Resolve paths relative to this script file, regardless of current working directory
$ProjectRoot = Split-Path -Parent $PSScriptRoot
$ReleaseDir  = Join-Path $ProjectRoot 'bin/Release'
$ZipPath     = Join-Path $ProjectRoot 'QuickLook.Plugin.TailwindCSS.zip'
$PluginPath  = Join-Path $ProjectRoot 'QuickLook.Plugin.TailwindCSS.qlplugin'

if ($Build) {
	# Try building the project in Release configuration before packing
	$csproj = Join-Path $ProjectRoot 'QuickLook.Plugin.TailwindCSS.csproj'
	if (Test-Path $csproj) {
		Write-Host "Building project in Release configuration..." -ForegroundColor Cyan
		dotnet build $csproj -c Release --nologo
	}
}

if (!(Test-Path $ReleaseDir)) {
	throw "Release directory not found: $ReleaseDir. Build the project (dotnet build -c Release) before packing."
}

# Clean previous output
Remove-Item $PluginPath -ErrorAction SilentlyContinue
Remove-Item $ZipPath -ErrorAction SilentlyContinue

# Gather files to pack, excluding symbols and xml docs (use absolute paths for Compress-Archive)
$files = Get-ChildItem -Path $ReleaseDir -File | Where-Object { $_.Extension -notin @('.pdb', '.xml') } | Select-Object -ExpandProperty FullName
if (-not $files) {
	throw "No files found to pack in $ReleaseDir. Ensure the project was built in Release."
}

Write-Host "Packing $($files.Count) files from: $ReleaseDir" -ForegroundColor Cyan
Compress-Archive -LiteralPath $files -DestinationPath $ZipPath -Force
Move-Item $ZipPath $PluginPath -Force
Write-Host "Created plugin package: $PluginPath" -ForegroundColor Green
