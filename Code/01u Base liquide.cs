// Jarvis : « exploite la planète » sur une planète VIERGE et LIQUIDE (presque tout en eau, aucun courant). Règles de Zikfreed (6/12) :
//   - tout part de l'équateur, sur un socle de fondations mauves ;
//   - tour d'énergie (« Énergie · planète ») : demande 1000 accumulateurs pleins au plus, renvoie les vides ; 20 échangeurs en décharge,
//     deux rangées de 10 face à face, PARALLÈLES ; tapis des pleins à l'extérieur (séparateurs), tapis des vides au milieu, avalé du même côté ;
//     agrandissable par copier-coller d'une paire au bout ;
//   - tour des liquides (« Liquides · planète ») : eau (pompes sur un carré d'eau laissé libre, reliées entre elles) et pétrole ;
//   - générateurs de distorsion par TAPIS : tour d'énergie -> tour des liquides -> stations des minerais (pas par drones ni vaisseaux) ;
//   - tout bâtiment a besoin d'un sol (fondation), sauf les tapis.
// Repère : « cases » de la grille de construction à l'équateur (x vers l'est, y vers le nord), à partir de la tour d'énergie.
// Branchements lus dans un plan de Zikfreed : tapis -> séparateur entrée 3 (ouest), séparateur -> tapis sortie 1 (est) et 0/2 (nord/sud) ;
// tapis -> échangeur port 0 (nord) ou 2 (sud) ; échangeur -> tapis par l'autre port ; un tapis en rejoint un autre par l'entrée 2 ou 3.
// Fil principal seulement.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;

namespace JarvisDSP
{
    static partial class Exploiter
    {
        const int Echangeur = 2209, Separateur = 2020, PompeAEau = 2306, AccuPlein = 2207, AccuVide = 2206, Eau = 1000, Petrole = 1007;
        const int MaxAccusPleins = 1000;  // ne pas vider les autres planètes (Zikfreed)
        const int Colonnes = 10;          // 2 rangées de 10 échangeurs
        const int PasEchangeurs = 10;     // cases entre deux échangeurs (toit de 11,7 m : 12,6 m entre les centres)
        const int RangeeEchangeurs = 5;   // y des rangées : +5 et -5
        const int LigneSeparateurs = 10;  // y des tapis des pleins : +10 et -10
        const int XPremier = 10;          // x du premier échangeur
        const int XLiquides = -30;        // x de la tour des liquides
        const int EcartMines = 24;        // cases entre deux stations
        const float YCollecteur = 19f, YPompes = 21.2f; // pompes sur l'eau, au nord du socle (qui relève le fond jusque vers y = 17)
        const float BordSocle = 13.5f;    // le socle couvre y de -13,5 à 13,5 (3 rangées de dalles de 9)

        // Le jeu donne la hauteur du sol depuis le centre ; le niveau du liquide (waterHeight) se compte depuis le rayon (voir 21a).
        internal static float Mer(PlanetData p) { return p.realRadius + p.waterHeight; }
        // Hauteur d'une fondation (le jeu : rayon x 100 + 20 cm). Tapis et bâtiments au-dessus de l'eau se posent à ce niveau, pas à la
        // surface de l'eau : sinon une fondation posée plus tard les enterre (Zikfreed, 6/12 : zone rouge sous les tapis).
        internal static float Niveau(PlanetData p) { return Mathf.Max(Mer(p), p.realRadius + 0.2f); }

        static bool liquide;              // pendant le calcul : planète vierge et liquide
        static readonly List<Vector3> toursSurEau = new List<Vector3>();

        // ---------- Type de planète ----------
        internal static float PartEau(PlanetData p)
        {
            if (p.waterItemId <= 0 || p.data == null) return 0;
            int n = 0, eau = 0;
            for (float lat = -80; lat <= 80; lat += 4)
                for (float lon = -180; lon < 180; lon += 4)
                {
                    n++;
                    if (p.data.QueryModifiedHeight(Maths.GetPosByLatitudeAndLongitude(lat, lon, p.realRadius)) < Mer(p) - 0.1f) eau++;
                }
            return n == 0 ? 0 : (float)eau / n;
        }

        static bool Vierge(PlanetFactory f)
        {
            PowerSystem ps = f.powerSystem;
            if (ps != null)
                for (int i = 1; i < ps.nodeCursor; i++)
                {
                    if (ps.nodePool[i].id != i) continue;
                    // Des centrales géothermiques seules ne comptent pas : la planète reste vierge (Gamma Pegasi I, 9/12 : 9 centrales
                    // d'essai sur la lave, et la ferme se calculait sans base ni échangeurs).
                    int g = f.entityPool[ps.nodePool[i].entityId].powerGenId;
                    if (g > 0 && ps.genPool[g].geothermal) continue;
                    return false;
                }
            return true;
        }

        static bool AvecPetrole(PlanetFactory f)
        {
            for (int i = 1; i < f.veinCursor; i++) if (f.veinPool[i].id == i && f.veinPool[i].type == EVeinType.Oil && f.veinPool[i].amount > 0) return true;
            return false;
        }

        internal static string TypeDePlanete(PlanetFactory f, PlanetData p, out bool baseLiquide)
        {
            float eau = PartEau(p);
            bool vierge = Vierge(f), estLiquide = eau >= 0.6f, petrole = AvecPetrole(f);
            baseLiquide = vierge && estLiquide;
            return (vierge ? "vierge" : "déjà colonisée") + (estLiquide ? ", liquide (" + Mathf.RoundToInt(eau * 100) + " % d'eau)" : eau > 0 ? ", " + Mathf.RoundToInt(eau * 100) + " % d'eau" : "") + (petrole ? ", avec du pétrole" : "");
        }

        // ---------- Repère en cases ----------
        class Repere
        {
            public PlanetData P;
            public float Lat0, Lon0, Deg;
            // Au niveau du sol (fondations, plage) ou de l'eau, jamais dedans : le jeu laisse poser un fantôme enfoncé,
            // un humain non (essai du 6/12 : tronc et réservoirs « dans le sol », impossibles à brancher ensuite).
            public Vector3 A(float x, float y)
            {
                Vector3 v = Maths.GetPosByLatitudeAndLongitude(Lat0 + y * Deg, Lon0 + x * Deg, P.realRadius);
                return P.data == null ? v : v.normalized * Mathf.Max(P.data.QueryModifiedHeight(v), Niveau(P));
            }
        }

        static float LatDe(Vector3 v) { return Mathf.Asin(Mathf.Clamp(v.normalized.y, -1, 1)) * Mathf.Rad2Deg; }
        static float LonDe(Vector3 v)
        {
            Vector3 a = Maths.GetPosByLatitudeAndLongitude(0, 0, 1), b = Maths.GetPosByLatitudeAndLongitude(0, 90, 1);
            Vector3 h = new Vector3(v.x, 0, v.z).normalized;
            return Mathf.Atan2(Vector3.Dot(h, b), Vector3.Dot(h, a)) * Mathf.Rad2Deg;
        }

        static Repere RepereEn(PlanetData p, float lon)
        {
            Vector3 c = p.aux.Snap(Maths.GetPosByLatitudeAndLongitude(0, lon, p.realRadius), true);
            return new Repere { P = p, Lat0 = LatDe(c), Lon0 = LonDe(c), Deg = 360f / (5f * Segments(p)) };
        }

        // Port d'un bâtiment, dans le monde.
        static Vector3 Port(ItemProto it, Vector3 pos, Quaternion rot, int k) { return pos + rot * it.prefabDesc.portPoses[k].position; }

        // ---------- Tapis prévus, posés à la fin (le meilleur convoyeur dont il y a assez) ----------
        class Chemin
        {
            public List<Vector3> P = new List<Vector3>();
            public int De, DePort = -1, Vers, VersPort = -1;
            public Chemin VersChemin; public int VersIndex, VersEntree;
            public List<int> Ids = new List<int>();
        }

        // Cases d'une ligne brisée (coudes en cases, segments droits nord-sud ou est-ouest), une case par pas.
        static void Ligne(Chemin c, Repere r, params float[] xy)
        {
            int m = xy.Length / 2;
            if (m == 0) return;
            for (int k = 0; k + 1 < m; k++)
            {
                float x = xy[2 * k], y = xy[2 * k + 1], x2 = xy[2 * k + 2], y2 = xy[2 * k + 3];
                int n = Mathf.RoundToInt(Mathf.Max(Mathf.Abs(x2 - x), Mathf.Abs(y2 - y)));
                for (int i = 0; i < n; i++) c.P.Add(r.A(x + (x2 - x) * i / n, y + (y2 - y) * i / n));
            }
            c.P.Add(r.A(xy[2 * m - 2], xy[2 * m - 1]));
        }

        // Pendant la pose du pétrole : une case (x, y) déjà prise (foreuse, bâtiment, fantôme). null = pas d'esquive.
        static Func<float, float, bool> bloque;
        // Les cases des lignes droites du pétrole (voies, méridiens, détours) : un contournement ne les croise pas (Sargas II, 7/12 : rectangle et bout de tapis).
        static HashSet<long> reserve;
        static long Cle(float x, float y) { return (long)Mathf.RoundToInt(x) * 100003L + Mathf.RoundToInt(y); }

        // Comme Ligne, mais le tapis esquive ce qui est sur son chemin (Zikfreed, 7/12 : les foreuses d'abord, puis les tapis qui
        // « esquivent ce qui est sur ton chemin ») : devant un obstacle, il s'écarte de côté (1 à 15 cases), longe l'obstacle et revient.
        // Les 4 premières et 4 dernières cases ne sont pas testées : elles touchent les bâtiments qu'elles relient.
        static void LigneE(Chemin c, Repere r, params float[] xy)
        {
            int m = xy.Length / 2;
            if (m == 0) return;
            if (bloque == null) { Ligne(c, r, xy); return; }
            List<float[]> cs = new List<float[]>();
            for (int k = 0; k + 1 < m; k++)
            {
                float x = xy[2 * k], y = xy[2 * k + 1], x2 = xy[2 * k + 2], y2 = xy[2 * k + 3];
                int n = Mathf.RoundToInt(Mathf.Max(Mathf.Abs(x2 - x), Mathf.Abs(y2 - y)));
                for (int i = 0; i < n; i++) cs.Add(new[] { x + (x2 - x) * i / n, y + (y2 - y) * i / n });
            }
            cs.Add(new[] { xy[2 * m - 2], xy[2 * m - 1] });
            int N = cs.Count;
            Func<int, bool> libre = i => i < 4 || i > N - 5 || !bloque(cs[i][0], cs[i][1]);
            List<float[]> o = new List<float[]>();
            int a = 0;
            while (a < N)
            {
                if (libre(a)) { o.Add(cs[a]); a++; continue; }
                int j = a;
                while (j < N && !libre(j)) j++;
                if (j >= N) { for (int u = a; u < N; u++) o.Add(cs[u]); break; }
                float[] av = cs[a - 1], ap = cs[j];
                float dx = Mathf.Sign(cs[a][0] - av[0]) * (Mathf.Abs(cs[a][0] - av[0]) > 0.3f ? 1 : 0), dy = Mathf.Sign(cs[a][1] - av[1]) * (Mathf.Abs(cs[a][1] - av[1]) > 0.3f ? 1 : 0);
                float px = -dy, py = dx; // de côté
                List<float[]> t = null;
                for (int d = 1; d <= 15 && t == null; d++)
                    foreach (int sg in new[] { 1, -1 })
                    {
                        List<float[]> e = new List<float[]>();
                        for (int s = 1; s <= d; s++) e.Add(new[] { av[0] + px * sg * s, av[1] + py * sg * s });
                        for (int u = a; u <= j; u++) e.Add(new[] { cs[u][0] + px * sg * d, cs[u][1] + py * sg * d });
                        for (int s = d - 1; s >= 1; s--) e.Add(new[] { ap[0] + px * sg * s, ap[1] + py * sg * s });
                        if (e.Any(z => bloque(z[0], z[1]) || (reserve != null && reserve.Contains(Cle(z[0], z[1]))))) continue; // ni obstacle, ni une autre ligne du pétrole
                        t = e; break;
                    }
                if (t != null) { o.AddRange(t); esquives++; }
                else for (int u = a; u < j; u++) o.Add(cs[u]); // pas de place autour : tant pis, le joueur verra
                a = j;
            }
            foreach (float[] z in o) c.P.Add(r.A(z[0], z[1]));
        }
        static int esquives;

