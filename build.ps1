# Baut alles, was in ein Release gehoert:
#
#   dist\app\                                   kleine EXE (~0,2 MB, braucht .NET 8)
#   dist\Windows11-Soundbar-Changer-Setup.exe   Installer (holt .NET bei Bedarf)
#   dist\Windows11-Soundbar-Changer-portable.zip  ohne alles lauffaehig (~65 MB)
#
# Aufruf:  .\build.ps1
$ErrorActionPreference = "Stop"
Push-Location $PSScriptRoot
try {
    Get-Process Windows11SoundbarChanger -ErrorAction SilentlyContinue | Stop-Process -Force
    Remove-Item dist -Recurse -Force -ErrorAction SilentlyContinue

    Write-Host "== kleine Fassung (braucht .NET 8 Desktop Runtime) =="
    dotnet publish -c Release -r win-x64 --self-contained false `
        -p:PublishSingleFile=true -p:DebugType=none -o dist\app

    Write-Host "== tragbare Fassung (bringt .NET mit) =="
    dotnet publish -c Release -r win-x64 --self-contained true `
        -p:PublishSingleFile=true -p:EnableCompressionInSingleFile=true `
        -p:IncludeNativeLibrariesForSelfExtract=true -p:DebugType=none -o dist\portable
    Compress-Archive -Path dist\portable\* -DestinationPath dist\Windows11-Soundbar-Changer-portable.zip -Force

    Write-Host "== Installer =="
    $iscc = @(
        "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe",
        "${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe",
        "$env:ProgramFiles\Inno Setup 6\ISCC.exe"
    ) | Where-Object { Test-Path $_ } | Select-Object -First 1
    if (-not $iscc) {
        Write-Warning "Inno Setup fehlt -- kein Installer gebaut. Holen mit: winget install JRSoftware.InnoSetup"
    } else {
        & $iscc /Q installer\setup.iss
    }

    Write-Host ""
    Get-ChildItem dist -File | Select-Object Name, @{n = "MB"; e = { "{0:N1}" -f ($_.Length / 1MB) } } | Format-Table -AutoSize
    "{0:N2} MB  dist\app\Windows11SoundbarChanger.exe" -f ((Get-Item dist\app\Windows11SoundbarChanger.exe).Length / 1MB)
}
finally { Pop-Location }
