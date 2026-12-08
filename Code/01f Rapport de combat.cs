// Rapport de combat : ennemis détruits et pertes depuis le début du combat.
// Lit les statistiques de destruction du jeu (écran Statistiques). Aucune écriture. Fil principal seulement.
using System;
using System.Collections.Generic;
using System.Linq;

namespace JarvisDSP
{
    static partial class Rapport
    {
        static Dictionary<int, long> depart;     // destructions par modèle au début du combat
        static GameData departPour;
        static string dernierRapport = "", derniersRestes = "";
        static bool combatAvant;
        static int secondes, palierPertes;       // alerte de pertes : à 25 vaisseaux perdus, puis à chaque doublement

        // Total de tout ce qui a été détruit, par modèle, sur toutes les étoiles et planètes.
        static Dictionary<int, long> Destructions()
        {
            Dictionary<int, long> d = new Dictionary<int, long>();
            KillStatistics k = GameMain.statistics.kill;
            foreach (AstroKillStat[] pool in new AstroKillStat[][] { k.starKillStatPool, k.factoryKillStatPool })
            {
                if (pool == null) continue;
                foreach (AstroKillStat a in pool)
                {
                    if (a == null || a.killStatPool == null) continue;
                    foreach (KillStat s in a.killStatPool)
                    {
                        if (s == null || s.total == null || s.total.Length == 0) continue;
                        long v;
                        d.TryGetValue(s.modelIndex, out v);
                        d[s.modelIndex] = v + s.total[s.total.Length - 1]; // dernier niveau = depuis toujours
                    }
                }
            }
            return d;
        }

        static void CommencerCombat()
        {
            depart = Destructions();
            departPour = GameMain.data;
            dernierRapport = "";
            secondes = 0;
            palierPertes = 25;
        }

        static long VaisseauxPerdus()
        {
            long n = 0;
            foreach (KeyValuePair<int, long> x in Destructions())
            {
                long avant;
                depart.TryGetValue(x.Key, out avant);
                if (x.Value <= avant) continue;
                ModelProto m = LDB.models.Select(x.Key);
                if (m != null && m.ObjectType == EObjectType.Craft) n += x.Value - avant;
            }
            return n;
        }

        // Toutes les 5 secondes suffisent : le calcul parcourt toutes les statistiques.
        static void SuivrePertes(Action<int, string, string> dire)
        {
            if (depart == null || ++secondes % 5 != 0) return;
            long n = VaisseauxPerdus();
            if (n < palierPertes) return;
            while (palierPertes <= n) palierPertes *= 2;
            dire(154, "", "vaisseaux=" + n);
        }

        static string Liste(List<KeyValuePair<string, long>> l)
        {
            string s = string.Join(", ", l.OrderByDescending(x => x.Value).Take(4).Select(x => x.Value + " " + x.Key).ToArray());
            return l.Count > 4 ? s + T(", et {0} autres", l.OrderByDescending(x => x.Value).Skip(4).Sum(x => x.Value)) : s;
        }

        // Vide si rien n'a été détruit. Court : les totaux seulement. Long : le détail de nos pertes.
        static string RapportCombat(bool detail)
        {
            if (depart == null || departPour != GameMain.data) return "";
            List<KeyValuePair<string, long>> ennemis = new List<KeyValuePair<string, long>>(), vaisseaux = new List<KeyValuePair<string, long>>(), batiments = new List<KeyValuePair<string, long>>();
            foreach (KeyValuePair<int, long> x in Destructions())
            {
                long avant;
                depart.TryGetValue(x.Key, out avant);
                if (x.Value <= avant) continue;
                ModelProto m = LDB.models.Select(x.Key);
                if (m == null) continue;
                KeyValuePair<string, long> l = new KeyValuePair<string, long>(m.displayName.Trim(), x.Value - avant);
                if (m.ObjectType == EObjectType.Enemy) ennemis.Add(l);
                else if (m.ObjectType == EObjectType.Craft) vaisseaux.Add(l);
                else if (m.ObjectType == EObjectType.None) batiments.Add(l);
            }
            batimentsPerdus = batiments.Count > 0;
            if (ennemis.Count + vaisseaux.Count + batiments.Count == 0) return "";
            if (!detail) return T("Ennemis détruits : {0}. Vaisseaux perdus : {1}", ennemis.Sum(x => x.Value), vaisseaux.Sum(x => x.Value)) + (batiments.Count == 0 ? "" : T(". Bâtiments perdus : {0}", batiments.Sum(x => x.Value)));
            return (vaisseaux.Count == 0 ? T("Aucun vaisseau perdu") : T("Vaisseaux perdus, {0} : {1}", vaisseaux.Sum(x => x.Value), Liste(vaisseaux)))
                 + (batiments.Count == 0 ? "" : T(". Bâtiments perdus, {0} : {1}", batiments.Sum(x => x.Value), Liste(batiments)))
                 + T(". Ennemis détruits : {0}", ennemis.Sum(x => x.Value));
        }
        static bool batimentsPerdus;

        // Appelé chaque seconde : repère le début et la fin du combat. Le rapport n'est pas répété s'il vient d'être dit.
        public static void SuivreCombat(bool combat, Action<int, string, string> dire)
        {
            if (departPour != null && departPour != GameMain.data) { combatAvant = false; depart = null; departPour = null; }
            if (combat && !combatAvant) CommencerCombat();
            if (!combat && combatAvant)
            {
                string r = RapportCombat(false), restes = Restes();
                // Une graine abattue ne mérite pas un rapport, sauf si on a perdu des bâtiments pendant ce temps.
                bool graine = DateTime.Now - chasse < TimeSpan.FromSeconds(60) && !batimentsPerdus;
                if (r != "" && r != dernierRapport && !graine) dire(150, "", r);
                dernierRapport = r;
                if (!graine && restes != "" && restes != derniersRestes) dire(155, "", restes);
                derniersRestes = restes;
            }
            if (combat) SuivrePertes(dire);
            combatAvant = combat;
        }

        static string RapportDemande()
        {
            string r = RapportCombat(true);
            return r == "" ? T("Rien n'a été détruit pendant ce combat") : r;
        }
    }
}