        // Un filon solide (pas le pétrole) à moins de d mètres : la place d'une foreuse, que l'anneau laisse libre.
        static bool PresDUnFilon(PlanetFactory f, Vector3 q, float d)
        {
            float d2 = d * d;
            for (int i = 1; i < f.veinCursor; i++)
            {
                VeinData v = f.veinPool[i];
                if (v.id != i || v.amount <= 0 || v.type == EVeinType.Oil) continue;
                if ((v.pos - q).sqrMagnitude < d2) return true;
            }
            return false;
        }

        static int IndexDe(Chemin c, Vector3 q)
        {
            int mieux = 0;
            float d = float.MaxValue;
            for (int i = 0; i < c.P.Count; i++) { float x = (c.P[i] - q).sqrMagnitude; if (x < d) { d = x; mieux = i; } }
            return mieux;
        }

        static int PoserChemins(PlanetFactory f, PlanetData p, List<Chemin> l, StringBuilder b)
        {
            int total = l.Sum(c => c.P.Count);
            if (total == 0) return 0;
            ItemProto it = null;
            foreach (int id in new[] { 2003, 2002, 2001 })
                if (GameMain.mainPlayer.package.GetItemCount(id) >= total) { it = LDB.items.Select(id); break; }
            // Pas assez d'aucun : le meilleur débloqué, posé quand même ; ce qui manque reste en fantômes (Zikfreed, 7/12, pétrole de Sargas II).
            if (it == null)
            {
                foreach (int id in new[] { 2003, 2002, 2001 })
                    if (GameMain.history.ItemUnlocked(id) || GameMain.mainPlayer.package.GetItemCount(id) > 0) { it = LDB.items.Select(id); break; }
                if (it == null) it = LDB.items.Select(2001);
                b.Append("  MANQUE ").Append(total - GameMain.mainPlayer.package.GetItemCount(it.ID)).Append(" ").Append(NomObjet(it.ID)).Append(" dans le mécha (restent en fantômes).\n");
            }
            // D'abord tous les tapis, puis les branchements (un tapis peut en rejoindre un autre posé plus tard).
            // Hauteur : sur le sol (plage relevée par le socle) ou à la surface de l'eau, jamais dedans (essai du 6/12 : tronc « parti dans le sol »).
            float mer = Niveau(p);
            foreach (Chemin c in l)
                for (int k = 0; k < c.P.Count; k++)
                    if (p.data != null) c.P[k] = c.P[k].normalized * Mathf.Max(Mathf.Max(p.data.QueryModifiedHeight(c.P[k]), mer), c.P[k].magnitude);
            foreach (Chemin c in l)
                for (int k = 0; k < c.P.Count; k++)
                {
                    Vector3 dir = k + 1 < c.P.Count ? c.P[k + 1] - c.P[k]
                                : c.VersChemin != null ? c.VersChemin.P[c.VersIndex] - c.P[k]
                                : k > 0 ? c.P[k] - c.P[k - 1] : Vector3.Cross(c.P[k].normalized, Vector3.up);
                    c.Ids.Add(Chantier.Ajouter(f, p, it, c.P[k], Quaternion.LookRotation(dir, c.P[k].normalized), null, 0));
                }
            foreach (Chemin c in l)
            {
                if (c.Ids.Count == 0) continue;
                if (c.De != 0) f.WriteObjectConn(-c.De, c.DePort, true, -c.Ids[0], 1);
                for (int k = 1; k < c.Ids.Count; k++) f.WriteObjectConn(-c.Ids[k - 1], 0, true, -c.Ids[k], 1);
                int fin = c.Ids[c.Ids.Count - 1];
                if (c.Vers != 0) f.WriteObjectConn(-fin, 0, true, -c.Vers, c.VersPort);
                else if (c.VersChemin != null && c.VersChemin.Ids.Count > c.VersIndex) f.WriteObjectConn(-fin, 0, true, -c.VersChemin.Ids[c.VersIndex], c.VersEntree);
            }
            b.Append("  Tapis de la base : ").Append(total).Append(" ").Append(NomObjet(it.ID)).Append('\n');
            return total;
        }

        // ---------- Le socle ----------
        class Socle { public Repere R; public float XMin, XMax; public int Mines; }

        // Longueur du socle vers l'ouest : tour des liquides puis les stations des minerais.
        const float MargeFilons = 14f; // cases (~18 m) gardées libres autour du socle pour les foreuses
        // Un point dans le socle (avec une marge en cases) : un trou de base rasée là est rebouché par les fondations.
        static bool DansSocle(Socle s, Vector3 pos, float marge)
        {
            float x = Mathf.DeltaAngle(s.R.Lon0, LonDe(pos)) / s.R.Deg, y = (LatDe(pos) - s.R.Lat0) / s.R.Deg;
            return x >= s.XMin - marge && x <= s.XMax + marge && Mathf.Abs(y) <= BordSocle + marge;
        }
        static float XMinSocle(int mines, bool liquides) { return (liquides ? XLiquides : 0) - EcartMines * mines - 8; }
        // Tour des liquides seulement s'il y a de l'eau ou du pétrole (Sargas III, 7/12 : sinon la 1re mine prend sa place).
        // Eau pompée seulement sur une planète liquide (Zikfreed, 7/12 : « pas besoin de pomper l'eau sur toutes les planètes »).
        static bool EstLiquide(PlanetData p) { return PartEau(p) >= 0.6f; }
        static bool AvecLiquides(PlanetFactory f, PlanetData p) { return EstLiquide(p) || AvecPetrole(f); }
        static int PairesEch = Colonnes; // ferme à éoliennes : autant de paires que le vent en nourrit (EstimerPaires)
        static float XMaxSocle { get { return XPremier + PasEchangeurs * (PairesEch - 1) + 7; } }

        // Place le long de l'équateur : sans filon ni bâtiment sous le socle, de l'eau au nord pour les pompes, près d'Icarus.
        static Socle PlaceSocle(PlanetFactory f, PlanetData p, Vector3 icarus, int mines)
        {
            float xmin = XMinSocle(mines, AvecLiquides(f, p)), deg = 360f / (5f * Segments(p));
            bool eauNord = EstLiquide(p); // pompes seulement sur une planète liquide
            float lonIcarus = LonDe(icarus);
            Socle mieux = null;
            float note = float.MaxValue;
            for (float lon = -180; lon < 180; lon += 1f)
            {
                float score = Mathf.Abs(Mathf.DeltaAngle(lon, lonIcarus)) * 2;
                float lonMin = lon + xmin * deg, lonMax = lon + XMaxSocle * deg, latMax = (BordSocle + 1) * deg;
                for (int i = 1; i < f.veinCursor; i++)
                {
                    VeinData v = f.veinPool[i];
                    if (v.id != i) continue;
                    float la = LatDe(v.pos), lo = LonDe(v.pos);
                    if (Mathf.Abs(la) <= latMax && Mathf.DeltaAngle(lonMin, lo) >= 0 && Mathf.DeltaAngle(lo, lonMax) >= 0) score += 1000;
                    // Et de la marge autour (Zikfreed, 7/12 : une station trop près d'un gisement empêche d'y mettre la foreuse comme il faut).
                    else if (Mathf.Abs(la) <= latMax + MargeFilons * deg && Mathf.DeltaAngle(lonMin - MargeFilons * deg, lo) >= 0 && Mathf.DeltaAngle(lo, lonMax + MargeFilons * deg) >= 0) score += 300;
                }
                for (int i = 1; i < f.entityCursor; i++)
                {
                    EntityData e = f.entityPool[i];
                    if (e.id != i) continue;
                    float la = LatDe(e.pos), lo = LonDe(e.pos);
                    if (Mathf.Abs(la) <= latMax && Mathf.DeltaAngle(lonMin, lo) >= 0 && Mathf.DeltaAngle(lo, lonMax) >= 0) score += 1000;
                }
                // Un trou de base rasée sous le socle ne compte pas (Zikfreed, 7/12) : les fondations le rebouchent, pas de géothermique là.
                for (int i = 1; i < f.ruinCursor; i++)
                {
                    RuinData ru = f.ruinPool[i];
                    if (ru.id != i) continue;
                    float la = LatDe(ru.pos), lo = LonDe(ru.pos);
                    if (Mathf.Abs(la) <= latMax + 3 * deg && Mathf.DeltaAngle(lonMin - 3 * deg, lo) >= 0 && Mathf.DeltaAngle(lo, lonMax + 3 * deg) >= 0) score += 5; // un peu, à égalité mieux vaut le garder pour la géothermie
                }
                // Planète de lave : pas de base sur la lave (Gamma Pegasi I, 9/12 : les échangeurs traversaient une rivière de lave ;
                // rien ne s'y pose, et la lave sert à la géothermie). Lourde pénalité par point de lave sous le socle (tous les 4 pas).
                if (PlaneteDeLave(p))
                    for (float x = xmin; x <= XMaxSocle && score < note; x += 4)
                        for (float y = -(BordSocle + 1); y <= BordSocle + 1; y += 4)
                            if (p.data.QueryModifiedHeight(Maths.GetPosByLatitudeAndLongitude(y * deg, lon + x * deg, p.realRadius)) < Mer(p) - 0.1f) score += x < XPremier ? 200 : 3; // tour et stations : jamais ; échangeurs : sautés, juste un peu plus long
                // Eau au nord pour les pompes (sinon elles ne se posent pas).
                if (eauNord)
                for (float x = xmin; x < XMaxSocle; x += 6)
                    if (p.data.QueryModifiedHeight(Maths.GetPosByLatitudeAndLongitude(YPompes * deg, lon + x * deg, p.realRadius)) >= Mer(p) - 0.5f) score += 20;
                if (score < note) { note = score; mieux = new Socle { R = RepereEn(p, lon), XMin = xmin, XMax = XMaxSocle, Mines = mines }; }
            }
            return mieux;
        }

