// Jarvis Cortex : /lignes?objet= — qui livre qui, entre planètes, pour un objet (Zikfreed, 9/12 : « vérifie que toutes les tours
// productrices touchent bien toutes les planètes », pour les accumulateurs pleins). Lecture seule.
// Pour chaque station interstellaire qui a l'objet : offre ou demande à distance, stock, portée des vaisseaux, charge minimum
// d'un départ, vaisseaux libres, propulseurs de distorsion. Puis, pour chaque demande : les offres qui l'atteignent
// (distance au plus la portée des DEUX tours, comme StationComponent.DetermineDispatch le vérifie) et celles qui ne l'atteignent pas.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace JarvisDSP
{
    static partial class Exploiter
    {
        const double AnneeLumiere = 2400000.0;

        class Liaison { public StationComponent S; public PlanetData P; public int Slot; public bool Offre; }

        internal static string Lignes(Dictionary<string, string> a)
        {
            if (!JarvisDSP.JarvisApi.EnPartie()) return "Aucune partie en cours.";
            string nom = ArgB(a, "objet");
            ItemProto it = null;
            int id;
            if (int.TryParse(nom, out id)) it = LDB.items.Select(id);
            if (it == null)
                foreach (ItemProto x in LDB.items.dataArray)
                    if (x != null && Sans(x.name.Translate()) == Sans(nom)) { it = x; break; }
            if (it == null) return "REFUS : objet= (nom exact du jeu ou numéro, ex. 2207 = accumulateur chargé).";
            GalacticTransport gt = GameMain.data.galacticTransport;
            List<Liaison> l = new List<Liaison>();
            for (int i = 1; i < gt.stationCursor; i++)
            {
                StationComponent s = gt.stationPool[i];
                if (s == null || s.gid != i || s.storage == null) continue;
                for (int k = 0; k < s.storage.Length; k++)
                {
                    if (s.storage[k].itemId != it.ID) continue;
                    if (s.storage[k].remoteLogic == ELogisticStorage.None) continue;
                    l.Add(new Liaison { S = s, P = GameMain.galaxy.PlanetById(s.planetId), Slot = k, Offre = s.storage[k].remoteLogic == ELogisticStorage.Supply });
                }
            }
            StringBuilder b = new StringBuilder("LIGNES « " + it.name.Translate() + " » entre planètes (lecture seule)\n");
            b.Append("OFFRES (tour : stock/max, portée des vaisseaux, départ à partir de, vaisseaux libres/total, distorsion)\n");
            foreach (Liaison o in l.Where(x => x.Offre)) Decrire(b, o);
            b.Append("DEMANDES\n");
            foreach (Liaison d in l.Where(x => !x.Offre))
            {
                Decrire(b, d);
                List<string> oui = new List<string>(), non = new List<string>();
                foreach (Liaison o in l.Where(x => x.Offre))
                {
                    if (o.P == null || d.P == null) continue;
                    double dist = (o.P.uPosition - d.P.uPosition).magnitude;
                    string t = o.P.displayName + " (" + N(dist / AnneeLumiere) + " al)";
                    if (o.P == d.P) oui.Add(o.P.displayName + " (même planète : drones)");
                    else if (dist <= o.S.tripRangeShips && dist <= d.S.tripRangeShips) oui.Add(t);
                    else non.Add(t + (dist > o.S.tripRangeShips ? " hors portée de l'offre" : " hors portée de la demande"));
                }
                b.Append("    atteinte par : ").Append(oui.Count > 0 ? string.Join(", ", oui.ToArray()) : "PERSONNE").Append('\n');
                if (non.Count > 0) b.Append("    PAS atteinte par : ").Append(string.Join(", ", non.ToArray())).Append('\n');
            }
            return b.ToString();
        }

        static void Decrire(StringBuilder b, Liaison x)
        {
            StationComponent s = x.S;
            StationStore st = s.storage[x.Slot];
            double portee = s.tripRangeShips / AnneeLumiere;
            b.Append("- ").Append(x.P != null ? x.P.displayName : "?").Append(" station ").Append(s.id).Append(" : ").Append(N(st.count)).Append('/').Append(N(st.max))
             .Append(", portée ").Append(portee >= 60 ? "illimitée" : N(portee) + " al")
             .Append(x.Offre ? ", départ à " + s.deliveryShips + " % d'un vaisseau" : "")
             .Append(", vaisseaux ").Append(s.idleShipCount).Append('/').Append(s.idleShipCount + s.workShipCount)
             .Append(", distorsion ").Append(s.warperCount).Append(s.warperNecessary ? " (exigée)" : "")
             .Append(", batterie ").Append(s.energyMax > 0 ? (100 * s.energy / s.energyMax) + " %" : "?").Append('\n');
        }

        static string Sans(string t)
        {
            string d = t.Normalize(NormalizationForm.FormD);
            StringBuilder b = new StringBuilder();
            foreach (char c in d) if (System.Globalization.CharUnicodeInfo.GetUnicodeCategory(c) != System.Globalization.UnicodeCategory.NonSpacingMark) b.Append(char.ToLowerInvariant(c));
            return b.ToString().Trim();
        }
    }
}
