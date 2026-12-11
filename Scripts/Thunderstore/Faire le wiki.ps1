# Wiki de Jarvis (Thunderstore, et copie lisible sur GitHub), quatre pages par langue.
# Sources : « Scripts\Thunderstore\Wiki\<code>\ » : 1 Démarrer, 2 Commandes (début), 3 Grands ordres, 4 Versions (écrits à la main)
# et Détails.txt (explications en plus du manuel ; « ! » en tête = à la place). La page 2 reçoit toutes les commandes de « 06 Langues\<code>\Phrases.txt »
# ([commandes] + [manuel]), rangées dans l'ordre d'une partie.
# Résultats (refaits de zéro à chaque fois, ignorés par Git) :
#   « Paquets\Wiki\Thunderstore\<code>\ » : une page du wiki Thunderstore par fichier, à coller ;
#   « Paquets\Wiki\GitHub\ » : le même wiki pour l'onglet Wiki du dépôt (Home, _Sidebar, pages « Langue-n-Titre », images) ;
#   « Paquets\Wiki\Aperçu\<code>.html » : pour relire sur le PC dans un navigateur, images comprises.
# Une langue de plus = un dossier de plus dans les sources : tout son wiki est refait.
$ErrorActionPreference = 'Stop'
$ici = Split-Path (Split-Path $PSScriptRoot)   # le dossier Jarvis
$sources = Join-Path $PSScriptRoot 'Wiki'
# Langues que la voix comprend dans la version publiée. Pour les autres, les phrases à dire sont les anglaises
# (le texte reste dans la langue de la page).
$voix = 'fr', 'en', 'zh', 'de', 'es', 'ja'
# Ordre des thèmes du [manuel] dans le wiki (numéros dans le manuel, à partir de 0) : parler, usine, vol, combat.
$ordre = 0, 3, 1, 2
$aussi = @{ fr = 'Aussi :'; en = 'Also:'; zh = '也可以说：'; de = 'Auch:'; es = 'También:'; ja = 'ほかに：'; ko = '또는:'; ru = 'Также:' }
$appels = @{ ja = 'ジャービス、'; zh = 'Jarvis，' }   # comment on l'appelle avant la phrase ; par défaut « Jarvis, »
# Bas de chaque page : date du jour où le wiki est refait (on le refait juste avant de le publier). Dates ISO : lisibles partout.
$miseAJour = @{ fr = 'Wiki mis à jour le'; en = 'Wiki updated on'; zh = '维基更新于'; de = 'Wiki aktualisiert am'; es = 'Wiki actualizada el'; ja = 'ウィキ更新日：'; ko = '위키 업데이트:'; ru = 'Вики обновлена' }
$aujourdhui = Get-Date -Format 'yyyy-MM-dd'
$utf8 = New-Object Text.UTF8Encoding $false
$langues = [ordered]@{ en = 'English'; fr = 'Français'; zh = '中文'; de = 'Deutsch'; es = 'Español'; ja = '日本語'; ko = '한국어'; ru = 'Русский' }
$racine = Join-Path $ici 'Paquets\Wiki'
if (Test-Path $racine) { Remove-Item $racine -Recurse -Force }
$github = Join-Path $racine 'GitHub'
New-Item -ItemType Directory -Force $github | Out-Null
$sommaire = [ordered]@{}   # langue -> pages GitHub, pour Home et _Sidebar
# Les captures vivent dans le wiki GitHub (dépôt à part) ; Thunderstore les affiche depuis là.
$urlImages = 'https://raw.githubusercontent.com/wiki/Zikfreed-Mods/Jarvis-DSP/images'
Copy-Item (Join-Path $sources 'images') (Join-Path $github 'images') -Recurse