        class Compte { public int Dalles, Fondations; public long Terre, ManqueF, ManqueT; public bool Manque; }

        // Une dalle carrée de fondations mauves (comme l'outil du jeu, voir Fondations()). oui = poser, sinon compter.
        static void Dalle(PlanetFactory f, PlanetData p, Player moi, Vector3 c, int taille, bool oui, Compte k)
        {
            PlatformSystem plat = f.platformSystem;
            if (plat == null) return;
            plat.EnsureReformData();
            Vector3[] points = new Vector3[taille * taille * 4];
            int[] cases = new int[taille * taille * 4];
            Vector3 centre;
            int couleur = CouleurMauve(), type = TypeDeDalle(plat);
            int n = p.aux.ReformSnap(c, 0, taille, type, couleur, points, cases, plat, out centre);
            if (n <= 0) return;
            float rayon = 0.990946f * taille;
            int cout = 0, gain = 0;
            f.ComputeFlattenTerrainReform(points, centre, rayon, n, ref cout, ref gain, 3f, 1f);
            long besoin = cout - gain;
            if (!oui) { k.Dalles++; k.Fondations += n; k.Terre += besoin; return; }
            if (moi.package.GetItemCount(Fondation) < n) { k.ManqueF += n; k.Manque = true; return; }
            if (moi.sandCount - besoin < 0) { k.ManqueT += besoin - moi.sandCount; k.Manque = true; return; }
            f.FlattenTerrainReform(centre, rayon, taille, false, false, 3f); // jeu mis à jour le 7/12 : plus de « out plantes »
            moi.SetSandCount(moi.sandCount - besoin, ESandSource.Reform);
            for (int i = 0; i < taille * taille && i < cases.Length; i++)
            {
                if (cases[i] < 0) continue;
                plat.SetReformType(cases[i], type);
                plat.SetReformColor(cases[i], couleur);
            }
            f.RefreshPlantersAfterReform();
            int id = Fondation, nb = n, inc;
            moi.package.TakeTailItems(ref id, ref nb, out inc, false);
            k.Dalles++; k.Fondations += n; k.Terre += besoin;
        }

        static void PaverSocle(PlanetFactory f, PlanetData p, Player moi, Socle s, bool oui, Compte k)
        {
            for (float x = s.XMin + 4.5f; x < s.XMax + 4.5f; x += TailleDalle)
                for (int y = -9; y <= 9; y += 9)
                    Dalle(f, p, moi, s.R.A(x, y), TailleDalle, oui, k);
        }

        // Sous une tour de Tesla posée sur l'eau : une petite dalle.
        static void PaverTours(PlanetFactory f, PlanetData p, Player moi, bool oui, Compte k)
        {
            foreach (Vector3 q in toursSurEau) Dalle(f, p, moi, q, 5, oui, k); // 5 x 5 : assez pour une station satellite (7/12)
        }

        // Minerais solides de la planète (les stations des minerais).
        static List<int> MineraisSolides(PlanetFactory f)
        {
            HashSet<int> l = new HashSet<int>();
            for (int i = 1; i < f.veinCursor; i++) if (f.veinPool[i].id == i && f.veinPool[i].amount > 0) Minerai(l, f.veinPool[i].type);
            return l.OrderBy(x => x).ToList();
        }

        static int NombreDeMines(int minerais)
        {
            int places = Math.Max(2, LDB.items.Select(StationInterstellaire).prefabDesc.stationMaxItemKinds);
            return minerais == 0 ? 0 : (minerais + places - 1) / places;
        }

