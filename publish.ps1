# Baut eine einzelne EXE, die ohne installiertes .NET laeuft.
# Ergebnis: publish\GlappaVolumeBar.exe  (+ Ordner "skins" und settings.json)
$ErrorActionPreference = "Stop"
dotnet publish -c Release -r win-x64 --self-contained true `
    -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true `
    -o publish
Write-Host ""
Write-Host "Fertig: $(Resolve-Path publish)\GlappaVolumeBar.exe"
