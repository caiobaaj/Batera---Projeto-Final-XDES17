param([Parameter(Mandatory=$true)][string]$Pacote)
$ErrorActionPreference = "Stop"
$root = $PSScriptRoot
if (!(Test-Path (Join-Path $root "Assets"))) { throw "Extraia o patch na raiz do projeto Unity." }
$tmp = Join-Path ([System.IO.Path]::GetTempPath()) ([guid]::NewGuid().ToString())
try {
    Expand-Archive -LiteralPath $Pacote -DestinationPath $tmp
    $dest = Join-Path $root "Assets\StreamingAssets\Musicas"
    foreach ($nome in @("WeWillRockYou","FlowerInAHurricane")) {
        $src = Join-Path $tmp $nome
        $dst = Join-Path $dest $nome
        New-Item -ItemType Directory -Force -Path $dst | Out-Null
        foreach ($arquivo in @("chart.json","audio.mp3","drumless.mp3","cover.png","cover.jpg")) {
            $p = Join-Path $src $arquivo
            if (Test-Path -LiteralPath $p) { Copy-Item -LiteralPath $p -Destination $dst -Force }
            elseif ($arquivo -in @("chart.json","audio.mp3","drumless.mp3")) { Write-Warning "$nome : falta $arquivo" }
        }
    }
    Write-Host "Importacao concluida. Confira os avisos."
} finally { if (Test-Path $tmp) { Remove-Item -LiteralPath $tmp -Recurse -Force } }