        // ---------- La base : tour d'énergie, échangeurs, tour des liquides, pompes, stations des minerais ----------
        static void PoserBase(PlanetFactory f, PlanetData p, Player moi, Socle s, StringBuilder b, Bilan bl, List<Cible> aRelier, List<Noeud> noeuds)
        {
            Repere r = s.R;
            ItemProto station = LDB.items.Select(StationInterstellaire), ech = LDB.items.Select(Echangeur), sep = LDB.items.Select(Separateur), pompe = LDB.items.Select(PompeAEau);
            List<Chemin> chemins = new List<Chemin>();
            string planete = p.displayName;

            // Toute planète vierge a sa base (Zikfreed, 7/12, Sargas III) ; la tour des liquides seulement s'il y a de l'eau ou du pétrole.
            bool petrole = AvecPetrole(f);
            bool liquides = AvecLiquides(f, p);
            int mines = s.Mines;
            // Ce qui manque dans le mécha reste en fantômes (Zikfreed, 7/12 : « je pose le blueprint »).
            int stockStations = moi.package.GetItemCount(StationInterstellaire), besoinStations = 1 + (liquides ? 1 : 0) + mines;
            if (stockStations < besoinStations) { b.Append("  MANQUE ").Append(besoinStations - stockStations).Append(" station(s) interstellaire(s) dans le mécha (restent en fantômes).\n"); bl.ManqueStations = besoinStations - stockStations; }

            // Tour d'énergie (x = 0) : port 1 (nord) et 7 (sud) sortent les pleins, port 10 (est) avale les vides, port 4 (ouest) sort les générateurs de distorsion.
            Vector3 posE = r.A(0, 0);
            Quaternion rotE = Maths.SphericalRotation(posE, 0);
            int idE = Chantier.Ajouter(f, p, station, posE, rotE, null, 0);
            bl.Stations++;
            aRelier.Add(new Cible { Pos = posE, Nom = "tour d'énergie" });
            // Ferme à éoliennes : les échangeurs chargent ; la tour demande les vides (sortis par les ports 1 et 7) et renvoie les pleins.
            Chantier.ReglerStation(posE, modeEolien ? new[] {
                new[] { AccuVide, (int)ELogisticStorage.Demand, (int)ELogisticStorage.Demand, 0 }, // ferme : tous les vides (Zikfreed, 9/12), 0 = max de la techno
                new[] { AccuPlein, (int)ELogisticStorage.Supply, (int)ELogisticStorage.Supply, 0 },
                new[] { Chantier.Distorteur, (int)ELogisticStorage.Supply, (int)ELogisticStorage.Demand, Chantier.LimiteDistorteurs() } } : new[] {
                new[] { AccuPlein, (int)ELogisticStorage.Demand, (int)ELogisticStorage.Demand, MaxAccusPleins },
                new[] { AccuVide, (int)ELogisticStorage.Supply, (int)ELogisticStorage.Supply, 0 },
                new[] { Chantier.Distorteur, (int)ELogisticStorage.Supply, (int)ELogisticStorage.Demand, Chantier.LimiteDistorteurs() } },
                new[] { new[] { 1, 1 }, new[] { 7, 1 }, new[] { 4, Chantier.ReserveDistorteurs } }, "Énergie · " + planete);
            b.Append("- Tour d'énergie en ").Append(Chantier.Position(posE)).Append(modeEolien ? " : accumulateurs vides demandés (sans limite" : " : accumulateurs pleins demandés (max " + MaxAccusPleins).Append(modeEolien ? "), pleins renvoyés, générateurs de distorsion\n" : "), vides renvoyés, générateurs de distorsion\n");

            // Échangeurs : autant de paires que le stock le permet (10 au plus).
            int paires = PairesEch; // 20 d'habitude ; ferme à éoliennes : selon le vent. Les manquants restent en fantômes
            bool echEnStock = moi.package.GetItemCount(Echangeur) >= 2 * paires;
            if (Math.Min(moi.package.GetItemCount(Echangeur), moi.package.GetItemCount(Separateur)) < 2 * paires) b.Append("  MANQUE (restent en fantômes) pour ").Append(2 * paires).Append(" échangeurs : ").Append(Math.Max(0, 2 * paires - moi.package.GetItemCount(Echangeur))).Append(" échangeurs, ").Append(Math.Max(0, 2 * paires - moi.package.GetItemCount(Separateur))).Append(" séparateurs\n");
            // Planète de lave : les colonnes d'échangeurs sautent la lave, les tapis passent par-dessus (Zikfreed, 9/12 : « tu construis
            // 10 échangeurs, tu passes au-dessus de la lave, tu en construis 30… » ; une seule tour d'énergie). Ailleurs : une colonne tous les 10 pas.
            List<float> cols = new List<float>();
            int sautees = 0;
            for (float xc = XPremier; cols.Count < paires && xc < XPremier + PasEchangeurs * paires * 3; xc += PasEchangeurs)
            {
                bool sec = true;
                if (PlaneteDeLave(p))
                    foreach (float sy in new[] { 1f, -1f })
                        if (!AuSec(p, r.A(xc, sy * RangeeEchangeurs), 4.5f) || !AuSec(p, r.A(xc, sy * LigneSeparateurs), 2f)) sec = false;
                if (sec) cols.Add(xc); else sautees++;
            }
            paires = cols.Count;
            if (paires > 0) s.XMax = Mathf.Max(s.XMax, cols[paires - 1] + 7); // le socle (zone réservée) suit la dernière colonne
            if (sautees > 0) b.Append("  Lave : ").Append(sautees).Append(" places d'échangeurs sautées, les tapis passent par-dessus\n");
            if (paires > 0)
            {
                int xDernier = (int)cols[paires - 1];
                // Tapis des vides, au milieu : de l'est vers la tour (port 10).
                Chemin milieu = new Chemin { Vers = idE, VersPort = 10 };
                Ligne(milieu, r, xDernier, 0, 3, 0);
                milieu.P.Add(Port(station, posE, rotE, 10));
                chemins.Add(milieu);
                int[] seps = new int[2];
                Chemin[] amont = new Chemin[2];
                for (int c = 0; c < paires; c++)
                {
                    float x = cols[c];
                    for (int cote = 0; cote < 2; cote++)
                    {
                        float sy = cote == 0 ? 1 : -1;
                        Vector3 pe = r.A(x, sy * RangeeEchangeurs), ps = r.A(x, sy * LigneSeparateurs);
                        Quaternion qe = Maths.SphericalRotation(pe, 0), qs = Maths.SphericalRotation(ps, 0);
                        int idEch = Chantier.Ajouter(f, p, ech, pe, qe, null, 0, new[] { modeEolien ? 1 : -1 }); // -1 = décharge, 1 = charge (ferme à éoliennes)
                        int idSep = Chantier.Ajouter(f, p, sep, ps, qs, null, 0);
                        // Point de départ du réseau seulement si le mécha les a : des échangeurs en fantômes coupaient le réseau en deux
                        // tant qu'ils n'étaient pas livrés (Sargas III, 7/12) ; l'anneau et la toile s'en passent, l'anneau les touche une fois posés.
                        if (echEnStock) noeuds.Add(new Noeud { Pos = pe, Couvre = ech.prefabDesc.powerCoverRadius, Relie = ech.prefabDesc.powerConnectDistance });
                        int portExt = cote == 0 ? 0 : 2, portInt = cote == 0 ? 2 : 0, sortieSep = cote == 0 ? 2 : 0;
                        // Séparateur -> échangeur (pleins).
                        Chemin br = new Chemin { De = idSep, DePort = sortieSep, Vers = idEch, VersPort = portExt };
                        br.P.Add(Port(sep, ps, qs, sortieSep));
                        br.P.Add(r.A(x, sy * 9.01f));
                        br.P.Add(r.A(x, sy * 8.05f));
                        br.P.Add(Port(ech, pe, qe, portExt));
                        chemins.Add(br);
                        // Échangeur -> tapis du milieu (vides).
                        Chemin re = new Chemin { De = idEch, DePort = portInt, VersChemin = milieu, VersEntree = cote == 0 ? 2 : 3 };
                        re.P.Add(Port(ech, pe, qe, portInt));
                        re.P.Add(r.A(x, sy * 1.93f));
                        re.P.Add(r.A(x, sy * 1f));
                        re.VersIndex = IndexDe(milieu, r.A(x, 0));
                        chemins.Add(re);
                        // Tapis des pleins : de la tour (1re colonne) ou du séparateur précédent (sortie 1, est) jusqu'à l'entrée 3 (ouest) de celui-ci.
                        Chemin am;
                        if (c == 0)
                        {
                            int portT = cote == 0 ? 1 : 7;
                            am = new Chemin { De = idE, DePort = portT, Vers = idSep, VersPort = 3 };
                            am.P.Add(Port(station, posE, rotE, portT));
                            Ligne(am, r, 0, sy * 3, 0, sy * LigneSeparateurs, x - 1, sy * LigneSeparateurs);
                        }
                        else
                        {
                            float xa = cols[c - 1];
                            am = new Chemin { De = seps[cote], DePort = 1, Vers = idSep, VersPort = 3 };
                            am.P.Add(Port(sep, r.A(xa, sy * LigneSeparateurs), Maths.SphericalRotation(r.A(xa, sy * LigneSeparateurs), 0), 1));
                            Ligne(am, r, xa + 1, sy * LigneSeparateurs, x - 1, sy * LigneSeparateurs);
                        }
                        am.P.Add(Port(sep, ps, qs, 3));
                        chemins.Add(am);
                        seps[cote] = idSep;
                        amont[cote] = am;
                    }
                }
                bl.Echangeurs = 2 * paires;
                b.Append("- Échangeurs d'énergie : ").Append(2 * paires).Append(modeEolien ? " en charge, 2 rangées face à face, " : " en décharge, 2 rangées face à face, ").Append(N(PasEchangeurs * Case(p))).Append(" m entre les centres ; pleins à l'extérieur, vides au milieu\n");
            }

            // Tour des liquides : port 10 (est) avale les générateurs de distorsion, port 4 (ouest) les sort vers les mines ; ports 0 et 2 (nord) : l'eau.
            // Pas d'eau ni de pétrole : pas de tour des liquides, la 1re station des minerais prend sa place (même chaîne de distorteurs).
            Vector3 posL = Vector3.zero;
            Quaternion rotL = Quaternion.identity;
            int idL = 0;
            if (liquides)
            {
            posL = r.A(XLiquides, 0);
            rotL = Maths.SphericalRotation(posL, 0);
            idL = Chantier.Ajouter(f, p, station, posL, rotL, null, 0);
            bl.Stations++;
            aRelier.Add(new Cible { Pos = posL, Nom = "tour des liquides" });
            List<int[]> logL = new List<int[]>();
            if (liquide && p.waterItemId > 0) logL.Add(new[] { p.waterItemId, (int)ELogisticStorage.Supply, (int)ELogisticStorage.Supply, 0 }); // le liquide de la planète (eau, ou autre)
            if (petrole) logL.Add(new[] { Petrole, (int)ELogisticStorage.Supply, (int)ELogisticStorage.Supply, 0 });
            Chantier.ReglerStation(posL, logL.ToArray(), mines > 0 ? new[] { new[] { 3, Chantier.ReserveDistorteurs } } : null, "Liquides · " + planete);
            b.Append("- Tour des liquides en ").Append(Chantier.Position(posL)).Append(liquide ? " : eau" + (petrole ? ", pétrole" : "") : " : pétrole").Append('\n');
            // Arrivée par le port 11 (nord-est) : la moitié sud de la tour (ports 4 à 10) reste au pétrole.
            Chemin dEL = new Chemin { De = idE, DePort = 4, Vers = idL, VersPort = 11 };
            dEL.P.Add(Port(station, posE, rotE, 4));
            Ligne(dEL, r, -3, 0, -5, 0, -5, 1, XLiquides + 3, 1);
            dEL.P.Add(Port(station, posL, rotL, 11));
            chemins.Add(dEL);

            // Pompes à eau, au nord, sur l'eau ; deux collecteurs (ouest -> port 2, est -> port 0), sans dépasser un tapis.
            float debit = 75f / 60f * (GameMain.history != null ? GameMain.history.miningSpeedScale : 1f);
            int parCollecteur = Math.Max(1, (int)(29f / debit));
            int stockPompes = moi.package.GetItemCount(PompeAEau);
            int voulues = liquide ? 2 * parCollecteur : 0; // toutes, les manquantes restent en fantômes
            int posees = 0;
            // Une pompe à eau se pose AU BORD (points du jeu) : l'arrière (sortie) sur le sol, la prise au-dessus de l'eau.
            // Au nord du socle, tournée vers le sud ; le collecteur passe sur le socle, une rangée de tours de Tesla prévue derrière.
            ItemProto tesla = LDB.items.Select(TourDeTesla);
            for (int cote = 0; cote < 2 && posees < voulues; cote++)
            {
                int sens = cote == 0 ? -1 : 1, portL = cote == 0 ? 2 : 0;
                float xTour = XLiquides + sens;
                // Toutes les pompes d'un côté sur UNE ligne (Zikfreed : des pompes en escalier « brûlent les yeux ») :
                // la latitude où le plus de pompes se posent côte à côte, puis la rangée la plus courte.
                int voulu = Math.Min(parCollecteur, voulues - posees);
                List<float> xs = new List<float>();
                for (float x = XLiquides + 3 * sens; Mathf.Abs(x - XLiquides) < 140 && x <= -6; x += 2 * sens) xs.Add(x); // pas sur le départ des pleins (x > -6)
                List<KeyValuePair<Vector3, float>> ici = new List<KeyValuePair<Vector3, float>>();
                float yMin = 0, etendue = float.MaxValue;
                for (float y = 10; y <= 22; y += 0.1f)
                {
                    List<KeyValuePair<Vector3, float>> l = new List<KeyValuePair<Vector3, float>>();
                    foreach (float x in xs)
                    {
                        if (l.Count >= voulu) break;
                        Vector3 pp = r.A(x, y);
                        if (!BordOk(p, pompe.prefabDesc, pp, Maths.SphericalRotation(pp, 180f)) || Chantier.Occupe(f, pp, 1.2f, false) != null) continue;
                        l.Add(new KeyValuePair<Vector3, float>(pp, x));
                    }
                    float e = l.Count == 0 ? float.MaxValue : Mathf.Abs(l[l.Count - 1].Value - XLiquides);
                    if (l.Count > ici.Count || l.Count == ici.Count && e < etendue) { ici = l; yMin = y; etendue = e; }
                }
                if (ici.Count == 0) continue;
                // Collecteur à une case derrière la pompe la plus au sud (l'arrière d'une pompe va à 2,8 m de son centre).
                float yCol = Mathf.Floor(yMin - 2.8f / Case(p) - 1f);
                Chemin col = new Chemin { Vers = idL, VersPort = portL };
                float xLoin = ici[ici.Count - 1].Value;
                Ligne(col, r, xLoin, yCol, xTour, yCol, xTour, 3);
                col.P.Add(Port(station, posL, rotL, portL));
                chemins.Add(col);
                foreach (KeyValuePair<Vector3, float> x in ici)
                {
                    Quaternion qp = Maths.SphericalRotation(x.Key, 180f); // la sortie regarde le socle (sud), la prise la mer
                    int idP = Chantier.Ajouter(f, p, pompe, x.Key, qp, null, 0);
                    Chemin br = new Chemin { De = idP, DePort = 0, VersChemin = col, VersEntree = 2 };
                    br.P.Add(Port(pompe, x.Key, qp, 0));
                    float yBord = (LatDe(x.Key) - r.Lat0) / r.Deg - 2.8f / Case(p) - 0.1f; // juste derrière l'arrière de la pompe
                    br.P.Add(r.A(x.Value, yBord));
                    for (float y = Mathf.Floor(yBord - 0.3f); y > yCol; y -= 1) br.P.Add(r.A(x.Value, y));
                    br.VersIndex = IndexDe(col, r.A(x.Value, yCol));
                    chemins.Add(br);
                    aRelier.Add(new Cible { Pos = x.Key, Nom = "pompe à eau" });
                    posees++;
                }
                // Le courant des pompes : Relier choisit le moins de tours possible (réseau en arbre, 6/12).
            }
            bl.Pompes = posees;
            b.Append("- Pompes à eau : ").Append(posees).Append(" (stock ").Append(stockPompes).Append(", ").Append(N(debit * 60)).Append("/min chacune, ").Append(parCollecteur).Append(" au plus par tapis)\n");
            }

            // Stations des minerais, à l'ouest : récepteur local et télépourvoyeur ; générateurs de distorsion par tapis, de port 4 en port 10.
            List<int> objets = MineraisSolides(f);
            int places = Math.Max(2, station.prefabDesc.stationMaxItemKinds), pris = 0, avant = liquides ? idL : idE;
            Vector3 posAvant = liquides ? posL : posE;
            for (int m = 0; m < mines; m++)
            {
                float x = (liquides ? XLiquides : 0) - EcartMines * (m + 1);
                Vector3 pm = r.A(x, 0);
                Quaternion qm = Maths.SphericalRotation(pm, 0);
                int[] lot = objets.Skip(pris).Take(places).ToArray();
                pris += lot.Length;
                int idM = Chantier.Ajouter(f, p, station, pm, qm, null, 0);
                bl.Stations++;
                Chantier.Regler(pm, lot, m < mines - 1 ? 4 : -1, "Mine · " + planete + " · " + (m + 1) + (lot.Length > 0 ? " · " + string.Join(", ", lot.Select(o => NomObjet(o)).ToArray()) : ""));
                aRelier.Add(new Cible { Pos = pm, Nom = "station des minerais " + (m + 1) });
                // La tour des liquides sort par son port 3 (nord-ouest) : ses ports 4 et 5 sont au pétrole.
                int depart = avant == idL ? 3 : 4;
                Chemin d = new Chemin { De = avant, DePort = depart, Vers = idM, VersPort = 10 };
                d.P.Add(Port(station, posAvant, Maths.SphericalRotation(posAvant, 0), depart));
                if (depart == 3) Ligne(d, r, x + EcartMines - 3, 1, x + 5, 1, x + 5, 0, x + 3, 0);
                else Ligne(d, r, x + EcartMines - 3, 0, x + 3, 0);
                d.P.Add(Port(station, pm, qm, 10));
                chemins.Add(d);
                avant = idM; posAvant = pm;
                b.Append("- Station des minerais ").Append(m + 1).Append(" en ").Append(Chantier.Position(pm)).Append(" : ").Append(lot.Length > 0 ? string.Join(", ", lot.Select(o => NomObjet(o)).ToArray()) : "rien").Append('\n');
            }

            PoserChemins(f, p, chemins, b);
            YAnneau = YVoie - 5;
            // Le pétrole : son plan maintenant (dalles, et la latitude de l'anneau) ; ses pompes et ses tapis après les foreuses (CalculerTout).
            planPetrole = petrole ? PlanifierPetrole(f, p, moi, s, b) : null;
            if (planPetrole != null) { planPetrole.IdL = idL; planPetrole.PosL = posL; planPetrole.RotL = rotL; YAnneau = planPetrole.YBas - 5; }
            if (!modeEolien) PoserAnneau(f, p, moi, s, b, noeuds); // ferme à éoliennes : les éoliennes font le réseau, pas de stations satellites
        }

