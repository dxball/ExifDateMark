# Publish PhotoDateMark as minimal single-file executables (win-x64, self-contained).
# Output: .Muse\publish\single\PhotoDateMark.exe          (Avalonia, trimmed)
#         .Muse\publish\single\PhotoDateMark-WinForms.exe (WinForms, untrimmed)
# Usage: .\tools\publish-single.ps1 [-AvaloniaOnly] [-Version 0.1.0]
param(
    [switch]$AvaloniaOnly,
    [string]$Version
)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
Set-Location $root
$outDir = Join-Path $root '.Muse\publish\single'
New-Item -ItemType Directory -Force $outDir | Out-Null

$common = @('-c', 'Release', '-r', 'win-x64', '--self-contained', 'true',
    '-p:PublishSingleFile=true',
    '-p:IncludeNativeLibrariesForSelfExtract=true',
    '-p:EnableCompressionInSingleFile=true',
    '-p:DebugType=none', '-p:DebugSymbols=false',
    '-p:SatelliteResourceLanguages=zh-TW%3Ben%3Bja')
if ($Version) {
    $common += @("-p:Version=$Version", "-p:AssemblyVersion=$Version.0",
        "-p:FileVersion=$Version.0", "-p:InformationalVersion=$Version")
}

function Publish-One($name, $proj, $extra, $finalName) {
    $tmp = Join-Path $root ".Muse\publish\single-tmp-$name"
    if (Test-Path $tmp) { Remove-Item $tmp -Recurse -Force }
    dotnet publish $proj -o $tmp @common @extra
    if ($LASTEXITCODE -ne 0) { throw "publish $name failed" }
    # Native symbol files (Skia/HarfBuzz pdb) are not needed at runtime.
    Get-ChildItem $tmp -Filter *.pdb | Remove-Item -Force
    $files = Get-ChildItem $tmp -File
    if ($files.Count -ne 1) { throw "expected 1 file for $name, got $($files.Count)" }
    Copy-Item $files[0].FullName (Join-Path $outDir $finalName) -Force
    Remove-Item $tmp -Recurse -Force
    $final = Get-Item (Join-Path $outDir $finalName)
    Write-Host "$finalName $($final.Length) bytes"
}

Publish-One 'avalonia' 'src\PhotoDateMark.App.Avalonia\PhotoDateMark.App.Avalonia.csproj' @('-p:PublishTrimmed=true', '-p:TrimMode=full') 'PhotoDateMark.exe'
if (-not $AvaloniaOnly) {
    Publish-One 'winforms' 'src\PhotoDateMark.App.WinForms\PhotoDateMark.App.WinForms.csproj' @() 'PhotoDateMark-WinForms.exe'
}
