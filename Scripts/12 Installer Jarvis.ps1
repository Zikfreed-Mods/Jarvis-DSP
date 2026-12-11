# Installe Jarvis Voice Command dans un profil r2modman (ou Thunderstore Mod Manager) qui a déjà BepInEx.
# Ne touche ni au jeu, ni aux sauvegardes, ni aux autres mods. Relancer ce script = mettre à jour.
param([string]$Profil = '', [switch]$SansPause)
$ErrorActionPreference = 'Stop'

function Fin([string]$message) {
    Write-Host ''
    Write-Host $message
    if (-not $SansPause) { Read-Host 'Appuie sur Entrée pour fermer' | Out-Null }
    exit
}

# Les fichiers sont à côté du script (paquet téléchargé) ou dans « Programme » (dépôt compilé).
$source = if (Test-Path (Join-Path $PSScriptRoot 'JarvisDSP.dll')) { $PSScriptRoot } else { Join-Path $PSScriptRoot 'Programme' }
if (-not (Test-Path (Join-Path $source 'JarvisDSP.dll'))) {
    # Erreurs les plus probables : le zip « Source code » de GitHub, ou le script lancé sans décompresser.
    if (Test-Path (Join-Path $PSScriptRoot '01 JarvisDSP.cs')) {
        Fin ("Ceci est le CODE SOURCE, pas le paquet à installer.`n" +
             "Sur la page Releases, télécharge « Jarvis_Voice_DSP-<version>.zip » (pas « Source code »),`n" +
             "décompresse-le (clic droit > Extraire tout), puis double-clique sur « Installer Jarvis.cmd ».")
    }
    Fin ("JarvisDSP.dll est introuvable à côté du script.`n" +
         "Décompresse d'abord tout le zip (clic droit > Extraire tout), puis lance « Installer Jarvis.cmd » depuis le dossier décompressé.`n" +
         "Si le fichier disparaît après la décompression, c'est l'antivirus : regarde sa quarantaine.")
}
$fichiers = @('JarvisDSP.dll', 'JarvisVoix.exe')
foreach ($f in $fichiers) { if (-not (Test-Path (Join-Path $source $f))) { Fin "Fichier manquant : $f. Télécharge de nouveau le paquet complet." } }
if (-not (Test-Path (Join-Path $source 'Langues\fr\Phrases.txt'))) { Fin 'Dossier « Langues » manquant ou incomplet : télécharge de nouveau le paquet complet.' }

if (Get-Process DSPGAME -ErrorAction SilentlyContinue) { Fin 'Ferme le jeu d''abord, puis relance ce script.' }

# Profils qui ont BepInEx (r2modman et Thunderstore Mod Manager rangent leurs profils au même format).
if ($Profil -eq '') {
    $bases = @("$env:APPDATA\r2modmanPlus-local\DysonSphereProgram\profiles",
               "$env:APPDATA\Thunderstore Mod Manager\DataFolder\DysonSphereProgram\profiles")
    $profils = @($bases | Where-Object { Test-Path $_ } | ForEach-Object { Get-ChildItem $_ -Directory } |
        Where-Object { Test-Path (Join-Path $_.FullName 'BepInEx\core\BepInEx.dll') })
    if ($profils.Count -eq 0) {
        Fin ("Aucun profil avec BepInEx trouvé.`n" +
             "Dans r2modman : choisis Dyson Sphere Program, crée un profil (par exemple « Jarvis »),`n" +
             "installe « BepInExPack » de xiaoye97 (onglet Online), puis relance ce script.")
    }
    if ($profils.Count -eq 1) { $Profil = $profils[0].FullName }
    else {
        Write-Host 'Profils trouvés :'
        for ($i = 0; $i -lt $profils.Count; $i++) { Write-Host ("  {0}. {1}" -f ($i + 1), $profils[$i].Name) }
        $n = 0
        while ($n -lt 1 -or $n -gt $profils.Count) { [int]::TryParse((Read-Host 'Numéro du profil'), [ref]$n) | Out-Null }
        $Profil = $profils[$n - 1].FullName
    }
}
if (-not (Test-Path (Join-Path $Profil 'BepInEx\core\BepInEx.dll'))) { Fin "Pas de BepInEx dans $Profil." }

