// « Bétonne la planète » (demande de Zikfreed, 7/12) : fondations sur toute la planète où l'on est.
// Jarvis (la voix, sans IA) : couleur et motif choisis dans l'outil de fondations du mécha, lus au « oui » ; une autre couleur
// repeint tout ; fondations prises dans le mécha seulement. Cortex (Claude, /beton) : couleur=, zone=1 (production en jaune,
// le reste dans la couleur), fondations des stations et des coffres de la planète, puis du mécha.
// Payé comme la brosse du jeu : 1 fondation par case POSÉE (repeindre une fondation ne coûte rien, dit par Zikfreed le 8/12),
// du sable pour aplanir. Pas de triche : le bouton « tout bétonner » du jeu (PlanetFactory.PlanetReformAll) est réservé
// au bac à sable et ne coûte rien, on ne s'en sert pas.
// Deux passes (Zikfreed, 8/12) : du pôle sud au pôle nord, puis du nord au sud, plus serré, pour les cases oubliées.
// Filons laissés dehors (pas enterrés), trous des bases rasées protégés comme dans « exploite la planète ».
// ÉCRIT dans la partie : seulement sur ordre vocal du joueur, après « oui ». Petit à petit, quelques millisecondes par image (fil principal).
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using UnityEngine;

namespace JarvisDSP
{
    static partial class Exploiter
    {
        const int TailleBeton = 10;            // la plus grande brosse du jeu
        const float ZoneAutour = 10f;           // zone de production : 10 m autour de chaque machine
        const float StationDansZone = 30f;      // une station à moins de 30 m d'une machine fait partie de l'usine

        class EtatBeton
        {
            public PlanetData P;
            public int Type, Jaune, Rouge;
            public HashSet<int> Zone;
            public List<Vector3> Points;
            public List<Vector3> Trous;
            public List<Vector3> Pompes; // pompes à eau : leur eau est gardée (piscine de Zikfreed, 10/12 ; déconseillé, pas interdit)
            public int Suivant, Repeint;
            public long Fondations, Sable;
            public int Dalles, Repeintes;
            public bool Fini, Repeindre, Avance;
            public int Passe;
            public long CouvertesAvant, FondationsAvant; // mesure du bilan (bug du 9/12 : « 49,2k posées » pour 61,9k cases couvertes)
        }
        static EtatBeton beton;

