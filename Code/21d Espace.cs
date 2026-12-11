// Jarvis Cortex : /espace = les objets spéciaux de l'espace (demande de Zikfreed, 10/12, partie de test).
// Le jeu crée dans chaque galaxie des messages cosmiques, un communicateur de la Nuée des ombres et environ 500 « doodads »
// (DoodadManager, dans GameMain.gameScenario). Par défaut : seulement ce que le joueur a déjà détecté ou trouvé (pas de triche).
// spoil=1 : TOUT, y compris ce qui n'est pas trouvé = outil de développement, sans ligne dans /aide, jamais proposé aux joueurs.
// Lecture seule, fil principal.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using JarvisDSP;

namespace JarvisCortex
{
    static class Espace
    {
        const int Detecte = 3500000, Trouve = 3520000; // FeatureID.DETECTED_COSMIC_MESSAGE, FOUNDED_COSMIC_MESSAGE (+ n° du message)
        const double AnneeLumiere = 2400000.0;

        static string Distance(VectorLF3 a, VectorLF3 b)
        {
            double d = (a - b).magnitude;
            return d >= AnneeLumiere * 0.1 ? (d / AnneeLumiere).ToString("0.0") + " al" : (d / 40000.0).ToString("0.0") + " UA";
        }

        // Étoile la plus proche : le jeu ne note « nearStar » que pour les objets près d'une étoile (les autres sont dans le vide).
        static string Etoile(DoodadData x)
        {
            if (x.nearStar != null) return x.nearStar.displayName;
            StarData meilleure = null; double d = double.MaxValue;
            foreach (StarData s in GameMain.galaxy.stars)
            {
                if (s == null) continue;
                double v = (s.uPosition - x.uPosition).magnitude;
                if (v < d) { d = v; meilleure = s; }
            }
            return meilleure == null ? "?" : JarvisApi.T("dans le vide, à {0} de {1}", (d / AnneeLumiere).ToString("0.0") + " al", meilleure.displayName);
        }

        // cap= : pose le repère du jeu sur un objet de l'espace (le jeu le sait : PlayerNavigation.indicatorDoodadObjId,
        // comme le bouton de la carte des étoiles). Ordre du joueur seulement ; jamais de pilotage. Un objet pas encore détecté
        // ou trouvé demande spoil=1 (outil de développement, partie de test de Zikfreed, 10/12).
        // cible : numéro d'un message cosmique, « communicateur », ou un type d'épave (station, cargo, monolithe, meteorite) = la plus proche.
        // Ce que donne l'objet quand on clique « Obtenir l'objet » : des décorations (Player.vegetableCollection), puis un délai.
        static string Deco(DoodadProto p)
        {
            if (p == null || p.DecorationVegeIds == null || p.DecorationVegeIds.Length == 0) return "";
            List<string> l = new List<string>();
            for (int i = 0; i < p.DecorationVegeIds.Length; i++)
            {
                VegeProto v = LDB.veges.Select(p.DecorationVegeIds[i]);
                int n = p.DecorationCounts != null && i < p.DecorationCounts.Length ? p.DecorationCounts[i] : 1;
                l.Add(n + " × " + (v != null && !string.IsNullOrEmpty(v.name) ? v.name : "#" + p.DecorationVegeIds[i]));
            }
            return " ; " + JarvisApi.T("donne {0}, délai {1}", string.Join(", ", l.ToArray()), (p.DecorationCoolDown / 216000.0).ToString("0.#") + " h");
        }

        static string SansAccents(string s)
        {
            string d = s.ToLowerInvariant().Normalize(NormalizationForm.FormD);
            StringBuilder b = new StringBuilder();
            foreach (char ch in d) if (System.Globalization.CharUnicodeInfo.GetUnicodeCategory(ch) != System.Globalization.UnicodeCategory.NonSpacingMark) b.Append(ch);
            return b.ToString();
        }

