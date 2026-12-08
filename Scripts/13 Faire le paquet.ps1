# Fait les paquets à partager, au format r2modman / Thunderstore :
#   « Paquets\Jarvis_Voice_DSP-<version>.zip »     : Jarvis Voice Command (voix, commandes), version lue dans 01 JarvisDSP.cs ;
#   « Paquets\Jarvis_Cortex_DSP-<version>.zip »  : Jarvis Cortex, version lue dans 21 Jarvis Cortex.cs. A besoin du premier.
# À lancer après 02 Compiler.ps1.
$ErrorActionPreference = 'Stop'
$ici = Split-Path $PSScriptRoot   # le dossier Jarvis
$scripts = $PSScriptRoot
$code = Join-Path $ici 'Code'
$prog = Join-Path $ici 'Programme'
$utf8 = New-Object Text.UTF8Encoding($false)
Add-Type -AssemblyName System.IO.Compression, System.IO.Compression.FileSystem
$sortie = Join-Path $ici 'Paquets'
New-Item -ItemType Directory -Force $sortie | Out-Null

function Version([string]$fichier) {
    $texte = [IO.File]::ReadAllText((Join-Path $code $fichier))
    if ($texte -notmatch 'BepInPlugin\("[^"]+", "[^"]+", "(\d+\.\d+\.\d+)"\)') { throw "Version introuvable dans $fichier" }
    return $Matches[1]
}

function Paquet([string]$nom, [string]$version, [string]$description, [array]$fichiers, [string]$dll, [string]$codes) {
    if ($description.Length -gt 250) { throw "$nom : description trop longue (250 caractères maximum)" }
    foreach ($f in $fichiers) { if (-not (Test-Path $f.De)) { throw "Manquant : $($f.De)" } }
    if ((Get-Item (Join-Path $prog $dll)).LastWriteTime -lt (Get-ChildItem (Join-Path $code $codes) | Measure-Object LastWriteTime -Maximum).Maximum) {
        throw "$dll est plus vieux que le code : relancer 02 Compiler.ps1"
    }
    $manifeste = [ordered]@{
        name           = $nom
        version_number = $version
        website_url    = 'https://github.com/Zikfreed-Mods/Jarvis-DSP'
        description    = $description
        dependencies   = @('xiaoye97-BepInEx-5.4.17')
    }
    $zip = Join-Path $sortie "$nom-$version.zip"
    if (Test-Path $zip) { Remove-Item $zip }
    $z = [IO.Compression.ZipFile]::Open($zip, 'Create')
    try {
        $e = $z.CreateEntry('manifest.json')
        $w = New-Object IO.StreamWriter($e.Open(), $utf8)
        $w.Write(($manifeste | ConvertTo-Json))
        $w.Dispose()
        foreach ($f in $fichiers) { [IO.Compression.ZipFileExtensions]::CreateEntryFromFile($z, $f.De, $f.Nom) | Out-Null }
    } finally { $z.Dispose() }
    "Paquet : $zip"
}

# Listes fermées : rien d'autre ne part (surtout pas donnees.txt, qui pointe vers un dossier personnel).
$a = @(
    @{ De = Join-Path $prog 'JarvisDSP.dll';  Nom = 'JarvisDSP.dll' },
    @{ De = Join-Path $prog 'JarvisVoix.exe'; Nom = 'JarvisVoix.exe' },
    @{ De = Join-Path $prog 'Jarvis Launcher.exe'; Nom = 'Jarvis Launcher.exe' },
    @{ De = Join-Path $ici 'Images\icon.png';        Nom = 'icon.png' },
    @{ De = Join-Path $ici 'README.md';       Nom = 'README.md' },
    @{ De = Join-Path $ici 'README.fr.md';    Nom = 'README.fr.md' },
    @{ De = Join-Path $ici 'README.zh.md';    Nom = 'README.zh.md' },
    @{ De = Join-Path $scripts '12 Installer Jarvis.ps1'; Nom = 'Installer Jarvis.ps1' },
    @{ De = Join-Path $scripts '12 Installer Jarvis.cmd'; Nom = 'Installer Jarvis.cmd' })
$langues = Join-Path $ici '06 Langues'
foreach ($p in Get-ChildItem $langues -Recurse -File -Include 'Phrases.txt', 'Réponses.txt') { $a += @{ De = $p.FullName; Nom = 'Langues/' + $p.Directory.Name + '/' + $p.Name } }
# Une 1.0 parle toutes ses langues : pas de paquet avec des réponses non traduites.
& (Join-Path $scripts '02 Compiler.ps1') | Out-Null
if ($global:ReponsesManquantes -gt 0) { throw "$($global:ReponsesManquantes) réponses du mod sans traduction (06 Langues\<code>\Réponses.txt)" }
Paquet 'Jarvis_Voice_DSP' (Version '01 JarvisDSP.cs') `
    'Offline voice assistant for Dyson Sphere Program: ask your game out loud about power, bottlenecks, veins, the Dark Fog, routes. English, French, Chinese. Everything stays on your PC. Written with an AI (Claude).' `
    $a 'JarvisDSP.dll' '01*.cs'

$b = @(
    @{ De = Join-Path $prog 'JarvisCortex.dll'; Nom = 'JarvisCortex.dll' },
    @{ De = Join-Path $ici 'Images\icon.png';      Nom = 'icon.png' },
    @{ De = Join-Path $ici 'README.md';     Nom = 'README.md' },
    @{ De = Join-Path $scripts '22 Installer Jarvis Cortex.ps1'; Nom = 'Installer Jarvis Cortex.ps1' },
    @{ De = Join-Path $scripts '22 Installer Jarvis Cortex.cmd'; Nom = 'Installer Jarvis Cortex.cmd' })
Paquet 'Jarvis_Cortex_DSP' (Version '21 Jarvis Cortex.cs') `
    'Jarvis Cortex: lets an AI (your own Claude Code, no paid key) read your game and build in it, after your yes. Needs Jarvis Voice Command, installed first.' `
    $b 'JarvisCortex.dll' '2*.cs'

# Le launcher seul, à publier à côté des zips : c'est le fichier qu'on s'envoie. Il va chercher le reste lui-même.
$launcher = Join-Path $sortie 'Jarvis.Launcher.exe'
Copy-Item (Join-Path $prog 'Jarvis Launcher.exe') $launcher -Force
"Launcher : $launcher"