        // ---------- Pétrole ----------
        // Une pompe à pétrole sur chaque source (sur 3 dalles), sortie tournée vers l'équateur ; tapis le long du méridien jusqu'à sa voie
        // (au sud du socle), puis le long de la voie jusqu'au carrefour, devant la tour des liquides. Voies sans croisement : de la source la plus
        // loin à la plus proche, une source du sud prend la voie la plus au sud, une du nord la plus au nord.
        // Carrefour (montré par Zikfreed, 6/12) : sur une dalle de fondation, chaque voie passe par un groupeur à son arrivée, puis rejoint un tronc ;
        // chaque tronc passe par un groupeur juste avant son réservoir (en cascade : « ça empile mieux »).
        // Réservoirs : une pile n'a qu'UNE sortie (30/s) : 3 piles (ouest, centre, est), chacune avec sa propre entrée dans la tour (ports 6, 7, 8).
        // Les voies de l'ouest vont à la pile ouest ; celles de l'est, les plus au nord à la pile est, les plus au sud à la pile du centre
        // (elles passent sous le tronc de la pile est).
        const int PompeAPetrole = 2307, Groupeur = 2040, Reservoir = 2106, Etages = 4;
        const float YReservoir = -6f, YVoie = -19f, EcartVoies = 2f, EcartPiles = 7f; // piles espacées : 4 côtés libres (2 sorties, 2 entrées)

        // XV : la colonne où son tapis rejoint la voie (X, ou le bout du socle pour un détour) ; YN : la ligne du détour, au nord du socle.
        class Source { public int Veine; public Vector3 Pos; public float X, Y; public int Groupe; public float Voie; public int Pile; public float Debit; public bool Detour, Proche; public float XV, YN; }
        // Pompes qui partagent un tronc : M[0] = la plus loin du carrefour (tête du tronc), puis les autres vers le carrefour.
        class Branche { public List<Source> M = new List<Source>(); public bool Nord; public float Voie, Debit; public int Pile; }

        // Ordre de Zikfreed (7/12) : l'anneau et la base, puis TOUTES les foreuses, puis seulement les tapis du pétrole, qui esquivent ce qui est
        // sur leur chemin. Le plan (sources, troncs, voies) se calcule avant l'anneau : l'anneau passe juste au sud de la voie la plus basse.
        class PlanPetrole { public Socle S; public List<Source> L; public List<Branche> Branches; public int[] Piles; public int Etages; public float Capacite, YBas; public int IdL; public Vector3 PosL; public Quaternion RotL; public Compte K2; }
        static PlanPetrole planPetrole;   // pendant le calcul : le pétrole à poser après les foreuses

        static PlanPetrole PlanifierPetrole(PlanetFactory f, PlanetData p, Player moi, Socle s, StringBuilder b)
        {
            Repere r = s.R;
            List<Source> l = new List<Source>();
            for (int i = 1; i < f.veinCursor; i++)
            {
                VeinData v = f.veinPool[i];
                if (v.id != i || v.type != EVeinType.Oil || v.amount <= 0 || v.minerCount > 0) continue;
                Vector3 c = v.pos.normalized * p.realRadius;
                float x = Mathf.DeltaAngle(r.Lon0, LonDe(c)) / r.Deg, y = (LatDe(c) - r.Lat0) / r.Deg;
                l.Add(new Source { Veine = i, Pos = c, X = x, Y = y, Groupe = x < XLiquides ? -1 : 1 });
            }
            if (l.Count == 0) return null;
            foreach (Source x in l) x.XV = x.X;
            // Source du nord dont le méridien passe sur le socle (Sargas II, 7/12 : 5 sources laissées) : elle contourne le socle par son bout
            // (est pour le groupe est, ouest pour le groupe ouest) : son méridien jusqu'à une ligne au nord du socle, cette ligne jusqu'au bout,
            // puis le méridien du bout jusqu'à sa voie. Plusieurs détours d'un même côté : la plus lointaine descend le plus loin et passe le plus au nord.
            float yNord0 = liquide ? 30f : BordSocle + 2f; // au-delà des pompes à eau sur une planète liquide
            foreach (int g in new[] { -1, 1 })
            {
                List<Source> det = l.Where(x => x.Groupe == g && x.Y > 0 && x.X > s.XMin - 3 && x.X < s.XMax + 3).OrderBy(x => g * x.X).ToList();
                for (int j = 0; j < det.Count; j++)
                {
                    det[j].Detour = true;
                    det[j].XV = g > 0 ? s.XMax + 4 + 2 * j : s.XMin - 4 - 2 * j;
                    det[j].YN = yNord0 + 2 * j;
                }
            }
            // Pas de source au carrefour même, ni de détour trop près du socle (son tapis repartirait en arrière).
            // Source du sud dans la colonne du carrefour (Sargas II, 7/12) : un peu au nord de la pompe, elle file à côté du carrefour puis monte à sa voie.
            foreach (int g in new[] { -1, 1 })
            {
                List<Source> det = l.Where(x => !x.Detour && x.Groupe == g && x.Y < YVoie - 10 && Mathf.Abs(x.X - XLiquides) < 14).OrderBy(x => g * x.X).ToList();
                for (int j = 0; j < det.Count; j++) { det[j].Detour = true; det[j].XV = XLiquides + g * (15 + 2 * j); det[j].YN = det[j].Y + 8; }
            }
            foreach (Source x in l.Where(x => (x.Detour && x.Y > 0 && x.Y < x.YN + 7) || (!x.Detour && x.Y <= 0 && Mathf.Abs(x.X - XLiquides) < 14)).ToList())
            { b.Append("  Pétrole en ").Append(Chantier.Position(x.Pos)).Append(" : son chemin passe sur le socle ou le carrefour, pas encore prévu\n"); l.Remove(x); }
            // Tout est posé, même sans stock : ce qui manque reste en fantômes (Zikfreed, 7/12).
            int stockP = moi.package.GetItemCount(PompeAPetrole), stockG = moi.package.GetItemCount(Groupeur), stockR = moi.package.GetItemCount(Reservoir);
            if (stockP < l.Count) b.Append("  MANQUE ").Append(l.Count - stockP).Append(" pompes à pétrole (restent en fantômes)\n");
            if (l.Count == 0) return null;
            // Branches (Zikfreed, 6/12 : une ligne par pompe « coûte cher en tapis ») : les pompes voisines d'un même côté (est, ouest) et d'une
            // même moitié (nord, sud) partagent un tronc, tant que son débit tient sur un tapis empilé par 4 (marge de 20 %).
            float capacite = 30f * 4 * 0.8f;
            // Débit vu dans le jeu (Zikfreed, 6/12 : « Sortie 9,0674/s ») : quantité x oilSpeedMultiplier, SANS la vitesse de minage.
            foreach (Source x in l) x.Debit = f.veinPool[x.Veine].amount * VeinData.oilSpeedMultiplier;
            List<Branche> branches = new List<Branche>();
            foreach (int g in new[] { -1, 1 })
            {
                List<Branche> cote = new List<Branche>();
                foreach (bool nord in new[] { true, false })
                {
                    Branche bc = null;
                    foreach (Source x in l.Where(x => x.Groupe == g && (x.Y > YVoie) == nord).OrderByDescending(x => Mathf.Abs(x.XV - XLiquides)))
                    {
                        if (bc == null || bc.Debit + x.Debit > capacite) { bc = new Branche { Nord = nord }; cote.Add(bc); }
                        bc.M.Add(x);
                        bc.Debit += x.Debit;
                    }
                }
                // Voies sans croisement : en haut les branches du nord, la plus proche tout en haut ; puis celles du sud, la plus proche tout en bas.
                List<Branche> ordre = cote.Where(x => x.Nord).Reverse().Concat(cote.Where(x => !x.Nord)).ToList();
                for (int k = 0; k < ordre.Count; k++)
                {
                    ordre[k].Voie = YVoie - EcartVoies * k;
                    // Piles : 0 = ouest, 1 = centre, 2 = est.
                    ordre[k].Pile = g < 0 ? 0 : k < (ordre.Count + 1) / 2 ? 2 : 1;
                    foreach (Source x in ordre[k].M) { x.Voie = ordre[k].Voie; x.Pile = ordre[k].Pile; }
                }
                branches.AddRange(ordre);
            }
            // Les lignes du pétrole évitent les gisements (Zikfreed, 7/12 : un tapis passait là où va une foreuse) : les voies descendent
            // ensemble, et la ligne des détours du nord monte, jusqu'à ne passer à moins de 10 m d'aucun filon solide.
            List<Vector3> filons = new List<Vector3>();
            for (int i = 1; i < f.veinCursor; i++)
            {
                VeinData v = f.veinPool[i];
                if (v.id == i && v.amount > 0 && v.type != EVeinType.Oil && Mathf.Abs(LatDe(v.pos)) < 40) filons.Add(v.pos.normalized * p.realRadius);
            }
            Func<float, float, float, float, bool> ligneLibre = (x1, y1, x2, y2) =>
            {
                int n = Mathf.Max(1, Mathf.RoundToInt(Mathf.Max(Mathf.Abs(x2 - x1), Mathf.Abs(y2 - y1)) / 2));
                for (int i = 0; i <= n; i++)
                {
                    Vector3 q = r.A(x1 + (x2 - x1) * i / n, y1 + (y2 - y1) * i / n);
                    foreach (Vector3 v in filons) if ((v - q).sqrMagnitude < 256f) return false; // 16 m : la foreuse garde de la place pour bouger (Zikfreed, 7/12)
                }
                return true;
            };
            Func<Branche, float, bool> voieLibre = (br, dv) =>
            {
                float xp = XLiquides + EcartPiles * (br.Pile - 1), xl = br.M.Max(x => Mathf.Abs(x.XV - xp)) * (br.M[0].XV > xp ? 1 : -1) + xp;
                float v2 = br.Voie - dv, xa = Mathf.Min(xp, xl), xb = Mathf.Max(xp, xl);
                // Une pompe de la branche à moins de 12 cases de sa voie n'a pas la place de sortir, de passer son groupeur et d'entrer
                // (Sargas II, 7/12 : tapis en biais, « bug des tapis ») ; une pompe d'une autre branche ne doit pas être posée sur la voie.
                foreach (Source x in l)
                {
                    if (x.Detour) continue;
                    if (br.M.Contains(x)) { if (Mathf.Abs(x.Y - v2) < 12) return false; }
                    else if (x.X > xa - 4 && x.X < xb + 4 && Mathf.Abs(x.Y - v2) < 5) return false;
                }
                return ligneLibre(xp, v2, xl, v2);
            };
            int decalage = 0;
            int pire = int.MaxValue; // le décalage où le moins de voies posent problème (aucune, d'habitude)
            for (int dv = 0; dv <= 30 && pire > 0; dv++) { int k = branches.Count(br => !voieLibre(br, dv)); if (k < pire) { pire = k; decalage = dv; } }
            if (decalage > 0)
                foreach (Branche br in branches) { br.Voie -= decalage; foreach (Source x in br.M) x.Voie = br.Voie; }
            List<Source> nordDet = l.Where(x => x.Detour && x.Y > 0).ToList();
            for (int dn = 0; dn <= 20 && nordDet.Count > 0; dn++)
                if (nordDet.All(x => ligneLibre(x.X, x.YN + dn, x.XV, x.YN + dn) && ligneLibre(x.XV, x.YN + dn, x.XV, x.Voie)))
                {
                    foreach (Source x in nordDet) x.YN += dn;
                    break;
                }
            foreach (Source x in l.Where(x => x.Detour && x.Y > 0 && x.Y < x.YN + 7).ToList())
            { b.Append("  Pétrole en ").Append(Chantier.Position(x.Pos)).Append(" : trop près de la ligne du détour, pas encore prévu\n"); l.Remove(x); foreach (Branche br in branches) br.M.Remove(x); }
            branches.RemoveAll(br => br.M.Count == 0);
            if (l.Count == 0) return null;
            // Pompe trop près de sa voie (moins de 12 cases, Sargas II 7/12 : tapis en biais) : elle sort du côté opposé, fait le tour
            // à côté d'elle (6 cases vers le carrefour) et entre dans la voie par la colonne voisine.
            foreach (Source x in l.Where(x => !x.Detour && Mathf.Abs(x.Y - x.Voie) < 12))
            {
                float xp = XLiquides + EcartPiles * (x.Pile - 1), sens = x.Y < x.Voie ? 1 : -1;
                x.Proche = true; x.XV = x.X + (x.X > xp ? -6 : 6); x.YN = x.Y - sens * 8;
            }
            int besoinG = branches.Count + 2 * (l.Count - branches.Count) + 3;
            if (stockG < besoinG) b.Append("  MANQUE ").Append(besoinG - stockG).Append(" groupeurs automatiques (restent en fantômes)\n");
            int[] piles = Enumerable.Range(0, 3).Where(k => l.Any(x => x.Pile == k)).ToArray();
            int etages = Etages; // toujours 4 étages : les réservoirs manquants restent en fantômes (Zikfreed, 7/12)
            if (stockR < etages * piles.Length) b.Append("  MANQUE ").Append(etages * piles.Length - stockR).Append(" réservoirs de stockage (restent en fantômes)\n");
            // Une pile sort par 2 tapis vers la tour (2 x 30/s) : prévenir si une pile reçoit plus.
            foreach (int k in piles)
            {
                float arrive = l.Where(x => x.Pile == k).Sum(x => x.Debit);
                if (arrive > 2 * 30f * 0.95f) b.Append("  ATTENTION pile ").Append(new[] { "ouest", "centre", "est" }[k]).Append(" : ").Append(N(arrive)).Append("/s pour 60/s en sortie (accepté par Zikfreed, 7/12 : ça se réglera quand les sources baisseront)\n");
            }

            // Les dalles d'abord (le sol donne la hauteur des tapis et des bâtiments) : sous chaque pompe, puis le carrefour.
            // Posées ici, avant l'anneau et les foreuses : une dalle change la hauteur du sol sous ce qui est déjà prévu.
            Compte k2 = new Compte();
            float yBasTout = l.Min(x => x.Voie);
            foreach (Source x in l)
                foreach (float dy in new[] { -8f, 0f, 8f }) Dalle(f, p, moi, r.A(x.X, x.Y + dy), TailleDalle, true, k2);
            // Une dalle à chaque jonction sur un tronc (les deux groupeurs de la jonction ont besoin d'un sol).
            foreach (Branche br in branches) for (int i = 1; i < br.M.Count; i++) Dalle(f, p, moi, r.A(br.M[i].XV, br.Voie), TailleDalle, true, k2);
            for (float y = -18; y - 4.5f > yBasTout - 4; y -= TailleDalle)
                for (float x = XLiquides - TailleDalle; x <= XLiquides + TailleDalle; x += TailleDalle)
                    Dalle(f, p, moi, r.A(x, y), TailleDalle, true, k2);
            return new PlanPetrole { S = s, L = l, Branches = branches, Piles = piles, Etages = etages, Capacite = capacite, YBas = yBasTout, K2 = k2 };
        }