function Lire-Phrases([string]$code) {
    $r = @{ Commandes = @{}; Themes = New-Object Collections.Generic.List[object] }
    $section = ''; $theme = $null
    # Langue que la voix ne connaît pas (ko, ru) : son [manuel] traduit vit dans « Wiki\<code>\Manuel.txt » ;
    # les phrases à dire sont alors les anglaises.
    $fichier = Join-Path $ici "06 Langues\$code\Phrases.txt"
    if (-not (Test-Path $fichier)) { $fichier = Join-Path $sources "$code\Manuel.txt" }
    foreach ($l in [IO.File]::ReadAllLines($fichier, [Text.Encoding]::UTF8)) {
        if ($l -match '^\[(.+)\]\s*$') { $section = $Matches[1]; continue }
        if ($l -notmatch '^([a-z_]+)\s*=\s*(.*)$') { continue }
        $k = $Matches[1]; $v = $Matches[2].Replace('{nom}', 'Jarvis')
        if ($section -eq 'commandes') {
            $p = $v -split '\|', 3
            if ($p.Count -eq 3) { $r.Commandes[$k] = @{ Chemin = $p[0].Trim(); Phrases = @($p[2].Split(';') | ForEach-Object { $_.Trim() } | Where-Object { $_ }) } }
        }
        elseif ($section -eq 'manuel') {
            if ($k -eq 'theme') { $theme = @{ Titre = $v; Lignes = New-Object Collections.Generic.List[object] }; $r.Themes.Add($theme) }
            elseif ($theme) { $theme.Lignes.Add(@{ Cle = $k; Valeur = $v }) }
        }
    }
    return $r
}
# Petit convertisseur Markdown -> HTML (seulement ce que le wiki utilise), pour l'aperçu sur le PC.
function Convert-Ligne([string]$s) {
    $s = $s.Replace('&', '&amp;').Replace('<', '&lt;').Replace('>', '&gt;')
    $s = [regex]::Replace($s, '!\[([^\]]*)\]\(([^)]+)\)', '<img alt="$1" src="$2">')
    $s = [regex]::Replace($s, '\[([^\]]+)\]\(([^)]+)\)', '<a href="$2">$1</a>')
    $s = [regex]::Replace($s, '`([^`]+)`', '<code>$1</code>')
    $s = [regex]::Replace($s, '\*\*(.+?)\*\*', '<strong>$1</strong>')
    return [regex]::Replace($s, '(?<![\w*])\*(?!\s)(.+?)(?<!\s)\*(?![\w*])', '<em>$1</em>')
}
function Convert-Markdown([string]$md) {
    $o = New-Object Text.StringBuilder; $bloc = ''   # '', 'p', 'ul', 'ol', 'q'
    $fermer = { if ($bloc -eq 'p') { [void]$o.Append('</p>') } elseif ($bloc -eq 'ul') { [void]$o.Append('</li></ul>') } elseif ($bloc -eq 'ol') { [void]$o.Append('</li></ol>') } elseif ($bloc -eq 'q') { [void]$o.Append('</blockquote>') } elseif ($bloc -eq 't') { [void]$o.Append('</table>') }; [void]$o.AppendLine() }
    foreach ($l in ($md -split "`r?`n")) {
        if ($l.Trim() -eq '') { if ($bloc) { & $fermer; $bloc = '' }; continue }
        if ($l -match '^(#{1,4}) (.*)$') { if ($bloc) { & $fermer; $bloc = '' }; $n = $Matches[1].Length; [void]$o.AppendLine("<h$n>$(Convert-Ligne $Matches[2])</h$n>"); continue }
        if ($l -match '^\|') {   # tableau : 1re ligne = titres, ligne de tirets ignorée
            if ($l -match '^\|[\s\-:|]+\|\s*$') { continue }
            $cases = $l.Trim().Trim('|').Split('|') | ForEach-Object { Convert-Ligne $_.Trim() }
            if ($bloc -ne 't') { if ($bloc) { & $fermer }; [void]$o.Append('<table><tr>' + (($cases | ForEach-Object { "<th>$_</th>" }) -join '') + '</tr>'); $bloc = 't' }
            else { [void]$o.Append('<tr>' + (($cases | ForEach-Object { "<td>$_</td>" }) -join '') + '</tr>') }
            continue
        }
        if ($l -match '^> ?(.*)$') { $t = $Matches[1]; if ($bloc -ne 'q') { if ($bloc) { & $fermer }; [void]$o.Append('<blockquote>'); $bloc = 'q' } elseif ($t -notmatch '^- ') { [void]$o.Append(' ') }; if ($t -match '^- (.*)$') { $t = '<br>• ' + (Convert-Ligne $Matches[1]) } else { $t = Convert-Ligne $t }; [void]$o.Append($t); continue }
        if ($l -match '^- (.*)$') { if ($bloc -eq 'ul') { [void]$o.Append('</li><li>') } else { if ($bloc) { & $fermer }; [void]$o.Append('<ul><li>'); $bloc = 'ul' }; [void]$o.Append((Convert-Ligne $Matches[1])); continue }
        if ($l -match '^\d+\. (.*)$') { if ($bloc -eq 'ol') { [void]$o.Append('</li><li>') } else { if ($bloc) { & $fermer }; [void]$o.Append('<ol><li>'); $bloc = 'ol' }; [void]$o.Append((Convert-Ligne $Matches[1])); continue }
        if ($bloc -and $l -match '^\s+(.*)$') { [void]$o.Append(' ' + (Convert-Ligne $Matches[1])); continue }   # suite d'une ligne
        if ($bloc -eq 'p') { [void]$o.Append(' ') } else { if ($bloc) { & $fermer }; [void]$o.Append('<p>'); $bloc = 'p' }
        [void]$o.Append((Convert-Ligne $l))
    }
    if ($bloc) { & $fermer }
    return $o.ToString()
}
$styleApercu = 'body{font:16px/1.5 Segoe UI,"Microsoft YaHei","Yu Gothic UI",sans-serif;max-width:980px;margin:0 auto;padding:16px 24px;background:#0d1117;color:#e6edf3}' +
    'a{color:#58a6ff}h1{border-bottom:1px solid #30363d;padding-bottom:6px;margin-top:48px}h2{border-bottom:1px solid #21262d;padding-bottom:4px}' +
    'img{max-width:100%;border:1px solid #30363d;border-radius:6px;margin:8px 0}code{background:#161b22;padding:1px 5px;border-radius:4px}' +
    'blockquote{border-left:4px solid #3d444d;margin:12px 0;padding:4px 14px;color:#9198a1}li{margin:3px 0}table{border-collapse:collapse;margin:12px 0}th,td{border:1px solid #30363d;padding:6px 10px;vertical-align:top}th{background:#161b22}nav{position:sticky;top:0;background:#0d1117;padding:8px 0;border-bottom:1px solid #30363d}'