        internal static string Cap(string cible, bool spoil)
        {
            if (!JarvisApi.EnPartie()) return "ESPACE\n" + JarvisApi.T("Aucune partie en cours.");
            if (!Rapport.RepereAutorise) return "ESPACE\n" + JarvisApi.T("Le repère est désactivé dans les réglages.");
            DoodadManager dm = GameMain.gameScenario == null ? null : GameMain.gameScenario.doodadManager;
            Player j = GameMain.mainPlayer;
            GameHistoryData h = GameMain.history;
            if (dm == null || j == null || h == null || j.navigation == null) return "ESPACE\n" + JarvisApi.T("Rien à lire pour l'instant.");
            VectorLF3 moi = j.uPosition;
            string c = cible.Trim().ToLowerInvariant();
            DoodadData x = null;
            string nom = "";
            int n;
            if (int.TryParse(c, out n))
            {
                x = (dm.messages ?? new DoodadData[0]).FirstOrDefault(m => m != null && m.cosmicMsgProtoId == n);
                if (x != null && !spoil && !h.HasFeatureKey(Trouve + n) && !h.HasFeatureKey(Detecte + n)) return "ESPACE\n" + JarvisApi.T("Ce message n'est pas encore détecté.");
                nom = JarvisApi.T("Message n° {0}", n);
            }
            else if (c.StartsWith("comm"))
            {
                if (!spoil) return "ESPACE\n" + JarvisApi.T("Ce message n'est pas encore détecté.");
                x = dm.dfCommunicator;
                nom = JarvisApi.T("Communicateur de la Nuée des ombres");
            }
            else
            {
                if (!spoil) return "ESPACE\n" + JarvisApi.T("Ce message n'est pas encore détecté.");
                // Le type se cherche dans le nom du jeu, sans accents (« meteorite » trouve « Météorite extraterrestre »).
                string cle = SansAccents(c);
                if (cle.Length > 5) cle = cle.Substring(0, 5);
                foreach (DoodadData d in (dm.doodads ?? new DoodadData[0]).Where(d => d != null && d.protoId > 0).OrderBy(d => (d.uPosition - moi).magnitude))
                {
                    DoodadProto p = LDB.doodads.Select(d.protoId);
                    if (p == null || !SansAccents(p.name ?? "").Contains(cle)) continue;
                    x = d; nom = p.name; break;
                }
            }
            if (x == null) return "ESPACE\n" + JarvisApi.T("Objet introuvable : {0}", cible);
            j.navigation.indicatorDoodadObjId = x.objId;
            return "ESPACE\n" + JarvisApi.T("Repère posé sur {0} : {1}, à {2}. C'est toi qui voles.", nom, Etoile(x), Distance(x.uPosition, moi));
        }

        // recolter=1&spoil=1 : OUTIL DE DÉVELOPPEMENT (Zikfreed, 10/12, partie de test) : « Obtenir l'objet » sur tous les objets de
        // l'espace à la fois, sans y aller (DoodadManager.TryCollectDecoration(d, ignoreDistance: true)), pour voir ce que chacun donne.
        // Triche : jamais proposé aux joueurs, jamais dans /aide ni le wiki. Le délai du jeu (≈ 2 h) reste appliqué à chaque objet.
        internal static string Recolter(bool spoil)
        {
            if (!spoil) return "ESPACE\n" + JarvisApi.T("Ce message n'est pas encore détecté.");
            if (!JarvisApi.EnPartie()) return "ESPACE\n" + JarvisApi.T("Aucune partie en cours.");
            DoodadManager dm = GameMain.gameScenario == null ? null : GameMain.gameScenario.doodadManager;
            if (dm == null) return "ESPACE\n" + JarvisApi.T("Rien à lire pour l'instant.");
            List<DoodadData> tous = new List<DoodadData>();
            if (dm.messages != null) tous.AddRange(dm.messages.Where(x => x != null && x.protoId > 0));
            if (dm.dfCommunicator != null) tous.Add(dm.dfCommunicator);
            if (dm.doodads != null) tous.AddRange(dm.doodads.Where(x => x != null && x.protoId > 0));
            Dictionary<string, int[]> parType = new Dictionary<string, int[]>(); // nom -> { récoltés, en attente du délai, sans rien }
            foreach (DoodadData d in tous)
            {
                DoodadProto p = LDB.doodads.Select(d.protoId);
                string nom = (p != null && !string.IsNullOrEmpty(p.name) ? p.name : "#" + d.protoId) + Deco(p);
                int[] c;
                if (!parType.TryGetValue(nom, out c)) parType[nom] = c = new int[3];
                if (!dm.HasDecorationConfig(d)) c[2]++;
                else if (dm.GetDecorationCooldownRemainingTicks(d) > 0) c[1]++;
                else if (dm.TryCollectDecoration(d, true)) c[0]++;
                else c[2]++;
            }
            StringBuilder b = new StringBuilder("ESPACE (recolter=1 : outil de développement)\n");
            b.Append(JarvisApi.T("Par sorte d'objet : récoltés, en attente du délai, rien à prendre.")).Append('\n');
            foreach (KeyValuePair<string, int[]> x in parType.OrderByDescending(x => x.Value[0]))
                b.Append("  - ").Append(x.Key).Append(" : ").Append(x.Value[0]).Append(", ").Append(x.Value[1]).Append(", ").Append(x.Value[2]).Append('\n');
            return b.ToString();
        }

