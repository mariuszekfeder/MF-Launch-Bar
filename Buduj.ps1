param([string]$Cel = "Wydanie")
$ErrorActionPreference = 'Stop'
Push-Location $PSScriptRoot
try {
    dotnet build PasekDyskow.slnx -c Release --nologo -v:q -p:DebugType=None
    if ($LASTEXITCODE) {throw "Błąd budowania rozwiązania"}
    # Wersja Lite dla Windows x64 korzysta z zainstalowanego środowiska .NET Desktop Runtime.
    dotnet publish Host/PasekDyskow.csproj -c Release -r win-x64 --self-contained false -p:PublishSingleFile=true -p:DebugType=None -o $Cel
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
        Copy-Item "$folder/bin/Release/net10.0-windows/$id.dll" -Destination $dest
    }
} finally { Pop-Location }




