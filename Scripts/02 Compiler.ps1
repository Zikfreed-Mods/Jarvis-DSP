# Compile le mod avec le compilateur C# de Windows (rien à installer). Résultat dans « Programme ».
$ErrorActionPreference = 'Stop'
$racine = Split-Path $PSScriptRoot   # le dossier Jarvis
$code = Join-Path $racine 'Code'
$prog = Join-Path $racine 'Programme'
New-Item -ItemType Directory -Force $prog | Out-Null
$jeu  = 'C:\Program Files (x86)\Steam\steamapps\common\Dyson Sphere Program\DSPGAME_Data\Managed'
$bep  = Get-ChildItem "$env:APPDATA\r2modmanPlus-local\DysonSphereProgram\profiles\*\BepInEx\core\BepInEx.dll" | Select-Object -First 1
$csc  = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$out  = Join-Path $prog 'JarvisDSP.dll'
$refs = @('mscorlib', 'netstandard', 'System', 'System.Core', 'Assembly-CSharp', 'UnityEngine', 'UnityEngine.CoreModule', 'UnityEngine.UI', 'UnityEngine.InputLegacyModule', 'UnityEngine.UIModule', 'UnityEngine.TextRenderingModule') |
    ForEach-Object { "/r:$jeu\$_.dll" }
& $csc /nologo /noconfig /nostdlib+ /target:library /optimize+ /codepage:65001 /utf8output "/out:$out" $refs "/r:$($bep.FullName)" "/r:$($bep.DirectoryName)\0Harmony.dll" (Join-Path $code '01 JarvisDSP.cs') (Join-Path $code '01a Journal.cs') (Join-Path $code '01b Copilote.cs') (Join-Path $code '01c Vol.cs') (Join-Path $code '01d Ordres.cs') (Join-Path $code '01e Assaut.cs') (Join-Path $code '01f Rapport de combat.cs') (Join-Path $code '01g Bataille.cs') (Join-Path $code '01h Recherche et graines.cs') (Join-Path $code '01i Exploration.cs') (Join-Path $code '01j Balises.cs') (Join-Path $code '01k Fiche technique.cs') (Join-Path $code '01l Touches.cs') (Join-Path $code '01n Trous.cs') (Join-Path $code '01o Langue.cs') (Join-Path $code '01p Options.cs') (Join-Path $code '01q Planete.cs') (Join-Path $code '01r Chantier.cs') (Join-Path $code '01s Exploiter.cs') (Join-Path $code '01t Recherches.cs') (Join-Path $code '01u Base liquide.cs') (Join-Path $code '01v Beton.cs') (Join-Path $code '01w Raser.cs') (Join-Path $code '01x Eoliennes.cs') (Join-Path $code '01y Solaire.cs') (Join-Path $code '01z Blocs.cs') (Join-Path $code '01za Lignes.cs') (Join-Path $code '01zb Lave.cs') (Join-Path $code '01zc Surveiller.cs') (Join-Path $code '01zd Alertes masquees.cs') (Join-Path $code '01ze Mecha.cs') (Join-Path $code '01zf Espace.cs') (Join-Path $code '01zg Reprendre.cs')
if ($LASTEXITCODE -ne 0) { throw 'Compilation échouée' }
"OK : $out"

# Jarvis Cortex (mod séparé, a besoin de Jarvis Voice Command).
$outCortex = Join-Path $prog 'JarvisCortex.dll'
& $csc /nologo /noconfig /nostdlib+ /target:library /optimize+ /codepage:65001 /utf8output "/out:$outCortex" $refs "/r:$($bep.FullName)" "/r:$out" (Join-Path $code '21 Jarvis Cortex.cs') (Join-Path $code '21a Plans.cs') (Join-Path $code '21b Guide.cs') (Join-Path $code '21c IA.cs') (Join-Path $code '21d Espace.cs')
if ($LASTEXITCODE -ne 0) { throw 'Compilation de Jarvis Cortex échouée' }
"OK : $outCortex"