        static void PoserPetrole(PlanetFactory f, PlanetData p, Player moi, PlanPetrole plan, StringBuilder b, Bilan bl, List<Cible> aRelier)
        {
            Socle s = plan.S; Repere r = s.R;
            ItemProto pp = LDB.items.Select(PompeAPetrole), gr = LDB.items.Select(Groupeur), res = LDB.items.Select(Reservoir), station = LDB.items.Select(StationInterstellaire);
            List<Chemin> chemins = new List<Chemin>();
            List<Vector3> groupeurs = new List<Vector3>(); // à alimenter par les tours du carrefour
            List<Source> l = plan.L; List<Branche> branches = plan.Branches; int[] piles = plan.Piles; int etages = plan.Etages; float capacite = plan.Capacite;
            int idL = plan.IdL; Vector3 posL = plan.PosL; Quaternion rotL = plan.RotL;
            Compte k2 = plan.K2; // dalles déjà posées au plan (avant l'anneau et les foreuses : elles changent la hauteur du sol)
            float yBasTout = plan.YBas;
            // Les tapis du pétrole esquivent ce qui est déjà prévu (foreuses, anneau, base) ; jamais au carrefour (tronc, piles).
            bloque = (x, y) => Chantier.Occupe(f, r.A(x, y), 0.5f, true) != null;
            esquives = 0;
            reserve = new HashSet<long>();
            Action<float, float, float, float> garder = (x1, y1, x2, y2) =>
            {
                int n = Mathf.Max(1, Mathf.RoundToInt(Mathf.Max(Mathf.Abs(x2 - x1), Mathf.Abs(y2 - y1))));
                for (int i = 0; i <= n; i++) reserve.Add(Cle(x1 + (x2 - x1) * i / n, y1 + (y2 - y1) * i / n));
            };
            foreach (Branche br in branches)
            {
                float xp = XLiquides + EcartPiles * (br.Pile - 1);
                foreach (Source x in br.M) garder(xp, br.Voie, x.XV, br.Voie);
            }
            foreach (Source x in l)
            {
                if (!x.Detour && !x.Proche) { garder(x.X, x.Y, x.X, x.Voie); continue; }
                garder(x.X, x.Y, x.X, x.YN); garder(x.X, x.YN, x.XV, x.YN); garder(x.XV, x.YN, x.XV, x.Voie);
            }

            // Les piles de réservoirs, devant la tour, et leur tapis vers la tour.
            int[] idPile = new int[3];
            Chemin[] tronc = new Chemin[3];
            foreach (int k in piles)
            {
                float xp = XLiquides + EcartPiles * (k - 1);
                Vector3 pr = r.A(xp, YReservoir);
                Quaternion qr = Maths.SphericalRotation(pr, 0);
                int dessous = 0;
                for (int e = 0; e < etages; e++)
                {
                    int id = Chantier.Ajouter(f, p, res, pr + pr.normalized * (res.prefabDesc.lapJoint.y * e), qr, null, 0);
                    if (e == 0) idPile[k] = id;
                    else f.WriteObjectConn(-id, 14, false, -dessous, 15); // étage du dessus -> étage du dessous (comme le jeu)
                    dessous = id;
                }
                // Deux sorties par pile vers la tour (Zikfreed, 6/12 : une seule sortie à 30/s ne suivait pas, les réservoirs montaient).
                // Ouest : nord -> port 5, ouest -> port 4 ; centre : nord -> port 7, est -> port 8 ; est : nord -> port 9, est -> port 10.
                // La 2e entrée de chaque pile (côté libre) reste libre, « si jamais on a besoin ».
                int[] portsTour = k == 0 ? new[] { 5, 4 } : k == 1 ? new[] { 7, 8 } : new[] { 9, 10 };
                int[] portsPile = { 0, k == 0 ? 3 : 1 };
                for (int s2 = 0; s2 < 2; s2++)
                {
                    Chemin vt = new Chemin { De = idPile[k], DePort = portsPile[s2], Vers = idL, VersPort = portsTour[s2] };
                    vt.P.Add(Port(res, pr, qr, portsPile[s2]));
                    float cote = k == 0 ? -1 : 1;
                    if (s2 == 0 && k == 1) Ligne(vt, r, xp, -4, xp, -3);
                    else if (s2 == 0) Ligne(vt, r, xp, -4, xp, -1, XLiquides + 3 * cote, -1);
                    else if (k == 1) Ligne(vt, r, xp + 2.2f, YReservoir, xp + 2.2f, -4, xp + 1, -4, xp + 1, -3);
                    else Ligne(vt, r, xp + 2 * cote, YReservoir, xp + 2 * cote, 0, XLiquides + 3 * cote, 0);
                    vt.P.Add(Port(station, posL, rotL, portsTour[s2]));
                    chemins.Add(vt);
                }
                // Groupeur juste avant le réservoir, puis le tronc qui descend jusqu'à la voie la plus au sud de la pile.
                Vector3 pg = r.A(xp, -10f);
                Quaternion qg = Quaternion.LookRotation(r.A(xp, -9f) - pg, pg.normalized);
                int idG = Chantier.Ajouter(f, p, gr, pg, qg, null, 0);
                aRelier.Add(new Cible { Pos = pg, Nom = "groupeur du réservoir" });
                groupeurs.Add(pg);
                Chemin av = new Chemin { De = idG, DePort = 0, Vers = idPile[k], VersPort = 2 };
                av.P.Add(Port(gr, pg, qg, 0));
                av.P.Add(r.A(xp, -8.8f));
                av.P.Add(r.A(xp, -8f));
                av.P.Add(Port(res, pr, qr, 2));
                chemins.Add(av);
                float yBas = l.Where(x => x.Pile == k).Min(x => x.Voie);
                tronc[k] = new Chemin { Vers = idG, VersPort = 1 };
                Ligne(tronc[k], r, xp, yBas, xp, -12);
                tronc[k].P.Add(r.A(xp, -11.2f));
                tronc[k].P.Add(Port(gr, pg, qg, 1));
                chemins.Add(tronc[k]);
            }

            // Chaque branche : la pompe de tête descend son méridien jusqu'à la voie, puis la voie va au carrefour. Les autres pompes descendent
            // leur méridien et entrent dans le tronc par le côté. À chaque jonction, un groupeur sur chacun des deux tapis juste avant qu'ils
            // fusionnent (Zikfreed : « ça réempile comme il faut »).
            int nb = 0;
            foreach (Branche br in branches)
            {
                nb++;
                float V = br.Voie, xp = XLiquides + EcartPiles * (br.Pile - 1);
                Source tete = br.M[0];
                float cote = tete.XV > xp ? 1 : -1; // la voie arrive par l'est (+1) ou par l'ouest (-1)
                float dir = -cote;                 // sens du pétrole le long de la voie
                int[] idP = new int[br.M.Count];
                Vector3[] posP = new Vector3[br.M.Count];
                Quaternion[] qP = new Quaternion[br.M.Count];
                for (int i = 0; i < br.M.Count; i++)
                {
                    Source x = br.M[i];
                    posP[i] = r.A(x.X, x.Y);
                    qP[i] = Maths.SphericalRotation(posP[i], (x.Y < V) != x.Proche ? 0 : 180f); // sortie tournée vers la voie (à l'opposé si trop proche)
                    idP[i] = Chantier.Ajouter(f, p, pp, posP[i], qP[i], new List<int> { x.Veine }, 0);
                    aRelier.Add(new Cible { Pos = posP[i], Nom = "pompe à pétrole" });
                }
                // Groupeur d'arrivée au carrefour, puis le tronc de sa pile.
                Vector3 pa = r.A(xp + cote * 3.5f, V);
                Quaternion qa = Quaternion.LookRotation(r.A(xp + cote * 2.5f, V) - pa, pa.normalized);
                int idA = Chantier.Ajouter(f, p, gr, pa, qa, null, 0);
                aRelier.Add(new Cible { Pos = pa, Nom = "groupeur d'arrivée" });
                groupeurs.Add(pa);
                Chemin m = new Chemin { De = idA, DePort = 0, VersChemin = tronc[br.Pile], VersEntree = cote > 0 ? 2 : 3 };
                m.P.Add(Port(gr, pa, qa, 0));
                m.P.Add(r.A(xp + cote * 2f, V));
                m.P.Add(r.A(xp + cote * 1f, V));
                m.VersIndex = IndexDe(tronc[br.Pile], r.A(xp, V));
                // Le tronc, coupé par le groupeur de chaque jonction.
                int tapis = 0;
                float sens0 = tete.Y < V ? 1 : -1;
                Chemin seg = new Chemin { De = idP[0], DePort = 0 };
                seg.P.Add(Port(pp, posP[0], qP[0], 0));
                float so0 = tete.Proche ? -sens0 : sens0; // sens de sortie de la pompe
                seg.P.Add(r.A(tete.X, tete.Y + so0 * 4.8f));
                if (tete.Detour || tete.Proche) LigneE(seg, r, tete.X, tete.Y + so0 * 6f, tete.X, tete.YN, tete.XV, tete.YN, tete.XV, V); // autour du socle
                else LigneE(seg, r, tete.X, tete.Y + sens0 * 6f, tete.X, V);
                float xIci = tete.XV;
                List<Chemin> entrees = new List<Chemin>();
                for (int i = 1; i < br.M.Count; i++)
                {
                    Source x = br.M[i];
                    // Groupeur du tronc, juste en amont de la jonction.
                    Vector3 pj = r.A(x.XV - dir * 3.5f, V);
                    Quaternion qj = Quaternion.LookRotation(r.A(x.XV - dir * 2.5f, V) - pj, pj.normalized);
                    int idJ = Chantier.Ajouter(f, p, gr, pj, qj, null, 0);
                    aRelier.Add(new Cible { Pos = pj, Nom = "groupeur de jonction" });
                    seg.P.RemoveAt(seg.P.Count - 1);
                    LigneE(seg, r, xIci, V, x.XV - dir * 5f, V);
                    seg.P.Add(Port(gr, pj, qj, 1));
                    seg.Vers = idJ; seg.VersPort = 1;
                    chemins.Add(seg);
                    tapis += seg.P.Count;
                    seg = new Chemin { De = idJ, DePort = 0 };
                    seg.P.Add(Port(gr, pj, qj, 0));
                    seg.P.Add(r.A(x.XV - dir * 2f, V));
                    seg.P.Add(r.A(x.XV - dir * 1f, V));
                    seg.P.Add(r.A(x.XV, V));
                    xIci = x.XV;
                    // La pompe : son méridien, son groupeur juste avant la voie, puis l'entrée par le côté du tronc.
                    float sens = x.Y < V ? 1 : -1;
                    Vector3 pg = r.A(x.XV, V - sens * 3.5f);
                    Quaternion qg = Quaternion.LookRotation(r.A(x.XV, V - sens * 2.5f) - pg, pg.normalized);
                    int idG = Chantier.Ajouter(f, p, gr, pg, qg, null, 0);
                    aRelier.Add(new Cible { Pos = pg, Nom = "groupeur de jonction" });
                    Chemin c = new Chemin { De = idP[i], DePort = 0, Vers = idG, VersPort = 1 };
                    c.P.Add(Port(pp, posP[i], qP[i], 0));
                    float so = x.Proche ? -sens : sens; // sens de sortie de la pompe
                    c.P.Add(r.A(x.X, x.Y + so * 4.8f));
                    if (x.Detour || x.Proche) LigneE(c, r, x.X, x.Y + so * 6f, x.X, x.YN, x.XV, x.YN, x.XV, V - sens * 5f); // autour du socle
                    else LigneE(c, r, x.X, x.Y + sens * 6f, x.X, V - sens * 5f);
                    c.P.Add(Port(gr, pg, qg, 1));
                    chemins.Add(c);
                    tapis += c.P.Count;
                    // Côté d'entrée : 2 = à droite du sens du tronc, 3 = à gauche (comme au carrefour).
                    Chemin e = new Chemin { De = idG, DePort = 0, VersChemin = seg, VersEntree = (sens < 0) == (dir > 0) ? 3 : 2 };
                    e.P.Add(Port(gr, pg, qg, 0));
                    e.P.Add(r.A(x.XV, V - sens * 2f));
                    e.P.Add(r.A(x.XV, V - sens * 1f));
                    entrees.Add(e);
                }
                seg.P.RemoveAt(seg.P.Count - 1);
                LigneE(seg, r, xIci, V, xp + cote * 5f, V);
                seg.P.Add(Port(gr, pa, qa, 1));
                seg.Vers = idA; seg.VersPort = 1;
                chemins.Add(seg);
                tapis += seg.P.Count;
                foreach (Chemin e in entrees)
                {
                    Vector3 bout = e.P[e.P.Count - 1];
                    e.VersIndex = IndexDe(e.VersChemin, bout);
                    chemins.Add(e);
                }
                chemins.Add(m);
                b.Append("- Tronc ").Append(nb).Append(" (voie ").Append(N(V)).Append(", pile ").Append(new[] { "ouest", "centre", "est" }[br.Pile]).Append(") : ")
                 .Append(br.M.Count).Append(" pompes, ").Append(N(br.Debit)).Append("/s pour ").Append(N(capacite)).Append("/s, ").Append(tapis).Append(" tapis\n");
                foreach (Source x in br.M) b.Append("  pompe en ").Append(Chantier.Position(x.Pos)).Append(" : ").Append(N(x.Debit)).Append("/s\n");
            }
            // Le courant du carrefour : Relier le couvre avec le moins de tours possible (réseau en arbre, 6/12).
            bloque = null; reserve = null;
            if (esquives > 0) b.Append("  Tapis du pétrole : ").Append(esquives).Append(" obstacle(s) contourné(s)\n");
            b.Append("- Réservoirs de stockage : ").Append(piles.Length).Append(" piles de ").Append(etages).Append(" devant la tour des liquides, chacune avec son entrée ; dalles (pompes et carrefour) : ").Append(k2.Dalles)
             .Append(k2.Manque ? ", IL MANQUE " + N(k2.ManqueF) + " fondations " + N(k2.ManqueT) + " blocs de terre" : "").Append('\n');
            PoserChemins(f, p, chemins, b);
        }

