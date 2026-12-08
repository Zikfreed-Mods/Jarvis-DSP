# Installe Jarvis dans un profil r2modman séparé « Jarvis » (BepInEx + Jarvis, rien d'autre).
# Ne touche ni au profil Default, ni au dossier du jeu, ni aux sauvegardes.
# À relancer, jeu fermé, après chaque recompilation.
param([string]$Profil = "$env:APPDATA\r2modmanPlus-local\DysonSphereProgram\profiles\Jarvis")
$ErrorActionPreference = 'Stop'
$racine = Split-Path $PSScriptRoot   # le dossier Jarvis
$base = "$env:APPDATA\r2modmanPlus-local\DysonSphereProgram"
$dll  = Join-Path $racine 'Programme\JarvisDSP.dll'
if (-not (Test-Path $dll)) { throw "JarvisDSP.dll absent : lancer d'abord 02 Compiler.ps1" }

if (-not (Test-Path "$Profil\BepInEx\core\BepInEx.dll")) {
    New-Item -ItemType Directory -Force $Profil | Out-Null
    Copy-Item "$base\cache\xiaoye97-BepInEx\5.4.17\BepInExPack\*" $Profil -Recurse -Force
    # Déclare BepInEx à r2modman (première entrée du profil Default)
    $utf8 = New-Object Text.UTF8Encoding($false)
    $yml = [IO.File]::ReadAllText("$base\profiles\Default\mods.yml", $utf8)
    $fin = $yml.IndexOf("`n- manifestVersion", 5)
    if ($fin -gt 0) { $yml = $yml.Substring(0, $fin + 1) }
    [IO.File]::WriteAllText("$Profil\mods.yml", $yml, $utf8)
}
New-Item -ItemType Directory -Force "$Profil\BepInEx\plugins\JarvisDSP" | Out-Null
Copy-Item $dll "$Profil\BepInEx\plugins\JarvisDSP\" -Force
# Réponses traduites : le mod lit « Langues\<code>\Réponses.txt » à côté de lui.
if (Test-Path "$Profil\BepInEx\plugins\JarvisDSP\Langues") { Remove-Item "$Profil\BepInEx\plugins\JarvisDSP\Langues" -Recurse -Force }
Copy-Item (Join-Path $racine 'Programme\Langues') "$Profil\BepInEx\plugins\JarvisDSP\" -Recurse
# Jarvis Cortex, à côté (il a besoin de Jarvis Voice Command).
$cortex = Join-Path $racine 'Programme\JarvisCortex.dll'
if (Test-Path $cortex) {
    New-Item -ItemType Directory -Force "$Profil\BepInEx\plugins\JarvisCortex" | Out-Null
    Copy-Item $cortex "$Profil\BepInEx\plugins\JarvisCortex\" -Force
}
# Journal de la partie : « Perso\Historique » à côté du dossier Jarvis
$cfg = "$Profil\BepInEx\config\zikfreed.dsp.jarvis.cfg"
$utf8 = New-Object Text.UTF8Encoding($false)
$t = if (Test-Path $cfg) { [IO.File]::ReadAllText($cfg, $utf8) } else { New-Item -ItemType Directory -Force (Split-Path $cfg) | Out-Null; '' }
if ($t -notmatch '(?m)^\[Journal\]' -and (Test-Path (Join-Path (Split-Path $racine) 'Perso'))) {
    [IO.File]::WriteAllText($cfg, $t.TrimEnd() + "`r`n`r`n[Journal]`r`n`r`nDossier = " + ((Join-Path (Split-Path $racine) 'Perso') -replace '\\', '/') + "/Historique`r`n", $utf8)
}
"Installé dans $Profil"
