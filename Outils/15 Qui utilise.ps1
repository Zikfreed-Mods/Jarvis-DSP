# Cherche dans le code du jeu (Assembly-CSharp.dll) les méthodes qui utilisent un champ ou une méthode donnés.
# Exemple : & '.\15 Qui utilise.ps1' -cibles 'PowerGeneratorComponent.baseRuinId','EnemyDFGroundSystem.RemoveBase'
# Sert à comprendre ce que fait le jeu avant d'écrire du code qui agit sur la partie (ex. : quand le jeu retire une base
# rasée de la liste, 7/12). Lecture seule. Un StackOverflow à la toute fin est normal (types du jeu que .NET ne sait pas charger).
param([string[]]$cibles, [string]$jeu = '')
if ($jeu -eq '') { $jeu = Join-Path ${env:ProgramFiles(x86)} 'Steam\steamapps\common\Dyson Sphere Program\DSPGAME_Data\Managed' }
[AppDomain]::CurrentDomain.add_AssemblyResolve({ param($s, $e) $n = $e.Name.Split(',')[0]; $p = Join-Path $jeu "$n.dll"; if (Test-Path $p) { [Reflection.Assembly]::LoadFrom($p) } else { $null } })
$asm = [Reflection.Assembly]::LoadFrom("$jeu\Assembly-CSharp.dll")
$mod = $asm.ManifestModule
$bf = [Reflection.BindingFlags]'Public,NonPublic,Instance,Static,DeclaredOnly'
$types = try { $asm.GetTypes() } catch { $_.Exception.InnerException.Types | Where-Object { $_ } }
foreach ($t in $types) {
    foreach ($meth in @($t.GetMethods($bf)) + @($t.GetConstructors($bf))) {
        $body = try { $meth.GetMethodBody() } catch { $null }
        if (-not $body) { continue }
        $il = $body.GetILAsByteArray()
        for ($i = 0; $i -lt $il.Length - 4; $i++) {
            $op = $il[$i]
            # ldfld, ldflda, stfld, call, callvirt
            if ($op -eq 0x7B -or $op -eq 0x7C -or $op -eq 0x7D -or $op -eq 0x28 -or $op -eq 0x6F) {
                $tok = [BitConverter]::ToInt32($il, $i + 1)
                $k = $tok -shr 24
                if ($k -ne 4 -and $k -ne 6 -and $k -ne 10) { continue }
                $nom = try { $r = $mod.ResolveMember($tok); "$($r.DeclaringType.Name).$($r.Name)" } catch { $null }
                if ($nom -and ($cibles -contains $nom)) { "$($t.FullName).$($meth.Name) -> $nom"; break }
            }
        }
    }
}