function Lire-Details([string]$f) {
    $d = @{}
    if (Test-Path $f) { foreach ($l in [IO.File]::ReadAllLines($f, [Text.Encoding]::UTF8)) { if ($l -match '^([a-z_]+)\s*=\s*(.+)$') { $d[$Matches[1]] = $Matches[2].Trim() } } }
    return $d
}

$anglais = Lire-Phrases 'en'
$exemplesAnglais = @{}   # pour une langue que la voix ne comprend pas encore : l'exemple en italique suit la phrase anglaise
foreach ($t in $anglais.Themes) { foreach ($x in $t.Lignes) { $e = $x.Valeur -split '\|', 2; if ($e.Count -gt 1) { $exemplesAnglais[$x.Cle] = $e[1].Trim() } } }
foreach ($dossier in Get-ChildItem $sources -Directory | Where-Object { $_.Name -ne 'images' }) {
    $code = $dossier.Name
    $p = Lire-Phrases $code
    $dites = if ($voix -contains $code) { $p.Commandes } else { $anglais.Commandes }
    $appel = if (($voix -contains $code) -and $appels.ContainsKey($code)) { $appels[$code] } else { 'Jarvis, ' }
    $details = Lire-Details (Join-Path $dossier.FullName 'Détails.txt')
    $sortie = Join-Path $racine "Thunderstore\$code"
    New-Item -ItemType Directory -Force $sortie | Out-Null
    $langue = if ($langues.Contains($code)) { $langues[$code] } else { $code }
    $sommaire[$langue] = New-Object Collections.Generic.List[object]
    $n = 0; $html = New-Object Text.StringBuilder   # aperçu : les pages de la langue à la suite, avec les images
    foreach ($page in Get-ChildItem $dossier.FullName -Filter *.md | Sort-Object Name) {
        $texte = [IO.File]::ReadAllText($page.FullName, [Text.Encoding]::UTF8).TrimEnd()
        if ($page.Name.StartsWith('2 ')) {
            $o = New-Object Text.StringBuilder
            [void]$o.AppendLine($texte)
            foreach ($i in $ordre) {
                $t = $p.Themes[$i]
                [void]$o.AppendLine().AppendLine("## $($t.Titre)")
                $liste = $false
                foreach ($x in $t.Lignes) {
                    if ($x.Cle -eq 'note') { [void]$o.AppendLine().AppendLine("> $($x.Valeur)"); $liste = $false; continue }
                    if ($x.Cle -eq 'colonne') { [void]$o.AppendLine().AppendLine("### $($x.Valeur)").AppendLine(); $liste = $true; continue }
                    $c = $dites[$x.Cle]
                    if (-not $c) { continue }
                    if (-not $liste) { [void]$o.AppendLine(); $liste = $true }
                    $aide = $x.Valeur -split '\|', 2
                    $ex = if ($voix -notcontains $code -and $exemplesAnglais.ContainsKey($x.Cle)) { $exemplesAnglais[$x.Cle] } elseif ($aide.Count -gt 1) { $aide[1].Trim() } else { '…' }
                    $exemple = if ($c.Chemin.EndsWith('=')) { " *$ex*" } else { '' }
                    $nom = if ($x.Cle -eq 'oui' -or $x.Cle -eq 'non') { '' } else { $appel }   # « oui » / « non » : sans redire son nom
                    $ligne = "- **$nom$($c.Phrases[0])**$exemple"
                    $detail = $details[$x.Cle]
                    # « ! texte » dans Détails.txt remplace la ligne du manuel au lieu de la compléter
                    $quoi = if ($detail -and $detail.StartsWith('!')) { @($detail.Substring(1).Trim()) } else { @($aide[0].Trim(), $detail) | Where-Object { $_ } }
                    $espace = if ($code -eq 'zh' -or $code -eq 'ja') { '' } else { ' ' }   # pas d'espace entre deux phrases en chinois et en japonais
                    if ($quoi) { $ligne += ' — ' + ($quoi -join $espace) }
                    $autres = @($c.Phrases | Select-Object -Skip 1 -First 4)   # 4 au plus : le manuel du jeu les a toutes
                    if ($autres.Count) { $ligne += " *$($aussi[$code])$espace$($autres -join ' · ')*" }
                    [void]$o.AppendLine($ligne)
                }
            }
            $texte = $o.ToString().TrimEnd()
        }
        # Captures : « {images}/launcher-{langue}.png », dans la langue de la page (photos de la version en cours, 6 langues).
        $texte += "`n`n---`n*$($miseAJour[$code]) $aujourdhui*"
        $imageLangue = if (Test-Path (Join-Path $sources "images\launcher-$code.png")) { $code } else { 'en' }   # pas de capture dans cette langue : les anglaises
        $texte = $texte.Replace('{langue}', $imageLangue)
        [void]$html.AppendLine((Convert-Markdown $texte.Replace('{images}', '../GitHub/images')))
        $texte = $texte.Replace('{images}', $urlImages)
        [IO.File]::WriteAllText((Join-Path $sortie $page.Name), $texte + "`n", $utf8)
        # GitHub : un nom de page unique par langue, sans espace (« Français-1-Démarrer »)
        $nomGithub = "$langue-" + ($page.BaseName -replace '\s+', '-')
        [IO.File]::WriteAllText((Join-Path $github "$nomGithub.md"), $texte + "`n", $utf8)
        $sommaire[$langue].Add(@{ Page = $nomGithub; Titre = $page.BaseName })
        $n++
    }
    $dossierApercu = Join-Path $racine 'Aperçu'
    New-Item -ItemType Directory -Force $dossierApercu | Out-Null
    # Images glissées dans la page (data:) : l'aperçu s'ouvre seul, partout
    $corps = [regex]::Replace($html.ToString(), 'src="\.\./GitHub/images/([^"]+)"', {
        param($m) $f = Join-Path $sources "images\$($m.Groups[1].Value)"
        if (Test-Path $f) { 'src="data:image/png;base64,' + [Convert]::ToBase64String([IO.File]::ReadAllBytes($f)) + '"' } else { $m.Value } })
    $html = New-Object Text.StringBuilder; [void]$html.Append($corps)
    $haut = '<nav>' + (($langues.Keys | ForEach-Object { "<a href=""$_.html"">$($langues[$_])</a>" }) -join ' · ') + '</nav>'
    [IO.File]::WriteAllText((Join-Path $dossierApercu "$code.html"), "<!DOCTYPE html><html lang=$code><head><meta charset=utf-8><title>Jarvis wiki · $langue</title><style>$styleApercu</style></head><body>$haut`n$($html.ToString())</body></html>", $utf8)
    "$code : $n pages -> $sortie"
}

