// Jarvis : le chantier. Jarvis (ou Claude, par le serveur) pose des fantômes (bâtiments à construire) sur la planète où est Icarus ;
// les drones de construction sont retenus tant que le joueur n'a pas dit « oui » : il voit les fantômes, rien ne se construit.
//   « oui »         -> /fantomes?valider=1 : les drones repartent comme avant, ils construisent.
//   « non », « annule » -> /fantomes?annuler=1 : les fantômes du chantier sont retirés, les drones repartent comme avant.
// Seuls les fantômes du chantier sont touchés, jamais ceux du joueur. Les réparations ne sont jamais coupées.
// Précaution : l'état d'avant est écrit dans %APPDATA%\Jarvis DSP\Chantier.txt. Si le jeu se ferme pendant l'attente,
// au prochain chargement de cette partie les fantômes non validés sont retirés et les drones remis comme avant.
// Fil principal seulement.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;

namespace JarvisDSP
{
    static class Chantier
    {
        class Fantome { public int Id, Objet; public Vector3 Pos; }

        // Stations à régler une fois construites (le réglage d'un fantôme de station n'est pas sûr) : position, objets (récepteur local, télépourvoyeur).
        // Logique (tour d'énergie, tour des liquides) : par emplacement objet, logique locale, logique interstellaire, limite (0 = Max par techno).
        // Sorties : port -> emplacement sorti (1 à 5, ou 6 = réserve de générateurs de distorsion).
        class Reglage { public Vector3 Pos; public int[] Objets; public int PortSortie = -1; public bool Stocke; public string Nom = ""; public int[][] Logique; public int[][] Sorties; }
        internal const int Distorteur = 1210, MaxDistorteurs = 100, ReserveDistorteurs = 6; // 6 = réserve de distorteurs dans le réglage d'un port
        // Limite des distorteurs : au moins 100, ou la charge d'un vaisseau (recherche « Capacité des transporteurs ») : une livraison la remplit sans la dépasser.
        internal static int LimiteDistorteurs() { return Math.Max(MaxDistorteurs, GameMain.history != null ? GameMain.history.logisticShipCarries : 0); }
        static readonly List<Reglage> reglages = new List<Reglage>();

        // Pose un fantôme (drones retenus d'abord). filons : pour une foreuse ; ruine : trou de base rasée sous une centrale géothermique.
        internal static int Ajouter(PlanetFactory f, PlanetData p, ItemProto it, Vector3 pos, Quaternion rot, List<int> filons, int ruine)
        {
            return Ajouter(f, p, it, pos, rot, filons, ruine, null);
        }

        // parametres : réglages du bâtiment, comme dans un plan du jeu (échangeur d'énergie : -1 = décharge).
        internal static int Ajouter(PlanetFactory f, PlanetData p, ItemProto it, Vector3 pos, Quaternion rot, List<int> filons, int ruine, int[] parametres)
        {
            Retenir(f, p);
            PrebuildData b = default(PrebuildData);
            b.protoId = (short)it.ID;
            b.modelIndex = (short)it.prefabDesc.modelIndex;
            b.pos = b.pos2 = pos;
            b.rot = b.rot2 = rot;
            b.itemRequired = 1; // les drones vont le chercher dans l'inventaire du mécha
            // PAS de b.ruinId : pour le jeu, c'est une ruine à EFFACER quand le fantôme est bâti ou retiré
            // (PlanetFactory.RemovePrebuildWithComponents) : le trou disparaissait sous la centrale (essai du 6/12).
            if (it.prefabDesc.geothermal)
            {
                // Le jeu lit le trou dans parameters[0] de TOUT fantôme de centrale géothermique, 0 = pas de trou
                // (sinon erreur rouge de UIRemoveBasePitButton près d'un trou : Gamma Pegasi I, 9/12, centrales sur la lave).
                b.InitParametersArray(1);
                b.parameters[0] = ruine;
                b.paramCount = 1;
            }
            else if (filons != null && filons.Count > 0)
            {
                // Grande foreuse (isVeinCollector) : le jeu réserve 2048 cases (réglages, laissées à 0) et met les filons DERRIÈRE
                // (BuildTool_Click.CheckBuildConditions). Sinon, à la construction : nombre de filons négatif, erreur rouge OverflowException.
                int debut = it.prefabDesc.isVeinCollector ? 2048 : 0;
                b.InitParametersArray(debut + filons.Count);
                for (int i = 0; i < filons.Count; i++) b.parameters[debut + i] = filons[i];
                b.paramCount = debut + filons.Count;
            }
            else if (parametres != null && parametres.Length > 0)
            {
                b.InitParametersArray(parametres.Length);
                for (int i = 0; i < parametres.Length; i++) b.parameters[i] = parametres[i];
                b.paramCount = parametres.Length;
            }
            int id = f.AddPrebuildDataWithComponents(b);
            if (grille != null && grille.F == f && id > 0)
            {
                Ranger(grille.Fantomes, pos, id);
                grille.RayonMax = Mathf.Max(grille.RayonMax, RayonObjet(it.ID));
            }
            Fantome x = new Fantome();
            x.Id = id;
            x.Objet = it.ID;
            x.Pos = pos;
            fantomes.Add(x);
            if (grille == null) Ecrire(); // pendant un calcul : une seule écriture à la fin (FinIndex), sinon 26 s pour 4000 fantômes
            return id;
        }

        // portSortie : port qui ressort la réserve de distorteurs vers la station suivante (-1 = aucun).
        internal static void Regler(Vector3 pos, int[] objets, int portSortie, string nom)
        {
            Reglage r = new Reglage();
            r.Pos = pos;
            r.Objets = objets;
            r.PortSortie = portSortie;
            r.Nom = nom ?? "";
            reglages.Add(r);
            Ecrire();
        }

        // Station à logique libre : logique = { objet, locale, interstellaire, limite } par emplacement ; sorties = { port, emplacement }.
        internal static void ReglerStation(Vector3 pos, int[][] logique, int[][] sorties, string nom)
        {
            Reglage r = new Reglage();
            r.Pos = pos;
            r.Objets = logique.Select(x => x[0]).ToArray();
            r.Logique = logique;
            r.Sorties = sorties;
            r.Nom = nom ?? "";
            reglages.Add(r);
            Ecrire();
        }

        static string Code(int[][] l) { return l == null ? "" : string.Join(";", l.Select(x => string.Join(":", x.Select(v => v.ToString()).ToArray())).ToArray()); }
        static int[][] Decode(string s)
        {
            if (string.IsNullOrEmpty(s)) return null;
            return s.Split(';').Select(x => x.Split(':').Select(v => { int n; int.TryParse(v, out n); return n; }).ToArray()).ToArray();
        }

        internal static bool Attente(out string ou)
        {
            ou = partie + ", planète " + astre;
            return EnAttente();
        }
        internal static string PartieAttente { get { return partie; } }
        internal static int AstreAttente { get { return astre; } }
        internal static string Partie2() { return Partie(); }

