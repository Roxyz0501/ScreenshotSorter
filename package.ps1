$ErrorActionPreference = 'Stop'
Push-Location $PSScriptRoot
try {
    dotnet build ScreenshotSorter/ScreenshotSorter.csproj -c Release --no-incremental
    if ($LASTEXITCODE -ne 0) { throw 'Release build failed' }
    $manifest = Get-Content -Raw -Encoding UTF8 ScreenshotSorter/bin/Release/ScreenshotSorter.json | ConvertFrom-Json
    if ($manifest.AssemblyVersion -ne '1.0.0.1' -or !$manifest.RepoUrl -or !$manifest.IconUrl) { throw 'Invalid package metadata' }
    $stage = Join-Path $PSScriptRoot ('artifacts/package-' + [Guid]::NewGuid().ToString('N'))
    New-Item -ItemType Directory -Path (Join-Path $stage 'images') -Force | Out-Null
    foreach ($name in @('ScreenshotSorter.dll','ScreenshotSorter.json','LICENSE')) {
        Copy-Item -LiteralPath (Join-Path 'ScreenshotSorter/bin/Release' $name) -Destination $stage
    }
    Copy-Item -LiteralPath ScreenshotSorter/images/icon.png -Destination (Join-Path $stage 'images/icon.png')
    Copy-Item -LiteralPath README.md -Destination $stage
    $zip = Join-Path $PSScriptRoot 'artifacts/ScreenshotSorter-1.0.0.1.zip'
    Compress-Archive -Path (Join-Path $stage '*') -DestinationPath $zip -Force
    Get-FileHash -LiteralPath $zip -Algorithm SHA256
} finally { Pop-Location }