        internal static string Lire(bool spoil)
        {
            if (!JarvisApi.EnPartie()) return "ESPACE\n" + JarvisApi.T("Aucune partie en cours.");
            DoodadManager dm = GameMain.gameScenario == null ? null : GameMain.gameScenario.doodadManager;
            Player j = GameMain.mainPlayer;
            GameHistoryData h = GameMain.history;
            if (dm == null || j == null || h == null) return "ESPACE\n" + JarvisApi.T("Rien à lire pour l'instant.");
            VectorLF3 moi = j.uPosition;
            StringBuilder b = new StringBuilder("ESPACE" + (spoil ? " (spoil=1 : outil de développement, montre aussi ce qui n'est pas trouvé)" : "") + "\n");

            // Messages cosmiques.
            List<DoodadData> m = (dm.messages ?? new DoodadData[0]).Where(x => x != null && x.cosmicMsgProtoId > 0).ToList();
            int trouves = m.Count(x => h.HasFeatureKey(Trouve + x.cosmicMsgProtoId));
            int detectes = m.Count(x => h.HasFeatureKey(Detecte + x.cosmicMsgProtoId));
            b.Append(JarvisApi.T("Messages cosmiques : {0} dans la galaxie, {1} détectés, {2} trouvés.", m.Count, detectes, trouves)).Append('\n');
            foreach (DoodadData x in m.OrderBy(x => (x.uPosition - moi).magnitude))
            {
                bool t = h.HasFeatureKey(Trouve + x.cosmicMsgProtoId), d = h.HasFeatureKey(Detecte + x.cosmicMsgProtoId);
                if (!spoil && !t && !d) continue;
                // Le jeu ne nomme ses messages qu'en interne (« 坐标99 » = « coordonnées 99 », jamais traduit) : on donne le numéro.
                DoodadProto dp = LDB.doodads.Select(x.protoId);
                b.Append("  - ").Append(JarvisApi.T("Message n° {0}", x.cosmicMsgProtoId))
                 .Append(dp != null && !string.IsNullOrEmpty(dp.name) ? " (" + dp.name + ")" : "")
                 .Append(" : ").Append(Etoile(x))
                 .Append(", ").Append(Distance(x.uPosition, moi))
                 .Append(t ? ", trouvé" : d ? ", détecté" : ", pas trouvé").Append(Deco(dp)).Append('\n');
            }

            // Le reste : seulement en spoil (le joueur ne les connaît qu'en les croisant).
            if (!spoil) return b.ToString();
            if (dm.dfCommunicator != null)
                b.Append(JarvisApi.T("Communicateur de la Nuée des ombres : près de {0}, à {1}.",
                    Etoile(dm.dfCommunicator), Distance(dm.dfCommunicator.uPosition, moi))).Append('\n');
            List<DoodadData> o = (dm.doodads ?? new DoodadData[0]).Where(x => x != null && x.protoId > 0).ToList();
            b.Append(JarvisApi.T("Autres objets de l'espace (doodads) : {0}.", o.Count)).Append('\n');
            foreach (IGrouping<int, DoodadData> g in o.GroupBy(x => x.protoId).OrderByDescending(g => g.Count()))
            {
                DoodadProto p = LDB.doodads.Select(g.Key);
                DoodadData proche = g.OrderBy(x => (x.uPosition - moi).magnitude).First();
                b.Append("  - ").Append(p != null ? p.name : "#" + g.Key).Append(" : ").Append(g.Count())
                 .Append(", le plus proche : ").Append(Etoile(proche))
                 .Append(" (").Append(Distance(proche.uPosition, moi)).Append(")").Append(Deco(p)).Append('\n');
            }
            return b.ToString();
        }
    }
}
