// « Rebouche les trous » : comble d'un coup les trous des bases de la Nuée rasées, sur la planète où l'on est.
// ÉCRIT dans la partie : seulement sur ordre vocal du joueur, après sa réponse « oui ».
// Même geste que le bouton du jeu au-dessus d'un trou : il coûte des fondations et du sable, pris dans l'inventaire.
// Les trous qui portent une centrale géothermique sont laissés. Fil principal seulement.
using System;
using System.Collections.Generic;

namespace JarvisDSP
{
    static partial class Rapport
    {
        const int Fondation = 1131;

        static List<int> TrousOuverts(PlanetFactory f)
        {
            List<int> l = new List<int>();
            if (f == null || f.enemySystem == null) return l;
            HashSet<int> geothermie = new HashSet<int>();
            PowerSystem ps = f.powerSystem;
            for (int i = 1; ps != null && i < ps.genCursor; i++)
                if (ps.genPool[i].id == i && ps.genPool[i].geothermal && ps.genPool[i].baseRuinId > 0) geothermie.Add(ps.genPool[i].baseRuinId);
            for (int i = 1; i < f.enemySystem.bases.cursor; i++)
            {
                DFGBaseComponent x = f.enemySystem.bases.buffer[i];
                if (x == null || x.id != i || x.ruinId <= 0 || geothermie.Contains(x.ruinId) || !BaseRasee(f, x)) continue;
                if (x.ruinId < f.ruinCursor && f.ruinPool[x.ruinId].id == x.ruinId) l.Add(x.ruinId);
            }
            return l;
        }

        static long Fondations(Player j) { return j.package.GetItemCount(Fondation) + (j.inhandItemId == Fondation ? j.inhandItemCount : 0); }

        // Étape 1 : compter et demander.
        static string Reboucher()
        {
            PlanetData p = GameMain.localPlanet;
            Player j = GameMain.mainPlayer;
            if (p == null || p.factory == null || j == null || j.sailing)
                return T("Pose-toi sur la planète d'abord.");
            List<int> trous = TrousOuverts(p.factory);
            if (trous.Count == 0) return T("Aucun trou à reboucher sur {0}.", p.displayName);
            propositionPour = GameMain.data;
            propositionFin = DateTime.Now.AddSeconds(40);
            proposition = delegate { return ReboucherMaintenant(p); };
            return (trous.Count > 1 ? T("{0} trous sur {1}.", trous.Count, p.displayName) : T("{0} trou sur {1}.", trous.Count, p.displayName))
                 + T(" Tu as {0} fondations et {1} de sable. Je rebouche ?", N(Fondations(j)), N(j.sandCount));
        }

        // Étape 2 : après « oui ». S'arrête au premier trou que le jeu refuse (fondations ou sable insuffisants).
        static string ReboucherMaintenant(PlanetData p)
        {
            Player j = GameMain.mainPlayer;
            if (GameMain.localPlanet != p || p.factory == null || j.sailing) return T("Tu as quitté la planète. Rien n'est rebouché.");
            BuildTool_Reform outil = j.controller.actionBuild.reformTool;
            if (outil == null || outil.factory != p.factory) return T("L'outil de terrassement du jeu n'est pas prêt. Rien n'est rebouché.");
            List<int> trous = TrousOuverts(p.factory);
            long f0 = Fondations(j), s0 = j.sandCount;
            int faits = 0;
            foreach (int r in trous)
            {
                if (!outil.RemoveBasePit(r)) break;
                faits++;
            }
            long fondations = f0 - Fondations(j), sable = s0 - j.sandCount;
            string cout = T(" Coût : {0} fondations et {1} de sable.", N(fondations), N(sable));
            if (faits == trous.Count) return (faits > 1 ? T("{0} trous rebouchés.", faits) : T("Trou rebouché.")) + cout;
            return T("{0} trous rebouchés sur {1}. Il manque des fondations ou du sable.", faits, trous.Count) + cout;
        }
    }
}
