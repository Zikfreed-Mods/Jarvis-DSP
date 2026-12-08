# Remplit « 06 Langues\en\Réponses.txt » et « \zh\Réponses.txt » avec « Outils\Traductions réponses.txt »
# (une ligne : français ||| anglais ||| chinois). À lancer après 02 Compiler.ps1, qui a mis les phrases du code dans l'ordre.
$ErrorActionPreference = 'Stop'
$atelier = $PSScriptRoot
$langues = Join-Path (Split-Path $atelier) '06 Langues'
$table = @{}
foreach ($l in [IO.File]::ReadAllLines((Join-Path $atelier 'Traductions réponses.txt'))) {
    if ($l.StartsWith('#') -or $l.Trim() -eq '') { continue }
    $p = $l -split ' \|\|\| '
    if ($p.Count -ne 3) { throw "Ligne mal formée : $l" }
    $table[$p[0].Trim(' ')] = @{ en = $p[1].Trim(' '); zh = $p[2].Trim(' ') }
}
$bom = New-Object Text.UTF8Encoding $true
$entetes = @{
    en = '# Mod replies in English. Translated with AI from French by a French speaker who does not speak English: corrections welcome (GitHub issues). One entry: "fr:" the sentence in the code, then "en:" its translation. {0}, {1}... = values; \n = new line. Empty line = French.'
    zh = '# 模组回复（简体中文）。由不会中文的法语使用者借助 AI 从法语翻译，欢迎指正（GitHub issues）。每条：“fr:” 为代码中的原句，下一行 “zh:” 为译文。{0}、{1}…… = 数值；\n = 换行。留空 = 使用法语。'
}
foreach ($code in 'en', 'zh') {
    $f = Join-Path $langues "$code\Réponses.txt"
    $sortie = New-Object Collections.Generic.List[string]
    $sortie.Add($entetes[$code])
    $source = $null; $manque = 0; $debut = $true
    foreach ($l in [IO.File]::ReadAllLines($f)) {
        if ($debut -and $l.StartsWith('#')) { continue }   # ancienne en-tête : remplacée
        $debut = $false
        if ($l.StartsWith('fr:')) { $source = $l.Substring(3).Trim(' '); $sortie.Add($l); continue }
        if ($l.StartsWith("${code}:") -and $source -ne $null) {
            if ($table.ContainsKey($source)) { $sortie.Add("${code}: " + $table[$source][$code]) } else { $sortie.Add($l); $manque++; Write-Host "Sans traduction : $source" }
            $source = $null; continue
        }
        $sortie.Add($l)
    }
    [IO.File]::WriteAllLines($f, $sortie, $bom)
    "$code : $manque sans traduction"
}