        // /betonner (voix) et /beton (Cortex, avance = vrai) : coût et question ; fin=1 : arrête ; etat=1 : où on en est.
        internal static string Betonner(Dictionary<string, string> a, bool avance)
        {
            if (!JarvisDSP.JarvisApi.EnPartie()) return T("Aucune partie en cours (menu principal ou chargement).");
            string fin;
            if (a.TryGetValue("fin", out fin) && fin == "1")
            {
                if (beton == null || beton.Fini) return T("Aucun bétonnage en cours.");
                beton.Fini = true;
                return T("Bétonnage arrêté.") + " " + BilanBeton(beton);
            }
            if (beton != null && !beton.Fini) return T("Le bétonnage est déjà en cours.") + " " + BilanBeton(beton);
            // etat=1 : lecture seule, pour Claude (ne pose jamais la question « Je bétonne ? », erreur du 7/12 sur Sargas II).
            if (ArgB(a, "etat") == "1") return beton == null ? T("Aucun bétonnage en cours.") : "FINI (" + beton.P.displayName + ", passe " + beton.Passe + ") : " + BilanBeton(beton);
            PlanetData p = GameMain.localPlanet;
            Player moi = GameMain.mainPlayer;
            if (p == null || p.factory == null || moi == null || moi.sailing) return T("Pose-toi sur la planète d'abord.");
            PlanetFactory f = p.factory;
            PlatformSystem plat = f.platformSystem;
            if (plat == null) return T("Pose-toi sur la planète d'abord.");
            plat.EnsureReformData();
            // Voix : couleur et motif de l'outil de fondations du mécha ; tout ce qui n'a pas cette couleur est repeint (gratuit).
            // Cortex : couleur= (nom ou numéro de palette), zone=1 (production en jaune), repeindre=0 pour laisser les anciennes couleurs.
            BuildTool_Reform outil = moi.controller != null && moi.controller.actionBuild != null ? moi.controller.actionBuild.reformTool : null;
            int brosse = outil != null ? outil.brushColor : 0;
            int fond = avance ? CouleurNommee(ArgB(a, "couleur"), brosse) : brosse;
            int motif = outil != null && outil.brushType > 0 ? outil.brushType : TypeDeDalle(plat);
            bool avecZone = avance && ArgB(a, "zone") == "1";
            bool repeint = !avance || ArgB(a, "repeindre") != "0";
            EtatBeton e = Preparer(p, fond, motif, avecZone, repeint, avance);
            int max = Math.Min(plat.maxReformCount, plat.reformData.Length);
            long poser = 0, repeindre = 0, couvertes = 0;
            for (int i = 0; i < max; i++)
            {
                if (plat.IsReformBanned(i)) continue;
                if (plat.GetReformType(i) <= 0) poser++;
                else
                {
                    couvertes++;
                    if (repeint && plat.GetReformColor(i) != (e.Zone.Contains(i) ? e.Jaune : e.Rouge)) repeindre++;
                }
            }
            // L'eau gardée près des pompes ne compte pas (bug du 11/12 : « 2870 cases à bétonner », puis 0 posée).
            long gardees = EauGardee(e, plat);
            poser = Math.Max(0, poser - gardees);
            if (poser == 0 && repeindre == 0)
                return gardees > 0 ? T("Rien à bétonner sur {0} : il ne reste que l'eau que je garde près de tes {1} pompes à eau.", p.displayName, e.Pompes.Count)
                                   : T("{0} est déjà entièrement bétonnée.", p.displayName);
            long sable = EstimerSable(f, p, plat, e);
            long stock = (avance ? FondationsEnStation(f) : 0) + moi.package.GetItemCount(Fondation);
            JarvisDSP.JarvisApi.Proposer(delegate { return LancerBeton(p, fond, motif, avecZone, repeint, avance); }, null);
            if (avance) return QuestionCortex(p, e, avecZone, poser, repeindre, couvertes, gardees, sable, stock, moi.sandCount);
            string r = (avecZone
                        ? T("{0} : {1} cases à bétonner et {2} à repeindre, zone de production en jaune, le reste en rouge.", p.displayName, N(poser), N(repeindre))
                        : T("{0} : {1} cases à bétonner et {2} à repeindre, toute la planète de la même couleur.", p.displayName, N(poser), N(repeindre)))
                     + " " + (avance
                        ? T("Il faut {0} fondations et environ {1} de sable. Tu as {2} fondations (stations, coffres de la planète et mécha) et {3} de sable.", N(poser), N(sable), N(stock), N(moi.sandCount))
                        : T("Il faut {0} fondations et environ {1} de sable. Tu as {2} fondations dans le mécha et {3} de sable.", N(poser), N(sable), N(stock), N(moi.sandCount)));
            if (stock < poser || moi.sandCount < sable) r += " " + T("Je m'arrêterai quand il n'y en aura plus.");
            // Le béton comble l'eau, sauf près des pompes à eau (gardée : PresDeLEau).
            if (p.waterItemId > 0)
            {
                int sousLEau = 0, vus = 0;
                for (int i = 0; i < e.Points.Count; i += 20, vus++) if (p.data.QueryModifiedHeight(e.Points[i]) < Mer(p) - 0.1f) sousLEau++;
                int pc = vus > 0 ? Mathf.RoundToInt(100f * sousLEau / vus) : 0;
                if (pc > 0) r += " " + (e.Pompes.Count > 0 ? T("Attention : {0} % de la planète est sous l'eau. Le béton la comble, sauf l'eau près de tes {1} pompes à eau, que je garde.", pc, e.Pompes.Count) : T("Attention : {0} % de la planète est sous l'eau. Le béton va la combler.", pc));
            }
            return r + " " + T("Je bétonne ?");
        }