# Commande vocale (programme séparé). Les voix viennent de Windows (fichiers .winmd fournis avec le système).
$fx = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319'
$wm = 'C:\Windows\System32\WinMetadata'
& $csc /nologo /target:winexe /optimize+ /codepage:65001 /utf8output "/out:$(Join-Path $prog 'JarvisVoix.exe')" `
    "/r:$fx\WPF\System.Speech.dll" /r:System.Windows.Forms.dll /r:System.Drawing.dll "/r:$fx\System.Runtime.dll" "/r:$fx\System.Runtime.WindowsRuntime.dll" `
    "/r:$wm\Windows.Foundation.winmd" "/r:$wm\Windows.Media.winmd" "/r:$wm\Windows.Storage.winmd" `
    (Join-Path $code '05 JarvisVoix.cs') (Join-Path $code '05a Réglage vocal.cs') (Join-Path $code '05b Manuel.cs')
if ($LASTEXITCODE -ne 0) { throw 'Compilation de la voix échouée' }
'OK : JarvisVoix.exe'

# Launcher (programme à part, léger) : ses textes « 06 Langues\<code>\Launcher.txt » sont glissés dedans.
# Il connaît la version de Jarvis (celle du BepInPlugin du 01), pour les mises à jour.
if ([IO.File]::ReadAllText((Join-Path $code '01 JarvisDSP.cs')) -notmatch 'BepInPlugin\("zikfreed\.dsp\.jarvis", "[^"]+", "(\d+\.\d+\.\d+)"\)') { throw 'Version introuvable dans 01 JarvisDSP.cs' }
$versionCs = Join-Path $prog 'VersionJarvis.cs'
[IO.File]::WriteAllText($versionCs, "static class VersionJarvis { public const string Voix = `"$($Matches[1])`"; }", (New-Object Text.UTF8Encoding $false))
$textesLauncher = Get-ChildItem (Join-Path $racine '06 Langues') -Directory | Where-Object { Test-Path (Join-Path $_.FullName 'Launcher.txt') } |
    ForEach-Object { "/resource:$(Join-Path $_.FullName 'Launcher.txt'),Launcher.$($_.Name).txt" }