        // Comme le jeu (BuildTool_Click.CheckBuildConditions) : chaque point de sol à moins de 0,27 m sous la mer (et pas sous -0,3 m),
        // chaque point d'eau sous plus de 0,27 m d'eau. Avec une marge de 0,1 m.
        static bool BordOk(PlanetData p, PrefabDesc d, Vector3 pos, Quaternion rot)
        {
            float mer = Mer(p);
            if (d.landPoints != null)
                foreach (Vector3 l in d.landPoints)
                {
                    Vector3 q = pos + rot * new Vector3(l.x, 0, l.z);
                    float h = p.data.QueryModifiedHeight(q.normalized * p.realRadius);
                    if (h < mer - 0.17f || h < p.realRadius - 0.2f) return false;
                }
            if (d.waterPoints != null)
                foreach (Vector3 w in d.waterPoints)
                {
                    Vector3 q = pos + rot * new Vector3(w.x, 0, w.z);
                    if (p.data.QueryModifiedHeight(q.normalized * p.realRadius) > mer - 0.37f) return false;
                }
            return true;
        }

        // Tout le bâtiment au-dessus de l'eau (une pompe à eau ne se pose que sur l'eau).
        static bool SurEau(PlanetData p, Vector3 q, float r)
        {
            Vector3 n = q.normalized, e1 = Vector3.Cross(n, Vector3.up).normalized, e2 = Vector3.Cross(n, e1);
            for (int k = 0; k < 9; k++)
            {
                float ang = k * Mathf.PI / 4;
                Vector3 x = k == 0 ? q : (q + (e1 * Mathf.Cos(ang) + e2 * Mathf.Sin(ang)) * r).normalized * p.realRadius;
                if (p.data.QueryModifiedHeight(x) >= Mer(p) - 0.3f) return false;
            }
            return true;
        }


        // ---------- Anneau électrique (Zikfreed, 6/12 au soir) ----------
        // D'abord un anneau de stations satellites tout autour de la planète, sur une latitude un peu au sud de la base (juste au sud
        // des voies du pétrole : leurs groupeurs tombent dans les cercles) ; deux stations voisines se relient quand leurs cercles se
        // touchent (liaison 53 m). Le reste se raccorde ensuite à l'anneau au plus près (Relier, toile d'araignée).
        static float YAnneau = -24f;
        internal static int AnneauSat, AnneauTesla; // déjà pris dans le mécha par l'anneau (Relier ne les compte plus)

        static Vector3? PlaceAnneau(PlanetFactory f, PlanetData p, Repere r, float x0, float y0, float rayon, bool large)
        {
            // L'anneau doit rester régulier (Zikfreed, 7/12) : l'eau ne le fait jamais bouger (une dalle de fondations dessous,
            // PoserTour la note, PaverTours la pose) ; il ne s'écarte que des gisements (plus de 12 m de tout filon solide) et de ce qui
            // est déjà prévu, de 3 cases au plus en longitude (la liaison avec les voisines tient) et 5 en latitude.
            for (int passe = large ? 0 : 1; passe < 2; passe++) // tours de Tesla (liaison courte) : pas d'écart large
                foreach (float dx in new[] { 0f, 1f, -1f, 2f, -2f, 3f, -3f })
                    foreach (float dy in new[] { 0f, 1f, -1f, 2f, -2f, 3f, -3f, 4f, -4f, 5f, -5f })
                    {
                        if (passe == 1 && Mathf.Abs(dy) > 2) continue;
                        Vector3 c = p.aux.Snap(r.A(x0 + dx, y0 + dy).normalized * p.realRadius, true);
                        if (Chantier.Occupe(f, c, rayon, false) != null || TropPres(f, c)) continue;
                        if (passe == 0 && PresDUnFilon(f, c, 12f)) continue;
                        return c;
                    }
            return null;
        }