# Accueil et menu du wiki GitHub, dans l'ordre des langues ci-dessus
$ordreLangues = @($langues.Values | Where-Object { $sommaire.Contains($_) }) + @($sommaire.Keys | Where-Object { $langues.Values -notcontains $_ })
$menu = New-Object Text.StringBuilder
$accueil = New-Object Text.StringBuilder
[void]$accueil.AppendLine('# Jarvis — wiki').AppendLine()
[void]$accueil.AppendLine('Voice assistant for Dyson Sphere Program. Choose your language · Choisis ta langue · 选择语言 · Sprache wählen · Elige tu idioma · 言語を選択 · 언어 선택 · Выбери язык').AppendLine()
foreach ($l in $ordreLangues) {
    [void]$menu.AppendLine("**$l**").AppendLine()
    $liens = foreach ($p in $sommaire[$l]) { "[$($p.Titre)]($($p.Page))" }
    foreach ($lien in $liens) { [void]$menu.AppendLine("- $lien") }
    [void]$menu.AppendLine()
    [void]$accueil.AppendLine("- **$l** : " + ($liens -join ' · '))
}
[void]$accueil.AppendLine().AppendLine('Mod: [Thunderstore](https://thunderstore.io/c/dyson-sphere-program/p/Zikfreed/Jarvis_Voice_DSP/) · [Releases](https://github.com/Zikfreed-Mods/Jarvis-DSP/releases)')
[IO.File]::WriteAllText((Join-Path $github 'Home.md'), $accueil.ToString(), $utf8)
[IO.File]::WriteAllText((Join-Path $github '_Sidebar.md'), $menu.ToString(), $utf8)
"GitHub : $(@(Get-ChildItem $github -Filter *.md).Count) fichiers -> $github"
