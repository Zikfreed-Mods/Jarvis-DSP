// Journal local de la partie : un relevé toutes les 5 minutes, et le résumé de son évolution.
// Ce fichier ne touche à AUCUN objet du jeu : il peut tourner hors du fil principal et se tester sans le jeu.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;

namespace JarvisDSP
{
    static partial class Rapport
    {
        static readonly CultureInfo Fr = CultureInfo.GetCultureInfo("fr-FR");

        internal static string Simple(string s)
        {
            StringBuilder b = new StringBuilder();
            foreach (char c in (s ?? "").Normalize(NormalizationForm.FormD))
                if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark) b.Append(char.ToLowerInvariant(c));
            return b.ToString().Replace('’', '\'').Trim();
        }
        internal static bool Contient(string texte, string cherche) { return cherche == "" || Simple(texte).Contains(Simple(cherche)); }

        internal static string N(double v)
        {
            double x = Math.Abs(v);
            if (x >= 1e9) return (v / 1e9).ToString("0.##", Affichage) + "G";
            if (x >= 1e6) return (v / 1e6).ToString("0.##", Affichage) + "M";
            if (x >= 1e4) return (v / 1e3).ToString("0.#", Affichage) + "k";
            return v.ToString(x >= 100 ? "0" : "0.#", Affichage);
        }
        internal static string W(double w)
        {
            double x = Math.Abs(w);
            if (x >= 1e12) return (w / 1e12).ToString("0.##", Affichage) + " TW";
            if (x >= 1e9) return (w / 1e9).ToString("0.##", Affichage) + " GW";
            if (x >= 1e6) return (w / 1e6).ToString("0.#", Affichage) + " MW";
            return (w / 1e3).ToString("0", Affichage) + " kW";
        }
        internal static string Pct(double r) { return (r * 100).ToString("0.#", Affichage) + "%"; }
        internal static string Duree(double minutes)
        {
            if (minutes < 60) return minutes.ToString("0", Affichage) + " min";
            if (minutes < 6000) return (minutes / 60).ToString("0.#", Affichage) + " h";
            return ">100 h";
        }
    }

    // Annonces du jeu (en haut à droite de l'écran), numérotées : la voix demande celles qu'elle n'a pas encore lues.
    static class Annonces
    {
        static readonly List<string> liste = new List<string>();
        static int dernier;
        public static volatile bool Combat; // la voix garde alors les annonces secondaires pour plus tard
        public static volatile int Volume = 100; // volume de la voix, de 0 à 100 (Options > Jarvis)
        public static Func<int, bool> Filtre; // annonces coupées par le joueur (Options > Jarvis)

        public static void Ajouter(int code, string lieu, string nom)
        {
            Func<int, bool> f = Filtre;
            if (f != null && !f(code)) return;
            lock (liste)
            {
                liste.Add(++dernier + "|" + code + "|" + lieu + "|" + nom);
                if (liste.Count > 100) liste.RemoveAt(0);
            }
            Historique.Commande("annonce", code.ToString(), (lieu + " " + nom).Trim());
        }

        // Voix de Cortex (Zikfreed, 11/12) : texte libre, dit par la voix avec une autre voix que celle de Jarvis (code 190).
        public static void DireCortex(string texte)
        {
            if (string.IsNullOrEmpty(texte)) return;
            Ajouter(190, "", texte.Replace('|', '/').Replace("\r", "").Replace('\n', ' ').Trim());
        }

        // « depuis » absent : donne seulement le dernier numéro, sans ressasser les anciennes.
        public static string Depuis(Dictionary<string, string> a)
        {
            string v;
            int n;
            lock (liste)
            {
                if (!a.TryGetValue("depuis", out v) || !int.TryParse(v, out n)) n = dernier;
                return "ANNONCES|" + dernier + "|" + (Combat ? "1" : "0") + "|" + Volume + "|" + Historique.Partie + "\n" + string.Join("\n", liste.Where(l => int.Parse(l.Substring(0, l.IndexOf('|'))) > n).ToArray());
            }
        }
    }

    // Fichiers : <Dossier>\<partie>\<jour>.csv, une ligne par mesure :
    //   date;tick;type;lieu;nom;valeurs...
    // types : reprise | objet (prod et conso CUMULÉES, réf prod, réf conso, stock) | energie (demande W, capacité W, satisfaction)
    //         filon (reste exploité) | ruche et base (niveau, menace 0-1, vagues, unités) | goulot (machines bloquées)
    //         recherche (avancement 0-1, hash/min) | sphere (W produits, voiles, points de structure, cellules)
    static class Historique
    {
        class Releve
        {
            public DateTime Date;
            public long Tick;
            public bool Reprise;
            public Dictionary<string, double[]> V = new Dictionary<string, double[]>(); // clé « type;lieu;nom »
        }

        const string FormatDate = "yyyy-MM-dd HH:mm:ss";
        static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
        static readonly object verrou = new object();

        public static string Dossier = "";
        public static volatile string Partie = "";
        static long tickActuel;
        public static long TickActuel { get { return System.Threading.Interlocked.Read(ref tickActuel); } set { System.Threading.Interlocked.Exchange(ref tickActuel, value); } }

        public static void Ajouter(StringBuilder b, string type, string lieu, string nom, params double[] v)
        {
            b.Append(type).Append(';').Append(Propre(lieu)).Append(';').Append(Propre(nom));
            foreach (double x in v) b.Append(';').Append(x.ToString("0.####", Inv));
            b.Append('\n');
        }
        static string Propre(string s) { return (s ?? "").Replace(';', ',').Replace('\n', ' ').Replace('\r', ' ').Trim(); }

        // Graine de la galaxie de la partie en cours : le dossier du journal la garde dans « graine.txt »,
        // pour que le journal continue quand la sauvegarde est renommée.
        public static volatile string Cle = "";
        static readonly Dictionary<string, string> dossiers = new Dictionary<string, string>();

        static string DossierPartie(string partie)
        {
            string p = string.Join("_", partie.Split(Path.GetInvalidFileNameChars())).Trim(' ', '.');
            string d = Path.Combine(Dossier, p == "" ? "sans nom" : p);
            string cle = Cle;
            if (cle == "") return d;
            lock (dossiers)
            {
                string vu;
                if (dossiers.TryGetValue(partie + "|" + cle, out vu)) return vu;
                string res = d;
                if (!(File.Exists(Path.Combine(d, "graine.txt")) && File.ReadAllText(Path.Combine(d, "graine.txt")).Trim() == cle))
                {
                    if (Directory.Exists(Dossier))
                        foreach (string x in Directory.GetDirectories(Dossier))
                        {
                            string m = Path.Combine(x, "graine.txt");
                            if (File.Exists(m) && File.ReadAllText(m).Trim() == cle) { res = x; break; }
                        }
                    if (res == d)
                    {
                        Directory.CreateDirectory(d);
                        string m = Path.Combine(d, "graine.txt");
                        if (!File.Exists(m)) File.WriteAllText(m, cle);
                    }
                }
                dossiers[partie + "|" + cle] = res;
                return res;
            }
        }

        // Journal de Jarvis (décision de Zikfreed, 8/12) : chaque commande reçue par le mod (voix ou outil), chaque annonce,
        // et les versions au chargement. Anonyme : rien que des données du jeu. « Commandes <jour>.txt », dans le dossier de la partie.
        public static void Commande(string qui, string quoi, string reponse)
        {
            DateTime date = DateTime.Now;
            string partie = Partie;
            string r = (reponse ?? "").Replace("\r", "").Split('\n')[0];
            if (r.Length > 160) r = r.Substring(0, 160) + "…";
            string ligne = date.ToString("HH:mm:ss", Inv) + " | " + qui + " | " + quoi + (r != "" ? " | " + r : "") + "\r\n";
            System.Threading.ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    lock (verrou)
                    {
                        string d = partie == "" ? Dossier : DossierPartie(partie);
                        Directory.CreateDirectory(d);
                        File.AppendAllText(Path.Combine(d, "Commandes " + date.ToString("yyyy-MM-dd", Inv) + ".txt"), ligne, new UTF8Encoding(false));
                    }
                }
                catch { }
            });
        }

        public static void Ecrire(string partie, DateTime date, long tick, string lignes)
        {
            string tete = date.ToString(FormatDate, Inv) + ";" + tick + ";";
            StringBuilder b = new StringBuilder();
            foreach (string l in lignes.Split('\n')) if (l != "") b.Append(tete).Append(l).Append("\r\n");
            lock (verrou)
            {
                string d = DossierPartie(partie);
                Directory.CreateDirectory(d);
                File.AppendAllText(Path.Combine(d, date.ToString("yyyy-MM-dd", Inv) + ".csv"), b.ToString(), new UTF8Encoding(false));
            }
        }

        // Relevés de la ligne de temps actuelle, du plus ancien au plus récent.
        // Après un retour à une vieille sauvegarde, les relevés « du futur abandonné » sont écartés.
        static List<Releve> Lire(string partie, double heures)
        {
            List<Releve> garde = new List<Releve>();
            string d = DossierPartie(partie);
            if (!Directory.Exists(d)) return garde;
            long limite = TickActuel + 1, debut = TickActuel - (long)(heures * 216000);
            foreach (string f in Directory.GetFiles(d, "*.csv").OrderByDescending(x => x, StringComparer.Ordinal))
            {
                List<Releve> jour = new List<Releve>();
                string[] lignes;
                lock (verrou) lignes = File.ReadAllLines(f, Encoding.UTF8);
                string tete = "";
                foreach (string l in lignes)
                {
                    string[] c = l.Split(';');
                    long tick;
                    DateTime date;
                    if (c.Length < 5 || !long.TryParse(c[1], out tick) || !DateTime.TryParseExact(c[0], FormatDate, Inv, DateTimeStyles.None, out date)) continue;
                    bool reprise = c[2] == "reprise";
                    string t = c[0] + ";" + c[1] + reprise;
                    if (t != tete)
                    {
                        Releve n = new Releve();
                        n.Date = date;
                        n.Tick = tick;
                        n.Reprise = reprise;
                        jour.Add(n);
                        tete = t;
                    }
                    double[] v = new double[c.Length - 5];
                    for (int i = 0; i < v.Length; i++) double.TryParse(c[i + 5], NumberStyles.Float, Inv, out v[i]);
                    jour[jour.Count - 1].V[c[2] + ";" + c[3] + ";" + c[4]] = v;
                }
                for (int i = jour.Count - 1; i >= 0; i--)
                {
                    Releve r = jour[i];
                    if (r.Reprise) { limite = Math.Min(limite, r.Tick + 1); continue; }
                    if (r.Tick >= limite) continue;
                    limite = r.Tick;
                    garde.Add(r);
                    if (r.Tick <= debut) { garde.Reverse(); return garde; }
                }
            }
            garde.Reverse();
            return garde;
        }

        static string Arg(Dictionary<string, string> a, string k) { string v; return a.TryGetValue(k, out v) ? v : ""; }

        public static string Evolution(Dictionary<string, string> a)
        {
            if (Partie == "") return Rapport.T("Aucune partie en cours (menu principal ou chargement).");
            double heures;
            if (!double.TryParse(Arg(a, "heures").Replace(',', '.'), NumberStyles.Float, Inv, out heures) || heures <= 0) heures = 2;
            List<Releve> l = Lire(Partie, heures);
            if (l.Count < 2) return "ÉVOLUTION\n" + Rapport.T("Pas encore assez de relevés ({0}). Il en faut deux, un toutes les 5 minutes.", l.Count) + "\n";
            Releve x = l[0], y = l[l.Count - 1];
            double minutes = Math.Max(1, (y.Tick - x.Tick) / 3600.0);
            StringBuilder b = new StringBuilder("ÉVOLUTION sur " + Rapport.Duree(minutes) + " de jeu (" + x.Date.ToString("dd/MM HH:mm", Inv) + " -> " + y.Date.ToString("dd/MM HH:mm", Inv) + ", " + l.Count + " relevés)\n");
            string quoi = Arg(a, "quoi"), objet = Arg(a, "objet");
            int max;
            if (!int.TryParse(Arg(a, "max"), out max) || max <= 0) max = quoi == "" ? 5 : 15;
            if (objet != "") return b.Append(Objet(l, objet)).ToString();
            if (quoi == "" || quoi == "menace") b.Append(Menace(x, y));
            if (quoi == "" || quoi == "energie") b.Append(Energie(l));
            if (quoi == "" || quoi == "production") b.Append(Production(l, minutes, max));
            if (quoi == "" || quoi == "goulots") b.Append(Goulots(x, y, max));
            if (quoi == "" || quoi == "filons") b.Append(Filons(x, y, minutes, max));
            return b.ToString();
        }

        static string Fleche(double v1, double v2, Func<double, string> f) { string p = f(v1), q = f(v2); return p == q ? Rapport.T("stable à {0}", q) : p + " -> " + q; }
        static double[] Val(Releve r, string k, int n) { double[] v; return r.V.TryGetValue(k, out v) && v.Length >= n ? v : null; }

        static string Menace(Releve x, Releve y)
        {
            StringBuilder b = new StringBuilder();
            int stables = 0;
            foreach (string k in y.V.Keys.Where(k => k.StartsWith("ruche;") || k.StartsWith("base;")))
            {
                double[] q = Val(y, k, 4), p = Val(x, k, 4);
                if (q == null) continue;
                // Rien n'a bougé : on compte sans détailler.
                if (p != null && Rapport.Pct(p[1]) == Rapport.Pct(q[1]) && p[0] == q[0] && p[2] == q[2] && p[3] == q[3]) { stables++; continue; }
                string[] c = k.Split(';');
                b.Append("- ").Append(c[0] == "ruche" ? Rapport.T("Ruche {0} ({1}) : ", c[2], c[1]) : Rapport.T("Base au sol {0} ({1}) : ", c[2], c[1]));
                if (p == null) b.Append(Rapport.T("NOUVELLE, niveau {0}, menace {1}, unités {2}", q[0], Rapport.Pct(q[1]), Rapport.N(q[3]))).Append('\n');
                else b.Append(Rapport.T("menace {0}, niveau {1}, unités {2}", Fleche(p[1], q[1], Rapport.Pct), Fleche(p[0], q[0], Rapport.N), Fleche(p[3], q[3], Rapport.N)))
                      .Append(q[2] > p[2] ? Rapport.T(", {0} vague(s) lancée(s)", q[2] - p[2]) : "").Append('\n');
            }
            foreach (string k in x.V.Keys.Where(k => (k.StartsWith("ruche;") || k.StartsWith("base;")) && !y.V.ContainsKey(k)))
                b.Append("- ").Append(Rapport.T("{0} ({1}) : disparue", k.Split(';')[2], k.Split(';')[1])).Append('\n');
            if (stables > 0) b.Append("- ").Append(Rapport.T("{0} ruches ou bases sans changement", stables)).Append('\n');
            return b.Length == 0 ? "- " + Rapport.T("Nuée des ombres : rien à signaler") + "\n" : b.ToString();
        }

        static string Energie(List<Releve> l)
        {
            StringBuilder b = new StringBuilder();
            Releve x = l[0], y = l[l.Count - 1];
            foreach (string k in y.V.Keys.Where(k => k.StartsWith("energie;")))
            {
                double[] q = Val(y, k, 3), p = Val(x, k, 3);
                if (q == null || p == null) continue;
                double pire = l.Select(r => Val(r, k, 3)).Where(v => v != null).Min(v => v[2]);
                b.Append("- ").Append(Rapport.T("Énergie {0} : demande {1}, capacité {2}", k.Split(';')[1], Fleche(p[0], q[0], Rapport.W), Fleche(p[1], q[1], Rapport.W)))
                 .Append(pire < 0.995 ? Rapport.T(", satisfaction tombée à {0}", Rapport.Pct(pire)) : "").Append('\n');
            }
            return b.ToString();
        }

        class Bilan { public string Nom; public double P, C, S1, S2, P1, P2; }

        // Somme sur toutes les planètes, par objet.
        static Dictionary<string, double[]> Objets(Releve r)
        {
            Dictionary<string, double[]> d = new Dictionary<string, double[]>();
            foreach (KeyValuePair<string, double[]> e in r.V)
            {
                if (!e.Key.StartsWith("objet;") || e.Value.Length < 5) continue;
                string n = e.Key.Split(';')[2];
                double[] t;
                if (!d.TryGetValue(n, out t)) d[n] = t = new double[5];
                for (int i = 0; i < 5; i++) t[i] += e.Value[i];
            }
            return d;
        }

        static string Production(List<Releve> l, double minutes, int max)
        {
            Releve milieu = l[l.Count / 2];
            Dictionary<string, double[]> x = Objets(l[0]), m = Objets(milieu), y = Objets(l[l.Count - 1]);
            double avant = Math.Max(1, (milieu.Tick - l[0].Tick) / 3600.0), apres = Math.Max(1, (l[l.Count - 1].Tick - milieu.Tick) / 3600.0);
            List<Bilan> t = new List<Bilan>();
            foreach (KeyValuePair<string, double[]> e in y)
            {
                double[] p, q = e.Value, z;
                if (!x.TryGetValue(e.Key, out p)) p = new double[5];
                if (!m.TryGetValue(e.Key, out z)) z = p;
                Bilan o = new Bilan();
                o.Nom = e.Key;
                o.P = (q[0] - p[0]) / minutes;
                o.C = (q[1] - p[1]) / minutes;
                o.P1 = (z[0] - p[0]) / avant;
                o.P2 = (q[0] - z[0]) / apres;
                o.S1 = p[4];
                o.S2 = q[4];
                t.Add(o);
            }
            StringBuilder b = new StringBuilder();
            foreach (Bilan o in t.Where(o => o.S1 >= 100 && o.S2 < o.S1 * 0.9).OrderBy(o => o.S2 / o.S1).Take(max))
                b.Append("- ").Append(Rapport.T("Stock en baisse, {0} : {1} (prod {2}/min, conso {3}/min)", o.Nom, Fleche(o.S1, o.S2, Rapport.N), Rapport.N(o.P), Rapport.N(o.C))).Append('\n');
            if (l.Count >= 3)
                foreach (Bilan o in t.Where(o => o.P1 >= 10 && o.P2 < o.P1 * 0.7).OrderByDescending(o => o.P1 - o.P2).Take(max))
                    b.Append("- ").Append(Rapport.T("Production en baisse, {0} : {1} par minute", o.Nom, Fleche(o.P1, o.P2, Rapport.N))).Append('\n');
            if (l.Count >= 3)
                foreach (Bilan o in t.Where(o => o.P2 >= 10 && o.P2 > o.P1 * 1.4).OrderByDescending(o => o.P2 - o.P1).Take(max))
                    b.Append("- ").Append(Rapport.T("Production en hausse, {0} : {1} par minute", o.Nom, Fleche(o.P1, o.P2, Rapport.N))).Append('\n');
            return b.Length == 0 ? "- " + Rapport.T("Production : pas de changement marquant") + "\n" : b.ToString();
        }

        static string Objet(List<Releve> l, string objet)
        {
            List<string> noms = l.SelectMany(r => r.V.Keys).Where(k => k.StartsWith("objet;")).Select(k => k.Split(';')[2]).Distinct().Where(n => Rapport.Contient(n, objet)).ToList();
            string nom = noms.FirstOrDefault(n => Rapport.Simple(n) == Rapport.Simple(objet)) ?? (noms.Count == 1 ? noms[0] : null);
            if (nom == null) return (noms.Count == 0 ? Rapport.T("Objet introuvable dans le journal : {0}", objet) : Rapport.T("Plusieurs objets : {0}", string.Join(", ", noms.Take(20).ToArray()))) + "\n";
            StringBuilder b = new StringBuilder(nom + Rapport.T(" (heure | prod/min | conso/min | stock)") + "\n");
            int pas = Math.Max(1, (l.Count - 1 + 11) / 12); // 12 lignes au plus
            Releve avant = l[0];
            for (int i = pas; ; i += pas)
            {
                Releve r = l[Math.Min(i, l.Count - 1)];
                double[] p, q;
                if (r != avant && Objets(r).TryGetValue(nom, out q))
                {
                    if (!Objets(avant).TryGetValue(nom, out p)) p = new double[5];
                    double m = Math.Max(1, (r.Tick - avant.Tick) / 3600.0);
                    b.Append(r.Date.ToString("HH:mm", Inv)).Append(" | ").Append(Rapport.N((q[0] - p[0]) / m)).Append(" | ").Append(Rapport.N((q[1] - p[1]) / m)).Append(" | ").Append(Rapport.N(q[4])).Append('\n');
                }
                avant = r;
                if (i >= l.Count - 1) return b.ToString();
            }
        }

        static string Goulots(Releve x, Releve y, int max)
        {
            StringBuilder b = new StringBuilder();
            var t = x.V.Keys.Concat(y.V.Keys).Where(k => k.StartsWith("goulot;")).Distinct()
                .Select(k => new { Nom = k.Split(';')[2], P = (Val(x, k, 1) ?? new double[1])[0], Q = (Val(y, k, 1) ?? new double[1])[0] })
                .Where(o => Math.Abs(o.Q - o.P) >= 10).OrderByDescending(o => Math.Abs(o.Q - o.P));
            foreach (var o in t.Take(max))
                b.Append("- ").Append(o.Q > o.P ? Rapport.T("Goulot qui s'aggrave, {0} : {1} machines bloquées", o.Nom, Fleche(o.P, o.Q, Rapport.N)) : Rapport.T("Goulot qui s'améliore, {0} : {1} machines bloquées", o.Nom, Fleche(o.P, o.Q, Rapport.N))).Append('\n');
            return b.ToString();
        }

        static string Filons(Releve x, Releve y, double minutes, int max)
        {
            StringBuilder b = new StringBuilder();
            var t = y.V.Keys.Where(k => k.StartsWith("filon;") && Val(x, k, 1) != null && Val(y, k, 1) != null)
                .Select(k => new { Cle = k.Split(';'), P = x.V[k][0], Q = y.V[k][0] }).Where(o => o.Q < o.P).OrderBy(o => o.Q / (o.P - o.Q));
            foreach (var o in t.Take(max))
                b.Append("- ").Append(Rapport.T("Filon {0} sur {1} : {2}, vide dans {3} à ce rythme", o.Cle[2], o.Cle[1], Fleche(o.P, o.Q, Rapport.N), Rapport.Duree(o.Q / ((o.P - o.Q) / minutes)))).Append('\n');
            return b.ToString();
        }
    }
}