        // Tout le pied du bâtiment sur la terre ferme (pas d'eau sous lui).
        static bool AuSec(PlanetData p, Vector3 q, float r)
        {
            if (p.waterItemId == 0 || p.data == null) return true; // -1 = lave (9/12) : on ne pose rien dessus non plus
            Vector3 n = q.normalized, e1 = Vector3.Cross(n, Vector3.up).normalized, e2 = Vector3.Cross(n, e1);
            if (e1.sqrMagnitude < 0.5f) { e1 = Vector3.Cross(n, Vector3.right).normalized; e2 = Vector3.Cross(n, e1); }
            for (int k = 0; k < 9; k++)
            {
                float ang = k * Mathf.PI / 4;
                Vector3 x = k == 0 ? q : (q + (e1 * Mathf.Cos(ang) + e2 * Mathf.Sin(ang)) * r).normalized * p.realRadius;
                if (p.data.QueryModifiedHeight(x) < Mer(p) - 0.1f) return false;
            }
            return true;
        }

        static void PoserAnneau(PlanetFactory f, PlanetData p, Player moi, Socle s, StringBuilder b, List<Noeud> noeuds)
        {
            AnneauSat = AnneauTesla = 0;
            Repere r = s.R;
            float lat = r.Lat0 + YAnneau * r.Deg;
            float tour = 2 * Mathf.PI * p.realRadius * Mathf.Cos(lat * Mathf.Deg2Rad);
            ItemProto it = null;
            int n = 0;
            foreach (int id in new[] { StationSatellite, TourDeTesla })
            {
                ItemProto c = LDB.items.Select(id);
                int k = Mathf.CeilToInt(tour / (c.prefabDesc.powerConnectDistance - (id == StationSatellite ? 8f : 5f))); // 8 m : une station peut glisser de 3 cases (Zikfreed, 7/12 : écarts un peu plus grands)
                // La plus évoluée débloquée, même si le mécha n'en a pas assez : les manquantes restent en fantômes (Zikfreed, 6/12).
                if (GameMain.history.ItemUnlocked(id) || moi.package.GetItemCount(id) > 0) { it = c; n = k; break; }
            }
            if (it == null) { b.Append("- Anneau électrique : pas assez de stations satellites ni de tours de Tesla dans le mécha, réseau en toile seulement\n"); return; }
            float rayon = Mathf.Max(1f, Chantier.Rayon(it.prefabDesc)), pasX = 360f / n / r.Deg;
            List<Noeud> anneau = new List<Noeud>();
            int manque = 0;
            for (int i = 0; i < n; i++)
            {
                Vector3? q = PlaceAnneau(f, p, r, XLiquides + i * pasX, YAnneau, rayon, it.ID == StationSatellite); // la première face au carrefour du pétrole
                if (q == null) { manque++; continue; }
                PoserTour(f, p, it, q.Value);
                anneau.Add(new Noeud { Pos = q.Value, Couvre = it.prefabDesc.powerCoverRadius, Relie = it.prefabDesc.powerConnectDistance });
            }
            // Raccord à l'énergie (échangeurs) : la station de l'anneau la plus proche, puis une chaîne si elle n'est pas à portée.
            int pont = 0;
            if (noeuds.Count > 0 && anneau.Count > 0)
            {
                Noeud a = null, e = null;
                float d = float.MaxValue;
                foreach (Noeud x in anneau) foreach (Noeud y in noeuds) { float dd = (x.Pos - y.Pos).magnitude; if (dd < d) { d = dd; a = x; e = y; } }
                Noeud ic = a;
                for (int g = 0; g < 10 && (ic.Pos - e.Pos).magnitude > Mathf.Max(ic.Relie, e.Relie) - 0.5f; g++)
                {
                    float port = it.prefabDesc.powerConnectDistance, dist = (ic.Pos - e.Pos).magnitude;
                    float pas = Mathf.Clamp(dist - (Mathf.Max(port, e.Relie) - 1f), 2f, port - 0.5f);
                    Vector3? q = PlaceTour(f, p, ic.Pos, e.Pos, pas, rayon, port);
                    if (q == null) break;
                    PoserTour(f, p, it, q.Value);
                    ic = new Noeud { Pos = q.Value, Couvre = it.prefabDesc.powerCoverRadius, Relie = port };
                    anneau.Add(ic);
                    pont++;
                }
            }
            if (it.ID == StationSatellite) AnneauSat = anneau.Count; else AnneauTesla = anneau.Count;
            noeuds.AddRange(anneau);
            b.Append("- Anneau électrique : ").Append(anneau.Count - pont).Append(" ").Append(it.ID == StationSatellite ? "stations satellites" : "tours de Tesla")
             .Append(" à ").Append(N(Mathf.Abs(lat))).Append(lat < 0 ? "° S" : "° N").Append(", ").Append(N(tour)).Append(" m de tour")
             .Append(pont > 0 ? ", " + pont + " pour le relier aux échangeurs" : "").Append(manque > 0 ? ", " + manque + " SANS PLACE (anneau coupé)" : "").Append('\n');
        }
        // ---------- Tours de Tesla en trop (outil de Claude : /exploiter?tours=1) ----------
        // Zikfreed (6/12) : « il y en a plein qui ne sont pas trop nécessaires ». Une tour est en trop si, sans elle, chaque bâtiment
        // qu'elle alimente reste sous une autre tour et le réseau ne se coupe pas en deux. Retirées une à une (l'ordre compte).
        static string ToursEnTrop()
        {
            PlanetFactory f = GameMain.localPlanet != null ? GameMain.localPlanet.factory : null;
            if (f == null || f.powerSystem == null) return "TOURS\nPas d'usine sur cette planète.";
            PowerSystem ps = f.powerSystem;
            List<Vector3> pos = new List<Vector3>();
            List<float> couvre = new List<float>(), relie = new List<float>();
            List<bool> tesla = new List<bool>();
            for (int i = 1; i < ps.nodeCursor; i++)
            {
                PowerNodeComponent n = ps.nodePool[i];
                if (n.id != i || n.entityId <= 0 || n.connectDistance <= 0) continue;
                pos.Add(f.entityPool[n.entityId].pos); couvre.Add(n.coverRadius); relie.Add(n.connectDistance);
                tesla.Add(f.entityPool[n.entityId].protoId == TourDeTesla || f.entityPool[n.entityId].protoId == StationSatellite);
            }
            List<Vector3> conso = new List<Vector3>();
            for (int i = 1; i < ps.consumerCursor; i++)
            {
                PowerConsumerComponent c = ps.consumerPool[i];
                if (c.id != i || c.entityId <= 0) continue;
                conso.Add(f.entityPool[c.entityId].pos);
            }
            int n0 = pos.Count;
            bool[] la = Enumerable.Repeat(true, n0).ToArray();
            Func<int> morceaux = () =>
            {
                int[] vu = new int[n0]; int k = 0;
                for (int s = 0; s < n0; s++)
                {
                    if (!la[s] || vu[s] != 0) continue;
                    k++; Stack<int> pile = new Stack<int>(); pile.Push(s); vu[s] = k;
                    while (pile.Count > 0)
                    {
                        int u = pile.Pop();
                        for (int v = 0; v < n0; v++)
                            if (la[v] && vu[v] == 0 && (pos[u] - pos[v]).magnitude <= Mathf.Max(relie[u], relie[v])) { vu[v] = k; pile.Push(v); }
                    }
                }
                return k;
            };
            Func<Vector3, bool> sousCourant = q => { for (int v = 0; v < n0; v++) if (la[v] && couvre[v] > 0 && (pos[v] - q).magnitude <= couvre[v]) return true; return false; };
            int avant = morceaux(), sansCourant = conso.Count(q => !sousCourant(q));
            List<Vector3> enTrop = new List<Vector3>();
            for (int t = 0; t < n0; t++)
            {
                if (!tesla[t]) continue;
                // Les bâtiments sous cette tour : encore sous une autre si on la retire ?
                List<Vector3> siens = conso.Where(q => (pos[t] - q).magnitude <= couvre[t]).ToList();
                la[t] = false;
                if (siens.All(q => sousCourant(q)) && morceaux() <= avant) { enTrop.Add(pos[t]); continue; }
                la[t] = true;
            }
            StringBuilder b = new StringBuilder("TOURS de " + GameMain.localPlanet.displayName + " : " + tesla.Count(x => x) + " tours de courant (Tesla et stations satellites), " + n0 + " points du réseau, "
                + conso.Count + " bâtiments qui consomment" + (sansCourant > 0 ? " (" + sansCourant + " hors de toute zone)" : "") + ", " + avant + " réseau(x)\n");
            b.Append("En trop (retirées une à une, le reste garde le courant) : ").Append(enTrop.Count).Append('\n');
            foreach (Vector3 q in enTrop) b.Append("- ").Append(Chantier.Position(q)).Append('\n');
            // Chaque morceau du réseau : ses tours, ses bâtiments, ses centrales (essai de Sargas III, 7/12 : 2 réseaux, lequel a l'énergie ?).
            if (avant > 1)
            {
                for (int t = 0; t < n0; t++) la[t] = true;
                int[] lab = new int[n0]; int k = 0;
                for (int s0 = 0; s0 < n0; s0++)
                {
                    if (lab[s0] != 0) continue;
                    k++; Stack<int> pile = new Stack<int>(); pile.Push(s0); lab[s0] = k;
                    while (pile.Count > 0)
                    {
                        int u = pile.Pop();
                        for (int v = 0; v < n0; v++)
                            if (lab[v] == 0 && (pos[u] - pos[v]).magnitude <= Mathf.Max(relie[u], relie[v])) { lab[v] = k; pile.Push(v); }
                    }
                }
                List<Vector3> gens = new List<Vector3>();
                for (int i = 1; i < ps.genCursor; i++) if (ps.genPool[i].id == i && ps.genPool[i].entityId > 0) gens.Add(f.entityPool[ps.genPool[i].entityId].pos);
                for (int m = 1; m <= k; m++)
                {
                    List<int> ici = Enumerable.Range(0, n0).Where(v => lab[v] == m).ToList();
                    Func<Vector3, bool> dedans = q => ici.Any(v => couvre[v] > 0 && (pos[v] - q).magnitude <= couvre[v]);
                    b.Append("Morceau ").Append(m).Append(" : ").Append(ici.Count).Append(" points (").Append(ici.Count(v => tesla[v])).Append(" tours), ")
                     .Append(conso.Count(dedans)).Append(" bâtiments, ").Append(gens.Count(dedans)).Append(" centrales, vers ").Append(Chantier.Position(pos[ici[0]])).Append('\n');
                }
            }
            return b.ToString();
        }
    }
}
