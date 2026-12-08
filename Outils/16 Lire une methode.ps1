# Montre, dans l'ordre, les champs lus ou écrits (SET) et les méthodes appelées par une méthode du jeu.
# Exemple : & '.\16 Lire une methode.ps1' BuildTool_Click CreatePrebuilds
# Assez pour suivre ce que fait le jeu sans décompilateur. Lecture seule.
param([string]$type, [string]$methode, [string]$jeu = '')
if ($jeu -eq '') { $jeu = Join-Path ${env:ProgramFiles(x86)} 'Steam\steamapps\common\Dyson Sphere Program\DSPGAME_Data\Managed' }
[AppDomain]::CurrentDomain.add_AssemblyResolve({ param($s, $e) $n = $e.Name.Split(',')[0]; $p = Join-Path $jeu "$n.dll"; if (Test-Path $p) { [Reflection.Assembly]::LoadFrom($p) } else { $null } })
$asm = [Reflection.Assembly]::LoadFrom("$jeu\Assembly-CSharp.dll")
$mod = $asm.ManifestModule
$bf = [Reflection.BindingFlags]'Public,NonPublic,Instance,Static,DeclaredOnly'
$t = $asm.GetType($type)
foreach ($meth in $t.GetMethods($bf) | Where-Object { $_.Name -eq $methode }) {
    "== $($meth.ToString())"
    $il = $meth.GetMethodBody().GetILAsByteArray()
    for ($i = 0; $i -lt $il.Length - 4; $i++) {
        $op = $il[$i]
        # ldfld, ldflda, stfld, ldsfld, stsfld, call, callvirt, newobj
        if ($op -in 0x7B, 0x7C, 0x7D, 0x7E, 0x80, 0x28, 0x6F, 0x73) {
            $tok = [BitConverter]::ToInt32($il, $i + 1)
            $k = $tok -shr 24
            if ($k -ne 4 -and $k -ne 6 -and $k -ne 10) { continue }
            $nom = try { $r = $mod.ResolveMember($tok); "$($r.DeclaringType.Name).$($r.Name)" } catch { $null }
            if ($nom) { "{0:X4} {1}{2}" -f $i, $(if ($op -eq 0x7D -or $op -eq 0x80) { 'SET ' } else { '' }), $nom; $i += 4 }
        }
    }
}