        // L'attente en cours : une seule à la fois, sur une seule planète.
        static string partie = "";
        static int astre;
        static int mecha = -1;                                               // drones de construction du mécha avant l'attente (1/0), -1 = pas retenus
        static readonly Dictionary<int, bool> bases = new Dictionary<int, bool>(); // bases de combat : id -> drones de construction avant
        static readonly List<Fantome> fantomes = new List<Fantome>();
        static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        static string Fichier()
        {
            return Path.Combine(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Jarvis DSP"), "Chantier.txt");
        }

        static string N(double v) { return JarvisDSP.JarvisApi.Nombre(v); }
        static string NomObjet(int id) { return JarvisDSP.JarvisApi.NomObjet(id); }
        static string Partie() { return string.IsNullOrEmpty(GameMain.gameName) ? "sans nom" : GameMain.gameName; }
        static bool EnAttente() { return mecha >= 0 || fantomes.Count > 0; }

        // ---------- Poser ----------

        // objet = nom (une partie suffit) ou numéro ; lat, lon en degrés (nord et est positifs) ; angle en degrés (0 = nord).
        internal static string Poser(Dictionary<string, string> a)
        {
            if (!JarvisDSP.JarvisApi.EnPartie()) return "Aucune partie en cours.";
            PlanetData p = GameMain.localPlanet;
            if (p == null || p.factory == null || GameMain.mainPlayer == null) return "REFUS : Icarus doit être posé sur une planète exploitée (les fantômes ne se posent que là où il est).";
            if (EnAttente() && (partie != Partie() || astre != p.id)) return "REFUS : une attente est en cours ailleurs (" + partie + ", planète " + astre + "). /fantomes?annuler=1 d'abord.";
            ItemProto it = Objet(Arg(a, "objet"));
            if (it == null) return "REFUS : objet inconnu « " + Arg(a, "objet") + " » (nom ou numéro d'un bâtiment).";
            PrefabDesc d = it.prefabDesc;
            if (!it.IsEntity || d == null || !d.hasBuildCollider) return "REFUS : « " + it.name + " » ne se pose pas comme un bâtiment.";
            if (d.isBelt || d.isInserter) return "REFUS : tapis et trieurs pas encore pris en charge (ils se relient à d'autres bâtiments).";
            PlanetFactory f = p.factory;
            bool foreuse = d.veinMiner || d.isVeinCollector;
            float r = Rayon(d);
            Vector3 pos;
            float angle;
            List<int> filons = new List<int>();
            int gisement;
            if (int.TryParse(Arg(a, "gisement"), out gisement))
            {
                // La place calculée par /foreuse : pas d'arrondi de latitude ou de longitude entre les deux.
                if (!foreuse) return "REFUS : gisement= ne sert qu'aux foreuses.";
                int rang;
                if (!int.TryParse(Arg(a, "rang"), out rang)) rang = 1;
                List<Placement> l = Placements(f, d, gisement);
                if (rang < 1 || rang > l.Count) return "REFUS : pas de placement n°" + rang + " pour le gisement " + gisement + " (voir /foreuse?gisement=" + gisement + ").";
                pos = l[rang - 1].Pos;
                angle = l[rang - 1].Angle;
                filons = l[rang - 1].Filons;
            }
            else
            {
                float lat, lon;
                if (!Nombre(Arg(a, "lat"), out lat) || !Nombre(Arg(a, "lon"), out lon)) return "REFUS : il faut lat et lon en degrés (nord et est positifs), par exemple lat=-61.1&lon=-51.45 ; ou, pour une foreuse, gisement=n&rang=1 (voir /foreuse).";
                if (!Nombre(Arg(a, "angle"), out angle)) angle = 0;
                pos = p.aux.Snap(Maths.GetPosByLatitudeAndLongitude(lat, lon, p.realRadius), true);
                if (foreuse)
                {
                    filons = Portee(f, d, pos, angle, -1);
                    if (filons.Count == 0)
                    {
                        float plus = float.MaxValue;
                        int proche = 0;
                        for (int i = 1; i < f.veinCursor; i++)
                        {
                            if (f.veinPool[i].id != i) continue;
                            float dist = (f.veinPool[i].pos - pos).magnitude;
                            if (dist < plus) { plus = dist; proche = i; }
                        }
                        return "REFUS : aucun filon à portée de cette foreuse à " + Position(pos) + " (angle " + N(angle) + "°). Filon le plus proche n°" + proche + " à "
                            + N(plus) + " m" + (Planete.Enterre(f, proche) ? " (enterré sous les fondations)" : "") + ". Mieux : /foreuse?gisement=n.";
                    }
                }
            }
            Quaternion rot = Maths.SphericalRotation(pos, angle);

            // Place libre ? Bâtiments, fantômes, et filons (sauf pour une foreuse, qui se pose dessus).
            string gene = Occupe(f, pos, r, foreuse);
            if (gene != null) return "REFUS : place prise à " + Position(pos) + " (" + gene + ").";

            int id = Ajouter(f, p, it, pos, rot, filons, 0);
            return "FANTÔME posé : " + it.name + " n°" + id + " en " + Position(pos) + ", à " + N((pos - GameMain.mainPlayer.position).magnitude) + " m d'Icarus"
                + (filons.Count > 0 ? ", " + filons.Count + " filons à portée" : "") + ". Drones retenus jusqu'au « oui » du joueur. En stock dans le mécha : "
                + GameMain.mainPlayer.package.GetItemCount(it.ID) + ".";
        }

        // ---------- La meilleure place pour une foreuse ----------
        // Le but du joueur : prendre tout le gisement d'un coup si possible, sinon le plus gros morceau ;
        // et pour la suite, de préférence la même place, foreuse simplement tournée.

        internal class Placement { public Vector3 Pos; public float Angle; public List<int> Filons; }

        // Filons à portée d'une foreuse posée là ; type = -1 : le type le plus présent (une foreuse ne prend qu'un minerai).
        static List<int> Portee(PlanetFactory f, PrefabDesc d, Vector3 pos, float angle, int type) { return Portee(f, d, pos, angle, type, null); }

        static List<int> Portee(PlanetFactory f, PrefabDesc d, Vector3 pos, float angle, int type, List<int> proches)
        {
            Pose pose = new Pose(pos, Maths.SphericalRotation(pos, angle));
            List<int> l = new List<int>();
            IEnumerable<int> tous = proches ?? Enumerable.Range(1, Math.Max(0, f.veinCursor - 1));
            foreach (int i in tous)
                if (f.veinPool[i].id == i && f.veinPool[i].amount > 0 && !Planete.Enterre(f, i) && (f.veinPool[i].pos - pos).sqrMagnitude < 900 && MinerComponent.IsTargetVeinInRange(f.veinPool[i].pos, pose, d)) l.Add(i);
            if (l.Count == 0) return l;
            if (type < 0) type = (int)l.GroupBy(i => f.veinPool[i].type).OrderByDescending(g => g.Count()).First().Key;
            return l.Where(i => (int)f.veinPool[i].type == type).ToList();
        }

        // Placement 1 = le plus de filons du gisement ; placement 2 = pour ce qui reste ensuite (même place tournée si ça suffit).
        internal static List<Placement> Placements(PlanetFactory f, PrefabDesc d, int groupe)
        {
            List<int> veines = new List<int>();
            for (int i = 1; i < f.veinCursor; i++) if (f.veinPool[i].id == i && f.veinPool[i].groupIndex == groupe && f.veinPool[i].amount > 0 && f.veinPool[i].minerCount == 0 && !Planete.Enterre(f, i)) veines.Add(i); // seulement les filons qu'aucune foreuse ne prend
            List<Placement> r = new List<Placement>();
            if (veines.Count == 0) return r;
            PlanetData p = f.planet;
            int type = (int)f.veinPool[veines[0]].type;
            Vector3 c = Vector3.zero;
            foreach (int i in veines) c += f.veinPool[i].pos;
            c /= veines.Count;
            float etendue = veines.Max(i => (f.veinPool[i].pos - c).magnitude);
            Vector3 n = c.normalized, e1 = Vector3.Cross(n, Mathf.Abs(n.y) < 0.9f ? Vector3.up : Vector3.right).normalized, e2 = Vector3.Cross(n, e1);

            // Places essayées : une grille autour du gisement, recalée sur la grille de construction du jeu.
            List<Vector3> places = new List<Vector3>();
            HashSet<string> vues = new HashSet<string>();
            float bord = etendue + 4;
            for (float u = -bord; u <= bord; u += 1.5f)
                for (float v = -bord; v <= bord; v += 1.5f)
                {
                    if (u * u + v * v > bord * bord) continue;
                    Vector3 q = p.aux.Snap((c + e1 * u + e2 * v).normalized * p.realRadius, true);
                    if (vues.Add(q.x.ToString("0.0") + q.y.ToString("0.0") + q.z.ToString("0.0"))) places.Add(q);
                }
            List<int> proches = new List<int>();
            for (int i = 1; i < f.veinCursor; i++) if (f.veinPool[i].id == i && (f.veinPool[i].pos - c).magnitude < bord + 30) proches.Add(i);
            List<Placement> essais = new List<Placement>();
            foreach (Vector3 q in places)
                for (float a = 0; a < 360; a += 15)
                {
                    List<int> l = Portee(f, d, q, a, type, proches);
                    if (l.Count == 0) continue;
                    Placement x = new Placement();
                    x.Pos = q;
                    x.Angle = a;
                    x.Filons = l;
                    essais.Add(x);
                }
            float rayon = Rayon(d);
            HashSet<int> pris = new HashSet<int>(veines);
            Func<Placement, int> gain = x => x.Filons.Count(i => pris.Contains(i));
            // Le meilleur libre : le plus de filons du gisement, puis le plus près du centre.
            Placement un = essais.OrderByDescending(gain).ThenBy(x => (x.Pos - c).sqrMagnitude)
                .FirstOrDefault(x => Occupe(f, x.Pos, rayon, true) == null);
            if (un == null) return r;
            r.Add(un);
            pris.ExceptWith(un.Filons);
            if (pris.Count == 0) return r;
            // La suite : même place tournée si elle prend autant que le meilleur ailleurs.
            Placement tourne = essais.Where(x => (x.Pos - un.Pos).sqrMagnitude < 0.01f).OrderByDescending(gain).FirstOrDefault();
            Placement ailleurs = essais.OrderByDescending(gain).ThenBy(x => (x.Pos - c).sqrMagnitude)
                .FirstOrDefault(x => (x.Pos - un.Pos).magnitude >= 2 * rayon && Occupe(f, x.Pos, rayon, true) == null);
            Placement deux = tourne != null && gain(tourne) > 0 && (ailleurs == null || gain(tourne) >= gain(ailleurs)) ? tourne : ailleurs;
            if (deux != null && gain(deux) > 0) r.Add(deux);
            return r;
        }

        // /foreuse?gisement=n[&objet=] : où poser la foreuse, et la suite.
        internal static string Foreuse(Dictionary<string, string> a)
        {
            if (!JarvisDSP.JarvisApi.EnPartie()) return "Aucune partie en cours.";
            PlanetData p = GameMain.localPlanet;
            if (p == null || p.factory == null) return "Icarus n'est pas sur une planète exploitée.";
            int g;
            if (!int.TryParse(Arg(a, "gisement"), out g)) return "Il faut gisement=n (numéros dans /planete).";
            ItemProto it = Objet(Arg(a, "objet") == "" ? "2316" : Arg(a, "objet"));
            if (it == null || it.prefabDesc == null || !(it.prefabDesc.veinMiner || it.prefabDesc.isVeinCollector)) return "Ce n'est pas une foreuse.";
            PlanetFactory f = p.factory;
            int total = 0, enterres = 0;
            for (int i = 1; i < f.veinCursor; i++)
                if (f.veinPool[i].id == i && f.veinPool[i].groupIndex == g && f.veinPool[i].amount > 0) { if (Planete.Enterre(f, i)) enterres++; else total++; }
            if (total == 0) return enterres > 0 ? "Gisement n°" + g + " enterré sous les fondations : aucune foreuse ne peut le prendre." : "Pas de gisement n°" + g + " ici, ou il est vide.";
            DateTime debut = DateTime.Now;
            List<Placement> l = Placements(f, it.prefabDesc, g);
            if (l.Count == 0) return "Aucune place libre pour " + it.name + " sur le gisement " + g + ".";
            StringBuilder b = new StringBuilder("FOREUSE " + it.name + " sur le gisement n°" + g + " (" + total + " filons" + (enterres > 0 ? ", plus " + enterres + " enterrés, laissés" : "") + "), calcul " + (int)(DateTime.Now - debut).TotalMilliseconds + " ms\n");
            for (int k = 0; k < l.Count; k++)
            {
                Placement x = l[k];
                bool memePlace = k == 1 && (x.Pos - l[0].Pos).sqrMagnitude < 0.01f;
                b.Append(k == 0 ? "1. Poser" : memePlace ? "2. Ensuite, quand elle est vide : même place, la tourner" : "2. Ensuite, pour le reste : la déplacer");
                b.Append(" à ").Append(Position(x.Pos)).Append(", angle ").Append(N(x.Angle)).Append("° : ").Append(x.Filons.Count(i => f.veinPool[i].groupIndex == g)).Append('/').Append(total).Append(" filons du gisement");
                int autres = x.Filons.Count(i => f.veinPool[i].groupIndex != g);
                if (autres > 0) b.Append(" (+ ").Append(autres).Append(" d'un gisement voisin)");
                b.Append(" -> /fantome?objet=").Append(it.ID).Append("&gisement=").Append(g).Append("&rang=").Append(k + 1).Append('\n');
            }
            if (l.Count == 1 && l[0].Filons.Count(i => f.veinPool[i].groupIndex == g) == total) b.Append("Tout le gisement d'un coup.\n");
            return b.ToString();
        }

        internal static float Rayon(PrefabDesc d)
        {
            // Toute l'emprise : une station a plusieurs blocs de collision, pas seulement celui du centre.
            float r = 0.5f;
            ColliderData[] l = d.buildColliders != null && d.buildColliders.Length > 0 ? d.buildColliders : new[] { d.buildCollider };
            foreach (ColliderData c in l)
                r = Mathf.Max(r, Mathf.Max(Mathf.Abs(c.pos.x) + c.ext.x, Mathf.Abs(c.pos.z) + c.ext.z));
            return r;
        }

        // ---------- Index par zone (gel du jeu de 6 s au « oui », essai du 6/12) ----------
        // Occupe() parcourait tous les bâtiments, fantômes et filons de la planète à chaque place essayée (des milliers de fois).
        // Pendant un calcul (Indexer ... FinIndex), on ne regarde que les cases de 16 m autour de la place.
        class Grille
        {
            public PlanetFactory F;
            public float RayonMax = 1f;
            public readonly Dictionary<long, List<int>> Batiments = new Dictionary<long, List<int>>(), Fantomes = new Dictionary<long, List<int>>(), Filons = new Dictionary<long, List<int>>();
        }
        const float CaseGrille = 16f;
        static Grille grille;

        static long Cle(int x, int y, int z) { return ((long)(x + 100) << 32) | ((long)(y + 100) << 16) | (long)(z + 100); }
        static long Cle(Vector3 v) { return Cle(Mathf.FloorToInt(v.x / CaseGrille), Mathf.FloorToInt(v.y / CaseGrille), Mathf.FloorToInt(v.z / CaseGrille)); }
        static void Ranger(Dictionary<long, List<int>> d, Vector3 v, int id)
        {
            List<int> l;
            long k = Cle(v);
            if (!d.TryGetValue(k, out l)) d[k] = l = new List<int>();
            l.Add(id);
        }

        internal static void Indexer(PlanetFactory f)
        {
            Grille g = new Grille { F = f };
            for (int i = 1; i < f.entityCursor; i++)
                if (f.entityPool[i].id == i) { Ranger(g.Batiments, f.entityPool[i].pos, i); g.RayonMax = Mathf.Max(g.RayonMax, RayonObjet(f.entityPool[i].protoId)); }
            for (int i = 1; i < f.prebuildCursor; i++)
                if (f.prebuildPool[i].id == i) { Ranger(g.Fantomes, f.prebuildPool[i].pos, i); g.RayonMax = Mathf.Max(g.RayonMax, RayonObjet(f.prebuildPool[i].protoId)); }
            for (int i = 1; i < f.veinCursor; i++)
                if (f.veinPool[i].id == i) Ranger(g.Filons, f.veinPool[i].pos, i);
            grille = g;
        }

        internal static void FinIndex() { bool calcul = grille != null; grille = null; if (calcul) Ecrire(); }

        // Les ids rangés dans les cases à moins de « portee » de pos (à revérifier : une case est un cube).
        static IEnumerable<int> Autour(Dictionary<long, List<int>> d, Vector3 pos, float portee)
        {
            int n = Mathf.CeilToInt(portee / CaseGrille);
            int cx = Mathf.FloorToInt(pos.x / CaseGrille), cy = Mathf.FloorToInt(pos.y / CaseGrille), cz = Mathf.FloorToInt(pos.z / CaseGrille);
            for (int x = cx - n; x <= cx + n; x++)
                for (int y = cy - n; y <= cy + n; y++)
                    for (int z = cz - n; z <= cz + n; z++)
                    {
                        List<int> l;
                        if (d.TryGetValue(Cle(x, y, z), out l)) foreach (int i in l) yield return i;
                    }
        }

        // Tours de courant (bâtiments et fantômes) à moins de « e » mètres de q.
        internal static bool TourProche(PlanetFactory f, Vector3 q, float e, int[] tours)
        {
            float e2 = e * e;
            if (grille != null && grille.F == f)
            {
                foreach (int i in Autour(grille.Batiments, q, e))
                    if (f.entityPool[i].id == i && Array.IndexOf(tours, (int)f.entityPool[i].protoId) >= 0 && (f.entityPool[i].pos - q).sqrMagnitude < e2) return true;
                foreach (int i in Autour(grille.Fantomes, q, e))
                    if (f.prebuildPool[i].id == i && Array.IndexOf(tours, (int)f.prebuildPool[i].protoId) >= 0 && (f.prebuildPool[i].pos - q).sqrMagnitude < e2) return true;
                return false;
            }
            for (int i = 1; i < f.entityCursor; i++)
                if (f.entityPool[i].id == i && Array.IndexOf(tours, (int)f.entityPool[i].protoId) >= 0 && (f.entityPool[i].pos - q).sqrMagnitude < e2) return true;
            for (int i = 1; i < f.prebuildCursor; i++)
                if (f.prebuildPool[i].id == i && Array.IndexOf(tours, (int)f.prebuildPool[i].protoId) >= 0 && (f.prebuildPool[i].pos - q).sqrMagnitude < e2) return true;
            return false;
        }

        internal static string Occupe(PlanetFactory f, Vector3 pos, float r, bool foreuse)
        {
            if (grille != null && grille.F == f)
            {
                float portee = r + grille.RayonMax + 1f;
                foreach (int i in Autour(grille.Batiments, pos, portee))
                {
                    EntityData e = f.entityPool[i];
                    if (e.id != i) continue;
                    if ((e.pos - pos).magnitude < r + RayonObjet(e.protoId) - 0.2f && Touche(e.pos, e.rot, e.protoId, pos, r)) return NomObjet(e.protoId) + " à " + N((e.pos - pos).magnitude) + " m";
                }
                foreach (int i in Autour(grille.Fantomes, pos, portee))
                {
                    PrebuildData e = f.prebuildPool[i];
                    if (e.id != i) continue;
                    if ((e.pos - pos).magnitude < r + RayonObjet(e.protoId) - 0.2f && Touche(e.pos, e.rot, e.protoId, pos, r)) return "fantôme de " + NomObjet(e.protoId) + " à " + N((e.pos - pos).magnitude) + " m";
                }
                if (!foreuse)
                    foreach (int i in Autour(grille.Filons, pos, r + 1f))
                        if (f.veinPool[i].id == i && (f.veinPool[i].pos - pos).magnitude < r + 0.3f) return "filon de " + NomObjet(f.veinPool[i].productId);
                return null;
            }
            for (int i = 1; i < f.entityCursor; i++)
            {
                EntityData e = f.entityPool[i];
                if (e.id != i || (e.pos - pos).sqrMagnitude > (r + 40) * (r + 40)) continue;
                if ((e.pos - pos).magnitude < r + RayonObjet(e.protoId) - 0.2f && Touche(e.pos, e.rot, e.protoId, pos, r)) return NomObjet(e.protoId) + " à " + N((e.pos - pos).magnitude) + " m";
            }
            for (int i = 1; i < f.prebuildCursor; i++)
            {
                PrebuildData e = f.prebuildPool[i];
                if (e.id != i || (e.pos - pos).sqrMagnitude > (r + 40) * (r + 40)) continue;
                if ((e.pos - pos).magnitude < r + RayonObjet(e.protoId) - 0.2f && Touche(e.pos, e.rot, e.protoId, pos, r)) return "fantôme de " + NomObjet(e.protoId) + " à " + N((e.pos - pos).magnitude) + " m";
            }
            if (!foreuse)
                for (int i = 1; i < f.veinCursor; i++)
                    if (f.veinPool[i].id == i && (f.veinPool[i].pos - pos).magnitude < r + 0.3f) return "filon de " + NomObjet(f.veinPool[i].productId);
            return null;
        }

        // Vraie emprise : les blocs de collision du bâtiment, dans son repère (une grande foreuse est un rectangle, pas un cercle).
        static bool Touche(Vector3 sa, Quaternion rot, int protoId, Vector3 q, float r)
        {
            ItemProto it = LDB.items.Select(protoId);
            if (it == null || it.prefabDesc == null || !it.prefabDesc.hasBuildCollider) return true;
            PrefabDesc d = it.prefabDesc;
            ColliderData[] l = d.buildColliders != null && d.buildColliders.Length > 0 ? d.buildColliders : new[] { d.buildCollider };
            Vector3 local = Quaternion.Inverse(rot) * (q - sa);
            foreach (ColliderData c in l)
            {
                Vector3 x = local - c.pos;
                if (Mathf.Abs(x.x) < c.ext.x + r - 0.1f && Mathf.Abs(x.z) < c.ext.z + r - 0.1f) return true;
            }
            return false;
        }

        static float RayonObjet(int protoId)
        {
            ItemProto it = LDB.items.Select(protoId);
            return it == null || it.prefabDesc == null || !it.prefabDesc.hasBuildCollider ? 1f : Rayon(it.prefabDesc);
        }

        internal static ItemProto Objet(string s)
        {
            int n;
            if (int.TryParse(s, out n)) return LDB.items.Select(n);
            string c = s.Trim().ToLowerInvariant();
            if (c == "") return null;
            ItemProto proche = null;
            foreach (ItemProto it in LDB.items.dataArray)
            {
                if (it == null || !it.IsEntity || it.name == null) continue;
                string nom = it.name.ToLowerInvariant();
                if (nom == c) return it;
                if (proche == null && nom.Contains(c)) proche = it;
            }
            return proche;
        }

        // ---------- Drones ----------

        static void Retenir(PlanetFactory f, PlanetData p)
        {
            if (mecha >= 0) return;
            partie = Partie();
            astre = p.id;
            ConstructionModuleComponent m = GameMain.mainPlayer.mecha.constructionModule;
            mecha = m.droneConstructEnabled ? 1 : 0;
            m.droneConstructEnabled = false;
            bases.Clear();
            if (f.defenseSystem != null && f.defenseSystem.battleBases != null)
                for (int i = 1; i < f.defenseSystem.battleBases.cursor; i++)
                {
                    BattleBaseComponent b = f.defenseSystem.battleBases.buffer[i];
                    if (b == null || b.id != i || b.constructionModule == null) continue;
                    bases[i] = b.constructionModule.droneConstructEnabled;
                    b.constructionModule.droneConstructEnabled = false;
                }
            Ecrire();
        }

        static void Rendre()
        {
            if (mecha >= 0 && GameMain.mainPlayer != null) GameMain.mainPlayer.mecha.constructionModule.droneConstructEnabled = mecha == 1;
            PlanetFactory f = Usine();
            if (f != null && f.defenseSystem != null && f.defenseSystem.battleBases != null)
                foreach (KeyValuePair<int, bool> x in bases)
                {
                    if (x.Key >= f.defenseSystem.battleBases.cursor) continue;
                    BattleBaseComponent b = f.defenseSystem.battleBases.buffer[x.Key];
                    if (b != null && b.id == x.Key && b.constructionModule != null) b.constructionModule.droneConstructEnabled = x.Value;
                }
            mecha = -1;
            bases.Clear();
        }

        // ---------- Bilan de fin de construction (demande du joueur, 6/12) ----------
        // Quand tous les fantômes validés sont bâtis : « Mise en production terminée. » (178),
        // ou « … N sans courant : lesquels » (179) pour qu'il aille voir. Jamais de tours reposées toutes seules.
        static List<Fantome> enConstruction = new List<Fantome>();
        static int astreConstruction;

        static void SuivreFin()
        {
            if (enConstruction.Count == 0 || Time.frameCount % 60 != 0) return;
            PlanetData p = GameMain.galaxy == null ? null : GameMain.galaxy.PlanetById(astreConstruction);
            PlanetFactory f = p == null ? null : p.factory;
            if (f == null) return; // planète déchargée : on attend
            if (enConstruction.Any(x => Present(f, x))) return;
            List<Fantome> faits = enConstruction;
            enConstruction = new List<Fantome>();
            PowerSystem ps = f.powerSystem;
            List<string> sansCourant = new List<string>();
            for (int i = 1; i < f.entityCursor; i++)
            {
                EntityData e = f.entityPool[i];
                if (e.id != i || e.powerConId <= 0 || ps == null || e.powerConId >= ps.consumerCursor) continue;
                if (ps.consumerPool[e.powerConId].networkId > 0) continue;
                if (!faits.Any(x => x.Objet == e.protoId && (x.Pos - e.pos).sqrMagnitude < 1f)) continue;
                sansCourant.Add(NomDe(f, e));
            }
            if (sansCourant.Count == 0) Annonces.Ajouter(178, "", "");
            else Annonces.Ajouter(179, string.Join(", ", sansCourant.Take(3).ToArray()) + (sansCourant.Count > 3 ? "…" : ""), "nombre=" + sansCourant.Count);
        }

        // « Minerai de fer 5 » pour une foreuse (gisement n°5), sinon le nom du bâtiment.
        static string NomDe(PlanetFactory f, EntityData e)
        {
            if (e.minerId > 0 && e.minerId < f.factorySystem.minerCursor)
            {
                int[] v = f.factorySystem.minerPool[e.minerId].veins;
                if (v != null && v.Length > 0 && v[0] > 0 && v[0] < f.veinCursor)
                {
                    VeinData d = f.veinPool[v[0]];
                    return Exploiter.NomFilon(d.type) + " " + d.groupIndex;
                }
            }
            return NomObjet(e.protoId);
        }

        internal static PlanetFactory Usine()
        {
            PlanetData p = GameMain.galaxy == null ? null : GameMain.galaxy.PlanetById(astre);
            return p == null ? null : p.factory;
        }

        // Un fantôme à nous est encore là (pas construit, pas retiré par le joueur) ?
        static bool Present(PlanetFactory f, Fantome x)
        {
            if (f == null || x.Id <= 0 || x.Id >= f.prebuildCursor) return false;
            PrebuildData b = f.prebuildPool[x.Id];
            return b.id == x.Id && b.protoId == x.Objet && (b.pos - x.Pos).sqrMagnitude < 0.01f;
        }

        // Quand le joueur pose lui-même une géothermique sur un trou, le jeu retire la base rasée de la liste « Base planétaire »
        // (BuildTool_Click.CreatePrebuilds : enemySystem.RemoveBase(id, false) puis gameScenario.NotifyOnRemovePit()).
        // Nos fantômes ne passent pas par là : on le fait à la validation, pour les géothermiques validées et celles déjà bâties (essai du 7/12).
        static int RelacherBases(PlanetFactory f, List<Fantome> valides)
        {
            if (f == null || f.enemySystem == null) return 0;
            HashSet<int> ruines = new HashSet<int>();
            foreach (Fantome x in valides)
            {
                PrebuildData b = f.prebuildPool[x.Id];
                ItemProto it = LDB.items.Select(b.protoId);
                if (it != null && it.prefabDesc.geothermal && b.parameters != null && b.paramCount > 0 && b.parameters[0] > 0) ruines.Add(b.parameters[0]);
            }
            PowerSystem ps = f.powerSystem;
            if (ps != null)
                for (int i = 1; i < ps.genCursor; i++)
                    if (ps.genPool[i].id == i && ps.genPool[i].geothermal && ps.genPool[i].baseRuinId > 0) ruines.Add(ps.genPool[i].baseRuinId);
            if (ruines.Count == 0) return 0;
            int n = 0;
            EnemyDFGroundSystem es = f.enemySystem;
            for (int i = 1; i < es.bases.cursor; i++)
            {
                DFGBaseComponent g = es.bases.buffer[i];
                if (g == null || g.id != i || g.ruinId <= 0 || !ruines.Contains(g.ruinId)) continue;
                es.RemoveBase(g.id, false);
                if (GameMain.gameScenario != null) GameMain.gameScenario.NotifyOnRemovePit();
                n++;
            }
            return n;
        }

        // ---------- Valider, annuler, lister ----------

        internal static string Fantomes(Dictionary<string, string> a)
        {
            if (!JarvisDSP.JarvisApi.EnPartie()) return "Aucune partie en cours.";
            if (Arg(a, "valider") == "1")
            {
                if (!EnAttente()) return "Rien en attente.";
                int n = fantomes.Count(x => Present(Usine(), x));
                // Bilan de fin : retenir ce qui part en construction (annonce 178 ou 179 quand tout est bâti).
                enConstruction = fantomes.Where(x => Present(Usine(), x)).ToList();
                astreConstruction = astre;
                RelacherBases(Usine(), enConstruction);
                Rendre();
                fantomes.Clear();
                Ecrire();
                // Essai rapide seulement (Claude, jamais la voix) : tout est bâti tout de suite, sans que le joueur se déplace,
                // avec les objets pris dans l'inventaire du mécha (un fantôme dont l'objet manque reste aux drones).
                if (Arg(a, "immediat") == "1")
                {
                    PlanetFactory fi = Usine();
                    Player moi = GameMain.mainPlayer;
                    int faits = 0, manque = 0;
                    foreach (Fantome x in enConstruction)
                    {
                        if (!Present(fi, x)) continue;
                        int inc, pris = moi.package.TakeItem(x.Objet, 1, out inc);
                        if (pris < 1) { manque++; continue; }
                        fi.BuildFinally(moi, x.Id, true, true);
                        faits++;
                    }
                    return "VALIDÉ ET BÂTI TOUT DE SUITE (essai) : " + faits + " bâtiment(s)" + (manque > 0 ? ", " + manque + " laissé(s) aux drones (objet manquant)" : "") + ".";
                }
                return "VALIDÉ : drones rendus, " + n + " fantôme(s) à construire.";
            }
            // Outil de développement, TOLÉRÉ (Zikfreed, 9/12 : pas de verrou, « on ne le vend pas ») : le /guide de Cortex dit de ne pas le proposer.
            if (Arg(a, "batir") == "1") return BatirTout();
            if (Arg(a, "annuler") == "1") return Annuler("ANNULÉ");
            if (Arg(a, "tous") == "1") return TousLesFantomes();
            PlanetFactory f = Usine();
            StringBuilder b = new StringBuilder("FANTÔMES DU CHANTIER");
            if (!EnAttente()) return b.Append(" : aucun, drones libres.").ToString();
            b.Append(" (" + partie + ", planète " + astre + ") : drones " + (mecha >= 0 ? "retenus" : "libres") + "\n");
            foreach (Fantome x in fantomes)
                b.Append("- ").Append(NomObjet(x.Objet)).Append(" n°").Append(x.Id).Append(" en ").Append(Position(x.Pos)).Append(Present(f, x) ? "" : " : plus là (construit ou retiré)").Append('\n');
            return b.Append("Le joueur dit « oui » : /fantomes?valider=1 ; « non » : /fantomes?annuler=1.").ToString();
        }

        // Construction « magique », OUTIL DE DÉVELOPPEMENT (Zikfreed, 9/12 : « on gagne du temps » pendant les essais) : tous les fantômes de la planète
        // où l'on est (déjà validés, ceux du joueur aussi), payés avec l'inventaire du mécha ; ce qui manque reste aux drones.
        static string BatirTout()
        {
            PlanetData p = GameMain.localPlanet;
            PlanetFactory f = p == null ? null : p.factory;
            if (f == null) return "Pas sur une planète.";
            if (EnAttente()) return "Chantier en attente : d'abord /fantomes?valider=1.";
            Player moi = GameMain.mainPlayer;
            int faits = 0;
            Dictionary<int, int> manque = new Dictionary<int, int>();
            int fin = f.prebuildCursor;
            for (int i = 1; i < fin; i++)
            {
                if (f.prebuildPool[i].id != i) continue;
                int objet = f.prebuildPool[i].protoId;
                if (f.prebuildPool[i].itemRequired > 0)
                {
                    int inc, pris = moi.package.TakeItem(objet, 1, out inc);
                    if (pris < 1) { int m; manque.TryGetValue(objet, out m); manque[objet] = m + 1; continue; }
                }
                f.BuildFinally(moi, i, true, true);
                faits++;
            }
            StringBuilder b = new StringBuilder("BÂTI TOUT DE SUITE sur " + p.displayName + " : " + faits + " bâtiment(s)");
            if (manque.Count > 0) b.Append(" ; restent aux drones (objet manquant) : ").Append(string.Join(", ", manque.Select(k => k.Value + " " + NomObjet(k.Key)).ToArray()));
            return b.Append('.').ToString();
        }

        // Tous les fantômes de la planète où l'on est (ceux du joueur aussi) : objet, place, angle, distances entre stations, tapis.
        static string TousLesFantomes()
        {
            PlanetData p = GameMain.localPlanet;
            PlanetFactory f = p == null ? null : p.factory;
            if (f == null) return "Pas sur une planète.";
            StringBuilder b = new StringBuilder("TOUS LES FANTÔMES de " + p.displayName + " :\n");
            List<int> stations = new List<int>();
            Dictionary<int, int> parObjet = new Dictionary<int, int>();
            for (int i = 1; i < f.prebuildCursor; i++)
            {
                PrebuildData e = f.prebuildPool[i];
                if (e.id != i) continue;
                bool mien = fantomes.Any(x => x.Id == i);
                ItemProto it = LDB.items.Select(e.protoId);
                bool tapis = it != null && it.prefabDesc != null && it.prefabDesc.isBelt;
                int n;
                parObjet.TryGetValue(e.protoId, out n);
                parObjet[e.protoId] = n + 1;
                if (it != null && it.prefabDesc != null && it.prefabDesc.isStation && !it.prefabDesc.isVeinCollector) stations.Add(i);
                if (tapis) continue;
                Vector3 av = e.rot * Vector3.forward;
                float angle = Vector3.SignedAngle(Maths.SphericalRotation(e.pos, 0) * Vector3.forward, av, e.pos.normalized);
                b.Append("- n°").Append(i).Append(' ').Append(NomObjet(e.protoId)).Append(mien ? " (chantier)" : "").Append(" en ").Append(Position(e.pos))
                 .Append(", angle ").Append(N(angle)).Append("°, rayon ").Append(N(RayonObjet(e.protoId))).Append(" m\n");
            }
            foreach (KeyValuePair<int, int> k in parObjet) b.Append("  total ").Append(NomObjet(k.Key)).Append(" : ").Append(k.Value).Append('\n');
            for (int i = 0; i < stations.Count; i++)
                for (int j = i + 1; j < stations.Count; j++)
                {
                    Vector3 u = f.prebuildPool[stations[i]].pos, v = f.prebuildPool[stations[j]].pos;
                    b.Append("  stations n°").Append(stations[i]).Append(" et n°").Append(stations[j]).Append(" : ").Append(N((u - v).magnitude)).Append(" m entre les centres\n");
                }
            // Stations construites à moins de 150 m d'Icarus, et l'écart entre elles (pour copier une rangée faite par le joueur).
            Vector3 ici = GameMain.mainPlayer.position;
            List<Vector3> faites = new List<Vector3>();
            for (int i = 1; i < f.entityCursor; i++)
            {
                EntityData e = f.entityPool[i];
                if (e.id != i || e.stationId <= 0 || (e.pos - ici).magnitude > 150) continue;
                ItemProto ie = LDB.items.Select(e.protoId);
                if (ie == null || ie.prefabDesc == null || ie.prefabDesc.isVeinCollector) continue; // la grande foreuse a aussi un stock de station
                faites.Add(e.pos);
                b.Append("- station construite (").Append(NomObjet(e.protoId)).Append(") en ").Append(Position(e.pos)).Append('\n');
            }
            for (int i = 0; i < faites.Count; i++)
                for (int j = i + 1; j < faites.Count; j++)
                    b.Append("  stations construites ").Append(i + 1).Append(" et ").Append(j + 1).Append(" : ").Append(N((faites[i] - faites[j]).magnitude)).Append(" m entre les centres\n");
            return b.ToString();
        }

        // Retire un fantôme du chantier en cours (tour de courant en trop, trouvée à la fin du calcul).
        // Fantômes du chantier en cours pour un objet (ce que le calcul a prévu de poser).
        internal static int Compter(int objet)
        {
            PlanetFactory f = Usine();
            return f == null ? 0 : fantomes.Count(x => x.Objet == objet && Present(f, x));
        }

        internal static void Retirer(PlanetFactory f, int id)
        {
            if (id <= 0 || id >= f.prebuildCursor || f.prebuildPool[id].id != id) return;
            f.RemovePrebuildWithComponents(id);
            fantomes.RemoveAll(x => x.Id == id);
        }

        static string Annuler(string titre)
        {
            if (!EnAttente()) return "Rien en attente.";
            PlanetFactory f = Usine();
            int n = 0;
            foreach (Fantome x in fantomes)
                if (Present(f, x))
                {
                    f.prebuildPool[x.Id].ruinId = 0; // sinon le jeu effacerait le trou avec le fantôme de centrale
                    f.RemovePrebuildWithComponents(x.Id);
                    n++;
                }
            fantomes.Clear();
            reglages.Clear();
            Rendre();
            Ecrire();
            return titre + " : " + n + " fantôme(s) du chantier retiré(s), drones rendus.";
        }

        // ---------- La précaution : fichier d'état, relu au chargement de la partie ----------

        static void Ecrire()
        {
            try
            {
                string fichier = Fichier();
                if (!EnAttente() && reglages.Count == 0) { if (File.Exists(fichier)) File.Delete(fichier); return; }
                StringBuilder b = new StringBuilder();
                b.Append("partie|").Append(partie.Replace('|', '/')).Append('|').Append(astre).Append('\n');
                b.Append("mecha|").Append(mecha).Append('\n');
                foreach (KeyValuePair<int, bool> x in bases) b.Append("base|").Append(x.Key).Append('|').Append(x.Value ? 1 : 0).Append('\n');
                foreach (Fantome x in fantomes)
                    b.Append("fantome|").Append(x.Id).Append('|').Append(x.Objet).Append('|').Append(x.Pos.x.ToString("R", Inv)).Append('|').Append(x.Pos.y.ToString("R", Inv)).Append('|').Append(x.Pos.z.ToString("R", Inv)).Append('\n');
                foreach (Reglage x in reglages)
                    b.Append("regler|").Append(x.Pos.x.ToString("R", Inv)).Append('|').Append(x.Pos.y.ToString("R", Inv)).Append('|').Append(x.Pos.z.ToString("R", Inv)).Append('|').Append(string.Join(",", x.Objets.Select(o => o.ToString()).ToArray())).Append('|').Append(x.PortSortie).Append('|').Append(x.Stocke ? 1 : 0).Append('|').Append(x.Nom.Replace('|', '/').Replace('\n', ' ')).Append('|').Append(Code(x.Logique)).Append('|').Append(Code(x.Sorties)).Append('\n');
                Directory.CreateDirectory(Path.GetDirectoryName(fichier));
                File.WriteAllText(fichier, b.ToString(), new UTF8Encoding(false));
            }
            catch (Exception e) { UnityEngine.Debug.LogWarning("Jarvis : chantier non écrit : " + e.Message); }
        }

        static object partieVue;

        // Appelé à chaque image : à chaque nouvelle partie chargée, une attente laissée en plan est annulée.
        static DateTime prochainReglage;

        // Stations construites depuis le « oui » : on les règle (récepteur local, télépourvoyeur), une fois.
        static string ReglerStations()
        {
            if (reglages.Count == 0 || DateTime.Now < prochainReglage) return null;
            prochainReglage = DateTime.Now.AddSeconds(1);
            PlanetFactory f = Usine();
            if (f == null || f.transport == null || GameMain.mainPlayer == null) return null;
            StringBuilder b = new StringBuilder();
            foreach (Reglage r in reglages.ToList())
                for (int i = 1; i < f.entityCursor; i++)
                {
                    EntityData e = f.entityPool[i];
                    if (e.id != i || e.stationId <= 0 || (e.pos - r.Pos).sqrMagnitude > 1) continue;
                    StationComponent sc = f.transport.stationPool[e.stationId];
                    if (sc == null) break;
                    if (!r.Stocke)
                    {
                        ItemProto it = LDB.items.Select(e.protoId);
                        // Limite = « Max par techno » : capacité de base + recherches (16 000 chez le joueur, pas 10 000).
                        int max = it == null || it.prefabDesc == null ? 5000 : it.prefabDesc.stationMaxItemCount;
                        if (GameMain.history != null) max += sc.isStellar ? GameMain.history.remoteStationExtraStorage : GameMain.history.localStationExtraStorage;
                        for (int k = 0; k < r.Objets.Length && k < sc.storage.Length; k++)
                        {
                            if (r.Logique != null && k < r.Logique.Length && r.Logique[k].Length >= 4)
                            {
                                int[] l = r.Logique[k];
                                f.transport.SetStationStorage(e.stationId, k, l[0], l[3] > 0 ? l[3] : max, (ELogisticStorage)l[1], sc.isStellar ? (ELogisticStorage)l[2] : ELogisticStorage.None, GameMain.mainPlayer);
                            }
                            else if (r.Objets[k] == Distorteur)
                                // Distorteurs (Zikfreed, 6/12) : « Télérécepteur » pour les faire venir, « Pourvoyeur local » pour que les autres stations de la planète puissent en demander.
                                f.transport.SetStationStorage(e.stationId, k, Distorteur, LimiteDistorteurs(), ELogisticStorage.Supply, ELogisticStorage.Demand, GameMain.mainPlayer);
                            else
                                // Minerai : « Récepteur local » (les drones le prennent aux grandes foreuses) et « Télépourvoyeur » (vers les autres planètes).
                                f.transport.SetStationStorage(e.stationId, k, r.Objets[k], max, ELogisticStorage.Demand, sc.isStellar ? ELogisticStorage.Supply : ELogisticStorage.None, GameMain.mainPlayer);
                        }
                        sc.droneAutoReplenish = true; // dépôt automatique des drones et des vaisseaux (demande du joueur)
                        sc.shipAutoReplenish = true;
                        sc.deliveryDrones = 100; // chargement minimum 100 % : pas de vaisseau qui part avec un seul minerai
                        sc.deliveryShips = 100;
                        // Puissance de recharge, portées, distance de distorsion, regroupement : jamais touchés (règle du joueur).
                        if (r.Nom != "") f.WriteExtraInfoOnEntity(e.id, r.Nom);
                        r.Stocke = true;
                        b.Append("Station réglée : ").Append(r.Nom != "" ? r.Nom + " : " : "").Append(string.Join(", ", r.Objets.Select(o => o == Distorteur ? "distorteurs (pourvoyeur local, télérécepteur)" : NomObjet(o) + (r.Logique != null ? "" : " (récepteur local, télépourvoyeur)")).ToArray())).Append(". ");
                    }
                    // Ports de sortie (tour d'énergie, tour des liquides) : chacun quand son tapis est construit.
                    if (r.Sorties != null && sc.slots != null)
                    {
                        List<int[]> reste = new List<int[]>();
                        foreach (int[] s in r.Sorties)
                        {
                            if (s.Length < 2 || s[0] < 0 || s[0] >= sc.slots.Length) continue;
                            if (sc.slots[s[0]].beltId <= 0) { reste.Add(s); continue; }
                            sc.slots[s[0]].dir = IODir.Output;
                            sc.slots[s[0]].storageIdx = s[1];
                            b.Append("Port ").Append(s[0] + 1).Append(" en sortie. ");
                        }
                        r.Sorties = reste.Count > 0 ? reste.ToArray() : null;
                        if (r.Sorties != null) { Ecrire(); break; }
                    }
                    // Le port vers la station suivante : seulement quand son tapis est construit.
                    if (r.PortSortie >= 0 && sc.slots != null && r.PortSortie < sc.slots.Length)
                    {
                        if (sc.slots[r.PortSortie].beltId <= 0) { Ecrire(); break; }
                        sc.slots[r.PortSortie].dir = IODir.Output;
                        sc.slots[r.PortSortie].storageIdx = ReserveDistorteurs;
                        b.Append("Port ").Append(r.PortSortie + 1).Append(" : sort les distorteurs vers la station suivante. ");
                    }
                    reglages.Remove(r);
                    break;
                }
            if (b.Length > 0) Ecrire();
            return b.Length > 0 ? b.ToString() : null;
        }

        // Fantômes de centrales géothermiques posés sans parameters (avant le 9/12) : le jeu plante (UIRemoveBasePitButton).
        // Réparés une fois par partie chargée : parameters[0] = 0 (pas de trou).
        static void ReparerGeothermie()
        {
            foreach (PlanetFactory f in GameMain.data.factories)
            {
                if (f == null) continue;
                for (int i = 1; i < f.prebuildCursor; i++)
                {
                    if (f.prebuildPool[i].id != i) continue;
                    PrefabDesc d = PlanetFactory.PrefabDescByModelIndex[f.prebuildPool[i].modelIndex];
                    if (d == null || !d.geothermal || (f.prebuildPool[i].parameters != null && f.prebuildPool[i].parameters.Length > 0)) continue;
                    f.prebuildPool[i].InitParametersArray(1);
                    f.prebuildPool[i].parameters[0] = 0;
                    f.prebuildPool[i].paramCount = 1;
                }
            }
        }

        internal static string Suivre()
        {
            if (!JarvisDSP.JarvisApi.EnPartie()) return null;
            if (ReferenceEquals(GameMain.data, partieVue)) { SuivreFin(); return ReglerStations(); }
            partieVue = GameMain.data;
            ReparerGeothermie();
            enConstruction = new List<Fantome>();
            // Une autre partie était en attente dans ce même lancement : on la laisse dans le fichier (elle sera annulée à son chargement).
            mecha = -1;
            bases.Clear();
            fantomes.Clear();
            reglages.Clear();
            string fichier = Fichier();
            if (!File.Exists(fichier)) return null;
            string[] l = File.ReadAllLines(fichier);
            string[] t = l.Length > 0 ? l[0].Split('|') : new string[0];
            if (t.Length < 3 || t[0] != "partie" || t[1] != Partie().Replace('|', '/')) return null;
            partie = Partie();
            int.TryParse(t[2], out astre);
            foreach (string ligne in l.Skip(1))
            {
                string[] c = ligne.Split('|');
                if (c[0] == "mecha" && c.Length > 1) int.TryParse(c[1], out mecha);
                else if (c[0] == "base" && c.Length > 2) { int i; if (int.TryParse(c[1], out i)) bases[i] = c[2] == "1"; }
                else if (c[0] == "fantome" && c.Length > 5)
                {
                    Fantome x = new Fantome();
                    float px, py, pz;
                    int.TryParse(c[1], out x.Id);
                    int.TryParse(c[2], out x.Objet);
                    float.TryParse(c[3], NumberStyles.Float, Inv, out px);
                    float.TryParse(c[4], NumberStyles.Float, Inv, out py);
                    float.TryParse(c[5], NumberStyles.Float, Inv, out pz);
                    x.Pos = new Vector3(px, py, pz);
                    fantomes.Add(x);
                }
                else if (c[0] == "regler" && c.Length > 4)
                {
                    Reglage x = new Reglage();
                    float px, py, pz;
                    float.TryParse(c[1], NumberStyles.Float, Inv, out px);
                    float.TryParse(c[2], NumberStyles.Float, Inv, out py);
                    float.TryParse(c[3], NumberStyles.Float, Inv, out pz);
                    x.Pos = new Vector3(px, py, pz);
                    x.Objets = c[4].Split(',').Select(o => { int v; int.TryParse(o, out v); return v; }).Where(v => v > 0).ToArray();
                    if (c.Length > 5) int.TryParse(c[5], out x.PortSortie);
                    if (c.Length > 6) x.Stocke = c[6] == "1";
                    if (c.Length > 7) x.Nom = c[7];
                    if (c.Length > 8) x.Logique = Decode(c[8]);
                    if (c.Length > 9) x.Sorties = Decode(c[9]);
                    reglages.Add(x);
                }
            }
            if (EnAttente()) return Annuler("Partie rechargée pendant une attente : chantier ANNULÉ");
            return reglages.Count > 0 ? "Stations du chantier à régler dès qu'elles seront construites : " + reglages.Count : null;
        }

        // ---------- Outils ----------

        internal static string Arg(Dictionary<string, string> a, string k) { string v; return a.TryGetValue(k, out v) ? v.Trim() : ""; }

        static bool Nombre(string s, out float v) { return float.TryParse(s.Replace(',', '.'), NumberStyles.Float, Inv, out v); }

        internal static string Position(Vector3 pos)
        {
            int latd, latf, logd, logf;
            bool nord, sud, ouest, est;
            Maths.GetLatitudeLongitude(pos, out latd, out latf, out logd, out logf, out nord, out sud, out ouest, out est);
            return latd + "°" + latf.ToString("00") + "' " + (nord ? "N" : sud ? "S" : "") + " " + logd + "°" + logf.ToString("00") + "' " + (est ? "E" : ouest ? "O" : "");
        }
    }
}
