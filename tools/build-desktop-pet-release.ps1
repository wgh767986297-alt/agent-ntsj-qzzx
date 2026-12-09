param(
  [string]$ReleaseBaseUrl = 'https://10.36.9.182:861/desktop-pet',
  [string]$SigningKeyPath = ''
)

$ErrorActionPreference = 'Stop'
$workspace = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$petProject = Join-Path $workspace 'desktop-pet'
if (-not $SigningKeyPath) {
  $SigningKeyPath = Join-Path $petProject '.release-secrets/updater.key'
}
$SigningKeyPath = (Resolve-Path $SigningKeyPath).Path
$version = (Get-Content (Join-Path $petProject 'src-tauri/tauri.conf.json') -Raw -Encoding UTF8 | ConvertFrom-Json).version
$bundleDir = Join-Path $petProject 'src-tauri/target/release/bundle/nsis'
$releaseDir = Join-Path $workspace "output/desktop-pet-release/releases/$version"
$publishDir = Join-Path $workspace 'output/desktop-pet-release'
$previousKey = $env:TAURI_SIGNING_PRIVATE_KEY

try {
  $env:TAURI_SIGNING_PRIVATE_KEY = $SigningKeyPath
  Push-Location $petProject
  try {
    npm run tauri build -- --bundles nsis
    if ($LASTEXITCODE -ne 0) { throw 'Desktop pet build failed' }
  } finally { Pop-Location }
} finally {
  $env:TAURI_SIGNING_PRIVATE_KEY = $previousKey
}

$installer = Get-ChildItem $bundleDir -Filter "*_${version}_x64-setup.exe" | Select-Object -First 1
if (-not $installer) { throw "NSIS installer for version $version was not found" }
$signaturePath = "$($installer.FullName).sig"
if (-not (Test-Path $signaturePath)) { throw 'Updater signature file was not found' }
$signature = (Get-Content $signaturePath -Raw -Encoding UTF8).Trim()
$releaseFileName = "desktop-pet-$version-x64-setup.exe"
New-Item -ItemType Directory -Path $releaseDir -Force | Out-Null
Copy-Item $installer.FullName (Join-Path $releaseDir $releaseFileName) -Force
Copy-Item $installer.FullName (Join-Path $publishDir 'setup.exe') -Force

$downloadUrl = "$($ReleaseBaseUrl.TrimEnd('/'))/releases/$version/$releaseFileName"
$manifest = [ordered]@{
  version = $version
  notes = "Desktop pet $version"
  platforms = [ordered]@{
    'windows-x86_64' = [ordered]@{ signature = $signature; url = $downloadUrl }
  }
}
$json = $manifest | ConvertTo-Json -Depth 5
[System.IO.File]::WriteAllText((Join-Path $publishDir 'latest.json'), $json, (New-Object System.Text.UTF8Encoding($false)))
Write-Output "Release directory: $publishDir"
Write-Output "Download URL: $($ReleaseBaseUrl.TrimEnd('/'))/setup.exe"
