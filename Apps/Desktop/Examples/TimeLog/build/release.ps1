<#
.SYNOPSIS
    Makes a TimeLog installer and update files with Velopack (course module 15).

.DESCRIPTION
    1. Publishes a self-contained win-x64 build into publish\ (the .NET runtime ships inside, so users install nothing).
    2. Packs it with "vpk pack" into releases\: TimeLog-win-Setup.exe (the installer), TimeLog-win-Portable.zip
       (runs without installing), a full .nupkg, and the releases.win.json feed that "Help > Check for updates" reads.

    Put the files from releases\ on a web server or a shared folder, and set "UpdateSource" in
    TimeLog\appsettings.json to that address before you publish, so installed copies know where to look.

.EXAMPLE
    .\build\release.ps1                  # version from Directory.Build.props
    .\build\release.ps1 -Version 1.1.0   # a different version (keep Directory.Build.props and CHANGELOG.md in step)
#>
param(
    [string] $Version
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
Push-Location $root
try {
    if (-not $Version) {
        $Version = (Select-Xml -Path Directory.Build.props -XPath '//Version').Node.InnerText
    }
    Write-Host "Making TimeLog $Version"

    $publish = Join-Path $root 'publish'
    $releases = Join-Path $root 'releases'
    if (Test-Path $publish) { Remove-Item -Recurse -Force $publish }

    dotnet tool restore
    if ($LASTEXITCODE -ne 0) { throw 'dotnet tool restore failed.' }

    dotnet publish TimeLog\TimeLog.csproj --configuration Release --runtime win-x64 --self-contained true `
        --output $publish "-p:Version=$Version"
    if ($LASTEXITCODE -ne 0) { throw 'dotnet publish failed.' }

    # Signing would go here, before packing: signtool sign /fd SHA256 /tr <timestamp-url> /td SHA256 publish\TimeLog.exe

    dotnet vpk pack --packId TimeLog --packVersion $Version --packDir $publish --mainExe TimeLog.exe `
        --runtime win-x64 --outputDir $releases
    if ($LASTEXITCODE -ne 0) { throw 'vpk pack failed.' }

    Write-Host ''
    Write-Host "Done. The installer is $releases\TimeLog-win-Setup.exe"
}
finally {
    Pop-Location
}