        // Question de Cortex en pourcentages (Zikfreed, 11/12 : « quand les chiffres deviennent absurdes, dis juste un pourcentage »).
        static string QuestionCortex(PlanetData p, EtatBeton e, bool avecZone, long poser, long repeindre, long couvertes, long gardees,
                                     long sable, long stock, long monSable)
        {
            long total = couvertes + poser + gardees;
            string r = T("{0} est bétonnée à {1} %.", p.displayName, Pourcent(couvertes, total, false));
            if (avecZone) r += " " + T("Zone de production en jaune, le reste en rouge.");
            if (poser > 0)
                r += " " + (stock >= poser
                    ? T("Tes fondations (stations, coffres de la planète et mécha) suffisent pour tout finir.")
                    : T("Avec tes fondations (stations, coffres de la planète et mécha), je peux faire environ {0} % de ce qu'il reste.", Pourcent(stock, poser, true)));
            if (sable > 0)
                r += " " + (sable <= monSable
                    ? T("Ça prendra environ {0} % de ton sable.", Pourcent(sable, monSable, true))
                    : T("Il te manque du sable : tu en as environ {0} % de ce qu'il faut.", Pourcent(monSable, sable, true)));
            if (repeindre > 0) r += " " + T("Je repeins aussi les fondations d'une autre couleur (gratuit).");
            if (e.Pompes.Count > 0 && gardees > 0) r += " " + T("Je garde un lac autour de tes {0} pompes à eau.", e.Pompes.Count);
            else if (p.waterItemId > 0 && e.Pompes.Count == 0) r += " " + T("Aucune pompe à eau : je comble toute l'eau.");
            if (stock < poser || monSable < sable) r += " " + T("Je m'arrêterai quand il n'y en aura plus.");
            // Dit en jeu par la voix de Cortex, sans le détail chiffré (pour l'IA seulement).
            Annonces.DireCortex(r + " " + T("Je bétonne ?"));
            r += " " + T("(Détail : {0} cases à poser, {1} à repeindre, {2} fondations disponibles.)", N(poser), N(repeindre), N(stock));
            return r + " " + T("Je bétonne ?");
        }

        // Arrondi grossier : le joueur ne chipote pas entre 30 et 40 %. Au-dessus de 10 : à la dizaine ; « cap » = jamais 0 ni plus de 100.
        static string Pourcent(long a, long b, bool cap)
        {
            if (b <= 0) return "100";
            double v = 100.0 * a / b;
            if (cap && v > 100) v = 100;
            long n = v >= 10 ? (long)Math.Round(v / 10) * 10 : (long)Math.Round(v);
            if (cap && n == 0 && a > 0) n = 1;
            return n.ToString();
        }

        // Cases nues que PresDeLEau refuse (à moins de 50 m d'une pompe à eau) : comptées sur une grille d'une case autour de chaque pompe.
        static long EauGardee(EtatBeton e, PlatformSystem plat)
        {
            if (e.Pompes == null || e.Pompes.Count == 0) return 0;
            float pas = Case(e.P);
            int k = Mathf.CeilToInt(50f / pas);
            HashSet<int> vus = new HashSet<int>();
            long n = 0;
            foreach (Vector3 pompe in e.Pompes)
            {
                Quaternion rot = Maths.SphericalRotation(pompe, 0);
                for (int dx = -k; dx <= k; dx++)
                    for (int dy = -k; dy <= k; dy++)
                    {
                        if ((dx * dx + dy * dy) * pas * pas > 2500f) continue;
                        Vector3 q = (pompe + rot * new Vector3(dx * pas, 0, dy * pas)).normalized * e.P.realRadius;
                        int idx = plat.GetReformIndexForPosition(q);
                        if (idx < 0 || !vus.Add(idx) || plat.IsReformBanned(idx) || plat.GetReformType(idx) > 0) continue;
                        if (PresDeLEau(e, q)) n++;
                    }
            }
            return n;
        }

        static EtatBeton Preparer(PlanetData p, int fond, int motif, bool avecZone, bool repeint, bool avance)
        {
            PlanetFactory f = p.factory;
            EtatBeton e = new EtatBeton();
            e.P = p;
            e.Type = motif;
            e.Repeindre = repeint;
            e.Avance = avance;
            e.Pompes = new List<Vector3>();
            for (int i = 1; i < f.factorySystem.minerCursor; i++)
                if (f.factorySystem.minerPool[i].id == i && f.factorySystem.minerPool[i].type == EMinerType.Water) e.Pompes.Add(f.entityPool[f.factorySystem.minerPool[i].entityId].pos);
            e.CouvertesAvant = Couvertes(p.factory.platformSystem);
            e.FondationsAvant = GameMain.mainPlayer.package.GetItemCount(Fondation) + (avance ? FondationsEnStation(f) : 0);
            e.Jaune = CouleurProche(1f / 6f);
            e.Rouge = fond;
            e.Zone = avecZone ? ZoneProduction(f, p) : new HashSet<int>();
            e.Trous = new List<Vector3>();
            for (int i = 1; i < f.ruinCursor; i++) if (f.ruinPool[i].id == i && f.ruinPool[i].modelIndex == TrouDeBase) e.Trous.Add(f.ruinPool[i].pos);
            // 1re passe, du pôle sud au pôle nord ; une dalle de 10 × 10 là où la case n'est pas encore bétonnée.
            // Voix : points tous les 2 cases (les dalles se chevauchent beaucoup). Cortex : tous les 9 cases, une seule case de
            // chevauchement, comme un joueur qui pose une bande puis la suivante (idée de Zikfreed, 11/12) ; la 2e passe bouche les trous.
            e.Points = Quadrillage(p, (avance ? 9f : 2f) * Case(p));
            e.Passe = 1;
            return e;
        }

