// Jarvis : où en est le joueur. Première chose à lire en arrivant dans une partie : toutes ses recherches.
// /recherches : stade de la partie (surtout : avant ou après les cubes blancs), matrices débloquées, recherches faites,
// améliorations (niveau atteint, y compris celles à l'infini), recherches en cours et suivantes possibles.
// Fil principal seulement. Lecture seule.
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace JarvisDSP
{
    static class Recherches
    {
        // Matrices, de la première à la dernière : bleue, rouge, jaune, violette, verte, blanche.
        static readonly int[] Matrices = { 6001, 6002, 6003, 6004, 6005, 6006 };
        static readonly string[] Couleurs = { "bleue", "rouge", "jaune", "violette", "verte", "blanche" };
        internal const int CubeBlanc = 6006;

        static string N(double v) { return JarvisDSP.JarvisApi.Nombre(v); }

        // Nombre de matrices débloquées (0 à 6), dans l'ordre du jeu.
        internal static int Matrice()
        {
            GameHistoryData h = GameMain.history;
            if (h == null) return 0;
            int n = 0;
            for (int i = 0; i < Matrices.Length; i++) if (h.ItemUnlocked(Matrices[i])) n = i + 1;
            return n;
        }

        internal static bool ApresCubesBlancs() { return GameMain.history != null && GameMain.history.ItemUnlocked(CubeBlanc); }

        // Le stade en mots : ce qui conditionne le plus de choses.
        internal static string Stade()
        {
            int m = Matrice();
            if (m == 6) return "APRÈS les cubes blancs (fin de partie : tout est possible)";
            if (m >= 4) return "milieu de partie, AVANT les cubes blancs (matrice " + Couleurs[m - 1] + ")";
            if (m >= 1) return "début de partie (matrice " + Couleurs[m - 1] + ")";
            return "tout début de partie (aucune matrice)";
        }

        // Niveau atteint d'une recherche (marche aussi pour celles à l'infini).
        static int Atteint(TechProto t, TechState s)
        {
            return s.unlocked ? s.maxLevel : s.curLevel - 1;
        }

        internal static string Decrire()
        {
            if (!JarvisDSP.JarvisApi.EnPartie()) return "Aucune partie en cours.";
            GameHistoryData h = GameMain.history;
            if (h == null || h.techStates == null) return "Recherches illisibles.";
            StringBuilder b = new StringBuilder("RECHERCHES : stade = " + Stade() + "\n");

            b.Append("MATRICES : ");
            for (int i = 0; i < Matrices.Length; i++)
                b.Append(i > 0 ? ", " : "").Append(Couleurs[i]).Append(h.ItemUnlocked(Matrices[i]) ? " oui" : " non");
            b.Append('\n');

            // Arbre principal (numéros < 2000) : faites, par matrice la plus chère demandée.
            List<TechProto> principales = new List<TechProto>(), ameliorations = new List<TechProto>();
            foreach (TechProto t in LDB.techs.dataArray)
            {
                if (t == null || !t.Published || t.IsHiddenTech || t.IsObsolete || !h.techStates.ContainsKey(t.ID)) continue;
                if (t.ID < 2000) principales.Add(t); else ameliorations.Add(t);
            }
            int faites = principales.Count(t => h.techStates[t.ID].unlocked);
            b.Append("ARBRE PRINCIPAL : ").Append(faites).Append(" recherches faites sur ").Append(principales.Count).Append('\n');
            for (int i = 0; i < Matrices.Length; i++)
            {
                int m = Matrices[i];
                List<TechProto> l = principales.Where(t => t.Items != null && t.Items.Length > 0 && t.Items.Max() == m).ToList();
                if (l.Count > 0) b.Append("- avec matrice ").Append(Couleurs[i]).Append(" : ").Append(l.Count(t => h.techStates[t.ID].unlocked)).Append('/').Append(l.Count).Append('\n');
            }

            // En cours.
            if (h.techQueue != null && h.techQueue.Any(x => x > 0))
            {
                b.Append("EN COURS : ");
                bool premier = true;
                foreach (int id in h.techQueue.Where(x => x > 0))
                {
                    TechProto t = LDB.techs.Select(id);
                    TechState s;
                    if (t == null || !h.techStates.TryGetValue(id, out s)) continue;
                    b.Append(premier ? "" : ", ").Append(t.name).Append(t.MaxLevel > t.Level ? " niveau " + s.curLevel : "");
                    if (premier && s.hashNeeded > 0) b.Append(" (").Append((int)(100.0 * s.hashUploaded / s.hashNeeded)).Append(" %)");
                    premier = false;
                }
                b.Append('\n');
            }

            // Suivantes possibles : pas faites, tous les prérequis faits.
            List<TechProto> suivantes = principales.Where(t => !h.techStates[t.ID].unlocked && (t.PreTechs == null || t.PreTechs.All(p => h.TechUnlocked(p)))).ToList();
            if (suivantes.Count > 0)
                b.Append("SUIVANTES POSSIBLES (").Append(suivantes.Count).Append(") : ").Append(string.Join(", ", suivantes.Take(15).Select(t => t.name).ToArray())).Append(suivantes.Count > 15 ? "…" : "").Append('\n');

            // Améliorations : niveau atteint par famille (même nom), y compris celles à l'infini.
            b.Append("AMÉLIORATIONS (niveau atteint) :\n");
            foreach (IGrouping<string, TechProto> g in ameliorations.GroupBy(t => t.name).OrderBy(g => g.Min(t => t.ID)))
            {
                int niveau = 0, max = 0;
                bool infini = false;
                foreach (TechProto t in g)
                {
                    TechState s = h.techStates[t.ID];
                    niveau = System.Math.Max(niveau, System.Math.Max(t.Level - 1, Atteint(t, s)));
                    max = System.Math.Max(max, t.MaxLevel);
                    if (t.MaxLevel > 1000) infini = true;
                }
                b.Append("- ").Append(g.Key).Append(" : ").Append(niveau).Append(infini ? " (à l'infini)" : " / " + max).Append('\n');
            }

            // Ce que le chantier en tire tout de suite.
            b.Append("POUR LE CHANTIER : vaisseaux qui distordent ").Append(h.logisticShipWarpDrive ? "oui" : "non")
             .Append(", charge d'un vaisseau ").Append(N(h.logisticShipCarries)).Append(", d'un drone ").Append(N(h.logisticDroneCarries))
             .Append(", stockage en plus des stations ").Append(N(h.remoteStationExtraStorage)).Append(" (interstellaire) / ").Append(N(h.localStationExtraStorage)).Append(" (planétaire)")
             .Append(", fondations ").Append(h.foundationUnlocked ? "oui" : "non").Append('\n');
            return b.ToString();
        }
    }
}
