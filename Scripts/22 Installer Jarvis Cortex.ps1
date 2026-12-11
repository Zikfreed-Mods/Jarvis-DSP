# Installe Jarvis Cortex à côté de Jarvis Voice Command, dans un profil r2modman qui l'a déjà.
# Ne touche ni au jeu, ni aux sauvegardes, ni aux autres mods. Relancer ce script = mettre à jour.
param([string]$Profil = '', [switch]$SansPause)
$ErrorActionPreference = 'Stop'

function Fin([string]$message) {
    Write-Host ''
    Write-Host $message
    if (-not $SansPause) { Read-Host 'Appuie sur Entrée pour fermer' | Out-Null }
    exit
}

# Le fichier est à côté du script (paquet téléchargé) ou dans « Programme » (dépôt compilé).
$source = if (Test-Path (Join-Path $PSScriptRoot 'JarvisCortex.dll')) { $PSScriptRoot } else { Join-Path $PSScriptRoot 'Programme' }
if (-not (Test-Path (Join-Path $source 'JarvisCortex.dll'))) {
    Fin ("JarvisCortex.dll est introuvable à côté du script.`n" +
         "Décompresse d'abord tout le zip « Jarvis_Cortex_DSP-<version>.zip » (clic droit > Extraire tout), puis lance « Installer Jarvis Cortex.cmd ».")
}
if (Get-Process DSPGAME -ErrorAction SilentlyContinue) { Fin 'Ferme le jeu d''abord, puis relance ce script.' }

# Seulement les profils où Jarvis Voice Command est installé : Jarvis Cortex ne marche pas sans lui.
if ($Profil -eq '') {
    $bases = @("$env:APPDATA\r2modmanPlus-local\DysonSphereProgram\profiles",
               "$env:APPDATA\Thunderstore Mod Manager\DataFolder\DysonSphereProgram\profiles")
    $profils = @($bases | Where-Object { Test-Path $_ } | ForEach-Object { Get-ChildItem $_ -Directory } |
        Where-Object { Get-ChildItem (Join-Path $_.FullName 'BepInEx\plugins') -Recurse -Filter 'JarvisDSP.dll' -ErrorAction SilentlyContinue })
    if ($profils.Count -eq 0) {
        Fin ("Jarvis Voice Command n'est installé dans aucun profil.`n" +
             "Installe d'abord Jarvis Voice Command (« Jarvis_Voice_DSP-<version>.zip », « Installer Jarvis.cmd »), puis relance ce script.")
    }
    if ($profils.Count -eq 1) { $Profil = $profils[0].FullName }
    else {
        Write-Host 'Profils avec Jarvis Voice Command :'
        for ($i = 0; $i -lt $profils.Count; $i++) { Write-Host ("  {0}. {1}" -f ($i + 1), $profils[$i].Name) }
        $n = 0
        while ($n -lt 1 -or $n -gt $profils.Count) { [int]::TryParse((Read-Host 'Numéro du profil'), [ref]$n) | Out-Null }
        $Profil = $profils[$n - 1].FullName
    }
}
$plugins = Join-Path $Profil 'BepInEx\plugins'
if (-not (Get-ChildItem $plugins -Recurse -Filter 'JarvisDSP.dll' -ErrorAction SilentlyContinue)) { Fin "Jarvis Voice Command n'est pas installé dans $Profil : installe-le d'abord." }

# Mise à jour : on remplace la copie déjà présente, où qu'elle soit.
$deja = Get-ChildItem $plugins -Recurse -Filter 'JarvisCortex.dll' -ErrorAction SilentlyContinue | Select-Object -First 1
$dest = if ($deja) { $deja.DirectoryName } else { Join-Path $plugins 'Jarvis_Cortex_DSP' }
New-Item -ItemType Directory -Force $dest | Out-Null
Copy-Item (Join-Path $source 'JarvisCortex.dll') $dest -Force
Unblock-File (Join-Path $dest 'JarvisCortex.dll') -ErrorAction SilentlyContinue
foreach ($f in @('manifest.json', 'icon.png', 'README.md')) { if (Test-Path (Join-Path $PSScriptRoot $f)) { Copy-Item (Join-Path $PSScriptRoot $f) $dest -Force } }
# Le manuel de Cortex (une page par langue) : à côté de la dll, pour le joueur et pour son IA.
$manuel = Join-Path $PSScriptRoot 'Manuel'
if (Test-Path $manuel) { Copy-Item $manuel $dest -Recurse -Force }
Fin "Jarvis Cortex installé dans : $dest`nLance le jeu depuis r2modman avec « Start modded »."
