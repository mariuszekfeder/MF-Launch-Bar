param(
    [string]$Cel,
    [ValidateSet('x64','x86')][string]$Architektura = $(if ([Environment]::Is64BitOperatingSystem) {'x64'} else {'x86'}),
    [string]$KatalogRoboczy
)
$Architektura=$Architektura.ToLowerInvariant()
if (!$Cel) { $Cel=if ($Architektura -eq 'x86') {'Wydanie-x86'} else {'Wydanie'} }
$rid="win-$Architektura"
$buildOptions=@()
if ($KatalogRoboczy) { $buildOptions=@('--artifacts-path',$KatalogRoboczy) }
$ErrorActionPreference = 'Stop'
Push-Location $PSScriptRoot
try {
    dotnet build PasekDyskow.slnx @buildOptions -p:UseAppHost=false -c Release --nologo -v:q -p:DebugType=None
    if ($LASTEXITCODE) {throw "Błąd budowania rozwiązania"}
    # Wtyczki pozostają AnyCPU. Wersja Lite wymaga Desktop Runtime zgodnego z procesem.
    dotnet publish Host/PasekDyskow.csproj -c Release @buildOptions -r $rid --self-contained false -p:PublishSingleFile=true -p:DebugType=None -o $Cel
    if ($LASTEXITCODE) {throw "Nie udało się zbudować paska"}
    $icons = New-Item -ItemType Directory -Path "$Cel/Ikony" -Force
    Copy-Item Host/MF.ico -Destination "$($icons.FullName)/MF Launch Bar.ico"
    $skins = New-Item -ItemType Directory -Path "$Cel/Skórki" -Force
    foreach ($asset in Get-ChildItem Skórki -File) {
        $path = Join-Path $skins.FullName $asset.Name
        if (!(Test-Path -LiteralPath $path)) { Copy-Item -LiteralPath $asset.FullName -Destination $path }
    }
    foreach ($id in 'Grupy','Skróty','Zegar','Dyski','Siec','CPU','RAM','Muzyka','Kosz','Dzwiek','Kalendarz','Zasilanie','NetSpeedTray') {
        $folder = switch ($id) {
            "Siec" { "Sieć" }
            "Dzwiek" { "Dźwięk" }
            default { $id }
        }
        $dest = New-Item -ItemType Directory -Force -Path "$Cel/Wtyczki/$folder"
        $plugin=if ($KatalogRoboczy) { "$KatalogRoboczy/bin/$id/release/$id.dll" } else { "$folder/bin/Release/net10.0-windows/$id.dll" }
        Copy-Item -LiteralPath $plugin -Destination $dest
    }
} finally { Pop-Location }




