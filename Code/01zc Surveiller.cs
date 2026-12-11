// Surveiller une tour (Zikfreed, 9/12) : l'IA (Cortex, /surveiller) dit quelle tour et quel objet suivre ; Jarvis (A) relève le
// stock toutes les 10 s et l'annonce tout seul, même sans IA : à moitié (avec le temps restant, d'après ce qui arrive vraiment),
// puis « tour pleine ». Lecture seule. Gardé dans %APPDATA%\Jarvis DSP\Surveillances.txt (une ligne par tour suivie, par partie).
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;

namespace JarvisDSP
{
    static partial class Exploiter
    {
        class Surveillance
        {
            public string Partie; public int Gid, Objet; public bool Moitie;
            public List<long> T = new List<long>(); public List<int> C = new List<int>(); // relevés (tick, stock), une heure au plus
        }
        static readonly List<Surveillance> surveillances = new List<Surveillance>();
        static object partieSurveillee;
        static string nomSurveille = ""; // le nom de la partie arrive après le chargement : on relit le fichier quand il change
        static long dernierReleve;
        const long TicksReleve = 600, FenetreReleves = 216000; // 10 s ; une heure

        static string FichierSurveillances()
        {
            return Path.Combine(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Jarvis DSP"), "Surveillances.txt");
        }

        static void EcrireSurveillances()
        {
            try
            {
                List<string> l = new List<string>();
                if (File.Exists(FichierSurveillances()))
                    l.AddRange(File.ReadAllLines(FichierSurveillances()).Where(x => !x.StartsWith(Historique.Partie + "|")));
                foreach (Surveillance s in surveillances) l.Add(s.Partie + "|" + s.Gid + "|" + s.Objet + "|" + (s.Moitie ? 1 : 0));
                Directory.CreateDirectory(Path.GetDirectoryName(FichierSurveillances()));
                File.WriteAllLines(FichierSurveillances(), l.ToArray());
            }
            catch { }
        }

        static void LireSurveillances()
        {
            surveillances.Clear();
            try
            {
                if (!File.Exists(FichierSurveillances())) return;
                foreach (string x in File.ReadAllLines(FichierSurveillances()))
                {
                    string[] c = x.Split('|');
                    int g, o;
                    if (c.Length < 4 || c[0] != Historique.Partie || !int.TryParse(c[1], out g) || !int.TryParse(c[2], out o)) continue;
                    surveillances.Add(new Surveillance { Partie = c[0], Gid = g, Objet = o, Moitie = c[3] == "1" });
                }
            }
            catch { }
        }

        static bool CaseSuivie(Surveillance s, out StationComponent st, out int k)
        {
            st = null; k = -1;
            GalacticTransport gt = GameMain.data.galacticTransport;
            if (s.Gid <= 0 || s.Gid >= gt.stationCursor) return false;
            st = gt.stationPool[s.Gid];
            if (st == null || st.gid != s.Gid || st.storage == null) return false;
            for (int i = 0; i < st.storage.Length; i++) if (st.storage[i].itemId == s.Objet) { k = i; return true; }
            return false;
        }

        // Objets par seconde qui arrivent vraiment (sur la dernière heure de relevés) ; 0 si rien ou pas assez de recul.
        static double Debit(Surveillance s)
        {
            int n = s.T.Count;
            if (n < 2 || s.T[n - 1] - s.T[0] < 3600) return 0; // une minute de recul au moins
            return Math.Max(0, (s.C[n - 1] - s.C[0]) / ((s.T[n - 1] - s.T[0]) / 60.0));
        }

        static string NomTour(StationComponent st)
        {
            PlanetData p = GameMain.galaxy.PlanetById(st.planetId);
            return (p != null ? p.displayName : "?");
        }

        // Chaque image (01) : un relevé toutes les 10 s, annonces 184 (à moitié, temps restant), 186 (à moitié, temps inconnu), 185 (pleine).
        internal static void SuivreSurveillances()
        {
            if (!JarvisDSP.JarvisApi.EnPartie()) return;
            if (Historique.Partie == "") return;
            if (!ReferenceEquals(partieSurveillee, GameMain.data) || nomSurveille != Historique.Partie) { partieSurveillee = GameMain.data; nomSurveille = Historique.Partie; LireSurveillances(); dernierReleve = 0; }
            if (surveillances.Count == 0) return;
            long t = GameMain.gameTick;
            if (t - dernierReleve < TicksReleve && t >= dernierReleve) return;
            dernierReleve = t;
            bool change = false;
            foreach (Surveillance s in surveillances.ToList())
            {
                StationComponent st; int k;
                if (!CaseSuivie(s, out st, out k)) { surveillances.Remove(s); change = true; continue; } // tour démontée ou objet retiré
                int c = st.storage[k].count, max = st.storage[k].max;
                s.T.Add(t); s.C.Add(c);
                while (s.T.Count > 2 && t - s.T[0] > FenetreReleves) { s.T.RemoveAt(0); s.C.RemoveAt(0); }
                string objet = LDB.items.Select(s.Objet).name.Translate().Replace(',', ' ').Replace('|', ' ');
                if (max > 0 && c >= max)
                {
                    Annonces.Ajouter(185, NomTour(st), "objet=" + objet);
                    surveillances.Remove(s); change = true;
                }
                else if (!s.Moitie && max > 0 && c * 2 >= max)
                {
                    double d = Debit(s);
                    if (d > 0) Annonces.Ajouter(184, NomTour(st), "objet=" + objet + ",temps=" + ((max - c) / d).ToString("0", CultureInfo.InvariantCulture));
                    else Annonces.Ajouter(186, NomTour(st), "objet=" + objet);
                    s.Moitie = true; change = true;
                }
            }
            if (change) EcrireSurveillances();
        }

        // /surveiller (Cortex) : planete= (défaut : où l'on est), station= (numéro de /lignes), objet= ; sans objet : la liste ; retirer=1.
        internal static string Surveiller(Dictionary<string, string> a)
        {
            if (!JarvisDSP.JarvisApi.EnPartie()) return "Aucune partie en cours.";
            if (Historique.Partie == "") return "Partie en cours de chargement, réessaie dans quelques secondes.";
            if (!ReferenceEquals(partieSurveillee, GameMain.data) || nomSurveille != Historique.Partie) { partieSurveillee = GameMain.data; nomSurveille = Historique.Partie; LireSurveillances(); }
            string nom = ArgB(a, "objet");
            if (nom == "") return ListeSurveillances();
            ItemProto it = null;
            int id;
            if (int.TryParse(nom, out id)) it = LDB.items.Select(id);
            if (it == null)
                foreach (ItemProto x in LDB.items.dataArray)
                    if (x != null && Sans(x.name.Translate()) == Sans(nom)) { it = x; break; }
            if (it == null) return "REFUS : objet= (nom exact du jeu ou numéro).";
            string pn = ArgB(a, "planete");
            PlanetData p = pn == "" ? GameMain.localPlanet : null;
            if (p == null && pn != "")
                foreach (StarData s in GameMain.galaxy.stars)
                    foreach (PlanetData q in s.planets)
                        if (Sans(q.displayName) == Sans(pn)) p = q;
            if (p == null) return "REFUS : planete= (nom exact), ou se poser sur la planète.";
            int num;
            int.TryParse(ArgB(a, "station"), out num);
            GalacticTransport gt = GameMain.data.galacticTransport;
            List<StationComponent> l = new List<StationComponent>();
            for (int i = 1; i < gt.stationCursor; i++)
            {
                StationComponent s = gt.stationPool[i];
                if (s == null || s.gid != i || s.planetId != p.id || s.storage == null) continue;
                if ((num == 0 || s.id == num) && s.storage.Any(x => x.itemId == it.ID)) l.Add(s);
            }
            if (l.Count == 0) return "REFUS : aucune tour de " + p.displayName + (num > 0 ? " n°" + num : "") + " n'a « " + it.name.Translate() + " ».";
            if (l.Count > 1) return "REFUS : plusieurs tours de " + p.displayName + " ont « " + it.name.Translate() + " » : station= " + string.Join(", ", l.Select(x => x.id.ToString()).ToArray()) + ".";
            StationComponent t = l[0];
            surveillances.RemoveAll(x => x.Gid == t.gid && x.Objet == it.ID);
            if (ArgB(a, "retirer") == "1") { EcrireSurveillances(); return "RETIRÉ : " + p.displayName + " station " + t.id + ", " + it.name.Translate() + "."; }
            int k = Array.FindIndex(t.storage, x => x.itemId == it.ID);
            surveillances.Add(new Surveillance { Partie = Historique.Partie, Gid = t.gid, Objet = it.ID, Moitie = t.storage[k].max > 0 && t.storage[k].count * 2 >= t.storage[k].max });
            EcrireSurveillances();
            return "SURVEILLÉ : " + p.displayName + " station " + t.id + ", " + it.name.Translate() + " : " + N(t.storage[k].count) + "/" + N(t.storage[k].max)
                + ". Jarvis l'annoncera à moitié (avec le temps restant) puis pleine. Relevé toutes les 10 s ; /surveiller = où on en est.";
        }

        static string ListeSurveillances()
        {
            StringBuilder b = new StringBuilder("TOURS SURVEILLÉES (relevé toutes les 10 s ; annonces à moitié puis pleine)\n");
            if (surveillances.Count == 0) return b.Append("Aucune. /surveiller?planete=&station=&objet= pour en ajouter une.").ToString();
            foreach (Surveillance s in surveillances)
            {
                StationComponent st; int k;
                if (!CaseSuivie(s, out st, out k)) continue;
                int c = st.storage[k].count, max = st.storage[k].max;
                double d = Debit(s);
                b.Append("- ").Append(NomTour(st)).Append(" station ").Append(st.id).Append(", ").Append(LDB.items.Select(s.Objet).name.Translate())
                    .Append(" : ").Append(N(c)).Append('/').Append(N(max)).Append(max > 0 ? " (" + (100 * c / max) + " %)" : "");
                if (d > 0) b.Append(", arrive ").Append(N(d * 60)).Append("/min, pleine dans ").Append(DureeSuivie((max - c) / d));
                else b.Append(s.T.Count < 7 ? ", débit : relevés en cours (une minute)" : ", rien n'arrive depuis ").Append(s.T.Count < 7 ? "" : DureeSuivie((s.T[s.T.Count - 1] - s.T[0]) / 60.0));
                b.Append('\n');
            }
            return b.ToString();
        }

        static string DureeSuivie(double s)
        {
            if (s < 90) return Math.Round(s) + " s";
            if (s < 5400) return Math.Round(s / 60) + " min";
            return Math.Round(s / 3600, 1).ToString(CultureInfo.InvariantCulture).Replace('.', ',') + " h";
        }
    }
}