        // Points réguliers sur toute la planète, rangée par rangée du sud au nord, espacés de « pas » mètres.
        static List<Vector3> Quadrillage(PlanetData p, float pas)
        {
            List<Vector3> l = new List<Vector3>();
            float r = p.realRadius;
            int rangees = Mathf.CeilToInt(Mathf.PI * r / pas);
            for (int k = 0; k < rangees; k++)
            {
                float lat = -Mathf.PI / 2 + (k + 0.5f) * Mathf.PI / rangees;
                int colonnes = Math.Max(1, Mathf.CeilToInt(2 * Mathf.PI * r * Mathf.Cos(lat) / pas));
                for (int j = 0; j < colonnes; j++)
                {
                    float lon = 2 * Mathf.PI * j / colonnes;
                    l.Add(new Vector3(r * Mathf.Cos(lat) * Mathf.Cos(lon), r * Mathf.Sin(lat), r * Mathf.Cos(lat) * Mathf.Sin(lon)));
                }
            }
            return l;
        }

        internal static string ArgB(Dictionary<string, string> a, string k) { string v; return a.TryGetValue(k, out v) ? v.Trim().ToLowerInvariant() : ""; }

        // couleur=vert (rouge, orange, jaune, vert, cyan, bleu, violet, mauve, rose) ou un numéro de la palette du jeu.
        static int CouleurNommee(string nom, int defaut)
        {
            if (nom == "") return defaut;
            int n;
            if (int.TryParse(nom, out n) && n >= 0) return n;
            switch (nom)
            {
                case "rouge": case "red": return CouleurProche(0f);
                case "orange": return CouleurProche(1f / 12f);
                case "jaune": case "yellow": return CouleurProche(1f / 6f);
                case "vert": case "green": return CouleurProche(1f / 3f);
                case "cyan": return CouleurProche(0.5f);
                case "bleu": case "blue": return CouleurProche(2f / 3f);
                case "violet": case "mauve": case "purple": return CouleurProche(0.75f);
                case "rose": case "pink": return CouleurProche(0.9f);
            }
            return defaut;
        }

        // /peindre?lat=&lon=&rayon=&couleur= (Cortex) : repeint les fondations déjà posées dans un cercle, gratuitement.
        // ÉCRIT dans la partie : seulement sur ordre du joueur.
        internal static string Peindre(Dictionary<string, string> a)
        {
            if (!JarvisDSP.JarvisApi.EnPartie()) return "Aucune partie en cours.";
            PlanetData p = GameMain.localPlanet;
            Player moi = GameMain.mainPlayer;
            if (p == null || p.factory == null || moi == null) return "Pas sur une planète.";
            float lat, lon, rayon;
            System.Globalization.CultureInfo inv = System.Globalization.CultureInfo.InvariantCulture;
            if (!float.TryParse(ArgB(a, "lat").Replace(',', '.'), System.Globalization.NumberStyles.Float, inv, out lat)
             || !float.TryParse(ArgB(a, "lon").Replace(',', '.'), System.Globalization.NumberStyles.Float, inv, out lon)
             || !float.TryParse(ArgB(a, "rayon").Replace(',', '.'), System.Globalization.NumberStyles.Float, inv, out rayon) || rayon <= 0)
                return "REFUS : il faut lat, lon (degrés, nord et est positifs) et rayon (mètres), et couleur=.";
            int couleur = CouleurNommee(ArgB(a, "couleur"), -1);
            if (couleur < 0) return "REFUS : couleur= rouge, orange, jaune, vert, cyan, bleu, violet, rose, ou un numéro de la palette.";
            PlanetFactory f = p.factory;
            PlatformSystem plat = f.platformSystem;
            plat.EnsureReformData();
            Vector3 c = Maths.GetPosByLatitudeAndLongitude(lat, lon, p.realRadius);
            Quaternion rot = Maths.SphericalRotation(c, 0);
            float pas = 0.5f * Case(p);
            int k = Mathf.CeilToInt(rayon / pas);
            HashSet<int> vus = new HashSet<int>();
            List<int> l = new List<int>();
            for (int dx = -k; dx <= k; dx++)
                for (int dy = -k; dy <= k; dy++)
                {
                    if ((dx * dx + dy * dy) * pas * pas > rayon * rayon) continue;
                    Vector3 q = (c + rot * new Vector3(dx * pas, 0, dy * pas)).normalized * p.realRadius;
                    int idx = plat.GetReformIndexForPosition(q);
                    if (idx < 0 || !vus.Add(idx) || plat.GetReformType(idx) <= 0 || plat.GetReformColor(idx) == couleur) continue;
                    l.Add(idx);
                }
            int pris = l.Count; // repeindre ne coûte rien
            for (int j = 0; j < pris; j++) plat.SetReformColor(l[j], couleur);
            return "PEINT : " + pris + " case(s) en couleur " + couleur + " dans un cercle de " + N(rayon) + " m autour de " + N(lat) + "°, " + N(lon) + "°"
                 + ".";
        }

