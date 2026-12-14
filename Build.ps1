param([switch]$SkipTests)

$ErrorActionPreference = 'Stop'

$projectRoot = [System.IO.Path]::GetFullPath($PSScriptRoot)
$solution = Join-Path $projectRoot 'TwitchCategorySwitcher.slnx'
$project = Join-Path $projectRoot 'TwitchCategorySwitcher.csproj'
$build = Join-Path $projectRoot 'Build'
$staging = Join-Path $projectRoot 'Build.staging'
$previous = Join-Path $projectRoot 'Build.previous'

function Assert-LocalDirectory($path) {
    $fullPath = [System.IO.Path]::GetFullPath($path)
    $parent = [System.IO.Path]::GetDirectoryName($fullPath)
    if ($parent -ne $projectRoot) {
        throw "Refusing to modify a directory outside the project: $fullPath"
    }
    if (Test-Path -LiteralPath $fullPath) {
        $item = Get-Item -LiteralPath $fullPath -Force
        if (-not $item.PSIsContainer -or ($item.Attributes -band [System.IO.FileAttributes]::ReparsePoint)) {
            throw "Expected a regular directory: $fullPath"
        }
    }
}

function Invoke-Dotnet([string[]]$arguments) {
    & dotnet @arguments
    if ($LASTEXITCODE -ne 0) {
        throw "dotnet $($arguments -join ' ') failed with exit code $LASTEXITCODE"
    }
}

foreach ($path in @($build, $staging, $previous)) {
    Assert-LocalDirectory $path
}

if ((-not (Test-Path -LiteralPath $build)) -and (Test-Path -LiteralPath $previous)) {
    Move-Item -LiteralPath $previous -Destination $build
}

Write-Host 'Building Release configuration...'
Invoke-Dotnet -arguments @('build', $solution, '-c', 'Release')

if (-not $SkipTests) {
    Write-Host 'Running solution tests (if present)...'
    Invoke-Dotnet -arguments @('test', $solution, '-c', 'Release', '--no-build')
}

if (Test-Path -LiteralPath $staging) {
    Remove-Item -LiteralPath $staging -Recurse -Force
}

Write-Host 'Publishing self-contained Windows x64 build to staging...'
Invoke-Dotnet -arguments @('publish', $project, '-c', 'Release', '-r', 'win-x64', '--self-contained', 'true', '-o', $staging)

$required = @(
    'TwitchCategorySwitcher.exe',
    'TwitchCategorySwitcher.dll',
    'TwitchCategorySwitcher.runtimeconfig.json',
    'hostfxr.dll',
    'hostpolicy.dll',
    'System.Private.CoreLib.dll',
    'PresentationFramework.dll'
)
foreach ($file in $required) {
    if (-not (Test-Path -LiteralPath (Join-Path $staging $file) -PathType Leaf)) {
        throw "Published build is missing $file. Existing Build was preserved."
    }
}

if (Test-Path -LiteralPath $previous) {
    Remove-Item -LiteralPath $previous -Recurse -Force
}

try {
    if (Test-Path -LiteralPath $build) {
        Move-Item -LiteralPath $build -Destination $previous -ErrorAction Stop
    }
    Move-Item -LiteralPath $staging -Destination $build -ErrorAction Stop
} catch {
    if ((-not (Test-Path -LiteralPath $build)) -and (Test-Path -LiteralPath $previous)) {
        Move-Item -LiteralPath $previous -Destination $build
    }
    throw "Could not replace Build. If the EXE is running, close it yourself and retry. $($_.Exception.Message)"
}

if (Test-Path -LiteralPath $previous) {
    Remove-Item -LiteralPath $previous -Recurse -Force
}

Write-Host "Ready: $(Join-Path $build 'TwitchCategorySwitcher.exe')"
