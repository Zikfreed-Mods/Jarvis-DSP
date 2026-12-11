// Jarvis Cortex : /blocs — peindre les blocs de production (Zikfreed, 9/12, Craft : « je perds énormément de temps à trouver
// la base des bâtiments et la tour des fondations »). Rouge = chaque bloc qui fabrique ; jaune = les machines qui font les fondations.
// Un bloc = ce qui est relié par tapis, trieurs, séparateurs… en s'arrêtant aux tours (stations) : chaque tour borde ses blocs.
// Le rectangle (latitude × longitude) englobe les machines du bloc et les tours à moins de 30 m d'elles, avec une marge ;
// les longs tapis ne l'agrandissent pas. Repeint seulement les fondations déjà posées : gratuit. Le reste de la planète est intact.
// voir=1 : la liste des blocs, rien n'est peint (lecture seule). Sinon : annonce puis « oui ». Fil principal seulement.
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace JarvisDSP
{
    static partial class Exploiter
    {
        const float MargeBloc = 4f, MargeFondations = 5f, TourDuBloc = 30f;

        class Bloc
        {
            public List<int> Machines = new List<int>();
            public List<int> Tours = new List<int>();
            public float LatMin = 90, LatMax = -90, LonMin = 0, LonMax = 0; // longitudes relatives à LonRef
            public float LonRef;
            public List<int> Coffres = new List<int>();
            public HashSet<int> ToursLiees = new HashSet<int>(); // tours reliées au bloc par un tapis ou un trieur
            public int Fusionnes; // bus : blocs voisins rattachés
            public bool Fondations, Bus; // Bus : au moins la moitié des machines fabriquent des bâtiments (le « bus » des bâtiments)
        }

        static int Racine(int[] u, int i) { while (u[i] != i) { u[i] = u[u[i]]; i = u[i]; } return i; }

        static bool Fabrique(EntityData e) { return e.assemblerId > 0 || e.labId > 0 || e.fractionatorId > 0; }

        static bool Tour(PlanetFactory f, EntityData e)
        {
            int s = e.stationId;
            return s > 0 && f.transport != null && s < f.transport.stationCursor && f.transport.stationPool[s] != null && !f.transport.stationPool[s].isVeinCollector;
        }

        static bool FaitDesFondations(PlanetFactory f, EntityData e)
        {
            if (e.assemblerId <= 0) return false;
            int r = f.factorySystem.assemblerPool[e.assemblerId].recipeId;
            RecipeProto rp = r > 0 ? LDB.recipes.Select(r) : null;
            return rp != null && rp.Results != null && rp.Results.Contains(Fondation);
        }

        // Une machine qui fabrique un bâtiment (objet qu'on pose : CanBuild), pas une pièce ni une matrice.
        static bool FaitDesBatiments(PlanetFactory f, EntityData e)
        {
            if (e.assemblerId <= 0) return false;
            int r = f.factorySystem.assemblerPool[e.assemblerId].recipeId;
            RecipeProto rp = r > 0 ? LDB.recipes.Select(r) : null;
            if (rp == null || rp.Results == null || rp.Results.Length == 0) return false;
            ItemProto it = LDB.items.Select(rp.Results[0]);
            return it != null && it.CanBuild;
        }

        static void LatLon(Vector3 v, out float lat, out float lon)
        {
            // La conversion du jeu (comme Chantier.Position) : nord et est positifs, à la minute d'arc près (6 cm à 200 m).
            int latd, latf, logd, logf;
            bool nord, sud, ouest, est;
            Maths.GetLatitudeLongitude(v, out latd, out latf, out logd, out logf, out nord, out sud, out ouest, out est);
            lat = (latd + latf / 60f) * (sud ? -1 : 1);
            lon = (logd + logf / 60f) * (ouest ? -1 : 1);
        }

        static float Ecart(float lon, float reference) { float d = lon - reference; while (d > 180) d -= 360; while (d < -180) d += 360; return d; }

        static int[] dernierU; static bool[] dernierTour; static List<int[]> dernierLiens; // du dernier TrouverBlocs (pour EtendreBus)

        static List<Bloc> TrouverBlocs(PlanetFactory f)
        {
            int n = f.entityCursor;
            int[] u = new int[n];
            for (int i = 0; i < n; i++) u[i] = i;
            bool[] tour = new bool[n];
            for (int i = 1; i < n; i++) if (f.entityPool[i].id == i && Tour(f, f.entityPool[i])) tour[i] = true;
            // Unir tout ce qui est relié, sauf à travers une tour ; noter les tours touchées (par tapis ou trieur).
            List<int[]> liensTours = new List<int[]>();
            for (int i = 1; i < n; i++)
            {
                if (f.entityPool[i].id != i || tour[i]) continue;
                for (int s = 0; s < 16; s++)
                {
                    bool sortie; int autre, autreSlot;
                    f.ReadObjectConn(i, s, out sortie, out autre, out autreSlot);
                    if (autre <= 0 || autre >= n || f.entityPool[autre].id != autre) continue;
                    if (tour[autre]) { liensTours.Add(new[] { i, autre }); continue; }
                    int a = Racine(u, i), b = Racine(u, autre);
                    if (a != b) u[a] = b;
                }
            }
            Dictionary<int, Bloc> parRacine = new Dictionary<int, Bloc>();
            for (int i = 1; i < n; i++)
            {
                if (f.entityPool[i].id != i || tour[i] || !Fabrique(f.entityPool[i])) continue;
                int r = Racine(u, i);
                Bloc bl;
                if (!parRacine.TryGetValue(r, out bl)) parRacine[r] = bl = new Bloc();
                bl.Machines.Add(i);
            }
            // Les coffres reliés au bloc en font partie (Zikfreed, 9/12 : les coffres pleins de fondations, à côté de la tour).
            for (int i = 1; i < n; i++)
            {
                if (f.entityPool[i].id != i || tour[i] || f.entityPool[i].storageId <= 0) continue;
                Bloc bl;
                if (parRacine.TryGetValue(Racine(u, i), out bl)) bl.Coffres.Add(i);
            }
            foreach (int[] l in liensTours)
            {
                Bloc bl;
                if (parRacine.TryGetValue(Racine(u, l[0]), out bl)) bl.ToursLiees.Add(l[1]);
            }
            List<Bloc> blocs = parRacine.Values.ToList();
            // Les tours à moins de 30 m d'une machine du bloc en font partie (le rectangle les englobe).
            float t2 = TourDuBloc * TourDuBloc;
            for (int i = 1; i < n; i++)
            {
                if (!tour[i]) continue;
                Vector3 pt = f.entityPool[i].pos;
                foreach (Bloc bl in blocs)
                    if (bl.Machines.Any(m => (f.entityPool[m].pos - pt).sqrMagnitude < t2)) bl.Tours.Add(i);
            }
            foreach (Bloc bl in blocs) Bornes(f, bl);
            dernierU = u; dernierTour = tour; dernierLiens = liensTours;
            return blocs.OrderByDescending(b => b.Machines.Count).ToList();
        }

        // Le rectangle du bloc : machines, tours proches et coffres.
        static void Bornes(PlanetFactory f, Bloc bl)
        {
            float lat0, lon0;
            LatLon(f.entityPool[bl.Machines[0]].pos, out lat0, out lon0);
            bl.LonRef = lon0;
            bl.LatMin = 90; bl.LatMax = -90; bl.LonMin = 360; bl.LonMax = -360;
            HashSet<int> tours = new HashSet<int>(bl.Tours);
            float R = f.planet.realRadius;
            foreach (int id in bl.Machines.Concat(bl.Tours).Concat(bl.Coffres))
            {
                float la, lo;
                LatLon(f.entityPool[id].pos, out la, out lo);
                lo = Ecart(lo, lon0);
                // Une tour compte avec sa largeur (le rectangle coupait les tours du bord en deux, essai du 9/12).
                float m = 0;
                if (tours.Contains(id)) { ItemProto it = LDB.items.Select(f.entityPool[id].protoId); if (it != null) m = Chantier.Rayon(it.prefabDesc); }
                float dLa = m / R * Mathf.Rad2Deg, dLo = dLa / Mathf.Max(0.05f, Mathf.Cos(la * Mathf.Deg2Rad));
                bl.LatMin = Mathf.Min(bl.LatMin, la - dLa); bl.LatMax = Mathf.Max(bl.LatMax, la + dLa);
                bl.LonMin = Mathf.Min(bl.LonMin, lo - dLo); bl.LonMax = Mathf.Max(bl.LonMax, lo + dLo);
            }
        }

        // Le bus des bâtiments s'étend à ce qui le sert (Zikfreed, 9/12 : « ça fait partie du bus, puisque ça le dessert ») :
        // ses tours (reliées par tapis, ou à 30 m d'une machine), et les PETITS groupes reliés à ces tours (au plus 60 éléments,
        // 20 m d'étendue, 3 machines : distributeur logistique + entrepôt + trieur + tapis, sur Craft). Une tour touchée par un
        // petit groupe entre aussi si elle est à 45 m du bus. Trois tours de plus au plus : pas d'effet boule de neige (essai
        // précédent : le bus avalait 213 blocs de proche en proche).
        static int EtendreBus(PlanetFactory f, Bloc bus)
        {
            int racineBus = Racine(dernierU, bus.Machines[0]);
            Dictionary<int, List<int>> parRacine = new Dictionary<int, List<int>>();
            for (int i = 1; i < f.entityCursor; i++)
            {
                if (f.entityPool[i].id != i || dernierTour[i]) continue;
                int r = Racine(dernierU, i);
                List<int> l;
                if (!parRacine.TryGetValue(r, out l)) parRacine[r] = l = new List<int>();
                l.Add(i);
            }
            Dictionary<int, HashSet<int>> groupesDeTour = new Dictionary<int, HashSet<int>>(), toursDeGroupe = new Dictionary<int, HashSet<int>>();
            foreach (int[] l in dernierLiens)
            {
                int r = Racine(dernierU, l[0]);
                HashSet<int> h;
                if (!groupesDeTour.TryGetValue(l[1], out h)) groupesDeTour[l[1]] = h = new HashSet<int>();
                h.Add(r);
                if (!toursDeGroupe.TryGetValue(r, out h)) toursDeGroupe[r] = h = new HashSet<int>();
                h.Add(l[1]);
            }
            // Les tours du bus : à 35 m au plus d'une machine ou d'un entrepôt du bus, reliées ou non (une tour reliée par un long
            // tapis agrandissait le bus jusqu'à 25° N, sur des fonderies ; la paire de tours planétaires de l'ouest restait dehors : 9/12).
            List<Vector3> coeur = bus.Machines.Concat(bus.Coffres).Select(id => f.entityPool[id].pos).ToList();
            HashSet<int> tours = new HashSet<int>();
            for (int t = 1; t < f.entityCursor; t++)
                if (dernierTour[t] && coeur.Any(q => (q - f.entityPool[t].pos).sqrMagnitude < 35f * 35f)) tours.Add(t);
            HashSet<int> pris = new HashSet<int> { racineBus };
            int ajoutes = 0;
            for (int tour = 0; tour < 3; tour++)
            {
                List<int> nouvellesTours = new List<int>();
                foreach (int t in tours.ToList())
                {
                    HashSet<int> gs;
                    if (!groupesDeTour.TryGetValue(t, out gs)) continue;
                    foreach (int r in gs)
                    {
                        if (pris.Contains(r)) continue;
                        List<int> g = parRacine[r];
                        if (g.Count > 60 || g.Count(id => Fabrique(f.entityPool[id])) > 3) continue;
                        float la1 = 90, la2 = -90, lo1 = 360, lo2 = -360, la, lo;
                        foreach (int id in g) { LatLon(f.entityPool[id].pos, out la, out lo); lo = Ecart(lo, bus.LonRef); la1 = Mathf.Min(la1, la); la2 = Mathf.Max(la2, la); lo1 = Mathf.Min(lo1, lo); lo2 = Mathf.Max(lo2, lo); }
                        float metres = Mathf.Deg2Rad * f.planet.realRadius;
                        if ((la2 - la1) * metres > 20f || (lo2 - lo1) * metres * Mathf.Cos(la1 * Mathf.Deg2Rad) > 20f) continue;
                        pris.Add(r);
                        ajoutes++;
                        bus.Coffres.AddRange(g); // au rectangle (ce ne sont pas des machines)
                        HashSet<int> ts;
                        if (toursDeGroupe.TryGetValue(r, out ts))
                            foreach (int t2 in ts)
                                if (!tours.Contains(t2) && g.Any(id => (f.entityPool[id].pos - f.entityPool[t2].pos).sqrMagnitude < 45f * 45f)) nouvellesTours.Add(t2);
                    }
                }
                if (nouvellesTours.Count == 0) break;
                foreach (int t in nouvellesTours) tours.Add(t);
            }
            bus.Tours = tours.ToList();
            Bornes(f, bus);
            return ajoutes;
        }

        // Les cases de fondation (déjà posées) dans un rectangle latitude × longitude, marge en mètres.
        static void CasesDuRectangle(PlanetData p, PlatformSystem plat, float latMin, float latMax, float lonRef, float lonMin, float lonMax, float marge, int couleur, Dictionary<int, int> peint)
        {
            float R = p.realRadius, pas = 0.5f * Case(p);
            float dLat = marge / R * Mathf.Rad2Deg, pasLat = pas / R * Mathf.Rad2Deg;
            for (float la = Mathf.Max(-89.5f, latMin - dLat); la <= Mathf.Min(89.5f, latMax + dLat); la += pasLat)
            {
                float c = Mathf.Max(0.05f, Mathf.Cos(la * Mathf.Deg2Rad));
                float dLon = dLat / c, pasLon = pasLat / c;
                for (float lo = lonMin - dLon; lo <= lonMax + dLon; lo += pasLon)
                {
                    int idx = plat.GetReformIndexForPosition(Maths.GetPosByLatitudeAndLongitude(la, lonRef + lo, R));
                    if (idx < 0 || plat.GetReformType(idx) <= 0) continue;
                    peint[idx] = couleur; // le jaune passe après le rouge : il l'emporte
                }
            }
        }

        static string NomBloc(PlanetFactory f, Bloc bl)
        {
            Dictionary<string, int> l = new Dictionary<string, int>();
            foreach (int m in bl.Machines)
            {
                EntityData e = f.entityPool[m];
                string nom = null;
                if (e.assemblerId > 0)
                {
                    int r = f.factorySystem.assemblerPool[e.assemblerId].recipeId;
                    RecipeProto rp = r > 0 ? LDB.recipes.Select(r) : null;
                    if (rp != null && rp.Results != null && rp.Results.Length > 0) nom = NomObjet(rp.Results[0]);
                }
                else if (e.labId > 0) nom = "labo";
                else nom = "fractionneur";
                if (nom == null) continue;
                int k; l.TryGetValue(nom, out k); l[nom] = k + 1;
            }
            return string.Join(", ", l.OrderByDescending(x => x.Value).Take(4).Select(x => x.Value + "× " + x.Key).ToArray()) + (l.Count > 4 ? " (" + l.Count + " produits)" : "");
        }


        // Lecture seule (pour Claude) : /blocs?zone=latMin,latMax,lonMin,lonMax — chaque groupe relié (sans passer par une tour)
        // qui a un bâtiment dans la zone : ses objets et son étendue. Les tours sont listées à part.
        static string ZoneBlocs(PlanetFactory f, string zone)
        {
            string[] z = zone.Split(';');
            System.Globalization.CultureInfo inv = System.Globalization.CultureInfo.InvariantCulture;
            float la1 = float.Parse(z[0], inv), la2 = float.Parse(z[1], inv), lo1 = float.Parse(z[2], inv), lo2 = float.Parse(z[3], inv);
            int n = f.entityCursor;
            int[] u = new int[n];
            for (int i = 0; i < n; i++) u[i] = i;
            bool[] tour = new bool[n];
            for (int i = 1; i < n; i++) if (f.entityPool[i].id == i && Tour(f, f.entityPool[i])) tour[i] = true;
            for (int i = 1; i < n; i++)
            {
                if (f.entityPool[i].id != i || tour[i]) continue;
                for (int s = 0; s < 16; s++)
                {
                    bool sortie; int autre, autreSlot;
                    f.ReadObjectConn(i, s, out sortie, out autre, out autreSlot);
                    if (autre <= 0 || autre >= n || tour[autre] || f.entityPool[autre].id != autre) continue;
                    int a = Racine(u, i), b = Racine(u, autre);
                    if (a != b) u[a] = b;
                }
            }
            Dictionary<int, List<int>> groupes = new Dictionary<int, List<int>>();
            for (int i = 1; i < n; i++)
            {
                if (f.entityPool[i].id != i) continue;
                int r = tour[i] ? -i : Racine(u, i);
                List<int> l;
                if (!groupes.TryGetValue(r, out l)) groupes[r] = l = new List<int>();
                l.Add(i);
            }
            System.Text.StringBuilder b2 = new System.Text.StringBuilder("ZONE " + zone + "\n");
            foreach (var g in groupes)
            {
                bool dedans = false;
                float a1 = 90, a2 = -90, o1 = 360, o2 = -360;
                foreach (int id in g.Value)
                {
                    float la, lo;
                    LatLon(f.entityPool[id].pos, out la, out lo);
                    if (la >= la1 && la <= la2 && lo >= lo1 && lo <= lo2) dedans = true;
                    a1 = Mathf.Min(a1, la); a2 = Mathf.Max(a2, la); o1 = Mathf.Min(o1, lo); o2 = Mathf.Max(o2, lo);
                }
                if (!dedans) continue;
                Dictionary<string, int> c = new Dictionary<string, int>();
                foreach (int id in g.Value) { string nom = NomObjet(f.entityPool[id].protoId); int k; c.TryGetValue(nom, out k); c[nom] = k + 1; }
                b2.Append(g.Key < 0 ? "TOUR " : "GROUPE ").Append(g.Value.Count).Append(" : lat ").Append(N(a1)).Append(" à ").Append(N(a2)).Append(", lon ").Append(N(o1)).Append(" à ").Append(N(o2)).Append(" : ")
                  .Append(string.Join(", ", c.OrderByDescending(x => x.Value).Take(6).Select(x => x.Value + "× " + x.Key).ToArray())).Append('\n');
            }
            return b2.ToString();
        }

        // /blocs (Cortex). ÉCRIT dans la partie (couleur des fondations) : seulement sur le « oui » du joueur.
        internal static string Blocs(Dictionary<string, string> a)
        {
            if (!JarvisDSP.JarvisApi.EnPartie()) return "Aucune partie en cours.";
            PlanetData p = GameMain.localPlanet;
            Player moi = GameMain.mainPlayer;
            if (p == null || p.factory == null || moi == null) return "Pas sur une planète.";
            PlanetFactory f = p.factory;
            PlatformSystem plat = f.platformSystem;
            plat.EnsureReformData();
            if (ArgB(a, "zone") != "") return ZoneBlocs(f, ArgB(a, "zone"));
            List<Bloc> blocs = TrouverBlocs(f);
            int rouge = CouleurNommee(ArgB(a, "rouge"), CouleurProche(0f)), jaune = CouleurNommee(ArgB(a, "jaune"), CouleurProche(1f / 6f));
            // Un bloc = UNE couleur (Zikfreed, 9/12 : « tout le bus de la même couleur », pour le voir en volant vite autour
            // de la planète). Jaune = un bloc fait surtout pour les fondations (au moins la moitié de ses machines) ; sinon rouge,
            // même si le bus contient un assembleur de fondations. Les rouges d'abord : un bloc jaune qui chevauche l'emporte.
            Dictionary<int, int> peint = new Dictionary<int, int>();
            int machinesF = 0;
            foreach (Bloc bl in blocs)
            {
                int nf = bl.Machines.Count(m => FaitDesFondations(f, f.entityPool[m]));
                machinesF += nf;
                bl.Fondations = nf > 0 && nf * 2 >= bl.Machines.Count;
                int nb = bl.Machines.Count(m => FaitDesBatiments(f, f.entityPool[m]));
                bl.Bus = !bl.Fondations && nb > 0 && nb * 2 >= bl.Machines.Count;
            }
            // Chaque bus des bâtiments prend les blocs qui le servent ; les blocs rattachés sortent de la liste.
            HashSet<Bloc> pris = new HashSet<Bloc>();
            foreach (Bloc bus in blocs.Where(x => x.Bus).ToList())
                bus.Fusionnes = EtendreBus(f, bus);
            blocs = blocs.Where(x => !pris.Contains(x)).OrderByDescending(x => x.Bus || x.Fondations).ThenByDescending(x => x.Machines.Count).ToList();
            // Par défaut, seulement le bus des bâtiments (rouge) et les fondations (jaune) : 261 blocs sur Craft, tout en rouge
            // noierait le bus (essai du 9/12). tous=1 : tous les blocs qui fabriquent.
            bool tous = ArgB(a, "tous") == "1";
            List<Bloc> choisis = blocs.Where(x => tous || x.Bus || x.Fondations).ToList();
            foreach (Bloc bl in choisis.Where(x => !x.Fondations).Concat(choisis.Where(x => x.Fondations)))
                CasesDuRectangle(p, plat, bl.LatMin, bl.LatMax, bl.LonRef, bl.LonMin, bl.LonMax, MargeBloc, bl.Fondations ? jaune : rouge, peint);
            List<int> aPeindre = peint.Where(x => plat.GetReformColor(x.Key) != x.Value).Select(x => x.Key).ToList();
            float latJ, lonJ;
            LatLon(moi.position, out latJ, out lonJ);
            System.Text.StringBuilder b = new System.Text.StringBuilder();
            b.Append("BLOCS DE PRODUCTION ").Append(p.displayName).Append(" : ").Append(blocs.Count).Append(" (rouge = couleur ").Append(rouge)
             .Append(", jaune = couleur ").Append(jaune).Append(") ; ").Append(machinesF).Append(" machines font des fondations ; ")
             .Append(N(peint.Count)).Append(" cases de fondation dans les rectangles, ").Append(N(aPeindre.Count)).Append(" à repeindre (gratuit)\n");
            int k = 0;
            foreach (Bloc bl in blocs)
            {
                int maxi; if (!int.TryParse(ArgB(a, "max"), out maxi)) maxi = 40;
                if (++k > maxi) { b.Append("(+").Append(blocs.Count - maxi).Append(" autres)\n"); break; }
                float R = p.realRadius, cLat = (bl.LatMin + bl.LatMax) / 2, cLon = bl.LonRef + (bl.LonMin + bl.LonMax) / 2;
                float haut = (bl.LatMax - bl.LatMin) * Mathf.Deg2Rad * R, large = (bl.LonMax - bl.LonMin) * Mathf.Deg2Rad * R * Mathf.Cos(cLat * Mathf.Deg2Rad);
                bool ici = latJ >= bl.LatMin - 1 && latJ <= bl.LatMax + 1 && Ecart(lonJ, bl.LonRef) >= bl.LonMin - 1 && Ecart(lonJ, bl.LonRef) <= bl.LonMax + 1;
                b.Append("- ").Append(Chantier.Position(Maths.GetPosByLatitudeAndLongitude(cLat, cLon, R))).Append(" : ").Append(N(large)).Append(" × ").Append(N(haut))
                 .Append(" m (lat ").Append(N(bl.LatMin)).Append(" à ").Append(N(bl.LatMax)).Append(", lon ").Append(N(bl.LonRef + bl.LonMin)).Append(" à ").Append(N(bl.LonRef + bl.LonMax)).Append("), ").Append(bl.Fusionnes > 0 ? bl.Fusionnes + " petits groupes rattachés (distributeurs…), " : "").Append(bl.Coffres.Count > 0 ? bl.Coffres.Count + " coffres, " : "").Append(bl.Machines.Count(m => FaitDesBatiments(f, f.entityPool[m]))).Append(" font des bâtiments, ").Append(bl.Machines.Count).Append(" machines, ").Append(bl.Tours.Count).Append(" tours")
                 .Append(bl.Fondations ? ", FONDATIONS" : bl.Bus ? ", BUS DES BÂTIMENTS" : "").Append(ici ? ", ICARUS DEDANS" : "").Append(" : ").Append(NomBloc(f, bl)).Append('\n');
            }
            if (ArgB(a, "voir") == "1") return b.ToString();
            if (aPeindre.Count == 0) return b.Append(T("Les blocs sont déjà peints.")).ToString();
            JarvisDSP.JarvisApi.Proposer(delegate
            {
                if (GameMain.localPlanet != p || p.factory == null) return T("Tu as quitté la planète. Rien n'est peint.");
                foreach (int idx in aPeindre) if (plat.GetReformType(idx) > 0) plat.SetReformColor(idx, peint[idx]);
                return T("Blocs peints : la production en rouge, les fondations en jaune.");
            }, null);
            return b.Append(T("{0} blocs de production, dont {1} pour les fondations. Je les peins en rouge, les fondations en jaune ?", choisis.Count, choisis.Count(x => x.Fondations))).ToString();
        }
    }
}