        // La couleur de la palette du jeu la plus proche d'une teinte (0 = rouge, 1/6 = jaune).
        static int CouleurProche(float teinte)
        {
            Color[] l = Configs.builtin != null ? Configs.builtin.reformColors : null;
            if (l == null) return 0;
            int mieux = 0;
            float d = float.MaxValue;
            for (int i = 0; i < l.Length; i++)
            {
                float h, s, v;
                Color.RGBToHSV(l[i], out h, out s, out v);
                if (s < 0.4f || v < 0.25f) continue;
                float dh = Mathf.Abs(h - teinte);
                dh = Mathf.Min(dh, 1f - dh);
                if (dh < d) { d = dh; mieux = i; }
            }
            return mieux;
        }

        // Cases à 10 m des machines (fours, assembleurs, labos, usines chimiques, raffineries, fractionneurs, éjecteurs, silos)
        // et des stations à moins de 30 m d'une machine. Les foreuses et leurs stations isolées restent dans le rouge.
        static HashSet<int> ZoneProduction(PlanetFactory f, PlanetData p)
        {
            PlatformSystem plat = f.platformSystem;
            List<Vector3> machines = new List<Vector3>(), stations = new List<Vector3>();
            HashSet<long> vus = new HashSet<long>();
            for (int i = 1; i < f.entityCursor; i++)
            {
                EntityData e = f.entityPool[i];
                if (e.id != i) continue;
                bool machine = e.assemblerId > 0 || e.labId > 0 || e.fractionatorId > 0 || e.ejectorId > 0 || e.siloId > 0;
                if (!machine && e.stationId <= 0) continue;
                if (e.stationId > 0 && e.minerId > 0) continue; // grande foreuse
                long cle = ((long)Mathf.RoundToInt(e.pos.x / 2f) * 1000003L + Mathf.RoundToInt(e.pos.y / 2f)) * 1000003L + Mathf.RoundToInt(e.pos.z / 2f);
                if (!vus.Add(cle)) continue;
                (machine ? machines : stations).Add(e.pos);
            }
            float s2 = StationDansZone * StationDansZone;
            foreach (Vector3 s in stations) if (machines.Any(m => (m - s).sqrMagnitude < s2)) machines.Add(s);
            HashSet<int> zone = new HashSet<int>();
            float pas = Case(p);
            int k = Mathf.CeilToInt(ZoneAutour / pas);
            float r2 = ZoneAutour * ZoneAutour;
            foreach (Vector3 c in machines)
            {
                Quaternion rot = Maths.SphericalRotation(c, 0);
                for (int dx = -k; dx <= k; dx++)
                    for (int dy = -k; dy <= k; dy++)
                    {
                        if ((dx * dx + dy * dy) * pas * pas > r2) continue;
                        Vector3 q = (c + rot * new Vector3(dx * pas, 0, dy * pas)).normalized * p.realRadius;
                        int idx = plat.GetReformIndexForPosition(q);
                        if (idx >= 0) zone.Add(idx);
                    }
            }
            return zone;
        }

