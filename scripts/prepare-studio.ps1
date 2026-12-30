# Build a separate local Launcher with the verified Yuzu feed and the pinned Workbench.
param([string]$Build)
$ErrorActionPreference = 'Stop'
$root = (Resolve-Path -LiteralPath "$PSScriptRoot/..").Path
$launcher = (Resolve-Path -LiteralPath "$root/../ked-launcher").Path
$workbench = (Resolve-Path -LiteralPath "$root/../ked-workbench").Path
$spec = Get-Content -Raw -Encoding UTF8 "$root/template.json" | ConvertFrom-Json
if (!$Build) { $Build = "$root/Builds/$($spec.version)" }
$buildRoot = (Resolve-Path -LiteralPath $Build).Path
$feed = Join-Path $buildRoot 'template-feed'
$destination = Join-Path $buildRoot 'Studio'
if (Test-Path -LiteralPath $destination) { throw "Studio folder already exists: $destination" }
$relative = "ked-template-yuzu/v$($spec.version)"
$package = (Get-Content -Raw -Encoding UTF8 "$feed/$relative/release.json" | ConvertFrom-Json).packages.'win-x64'
$archive = "ked-template-yuzu-v$($spec.version)-win-x64.zip"
if ($package.asset -ne $archive -or (Get-FileHash -LiteralPath "$feed/$relative/$archive").Hash -ne $package.sha256) {
    throw 'Invalid Yuzu archive'
}
if (!(Select-String -LiteralPath "$launcher/src/Kl.Core/TemplatePackage.cs" -Pattern 'ked-template-yuzu' -SimpleMatch -Quiet)) {
    throw 'Use a ked-launcher checkout containing 3723a91 or newer for Yuzu distribution support.'
}
$flags = @('-c','Release','-r','win-x64','--self-contained','true','-m:1',
    '-p:PublishSingleFile=true','-p:IncludeNativeLibrariesForSelfExtract=true',
    '-p:EnableCompressionInSingleFile=true','-p:UseSharedCompilation=false')
Push-Location $launcher
try {
    & "$launcher/Prepare-Workbench.ps1" -Source $workbench -Destination "$destination/workbench" -Pinned
    dotnet publish src/Kl.App @flags "-p:TemplateFeed=$feed" -o $destination
    if ($LASTEXITCODE) { throw 'Launcher publish failed' }
    dotnet publish src/Kl.Start @flags -o "$destination/export"
    if ($LASTEXITCODE) { throw 'KedStart publish failed' }
} finally { Pop-Location }
foreach ($file in 'KedLauncher.exe','workbench/KedWorkbench.exe','export/KedStart.exe','tools.json') {
    if (!(Test-Path -LiteralPath "$destination/$file" -PathType Leaf)) { throw "Missing $file" }
}
if ((Get-FileHash -LiteralPath "$destination/template-feed/$relative/$archive").Hash -ne $package.sha256) {
    throw 'Published template differs from the verified package'
}
Write-Output "$destination/KedLauncher.exe"