# Langues qui n'ont que le mode d'emploi du launcher (ko, ru) : « 06 Langues\<code>\Mode d'emploi.txt ».
$textesLauncher += @(Get-ChildItem (Join-Path $racine '06 Langues') -Directory | Where-Object { (Test-Path (Join-Path $_.FullName "Mode d'emploi.txt")) -and -not (Test-Path (Join-Path $_.FullName 'Launcher.txt')) } |
    ForEach-Object { "/resource:$(Join-Path $_.FullName "Mode d'emploi.txt"),Aide.$($_.Name).txt" })
& $csc /nologo /target:winexe /optimize+ /codepage:65001 /utf8output "/out:$(Join-Path $prog 'Jarvis Launcher.exe')" `
    "/r:$fx\WPF\System.Speech.dll" /r:System.Windows.Forms.dll /r:System.Drawing.dll `
    "/r:$fx\System.Web.Extensions.dll" "/r:$fx\System.IO.Compression.dll" "/r:$fx\System.IO.Compression.FileSystem.dll" `
    $textesLauncher (Join-Path $code '04a Jarvis Launcher.cs') $versionCs
if ($LASTEXITCODE -ne 0) { throw 'Compilation du launcher échouée' }
# Édition Thunderstore (r2modman) : même launcher, sans installation ni mise à jour (ni aucun accès à Internet).
New-Item -ItemType Directory -Force (Join-Path $prog 'Thunderstore') | Out-Null
& $csc /nologo /target:winexe /optimize+ /codepage:65001 /utf8output /define:THUNDERSTORE "/out:$(Join-Path $prog 'Thunderstore\Jarvis Launcher.exe')" `
    "/r:$fx\WPF\System.Speech.dll" /r:System.Windows.Forms.dll /r:System.Drawing.dll `
    "/r:$fx\System.Web.Extensions.dll" "/r:$fx\System.IO.Compression.dll" "/r:$fx\System.IO.Compression.FileSystem.dll" `
    $textesLauncher (Join-Path $code '04a Jarvis Launcher.cs') $versionCs
if ($LASTEXITCODE -ne 0) { throw 'Compilation du launcher Thunderstore échouée' }
'OK : Jarvis Launcher.exe (Thunderstore)'
'OK : Jarvis Launcher.exe'
# Chaque commande doit avoir sa ligne dans le manuel ([manuel]), dans chaque langue : sinon on s'arrête.
$langues = Join-Path $racine '06 Langues'
foreach ($f in Get-ChildItem $langues -Directory | ForEach-Object { Join-Path $_.FullName 'Phrases.txt' } | Where-Object { Test-Path $_ }) {
    $section = ''; $cmd = @{}; $man = @{}
    foreach ($l in [IO.File]::ReadAllLines($f)) {
        if ($l -match '^\[(.+)\]') { $section = $Matches[1]; continue }
        if ($l -match '^([a-z_]+)\s*=') {
            if ($section -eq 'commandes') { $cmd[$Matches[1]] = 1 } elseif ($section -eq 'manuel') { $man[$Matches[1]] = 1 }
        }
    }
    $manque = @($cmd.Keys | Where-Object { -not $man.ContainsKey($_) })
    if ($manque.Count -gt 0) { throw "$f : commandes absentes du manuel : $($manque -join ', ')" }
}
'OK : toutes les commandes sont dans le manuel'
# Launcher : chaque langue a les mêmes textes que le français, et un mode d'emploi.
$clesLauncher = { param($f) @([IO.File]::ReadAllLines($f, [Text.Encoding]::UTF8) | Where-Object { $_ -match '^[a-z_]+ = ' } | ForEach-Object { ($_ -split ' = ', 2)[0] }) }
$modele = & $clesLauncher (Join-Path $racine '06 Langues\fr\Launcher.txt')
foreach ($f in Get-ChildItem (Join-Path $racine '06 Langues') -Recurse -Filter 'Launcher.txt') {
    $manque = @($modele | Where-Object { (& $clesLauncher $f.FullName) -notcontains $_ })
    if ($manque.Count -gt 0) { throw "$($f.Directory.Name)\Launcher.txt : textes manquants : $($manque -join ', ')" }
    if ([IO.File]::ReadAllText($f.FullName) -notmatch '\[mode_emploi\]\s*\S') { throw "$($f.Directory.Name)\Launcher.txt : mode d'emploi vide" }
    if ([IO.File]::ReadAllText($f.FullName) -notmatch '\[mode_emploi_r2modman\]\s*\S') { throw "$($f.Directory.Name)\Launcher.txt : mode d'emploi r2modman vide" }
    if ([IO.File]::ReadAllText($f.FullName) -notmatch '\[mode_emploi_cortex\]\s*\S') { throw "$($f.Directory.Name)\Launcher.txt : mode d'emploi Cortex vide" }
}
foreach ($f in Get-ChildItem (Join-Path $racine '06 Langues') -Recurse -Filter "Mode d'emploi.txt") {
    foreach ($s in 'mode_emploi', 'mode_emploi_r2modman', 'mode_emploi_cortex') { if ([IO.File]::ReadAllText($f.FullName) -notmatch "\[$s\]\s*\S") { throw "$($f.Directory.Name)\Mode d'emploi.txt : [$s] vide" } }
}
'OK : textes du launcher complets'

# Réponses du mod : les phrases T("...") du code, dans l'ordre. « fr\Réponses.txt » est le modèle (refait ici) ;
# les autres langues sont remises dans le même ordre : traductions gardées, nouvelles phrases ajoutées vides, anciennes rangées à la fin.
$bom = New-Object Text.UTF8Encoding $true
$sources = New-Object Collections.Generic.List[string]; $vues = @{}; $origine = @{}
foreach ($c in Get-ChildItem (Join-Path $code '*.cs') | Where-Object { $_.Name -match '^(01|2)' } | Sort-Object Name) {   # Jarvis (01) et Cortex (2x, JarvisApi.T)
    foreach ($m in [regex]::Matches([IO.File]::ReadAllText($c.FullName), '\bT\(\s*"((?:[^"\\]|\\.)*)"')) {
        $s = ($m.Groups[1].Value -replace '\\"', '"' -replace '\\\\', '\').Trim(' ')   # les espaces du bord restent dans le code
        if (-not $vues.ContainsKey($s)) { $vues[$s] = 1; $sources.Add($s); $origine[$s] = $c.Name }
    }
}
$total = 0
foreach ($d in Get-ChildItem $langues -Directory | Where-Object { Test-Path (Join-Path $_.FullName 'Phrases.txt') }) { # ko, ru : mode d'emploi du launcher seulement
    $code = $d.Name; $f = Join-Path $d.FullName 'Réponses.txt'
    $entete = New-Object Collections.Generic.List[string]; $trad = @{}
    if (Test-Path $f) {
        $src = $null; $debut = $true
        foreach ($l in [IO.File]::ReadAllLines($f)) {
            if ($debut -and $l.StartsWith('#')) { $entete.Add($l); continue }
            $debut = $false
            if ($l.Length -lt 3 -or $l[2] -ne ':' -or $l.StartsWith('#')) { continue }
            $t = $l.Substring(3).Trim(' ')
            if ($l.StartsWith('fr:')) { $src = $t } elseif ($src -ne $null) { $trad[$src] = $t; $src = $null }
        }
    }
    if ($entete.Count -eq 0) { $entete.Add("# Réponses du mod ($code). Une entrée : « fr: » la phrase du code, puis « ${code}: » sa traduction. {0}, {1}... = valeurs ; \n = retour à la ligne. Ligne vide = le français.") }
    $o = New-Object Collections.Generic.List[string]; $o.AddRange($entete); $fichierPrec = ''; $vides = 0
    foreach ($s in $sources) {
        if ($origine[$s] -ne $fichierPrec) { $fichierPrec = $origine[$s]; $o.Add(''); $o.Add("# ---- $fichierPrec") }
        $o.Add("fr: $s")
        if ($code -ne 'fr') { $t = if ($trad.ContainsKey($s)) { $trad[$s] } else { '' }; if ($t -eq '') { $vides++ }; $o.Add("${code}: $t") }
    }
    $vieilles = @($trad.Keys | Where-Object { -not $vues.ContainsKey($_) -and $trad[$_] -ne '' })
    if ($code -ne 'fr' -and $vieilles.Count -gt 0) { $o.Add(''); $o.Add('# ---- Plus utilisées (à effacer quand plus besoin)'); foreach ($s in $vieilles) { $o.Add("fr: $s"); $o.Add("${code}: $($trad[$s])") } }
    [IO.File]::WriteAllLines($f, $o, $bom)
    if ($code -ne 'fr') { "Réponses $code : $($sources.Count - $vides) / $($sources.Count) traduites" ; $total += $vides }
}
$global:ReponsesManquantes = $total

# La voix et le mod lisent les langues à côté d'eux : « Langues\<code>\ ».
$dest = Join-Path $prog 'Langues'
if (Test-Path $dest) { Remove-Item $dest -Recurse -Force }
Copy-Item $langues $dest -Recurse
Get-ChildItem $dest -Directory | Where-Object { -not (Test-Path (Join-Path $_.FullName 'Phrases.txt')) } | Remove-Item -Recurse -Force # ko, ru : seulement dans le launcher
Get-ChildItem $prog -Filter '06 Phrases *.txt' | Remove-Item
# Atelier : les données personnelles restent dans « Perso », à côté du dossier Jarvis. Sans lui : %APPDATA%\Jarvis DSP.
$perso = Join-Path (Split-Path $racine) 'Perso'
$lien = Join-Path $prog 'donnees.txt'
if (Test-Path $perso) { [IO.File]::WriteAllText($lien, (Resolve-Path $perso).Path, (New-Object Text.UTF8Encoding $false)) } elseif (Test-Path $lien) { Remove-Item $lien }