        // Sable : mesuré sur une dalle sur 150 points de la 1re passe (moins de points en pas de 9 : une sur 20), ramené aux cases à bétonner.
        static long EstimerSable(PlanetFactory f, PlanetData p, PlatformSystem plat, EtatBeton e)
        {
            Vector3[] points = new Vector3[TailleBeton * TailleBeton * 4];
            int[] cases = new int[TailleBeton * TailleBeton * 4];
            long sable = 0, mesurees = 0;
            float rayon = 0.990946f * TailleBeton;
            int saut = e.Avance ? 20 : 150;
            for (int i = 0; i < e.Points.Count; i += saut)
            {
                int idx = plat.GetReformIndexForPosition(e.Points[i]);
                if (idx < 0 || plat.GetReformType(idx) > 0 || plat.IsReformBanned(idx)) continue;
                Vector3 centre;
                int n = p.aux.ReformSnap(e.Points[i], 0, TailleBeton, e.Type, e.Rouge, points, cases, plat, out centre);
                if (n <= 0) continue;
                int neuves = 0;
                for (int j = 0; j < n; j++) if (cases[j] >= 0 && plat.GetReformType(cases[j]) <= 0) neuves++;
                if (neuves == 0) continue;
                int cout = 0, gain = 0;
                f.ComputeFlattenTerrainReform(points, centre, rayon, n, ref cout, ref gain, 3f, 1f);
                sable += cout - gain;
                mesurees += neuves;
            }
            if (mesurees == 0) return 0;
            int max = Math.Min(plat.maxReformCount, plat.reformData.Length);
            long aPoser = 0;
            for (int i = 0; i < max; i++) if (!plat.IsReformBanned(i) && plat.GetReformType(i) <= 0) aPoser++;
            // Une dalle mesurée seule aplanit tout le cercle autour d'elle ; posées côte à côte, les dalles se partagent ce travail.
            // Mesure du 11/12 (Eta Octantis II, 93 % d'eau) : annoncé 480 par fondation, réel 125 à 150 : on garde 30 %.
            return Math.Max(0, sable * aPoser / mesurees * 3 / 10);
        }

        static string LancerBeton(PlanetData p, int fond, int motif, bool avecZone, bool repeint, bool avance)
        {
            if (GameMain.localPlanet != p || p.factory == null) return T("Tu as quitté la planète. Rien n'est bétonné.");
            beton = Preparer(p, fond, motif, avecZone, repeint, avance);
            return T("Bétonnage lancé. Je te préviens quand c'est fini.");
        }

        // Eau à moins de 14 m d'un point (une dalle de 10 cases aplanit ~10 m autour : essai du 10/12, 8 m remblayait les bords
        // de la piscine de Zikfreed), à moins de 50 m d'une pompe à eau : on n'y pose rien.
        static bool PresDeLEau(EtatBeton e, Vector3 c)
        {
            if (e.Pompes == null || e.Pompes.Count == 0 || !e.Pompes.Any(x => (x - c).magnitude < 50f)) return false;
            Vector3 n = c.normalized;
            Vector3 t1 = Vector3.Cross(n, Mathf.Abs(n.y) > 0.9f ? Vector3.right : Vector3.up).normalized, t2 = Vector3.Cross(n, t1);
            if (e.P.data.QueryModifiedHeight(c) < Mer(e.P) - 0.1f) return true;
            foreach (float r in new[] { 5f, 10f, 14f })
            for (int k = 0; k < 8; k++)
            {
                float a = k * Mathf.PI / 4f;
                Vector3 q = (c + (t1 * Mathf.Cos(a) + t2 * Mathf.Sin(a)) * r).normalized * c.magnitude;
                if (e.P.data.QueryModifiedHeight(q) < Mer(e.P) - 0.1f) return true;
            }
            return false;
        }

        // Cases couvertes de fondations sur la planète (hors cases interdites).
        static long Couvertes(PlatformSystem plat)
        {
            int max = Math.Min(plat.maxReformCount, plat.reformData.Length);
            long n = 0;
            for (int i = 0; i < max; i++) if (!plat.IsReformBanned(i) && plat.GetReformType(i) > 0) n++;
            return n;
        }

        static string BilanBeton(EtatBeton e)
        {
            string r = T("{0} fondations posées, {1} cases repeintes, {2} de sable.", N(e.Fondations), N(e.Repeintes), N(e.Sable));
            // Mesure directe, pour vérifier le compte : cases couvertes avant / maintenant, fondations réellement parties.
            if (e.P != null && e.P.factory != null && GameMain.localPlanet == e.P && GameMain.mainPlayer != null)
            {
                long maintenant = Couvertes(e.P.factory.platformSystem);
                long stock = GameMain.mainPlayer.package.GetItemCount(Fondation) + (e.Avance ? FondationsEnStation(e.P.factory) : 0);
                r += " " + T("Mesure : {0} cases couvertes ({1} de plus qu'au départ), {2} fondations parties de ton stock.", N(maintenant), N(maintenant - e.CouvertesAvant), N(e.FondationsAvant - stock));
            }
            return r;
        }

