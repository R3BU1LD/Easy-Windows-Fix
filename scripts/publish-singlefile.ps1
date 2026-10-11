param(
	[string]$Configuration = "Release",
	[string]$Runtime = "win-x64",
	[switch]$SelfContained = $true,
	[switch]$Trim = $false,
	[string]$Project = "Easy Windows Fix\Easy Windows Fix.csproj"
)

$publishDir = Join-Path -Path $PSScriptRoot -ChildPath "publish\$Runtime\$Configuration"
Write-Host "Publishing project: $Project" -ForegroundColor Cyan

$pubArgs = @(
	'publish', $Project,
	'-c', $Configuration,
	'-r', $Runtime,
	'/p:PublishSingleFile=true',
	"/p:SelfContained=$($SelfContained.IsPresent.ToString().ToLower())",
	"/p:PublishTrimmed=$($Trim.IsPresent.ToString().ToLower())",
	'/p:IncludeAllContentForSelfExtract=true',
	'/p:PublishReadyToRun=false',
	'-o', $publishDir
)

dotnet @pubArgs

if ($LASTEXITCODE -ne 0) {
	Write-Error "dotnet publish failed with exit code $LASTEXITCODE"
	exit $LASTEXITCODE
}

Write-Host "Publish complete. Output: $publishDir" -ForegroundColor Green
# Create a zip for distribution
$zipPath = Join-Path $PSScriptRoot "publish\EasyWindowsFix-$Runtime-$Configuration.zip"
if (Test-Path $zipPath) { Remove-Item $zipPath }

Add-Type -AssemblyName System.IO.Compression.FileSystem
[IO.Compression.ZipFile]::CreateFromDirectory($publishDir, $zipPath)
Write-Host "Created zip: $zipPath" -ForegroundColor Green
