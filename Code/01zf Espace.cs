// Annonces des objets de l'espace (demande de Zikfreed, 10/12 : « je n'ai pas entendu d'alerte en approchant du message »).
// Le jeu note lui-même quand un message cosmique est détecté (à portée de ses capteurs) puis trouvé (à moins de 40 km) :
// clés FeatureID.DETECTED_COSMIC_MESSAGE et FOUNDED_COSMIC_MESSAGE (+ n° du message) de GameHistoryData.
// Jarvis annonce le changement : 187 = détecté (avec la distance), 188 = trouvé. Rien au chargement (déjà connus).
// Pas de triche : seulement ce que le jeu vient de détecter. Lecture seule, fil principal (appelé chaque seconde par le 01).
using System;
using System.Collections.Generic;

namespace JarvisDSP
{
    static partial class Rapport
    {
        const int CleDetecte = 3500000, CleTrouve = 3520000;
        static readonly HashSet<int> espaceDit = new HashSet<int>();
        static GameData espaceDe;

        public static void SuivreEspace(Action<int, string, string> dire)
        {
            DoodadManager dm = GameMain.gameScenario == null ? null : GameMain.gameScenario.doodadManager;
            GameHistoryData h = GameMain.history;
            Player j = GameMain.mainPlayer;
            if (dm == null || h == null || j == null || dm.messages == null) return;
            bool premier = espaceDe != GameMain.data;
            if (premier) { espaceDit.Clear(); espaceDe = GameMain.data; }
            foreach (DoodadData m in dm.messages)
            {
                if (m == null || m.cosmicMsgProtoId <= 0) continue;
                int id = m.cosmicMsgProtoId;
                // Clé interne : id = détecté déjà dit, -id = trouvé déjà dit.
                if (h.HasFeatureKey(CleTrouve + id) && espaceDit.Add(-id))
                {
                    espaceDit.Add(id);
                    if (!premier) dire(188, NomMessage(m), "");
                }
                else if (h.HasFeatureKey(CleDetecte + id) && espaceDit.Add(id) && !premier)
                {
                    double d = (m.uPosition - j.uPosition).magnitude;
                    // Nombre entier, sans séparateur : la voix découpe les valeurs aux virgules.
                    dire(187, NomMessage(m), "distance=" + (d >= 2400000 ? T("{0} années-lumière", Math.Round(d / 2400000.0).ToString()) : T("{0} kilomètres", Math.Round(d / 1000.0).ToString())));
                }
            }
        }

        static string NomMessage(DoodadData m)
        {
            DoodadProto p = LDB.doodads.Select(m.protoId);
            return p != null && !string.IsNullOrEmpty(p.name) ? p.name : T("Message n° {0}", m.cosmicMsgProtoId);
        }
    }
}