        // Appelé à chaque image par le mod (fil principal du jeu).
        internal static void SuivreBeton()
        {
            EtatBeton e = beton;
            if (e == null || e.Fini) return;
            Player moi = GameMain.mainPlayer;
            if (GameMain.localPlanet != e.P || e.P.factory == null || moi == null)
            {
                ArreterBeton(e, T("tu as quitté la planète"));
                return;
            }
            PlanetFactory f = e.P.factory;
            PlatformSystem plat = f.platformSystem;
            Stopwatch sw = Stopwatch.StartNew();
            int max = Math.Min(plat.maxReformCount, plat.reformData.Length);
            // 1) Repeindre les fondations déjà posées : gratuit (en jeu, repeindre ne prend pas de fondation, Zikfreed le 8/12).
            if (!e.Repeindre) e.Repeint = max;
            while (e.Repeint < max && sw.ElapsedMilliseconds < 3)
            {
                int bout = Math.Min(max, e.Repeint + 5000);
                for (int i = e.Repeint; i < bout; i++)
                {
                    if (plat.GetReformType(i) <= 0 || plat.IsReformBanned(i)) continue;
                    int voulue = e.Zone.Contains(i) ? e.Jaune : e.Rouge;
                    if (plat.GetReformColor(i) != voulue) { plat.SetReformColor(i, voulue); e.Repeintes++; }
                }
                e.Repeint = bout;
            }
            if (e.Repeint < max) return;
            // 2) Bétonner le reste, dalle par dalle.
            Vector3[] points = new Vector3[TailleBeton * TailleBeton * 4];
            int[] cases = new int[TailleBeton * TailleBeton * 4];
            bool fait = false;
            while (e.Suivant < e.Points.Count && sw.ElapsedMilliseconds < 5)
            {
                Vector3 c = e.Points[e.Suivant];
                int idx = plat.GetReformIndexForPosition(c);
                if (idx < 0 || plat.GetReformType(idx) > 0 || plat.IsReformBanned(idx)) { e.Suivant++; continue; }
                if (PresDeLEau(e, c)) { e.Suivant++; continue; }
                // Là où le nombre de cases par rangée change (anneaux autour des pôles, vu par Zikfreed le 7/12), la dalle de 10 × 10
                // se cale à côté et laisse la case vérifiée nue : on réessaie en 5, 3 puis 1 tant qu'elle ne l'est pas.
                bool stop = false;
                foreach (int taille in new int[] { TailleBeton, 5, 3, 1 })
                {
                    if (plat.GetReformType(idx) > 0) break;
                    int r = PoserDalle(e, f, plat, moi, c, taille, points, cases);
                    if (r < 0) { stop = true; break; }
                    if (r > 0) fait = true;
                }
                if (stop) break;
                e.Suivant++;
            }
            if (fait) f.RefreshPlantersAfterReform();
            // 2e passe (idée de Zikfreed, 7/12 et 8/12) : on redescend du pôle nord au pôle sud, plus serré, seulement pour les cases oubliées.
            if (!e.Fini && e.Suivant >= e.Points.Count && e.Passe == 1)
            {
                e.Passe = 2;
                e.Points = Quadrillage(e.P, 0.7f * Case(e.P));
                e.Points.Reverse();
                e.Suivant = 0;
                return;
            }
            if (!e.Fini && e.Suivant >= e.Points.Count)
            {
                e.Fini = true;
                Annonces.Ajouter(182, e.P.displayName, "nombre=" + e.Fondations);
            }
        }