# Mise à jour : on remplace la copie déjà présente, où qu'elle soit (sinon le jeu chargerait deux Jarvis).
$plugins = Join-Path $Profil 'BepInEx\plugins'
New-Item -ItemType Directory -Force $plugins | Out-Null
$deja = Get-ChildItem $plugins -Recurse -Filter 'JarvisDSP.dll' -ErrorAction SilentlyContinue | Select-Object -First 1
$dest = if ($deja) { $deja.DirectoryName } else { Join-Path $plugins 'Jarvis_Voice_DSP' }
New-Item -ItemType Directory -Force $dest | Out-Null

# La voix se ferme toute seule quelques secondes après le jeu.
for ($i = 0; $i -lt 10 -and (Get-Process JarvisVoix -ErrorAction SilentlyContinue); $i++) { Start-Sleep 1 }
if (Get-Process JarvisVoix -ErrorAction SilentlyContinue) { Fin 'JarvisVoix tourne encore : quitte-le (clic droit sur son icône près de l''horloge), puis relance ce script.' }
# Le launcher (à partir de la 1.2.0) : à côté de la voix, qui l'ouvre pour « Jarvis, réglages ».
if (Test-Path (Join-Path $source 'Jarvis Launcher.exe')) { $fichiers += 'Jarvis Launcher.exe' }
foreach ($f in $fichiers) {
    Copy-Item (Join-Path $source $f) $dest -Force
    # Fichier venu d'Internet : sans ça, Windows bloquerait la voix au démarrage du jeu.
    Unblock-File (Join-Path $dest $f) -ErrorAction SilentlyContinue
}
# Langues : un dossier par langue. Les anciens fichiers « 06 Phrases » (avant la 1.0) sont retirés.
Get-ChildItem $dest -Filter '06 Phrases *.txt' -ErrorAction SilentlyContinue | Remove-Item
if (Test-Path (Join-Path $dest 'Langues')) { Remove-Item (Join-Path $dest 'Langues') -Recurse -Force }
Copy-Item (Join-Path $source 'Langues') $dest -Recurse
Get-ChildItem (Join-Path $dest 'Langues') -Recurse -File | Unblock-File -ErrorAction SilentlyContinue
foreach ($f in @('manifest.json', 'icon.png', 'README.md')) { if (Test-Path (Join-Path $source $f)) { Copy-Item (Join-Path $source $f) $dest -Force } }
Write-Host "Jarvis installé dans : $dest"

# Sans reconnaissance vocale de Windows dans sa langue, Jarvis parle mais n'entend rien.
try {
    Add-Type -AssemblyName System.Speech
    $langues = @([System.Speech.Recognition.SpeechRecognitionEngine]::InstalledRecognizers() | ForEach-Object { $_.Culture.Name })
    if (-not ($langues | Where-Object { $_.Split('-')[0] -in 'fr', 'en', 'zh', 'de', 'es', 'ja' })) {
        Write-Host ''
        Write-Host 'ATTENTION : Windows n''a de reconnaissance vocale dans aucune langue de Jarvis (français, anglais, chinois, allemand, espagnol, japonais).'
        Write-Host 'Paramètres Windows > Heure et langue > Langue et région > ta langue > Options > Reconnaissance vocale.'
    } elseif (-not ($langues | Where-Object { $_ -like 'fr*' })) {
        Write-Host ''
        Write-Host ('Pas de reconnaissance vocale en français. Langues disponibles : ' + ($langues -join ', ') + '. Choisis-en une dans la fenêtre de réglage.')
    }
} catch { }

Fin ("C'est prêt. Lance le jeu depuis r2modman avec « Start modded ».`n" +
     "La voix démarre avec le jeu, et sa fenêtre de réglage s'ouvre : choisis la voix, puis « Démarrer » pour l'essai du micro.")