        // Une dalle de taille × taille cases autour de c. Rend le nombre de cases posées ou repeintes, -1 s'il faut s'arrêter (manque).
        static int PoserDalle(EtatBeton e, PlanetFactory f, PlatformSystem plat, Player moi, Vector3 c, int taille, Vector3[] points, int[] cases)
        {
            Vector3 centre;
            Vector3 trou = e.Trous.Count > 0 ? e.Trous.OrderBy(x => (x - c).sqrMagnitude).First() : Vector3.zero;
            bool presTrou = e.Trous.Count > 0 && (trou - c).magnitude < RayonTrou;
            int n = presTrou
                ? e.P.aux.ReformSnapExceptDisableCircle(c, taille, e.Type, e.Rouge, trou, ProtegeTrou, points, cases, plat, out centre)
                : e.P.aux.ReformSnap(c, 0, taille, e.Type, e.Rouge, points, cases, plat, out centre);
            if (n <= 0) return 0;
            List<int> changer = new List<int>();
            for (int j = 0; j < n && j < cases.Length; j++)
            {
                int x = cases[j];
                if (x < 0 || plat.IsReformBanned(x)) continue;
                int voulue = e.Zone.Contains(x) ? e.Jaune : e.Rouge;
                if (plat.GetReformType(x) <= 0 || (e.Repeindre && plat.GetReformColor(x) != voulue)) changer.Add(x);
            }
            if (changer.Count == 0) return 0;
            float rayon = 0.990946f * taille;
            int cout = 0, gain = 0;
            f.ComputeFlattenTerrainReform(points, centre, rayon, n, ref cout, ref gain, 3f, 1f);
            long besoin = cout - gain;
            if (moi.sandCount < besoin) { ArreterBeton(e, T("il manque du sable")); return -1; }
            int neuves = changer.Count(x => plat.GetReformType(x) <= 0); // seules les cases nues coûtent une fondation
            if ((e.Avance ? FondationsEnStation(f) : 0) + moi.package.GetItemCount(Fondation) < neuves) { ArreterBeton(e, T("il manque des fondations")); return -1; }
            PrendreFondations(f, moi, neuves, e.Avance);
            f.FlattenTerrainReform(centre, rayon, taille, false, false, 3f);
            moi.SetSandCount(moi.sandCount - besoin, ESandSource.Reform);
            foreach (int x in changer)
            {
                if (plat.GetReformType(x) <= 0) plat.SetReformType(x, e.Type);
                plat.SetReformColor(x, e.Zone.Contains(x) ? e.Jaune : e.Rouge);
            }
            e.Fondations += neuves; e.Repeintes += changer.Count - neuves; e.Sable += besoin; e.Dalles++;
            return changer.Count;
        }

        // Après une erreur : on arrête sans rien dire (l'erreur est dans le journal du mod).
        internal static void StopperBeton() { if (beton != null) beton.Fini = true; }

        static void ArreterBeton(EtatBeton e, string pourquoi)
        {
            e.Fini = true;
            if (e.P != null && e.P.factory != null) e.P.factory.RefreshPlantersAfterReform();
            Annonces.Ajouter(183, pourquoi, "nombre=" + e.Fondations);
        }

        static long FondationsEnStation(PlanetFactory f)
        {
            long n = 0;
            if (f.transport == null) return 0;
            for (int i = 1; i < f.transport.stationCursor; i++)
            {
                StationComponent s = f.transport.stationPool[i];
                if (s == null || s.id != i || s.storage == null) continue;
                foreach (StationStore x in s.storage) if (x.itemId == Fondation && x.count > 0) n += x.count;
            }
            // Les coffres de la planète aussi (remarque de Zikfreed, 7/12 : il y en avait plein dedans).
            if (f.factoryStorage != null)
                for (int i = 1; i < f.factoryStorage.storageCursor; i++)
                {
                    StorageComponent c = f.factoryStorage.storagePool[i];
                    if (c != null && c.id == i) n += c.GetItemCount(Fondation);
                }
            return n;
        }

        // D'abord les stations de la planète, puis ses coffres, puis le mécha. Rend le nombre pris.
        static int PrendreFondations(PlanetFactory f, Player moi, int voulu, bool planete)
        {
            int pris = 0;
            if (planete && f.transport != null)
                for (int i = 1; i < f.transport.stationCursor && pris < voulu; i++)
                {
                    StationComponent s = f.transport.stationPool[i];
                    if (s == null || s.id != i || s.storage == null) continue;
                    for (int k = 0; k < s.storage.Length && pris < voulu; k++)
                    {
                        if (s.storage[k].itemId != Fondation || s.storage[k].count <= 0) continue;
                        int id = Fondation, nb = Math.Min(voulu - pris, s.storage[k].count), inc;
                        s.TakeItem(ref id, ref nb, out inc);
                        if (id == Fondation) pris += nb;
                    }
                }
            if (planete && f.factoryStorage != null)
                for (int i = 1; i < f.factoryStorage.storageCursor && pris < voulu; i++)
                {
                    StorageComponent c = f.factoryStorage.storagePool[i];
                    if (c == null || c.id != i) continue;
                    int inc;
                    pris += c.TakeItem(Fondation, voulu - pris, out inc);
                }
            if (pris < voulu)
            {
                int id = Fondation, nb = Math.Min(voulu - pris, moi.package.GetItemCount(Fondation)), inc;
                if (nb > 0) { moi.package.TakeTailItems(ref id, ref nb, out inc, false); pris += nb; }
            }
            return pris;
        }
    }
}
