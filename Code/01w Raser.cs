// « Rase la planète » (/raser) : démonte tout ce qui est construit sur la planète où l'on est, sauf les stations logistiques.
// Demande de Zikfreed (9/12), première étape de la ferme à éoliennes (Resource 1 IV).
// ÉCRIT dans la partie : seulement sur ordre du joueur, après DEUX « oui » (10/12). Même geste que le démontage du joueur
// (PlayerAction_Build.DoDismantleObject) : chaque bâtiment et son contenu vont dans l'inventaire du mécha ; ce qui
// ne rentre pas va dans des entrepôts posés à côté ; il s'arrête quand ils sont pleins (10/12). Les fantômes sont retirés aussi. Fil principal seulement.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace JarvisDSP
{
    static partial class Rapport
    {
        // Ce qui sera démonté : bâtiments (id > 0) sauf les stations, puis fantômes (id < 0).
        static List<int> ARaser(PlanetFactory f, out int stations, out int fantomes)
        {
            List<int> l = new List<int>();
            stations = 0; fantomes = 0;
            for (int i = 1; i < f.entityCursor; i++)
            {
                if (f.entityPool[i].id != i) continue;
                // JAMAIS le pod de départ (sous lequel le mécha apparaît), quels que soient les ordres (Zikfreed, 9/12) : certains
                // modes multijoueurs ne marchent plus sans lui, et des succès Steam en dépendent. Il se démonte à la main seulement.
                // Reconnu comme tout bâtiment que le joueur ne peut pas poser lui-même (pas d'objet constructible).
                ItemProto it = LDB.items.Select(f.entityPool[i].protoId);
                if (it == null || !it.CanBuild) continue;
                // Garder les stations logistiques ; les mines avancées ont aussi une « station » (isVeinCollector) : on les démonte.
                int s = f.entityPool[i].stationId;
                if (s > 0 && f.transport != null && s < f.transport.stationCursor && f.transport.stationPool[s] != null
                    && !f.transport.stationPool[s].isVeinCollector) { stations++; continue; }
                // Garder les entrepôts qui contiennent quelque chose (Zikfreed, 10/12) : dont ceux que « raser » vient de remplir.
                int st = f.entityPool[i].storageId;
                if (st > 0 && f.factoryStorage != null && st < f.factoryStorage.storageCursor && f.factoryStorage.storagePool[st] != null && !f.factoryStorage.storagePool[st].isEmpty) { stations++; continue; }
                // Pareil pour les réservoirs pleins (Zikfreed, 10/12 : ne pas toucher aux stocks de la planète, ni entrepôts ni réservoirs).
                int tk = f.entityPool[i].tankId;
                if (tk > 0 && f.factoryStorage != null && tk < f.factoryStorage.tankCursor && f.factoryStorage.tankPool[tk].fluidCount > 0) { stations++; continue; }
                // Jamais sous un entrepôt ou un réservoir plein, gardé (essai du 10/12 : des entrepôts flottaient).
                if ((st > 0 || tk > 0) && PleinDessus(f, i)) { stations++; continue; }
                l.Add(i);
            }
            for (int i = 1; i < f.prebuildCursor; i++)
                if (f.prebuildPool[i].id == i) { l.Add(-i); fantomes++; }
            return l;
        }

        // Ordre du démontage (Zikfreed, 10/12) : d'abord ce qui prend de la place sans rien contenir (tapis, trieurs, panneaux
        // solaires, foreuses, fantômes), puis l'industrie, puis ce qui contient quelque chose, et le courant et la défense en
        // dernier (on les déplace en dernier). Dans chaque temps, par sorte de bâtiment : les entrepôts se remplissent d'une sorte à la fois.
        static int Temps(PlanetFactory f, int id)
        {
            if (id < 0) return 0;
            EntityData e = f.entityPool[id];
            if (e.powerNodeId > 0 || e.powerAccId > 0 || e.powerExcId > 0 || e.turretId > 0 || e.fieldGenId > 0 || e.battleBaseId > 0 || e.beaconId > 0) return 3;
            if (e.powerGenId > 0 && !f.powerSystem.genPool[e.powerGenId].photovoltaic) return 3;
            if (e.beltId > 0 || e.inserterId > 0 || e.splitterId > 0 || e.monitorId > 0 || e.pilerId > 0 || e.minerId > 0 || e.spraycoaterId > 0 || e.powerGenId > 0) return 0;
            if (e.storageId > 0 || e.tankId > 0) return 2;
            return 1;
        }

        static void Trier(PlanetFactory f, List<int> l)
        {
            Dictionary<int, long> cle = new Dictionary<int, long>();
            foreach (int id in l)
            {
                int proto = id > 0 ? f.entityPool[id].protoId : f.prebuildPool[-id].protoId;
                cle[id] = ((long)Temps(f, id) << 40) | ((long)proto << 24) | (long)(id & 0xFFFFFF);
            }
            l.Sort((a, b) => cle[a].CompareTo(cle[b]));
        }

        // Étape 1 : compter et demander.
        internal static string Raser(bool evacuer)
        {
            PlanetData p = GameMain.localPlanet;
            Player j = GameMain.mainPlayer;
            if (p == null || p.factory == null || j == null || j.sailing)
                return T("Pose-toi sur la planète d'abord.");
            int stations, fantomes;
            List<int> l = ARaser(p.factory, out stations, out fantomes);
            if (l.Count == 0 && !evacuer) return T("Rien à démonter sur {0}.", p.displayName);
            // Zikfreed (10/12) : pas de 2e passe d'évacuation tant que les stations temporaires posées ne sont pas vidées au moins de moitié.
            int plein = evacuer && l.Count == 0 ? RemplissageTemporaires(p) : -1;
            if (plein > 50) return T("Tes stations temporaires sont encore pleines à {0} % : attends que les vaisseaux les vident avant de relancer.", plein);
            propositionPour = GameMain.data;
            propositionFin = DateTime.Now.AddSeconds(40);
            proposition = delegate { return RaserConfirmer(p, evacuer); };
            if (evacuer)
                return T("{0} : {1} bâtiments à démonter, dont {2} fantômes ; {3} stations, entrepôts et réservoirs non vides gardés.", p.displayName, N(l.Count - fantomes), N(fantomes), stations)
                     + " " + T("Puis j'évacue : les ressources rangées sur la planète partent dans des stations temporaires, les demandées d'abord. J'évacue ?");
            return T("{0} : {1} bâtiments à démonter, dont {2} fantômes ; {3} stations, entrepôts et réservoirs non vides gardés.", p.displayName, N(l.Count - fantomes), N(fantomes), stations)
                 + " " + T("Tout va dans ton inventaire ; ce qui ne rentre pas va dans des entrepôts à côté de toi. Je rase ?");
        }

        // Étape 2 : premier « oui » -> seconde question (deux « oui » exigés, Zikfreed 10/12 : éviter un désastre sur une grosse planète).
        static string RaserConfirmer(PlanetData p, bool evacuer)
        {
            Player j = GameMain.mainPlayer;
            if (GameMain.localPlanet != p || p.factory == null || j == null || j.sailing) return T("Tu as quitté la planète. Rien n'est démonté.");
            propositionPour = GameMain.data;
            propositionFin = DateTime.Now.AddSeconds(40);
            proposition = delegate { Dictionary<int, int> sac = Inventaire(GameMain.mainPlayer); dernierBilan = RaserMaintenant(p, sac); if (evacuer) { try { dernierBilan += " " + Evacuer(p, GameMain.mainPlayer, sac); } catch (Exception e) { UnityEngine.Debug.LogError("Jarvis, évacuer : " + e); } } Historique.Commande("jarvis", "/raser (bilan)", dernierBilan); return dernierBilan; };
            return T("Sûr ? Tout sera démonté sur {0}, sauf les stations logistiques et le pod de départ. Pas de retour en arrière. Je rase vraiment ?", p.displayName);
        }

        // Étape 3 : après le second « oui ».
        // Le démontage gèle le jeu plusieurs secondes : la réponse HTTP peut se perdre. /raser?etat=1 relit le dernier bilan.
        static string dernierBilan;

        internal static string RaserBilan()
        {
            string r = dernierBilan ?? T("Pas encore de démontage depuis le lancement du jeu.");
            PlanetData p = GameMain.localPlanet;
            if (p == null || p.factory == null) return r;
            // Objets au sol sur cette planète, par sorte.
            TrashContainer c = GameMain.data.trashSystem.container;
            Dictionary<int, long> sol = new Dictionary<int, long>();
            long total = 0;
            for (int i = 0; i < c.trashCursor; i++)
            {
                TrashObject x = c.trashObjPool[i];
                if (x.item <= 0 || x.count <= 0) continue;
                TrashData d = c.trashDataPool[i];
                if (d.nearPlanetId != p.id && d.landPlanetId != p.id) continue;
                long n; sol.TryGetValue(x.item, out n); sol[x.item] = n + x.count; total += x.count;
            }
            r += "\n" + T("Au sol sur {0} : {1} objets, {2} sortes.", p.displayName, N(total), sol.Count);
            List<KeyValuePair<int, long>> l = new List<KeyValuePair<int, long>>(sol);
            l.Sort((a, b) => b.Value.CompareTo(a.Value));
            for (int i = 0; i < l.Count && i < 8; i++)
            {
                ItemProto it = LDB.items.Select(l[i].Key);
                r += "\n  - " + (it == null ? l[i].Key.ToString() : it.name) + " : " + N(l[i].Value);
            }
            // Entrepôts de la planète : combien, cases libres.
            int ent = 0, libres = 0, cases = 0;
            PlanetFactory f = p.factory;
            for (int e = 1; e < f.entityCursor; e++)
            {
                if (f.entityPool[e].id != e || f.entityPool[e].storageId <= 0) continue;
                int pr = f.entityPool[e].protoId;
                if (pr != Entrepot && pr != EntrepotMk1) continue;
                StorageComponent s = f.factoryStorage.storagePool[f.entityPool[e].storageId];
                if (s == null) continue;
                ent++; cases += s.size;
                for (int g = 0; g < s.size; g++) if (s.grids[g].itemId == 0) libres++;
            }
            r += "\n" + T("Entrepôts sur {0} : {1}, {2} cases libres sur {3}.", p.displayName, ent, N(libres), N(cases));
            return r;
        }
        static string RaserMaintenant(PlanetData p, Dictionary<int, int> sac)
        {
            Player j = GameMain.mainPlayer;
            if (GameMain.localPlanet != p || p.factory == null || j.sailing) return T("Tu as quitté la planète. Rien n'est démonté.");
            PlayerAction_Build b = j.controller.actionBuild;
            int stations, fantomes;
            List<int> l = ARaser(p.factory, out stations, out fantomes);
            Trier(p.factory, l);
            // Ce qui ne rentre pas dans l'inventaire, le jeu le jette au sol (déchets) : on note les déchets d'avant.
            TrashContainer dechets = GameMain.data.trashSystem.container;
            HashSet<int> avant = new HashSet<int>();
            for (int i = 0; i < dechets.trashCursor; i++) if (dechets.trashObjPool[i].item > 0) avant.Add(i);
            int faits = 0;
            Compteur compte = new Compteur(dechets, avant);
            bool plein = false;
            foreach (int id in l)
            {
                // Un bâtiment peut avoir disparu avec un autre (ex. : tapis d'un trieur) : on vérifie avant.
                if (id > 0 ? p.factory.entityPool[id].id != id : p.factory.prebuildPool[-id].id != -id) continue;
                // Un réservoir lâche tout son fluide d'un coup (jusqu'à 10 000, des centaines de cases) : compté AVANT de le démonter.
                int tank = id > 0 ? p.factory.entityPool[id].tankId : 0;
                if (tank > 0 && p.factory.factoryStorage.tankPool[tank].fluidCount > 0
                    && compte.Manque(j, p.factory.factoryStorage.tankPool[tank].fluidId, p.factory.factoryStorage.tankPool[tank].fluidCount)) { plein = true; break; }
                bool ok = false;
                try { ok = b.DoDismantleObject(id); } catch (Exception) { ok = false; }
                if (ok) faits++;
                // Zikfreed (10/12) : ne démonter que ce qui rentre dans l'inventaire et dans les entrepôts qu'il porte (MK I et MK II).
                // Vérifié après CHAQUE bâtiment (essai du 10/12 : tous les 20, vingt réservoirs d'un coup ont jeté 171 500 objets au sol).
                if (compte.Manque(j, 0, 0)) { plein = true; break; }
            }
            int reste = ARaser(p.factory, out stations, out fantomes).Count;
            string r = T("{0} bâtiments démontés sur {1}.", N(faits), p.displayName);
            if (plein) r += " " + T("Je m'arrête : plus de place dans ton inventaire ni dans tes entrepôts. {0} bâtiments restent.", N(reste));
            else if (reste > 0) r += " " + T("{0} n'ont pas pu l'être.", N(reste));
            // Zikfreed (9/12) : ce qui tombe au sol va dans des entrepôts posés à côté du mécha.
            try { r += RangerDechets(p, j, dechets, avant, sac); } catch (Exception e) { UnityEngine.Debug.LogError("Jarvis, rase : rangement des déchets : " + e); }
            return r;
        }

        const int Entrepot = 2102, EntrepotMk1 = 2101; // entrepôts MK II et MK I (Zikfreed, 10/12 : tous les types)
        const int Reservoir = 2106; // Zikfreed (10/12) : les fluides dans des réservoirs (10 000 par réservoir contre 1200 dans un MK II)

        static int CapaciteReservoir()
        {
            ItemProto it = LDB.items.Select(Reservoir);
            return it == null || it.prefabDesc == null || it.prefabDesc.fluidStorageCount <= 0 ? 10000 : it.prefabDesc.fluidStorageCount;
        }

        static bool Fluide(int objet) { ItemProto it = LDB.items.Select(objet); return it != null && it.IsFluid; }

        static int Cases(int entrepot)
        {
            ItemProto it = LDB.items.Select(entrepot);
            return it == null || it.prefabDesc == null ? 0 : it.prefabDesc.storageCol * it.prefabDesc.storageRow;
        }

        // Ce qui est tombé au sol depuis le début, regroupé par objet, lu au fur et à mesure (vérifié après chaque bâtiment :
        // relire tous les déchets à chaque fois serait trop lent). Les nouveaux déchets prennent une place libre ou la suite.
        class Compteur
        {
            readonly TrashContainer d;
            readonly List<int> libres = new List<int>();
            readonly Dictionary<int, long> tot = new Dictionary<int, long>();
            int curseur;

            public Compteur(TrashContainer d, HashSet<int> avant)
            {
                this.d = d; curseur = d.trashCursor;
                for (int i = 0; i < curseur; i++) if (!avant.Contains(i)) libres.Add(i);
            }

            bool Ajouter(int i)
            {
                TrashObject x = d.trashObjPool[i];
                if (x.item <= 0 || x.count <= 0) return false;
                long c; tot.TryGetValue(x.item, out c); tot[x.item] = c + x.count;
                return true;
            }

            void Lire()
            {
                for (int k = libres.Count - 1; k >= 0; k--)
                    if (Ajouter(libres[k])) { libres[k] = libres[libres.Count - 1]; libres.RemoveAt(libres.Count - 1); }
                for (; curseur < d.trashCursor; curseur++) if (!Ajouter(curseur)) libres.Add(curseur);
            }

            // Vrai si ce qui est tombé au sol (plus, à venir, n unités de l'objet) ne tient plus dans les entrepôts
            // disponibles (portés, ou tombés au sol eux aussi).
            public bool Manque(Player j, int objet, long n)
            {
                Lire();
                long mk2 = j.package.GetItemCount(Entrepot), mk1 = j.package.GetItemCount(EntrepotMk1), besoin = 0, c;
                if (tot.TryGetValue(Entrepot, out c)) mk2 += c;
                if (tot.TryGetValue(EntrepotMk1, out c)) mk1 += c;
                long reservoirs = j.package.GetItemCount(Reservoir), cap = CapaciteReservoir();
                if (tot.TryGetValue(Reservoir, out c)) reservoirs += c;
                Dictionary<int, long> q = new Dictionary<int, long>(tot);
                if (objet > 0 && n > 0) { q.TryGetValue(objet, out c); q[objet] = c + n; }
                foreach (KeyValuePair<int, long> o in q)
                {
                    long r = o.Value;
                    if (Fluide(o.Key) && reservoirs > 0)
                    {
                        long pris = Math.Min(reservoirs, (r + cap - 1) / cap);
                        reservoirs -= pris; r = Math.Max(0, r - pris * cap);
                    }
                    besoin += Piles(o.Key, r);
                }
                // Une marge d'un entrepôt : chaque objet entamé peut laisser une case à moitié pleine.
                return besoin + Cases(Entrepot) > mk2 * Cases(Entrepot) + mk1 * Cases(EntrepotMk1);
            }

            static long Piles(int objet, long q)
            {
                ItemProto it = LDB.items.Select(objet);
                int pile = it == null || it.StackSize <= 0 ? 1 : it.StackSize;
                return (q + pile - 1) / pile;
            }
        }

        // Les déchets apparus pendant le démontage passent dans des entrepôts, en colonnes aussi hautes que la recherche le permet
        // (Zikfreed, 10/12), à l'est du mécha : MK II d'abord, puis MK I. Rangés par sorte d'objet : un entrepôt = une sorte, autant
        // que possible. Payé : chaque entrepôt est pris dans l'inventaire, ou parmi les déchets eux-mêmes ; sinon le reste reste au sol.
        static string RangerDechets(PlanetData p, Player j, TrashContainer dechets, HashSet<int> avant, Dictionary<int, int> sac)
        {
            List<int[]> objets = new List<int[]>(); // objet, nombre, inc, n° du déchet
            for (int i = 0; i < dechets.trashCursor; i++)
            {
                TrashObject x = dechets.trashObjPool[i];
                if (x.item <= 0 || x.count <= 0 || avant.Contains(i)) continue;
                objets.Add(new[] { x.item, x.count, x.inc, i });
            }
            // Zikfreed (10/12) : l'inventaire ne garde que les bâtiments ; les ressources que le démontage y a mises sont rangées aussi
            // (n° de déchet -1 : ce qui ne trouve pas de place y retourne).
            if (sac != null)
                foreach (KeyValuePair<int, int> o in Inventaire(j))
                {
                    int a; sac.TryGetValue(o.Key, out a);
                    ItemProto it = LDB.items.Select(o.Key);
                    if (o.Value <= a || it == null || it.CanBuild) continue;
                    int inc;
                    int q = j.package.TakeItem(o.Key, o.Value - a, out inc);
                    if (q > 0) objets.Add(new[] { o.Key, q, inc, -1 });
                }
            if (objets.Count == 0) return "";
            // Les entrepôts tombés au sol servent de coffres : rangés EN DERNIER (essai du 10/12 : triés par numéro, ils partaient
            // dans les coffres au milieu de la liste, et il en manquait ensuite : 38 601 objets restés au sol).
            objets.Sort((a, b) => { int ea = a[0] == Entrepot || a[0] == EntrepotMk1 || a[0] == Reservoir ? 1 : 0, eb = b[0] == Entrepot || b[0] == EntrepotMk1 || b[0] == Reservoir ? 1 : 0;
                return ea != eb ? ea.CompareTo(eb) : a[0] != b[0] ? a[0].CompareTo(b[0]) : a[3].CompareTo(b[3]); });
            Colonnes c = new Colonnes(p, j);
            Reservoirs res = new Reservoirs(p, j);
            int perdus = 0; long completes = 0;
            StorageComponent coffre = null;
            foreach (int[] o in objets)
            {
                int n = o[1], inc = o[2];
                // Zikfreed (10/12) : d'abord compléter les stations de la planète qui ont déjà cet objet.
                int avantStations = n;
                Completer(p.factory, o[0], ref n, ref inc);
                completes += avantStations - n;
                // Les fluides d'abord dans des réservoirs ; le reste, s'il en manque, en entrepôts.
                if (Fluide(o[0])) res.Remplir(o[0], ref n, ref inc, objets);
                while (n > 0)
                {
                    if (coffre == null)
                    {
                        coffre = c.Poser(Entrepot, objets) ?? c.Poser(EntrepotMk1, objets);
                        if (coffre == null) break;
                    }
                    int resteInc;
                    int mis = coffre.AddItem(o[0], n, inc, out resteInc, false);
                    if (mis <= 0) { coffre = null; continue; }
                    inc = resteInc; n -= mis;
                }
                if (o[3] < 0) { if (n > 0) { int x; j.package.AddItem(o[0], n, inc, out x, false); } }
                else if (n <= 0) GameMain.data.trashSystem.RemoveTrash(o[3]);
                else { dechets.trashObjPool[o[3]].count = n; dechets.trashObjPool[o[3]].inc = inc; perdus += n; }
            }
            string r = " " + T("Ce qui ne rentrait pas dans ton inventaire est dans {0} entrepôts à côté de toi.", c.Poses);
            if (res.Poses > 0) r += " " + T("Les fluides sont dans {0} réservoirs.", res.Poses);
            if (completes > 0) r += " " + T("{0} objets ajoutés aux stations de la planète qui en avaient déjà.", N(completes));
            if (perdus > 0) r += " " + T("Il manque des entrepôts : {0} objets restent au sol.", N(perdus));
            return r;
        }

        static long Place(PlanetFactory f, int objet)
        {
            long n = 0;
            if (f.transport == null) return 0;
            for (int s = 1; s < f.transport.stationCursor; s++)
            {
                StationComponent sc = f.transport.stationPool[s];
                if (sc == null || sc.id != s || sc.isVeinCollector || sc.isCollector || sc.storage == null) continue;
                foreach (StationStore e in sc.storage) if (e.itemId == objet && e.count < e.max) n += e.max - e.count;
            }
            return n;
        }

        // Ajoute l'objet aux stations de la planète qui l'ont déjà dans une case pas pleine (pas les grandes foreuses).
        static void Completer(PlanetFactory f, int objet, ref int n, ref int inc)
        {
            if (f.transport == null || n <= 0) return;
            for (int s = 1; s < f.transport.stationCursor && n > 0; s++)
            {
                StationComponent sc = f.transport.stationPool[s];
                if (sc == null || sc.id != s || sc.isVeinCollector || sc.isCollector || sc.storage == null) continue;
                for (int k = 0; k < sc.storage.Length && n > 0; k++)
                {
                    if (sc.storage[k].itemId != objet || sc.storage[k].count >= sc.storage[k].max) continue;
                    int mis = Math.Min(n, sc.storage[k].max - sc.storage[k].count);
                    int incMis = (int)((long)inc * mis / n);
                    sc.storage[k].count += mis; sc.storage[k].inc += incMis;
                    n -= mis; inc -= incMis;
                }
            }
        }

        // ---------- « Raser pour évacuer » (Zikfreed, 10/12) ----------
        // Ce qui est rangé sur la planète (tous les entrepôts et réservoirs, dont ceux que « raser » vient de poser ; le but : la vider) et
        // qu'une station demande quelque part (télérécepteur sur une autre planète, ou récepteur local sur celle-ci) part dans
        // des stations interstellaires « Temporaire » posées au nord du mécha, en télépourvoyeur : les vaisseaux des stations
        // qui demandent viennent les vider (comme un collecteur orbital, sans courant). Les entrepôts vidés sont démontés.
        const int StationInter = 2104;
        const int AccumulateurPlein = 2207;

        static string Evacuer(PlanetData p, Player j, Dictionary<int, int> avant)
        {
            PlanetFactory f = p.factory;
            // 1. Ce que les stations demandent.
            HashSet<int> demandes = new HashSet<int>();
            for (int i = 0; i < GameMain.data.factoryCount; i++)
            {
                PlanetFactory g = GameMain.data.factories[i];
                if (g == null || g.transport == null) continue;
                for (int s = 1; s < g.transport.stationCursor; s++)
                {
                    StationComponent sc = g.transport.stationPool[s];
                    if (sc == null || sc.id != s || sc.storage == null) continue;
                    foreach (StationStore e in sc.storage)
                    {
                        if (e.itemId <= 0) continue;
                        if (sc.isStellar && e.remoteLogic == ELogisticStorage.Demand && g != f) demandes.Add(e.itemId);
                        if (g == f && e.localLogic == ELogisticStorage.Demand) demandes.Add(e.itemId);
                    }
                }
            }
            // 2. Ce qui est rangé sur la planète (entrepôts MK I et II, réservoirs), et ce que le démontage vient de mettre dans
            //    l'inventaire hors bâtiments (Zikfreed, 10/12 : l'inventaire garde les bâtiments) : objets demandés seulement.
            Dictionary<int, long> total = new Dictionary<int, long>();
            List<int> sources = new List<int>();
            for (int e = 1; e < f.entityCursor; e++)
            {
                EntityData d = f.entityPool[e];
                if (d.id != e) continue; // toute la planète (Zikfreed, 10/12 : « pas besoin d'être près des entrepôts »)
                if ((d.protoId == Entrepot || d.protoId == EntrepotMk1) && d.storageId > 0)
                {
                    StorageComponent s = f.factoryStorage.storagePool[d.storageId];
                    if (s == null) continue;
                    bool utile = false;
                    for (int g = 0; g < s.size; g++)
                        if (s.grids[g].itemId > 0 && s.grids[g].count > 0 && Evacuable(s.grids[g].itemId))
                        { long c; total.TryGetValue(s.grids[g].itemId, out c); total[s.grids[g].itemId] = c + s.grids[g].count; utile = true; }
                    if (utile) sources.Add(e);
                }
                else if (d.protoId == Reservoir && d.tankId > 0)
                {
                    TankComponent t = f.factoryStorage.tankPool[d.tankId];
                    if (t.fluidCount <= 0 || !Evacuable(t.fluidId)) continue;
                    long c; total.TryGetValue(t.fluidId, out c); total[t.fluidId] = c + t.fluidCount;
                    sources.Add(e);
                }
            }
            Dictionary<int, int> duSac = new Dictionary<int, int>();
            if (avant != null)
                foreach (KeyValuePair<int, int> o in Inventaire(j))
                {
                    int a; avant.TryGetValue(o.Key, out a);
                    ItemProto it = LDB.items.Select(o.Key);
                    if (o.Value <= a || !Evacuable(o.Key)) continue;
                    duSac[o.Key] = o.Value - a;
                    long c; total.TryGetValue(o.Key, out c); total[o.Key] = c + o.Value - a;
                }
            if (total.Count == 0) return T("Rien à évacuer : plus de ressources rangées sur la planète.");
            // D'abord compléter les stations de la planète qui ont déjà l'objet (Zikfreed, 10/12).
            long completes = 0;
            foreach (int objet in new List<int>(total.Keys))
            {
                long place = Place(f, objet);
                if (place <= 0) continue;
                int pris;
                int inc = Prendre(f, sources, duSac, j, objet, (int)Math.Min(place, total[objet]), out pris);
                int n = pris;
                Completer(f, objet, ref n, ref inc);
                if (n > 0) { int x; j.package.AddItem(objet, n, inc, out x, false); }
                completes += pris - n; total[objet] -= pris - n;
                if (total[objet] <= 0) total.Remove(objet);
            }
            // 3. Stations temporaires : 5 cases, jamais deux fois le même objet dans une station (règle du jeu) ; les plus gros
            //    stocks d'abord ; un petit stock (moins d'un dixième de case) n'ouvre pas de station, il prend une case libre ou reste.
            ItemProto ils = LDB.items.Select(StationInter);
            int max = ils.prefabDesc.stationMaxItemCount + GameMain.history.remoteStationExtraStorage;
            int sortes = Math.Max(1, ils.prefabDesc.stationMaxItemKinds);
            List<KeyValuePair<int, long>> l = new List<KeyValuePair<int, long>>(total);
            // Zikfreed (10/12) : tout part, même ce que personne ne demande encore ; ce qui est demandé d'abord, puis le reste, les gros stocks d'abord.
            // Les accumulateurs chargés aussi en premier (Zikfreed : « ça repartira »).
            l.Sort((a, b) => { int da = demandes.Contains(a.Key) || a.Key == AccumulateurPlein ? 0 : 1, db = demandes.Contains(b.Key) || b.Key == AccumulateurPlein ? 0 : 1; return da != db ? da.CompareTo(db) : b.Value.CompareTo(a.Value); });
            int sortesDemandees = 0;
            foreach (KeyValuePair<int, long> x in l) if (demandes.Contains(x.Key)) sortesDemandees++;
            PostesTemporaires postes = new PostesTemporaires(p, j);
            List<Poste> ouverts = new List<Poste>();
            bool plusDeStation = false;
            long evacues = 0; int objetsEvacues = 0;
            foreach (KeyValuePair<int, long> o in l)
            {
                long reste = o.Value;
                bool un = false;
                while (reste > 0)
                {
                    Poste ps = ouverts.Find(x => x.Libres > 0 && !x.Objets.Contains(o.Key));
                    if (ps == null)
                    {
                        if (plusDeStation) break;
                        int id = postes.Poser(ils);
                        if (id <= 0) { plusDeStation = true; break; }
                        ps = new Poste { Id = id, Libres = sortes };
                        ouverts.Add(ps);
                    }
                    int pris;
                    int inc = Prendre(f, sources, duSac, j, o.Key, (int)Math.Min(reste, max), out pris);
                    if (pris <= 0) break;
                    int slot = sortes - ps.Libres;
                    f.transport.SetStationStorage(ps.Id, slot, o.Key, max, ELogisticStorage.Supply, ELogisticStorage.Supply, j);
                    StationComponent sc = f.transport.stationPool[ps.Id];
                    sc.storage[slot].count += pris; sc.storage[slot].inc += inc;
                    ps.Libres--; ps.Objets.Add(o.Key);
                    reste -= pris; evacues += pris; un = true;
                }
                if (un) objetsEvacues++;
            }
            // 4. Démonter les entrepôts et réservoirs vidés, du haut vers le bas des colonnes ; jamais un entrepôt sous un autre
            //    qui reste (essai du 10/12 : des entrepôts flottaient).
            PlayerAction_Build outil = j.controller.actionBuild;
            sources.Sort((x, y) => f.entityPool[y].pos.sqrMagnitude.CompareTo(f.entityPool[x].pos.sqrMagnitude));
            int demontes = 0;
            foreach (int e in sources)
            {
                if (f.entityPool[e].id != e) continue;
                bool vide = f.entityPool[e].storageId > 0 ? f.factoryStorage.storagePool[f.entityPool[e].storageId].isEmpty
                          : f.entityPool[e].tankId > 0 && f.factoryStorage.tankPool[f.entityPool[e].tankId].fluidCount <= 0;
                if (!vide || QuelqueChoseDessus(f, e, p.realRadius)) continue;
                try { if (outil.DoDismantleObject(e)) demontes++; } catch (Exception) { }
            }
            if (postes.Ids.Count > 0) evacuations[p.id] = new KeyValuePair<List<int>, long>(postes.Ids, ContenuStations(f, postes.Ids));
            string r = T("Évacuation : {0} stations temporaires, {1} objets de {2} sortes, dont {3} demandées ailleurs ; {4} entrepôts et réservoirs vidés démontés.", postes.Poses, N(evacues), objetsEvacues, sortesDemandees, demontes);
            if (completes > 0) r += " " + T("{0} objets ajoutés aux stations de la planète qui en avaient déjà.", N(completes));
            if (postes.Manque) r += " " + T("Il manque des stations interstellaires dans ton inventaire pour tout évacuer.");
            return r;
        }

        // Ce qui part en station : les ressources et produits, jamais un bâtiment (réservoir, foreuse… : ça ne partirait jamais).
        static bool Evacuable(int objet) { ItemProto it = LDB.items.Select(objet); return it != null && (!it.CanBuild || objet == AccumulateurPlein); }

        // Stations temporaires posées par la dernière évacuation de chaque planète, et ce que Jarvis y avait mis (oublié à la fermeture du jeu).
        static readonly Dictionary<int, KeyValuePair<List<int>, long>> evacuations = new Dictionary<int, KeyValuePair<List<int>, long>>();

        static long ContenuStations(PlanetFactory f, List<int> ids)
        {
            long n = 0;
            foreach (int s in ids)
            {
                if (s <= 0 || s >= f.transport.stationCursor) continue;
                StationComponent sc = f.transport.stationPool[s];
                if (sc == null || sc.id != s || sc.storage == null) continue;
                foreach (StationStore e in sc.storage) if (e.itemId > 0) n += e.count;
            }
            return n;
        }

        // Ce qui reste dans les stations temporaires de la dernière évacuation, en % de ce que Jarvis y avait mis (-1 : aucune).
        static int RemplissageTemporaires(PlanetData p)
        {
            KeyValuePair<List<int>, long> ev;
            if (!evacuations.TryGetValue(p.id, out ev) || ev.Value <= 0) return -1;
            return (int)(100 * ContenuStations(p.factory, ev.Key) / ev.Value);
        }

        class Poste { public int Id, Libres; public HashSet<int> Objets = new HashSet<int>(); }

        static Dictionary<int, int> Inventaire(Player j)
        {
            Dictionary<int, int> n = new Dictionary<int, int>();
            if (j == null || j.package == null) return n;
            for (int g = 0; g < j.package.size; g++)
            {
                int it = j.package.grids[g].itemId, c = j.package.grids[g].count;
                if (it <= 0 || c <= 0) continue;
                int a; n.TryGetValue(it, out a); n[it] = a + c;
            }
            return n;
        }

        // Vrai si un entrepôt ou un réservoir NON VIDE est posé au-dessus (même colonne, plus haut).
        static bool PleinDessus(PlanetFactory f, int e)
        {
            Vector3 a = f.entityPool[e].pos;
            float rayon = a.magnitude;
            for (int i = 1; i < f.entityCursor; i++)
            {
                EntityData d = f.entityPool[i];
                if (d.id != i || i == e || (d.storageId <= 0 && d.tankId <= 0)) continue;
                if (d.pos.magnitude <= a.magnitude + 0.5f || (d.pos.normalized - a.normalized).magnitude * rayon >= 1f) continue;
                if (d.storageId > 0 && !f.factoryStorage.storagePool[d.storageId].isEmpty) return true;
                if (d.tankId > 0 && f.factoryStorage.tankPool[d.tankId].fluidCount > 0) return true;
            }
            return false;
        }

        // Vrai si un entrepôt ou un réservoir est posé au-dessus (même colonne, plus haut).
        static bool QuelqueChoseDessus(PlanetFactory f, int e, float rayon)
        {
            Vector3 a = f.entityPool[e].pos;
            for (int i = 1; i < f.entityCursor; i++)
            {
                EntityData d = f.entityPool[i];
                if (d.id != i || i == e || (d.storageId <= 0 && d.tankId <= 0)) continue;
                if (d.pos.magnitude > a.magnitude + 0.5f && (d.pos.normalized - a.normalized).magnitude * rayon < 1f) return true;
            }
            return false;
        }

        // Retire n unités d'un objet des entrepôts et réservoirs sources ; rend le total « inc » (proliférateur) retiré.
        static int Prendre(PlanetFactory f, List<int> sources, Dictionary<int, int> duSac, Player j, int objet, int n, out int pris)
        {
            int inc = 0, reste = n;
            foreach (int e in sources)
            {
                if (reste <= 0) break;
                EntityData d = f.entityPool[e];
                if (d.id != e) continue;
                if (d.storageId > 0)
                {
                    int i;
                    int q = f.factoryStorage.storagePool[d.storageId].TakeItem(objet, reste, out i);
                    reste -= q; inc += i;
                }
                else if (d.tankId > 0 && f.factoryStorage.tankPool[d.tankId].fluidId == objet)
                {
                    TankComponent[] t = f.factoryStorage.tankPool;
                    int q = Math.Min(reste, t[d.tankId].fluidCount);
                    int i = t[d.tankId].fluidCount > 0 ? (int)((long)t[d.tankId].fluidInc * q / t[d.tankId].fluidCount) : 0;
                    t[d.tankId].fluidCount -= q; t[d.tankId].fluidInc -= i;
                    reste -= q; inc += i;
                }
            }
            // Puis ce que le démontage a mis dans l'inventaire.
            int sac;
            if (reste > 0 && duSac.TryGetValue(objet, out sac) && sac > 0)
            {
                int i;
                int q = j.package.TakeItem(objet, Math.Min(reste, sac), out i);
                duSac[objet] = sac - q; reste -= q; inc += i;
            }
            pris = n - reste;
            return inc;
        }

        // Stations « Temporaire » au nord du mécha, 4 par ligne, 34 m entre deux (16 m : elles se chevauchaient ; 26 m : les plateaux se touchaient, essais du 10/12), payées par l'inventaire.
        class PostesTemporaires
        {
            readonly PlanetData p; readonly PlanetFactory f; readonly Player j;
            readonly Vector3 depuis, est, nord;
            int k;
            public int Poses; public bool Manque;
            public List<int> Ids = new List<int>();

            public PostesTemporaires(PlanetData p, Player j)
            {
                this.p = p; f = p.factory; this.j = j; depuis = j.position;
                Vector3 haut = depuis.normalized;
                est = Vector3.Cross(Vector3.up, haut).normalized;
                if (est.sqrMagnitude < 0.5f) est = Vector3.Cross(Vector3.right, haut).normalized;
                nord = Vector3.Cross(haut, est);
            }

            public int Poser(ItemProto ent)
            {
                int inc;
                if (j.package.TakeItem(ent.ID, 1, out inc) < 1) { Manque = true; return 0; }
                for (; k < 60; k++)
                {
                    Vector3 v = depuis + nord * (36f + 34f * (k / 4)) + est * (34f * (k % 4) - 51f);
                    v = p.aux.Snap(v.normalized * p.realRadius, true);
                    if (Chantier.Occupe(f, v, 16f, false) != null) continue;
                    PrebuildData b = default(PrebuildData);
                    b.protoId = (short)ent.ID;
                    b.modelIndex = (short)ent.prefabDesc.modelIndex;
                    b.pos = b.pos2 = v;
                    b.rot = b.rot2 = Maths.SphericalRotation(v, 0);
                    int id = f.AddPrebuildDataWithComponents(b);
                    f.BuildFinally(j, id, true, true);
                    k++;
                    for (int e = f.entityCursor - 1; e > 0; e--)
                        if (f.entityPool[e].id == e && f.entityPool[e].protoId == ent.ID && (f.entityPool[e].pos - v).sqrMagnitude < 0.5f && f.entityPool[e].stationId > 0)
                        {
                            f.WriteExtraInfoOnEntity(e, T("Temporaire"));
                            Poses++;
                            Ids.Add(f.entityPool[e].stationId);
                            return f.entityPool[e].stationId;
                        }
                    return 0;
                }
                j.package.AddItem(ent.ID, 1, 0, out inc, false);
                return 0;
            }
        }

        // Réservoirs posés à l'OUEST du mécha (les entrepôts sont à l'est), un fluide par réservoir, 6 m entre deux, pas empilés.
        class Reservoirs
        {
            readonly PlanetData p; readonly PlanetFactory f; readonly Player j;
            readonly Vector3 depuis, ouest, nord;
            int k, actuel;
            public int Poses;

            public Reservoirs(PlanetData p, Player j)
            {
                this.p = p; f = p.factory; this.j = j; depuis = j.position;
                Vector3 haut = depuis.normalized;
                Vector3 est = Vector3.Cross(Vector3.up, haut).normalized;
                if (est.sqrMagnitude < 0.5f) est = Vector3.Cross(Vector3.right, haut).normalized;
                ouest = -est; nord = Vector3.Cross(haut, est);
            }

            public void Remplir(int fluide, ref int n, ref int inc, List<int[]> objets)
            {
                while (n > 0)
                {
                    TankComponent[] pool = f.factoryStorage.tankPool;
                    if (actuel <= 0 || pool[actuel].id != actuel || pool[actuel].fluidId != fluide || pool[actuel].fluidCount >= pool[actuel].fluidCapacity)
                    {
                        actuel = Poser(objets);
                        if (actuel <= 0) return;
                        pool = f.factoryStorage.tankPool;
                        pool[actuel].fluidId = fluide;
                    }
                    int mis = Math.Min(n, pool[actuel].fluidCapacity - pool[actuel].fluidCount);
                    int incMis = n > 0 ? (int)((long)inc * mis / n) : 0;
                    pool[actuel].fluidCount += mis; pool[actuel].fluidInc += incMis;
                    n -= mis; inc -= incMis;
                }
            }

            int Poser(List<int[]> objets)
            {
                ItemProto ent = LDB.items.Select(Reservoir);
                if (ent == null || ent.prefabDesc == null) return 0;
                int inc;
                int[] pris = null;
                if (j.package.TakeItem(Reservoir, 1, out inc) < 1)
                {
                    pris = objets.Find(o => o[0] == Reservoir && o[1] > 0);
                    if (pris == null) return 0;
                    pris[1]--;
                }
                for (; k < 200; k++)
                {
                    Vector3 v = depuis + ouest * (10f + 6f * (k % 6)) + nord * (6f * (k / 6));
                    v = p.aux.Snap(v.normalized * p.realRadius, true);
                    if (Chantier.Occupe(f, v, 3f, false) != null) continue;
                    PrebuildData b = default(PrebuildData);
                    b.protoId = (short)ent.ID;
                    b.modelIndex = (short)ent.prefabDesc.modelIndex;
                    b.pos = b.pos2 = v;
                    b.rot = b.rot2 = Maths.SphericalRotation(v, 0);
                    int id = f.AddPrebuildDataWithComponents(b);
                    f.BuildFinally(j, id, true, true);
                    k++;
                    for (int e = f.entityCursor - 1; e > 0; e--)
                        if (f.entityPool[e].id == e && f.entityPool[e].protoId == Reservoir && (f.entityPool[e].pos - v).sqrMagnitude < 0.5f && f.entityPool[e].tankId > 0)
                        { Poses++; return f.entityPool[e].tankId; }
                    return 0;
                }
                if (pris != null) pris[1]++; else j.package.AddItem(Reservoir, 1, 0, out inc, false);
                return 0;
            }
        }

        // Colonnes d'entrepôts empilés (même geste que l'outil de construction : liaison 14 -> 15 vers celui du dessous),
        // 8 colonnes par ligne, 4 m entre deux, à 8 m du mécha. Une colonne = un seul modèle.
        class Colonnes
        {
            readonly PlanetData p; readonly PlanetFactory f; readonly Player j;
            readonly Vector3 depuis, est, nord;
            readonly int hauteur;
            int k, modele, niveau, dessous;
            Vector3 pos;
            public int Poses;

            public Colonnes(PlanetData p, Player j)
            {
                this.p = p; f = p.factory; this.j = j; depuis = j.position;
                Vector3 haut = depuis.normalized;
                est = Vector3.Cross(Vector3.up, haut).normalized;
                if (est.sqrMagnitude < 0.5f) est = Vector3.Cross(Vector3.right, haut).normalized;
                nord = Vector3.Cross(haut, est);
                hauteur = Math.Max(1, GameMain.history.storageLevel);
            }

            public StorageComponent Poser(int m, List<int[]> objets)
            {
                ItemProto ent = LDB.items.Select(m);
                if (ent == null || ent.prefabDesc == null) return null;
                // Payer : l'inventaire, sinon un entrepôt parmi les déchets ramassés.
                int inc;
                int[] pris = null;
                if (j.package.TakeItem(m, 1, out inc) < 1)
                {
                    pris = objets.Find(o => o[0] == m && o[1] > 0);
                    if (pris == null) return null;
                    pris[1]--;
                }
                StorageComponent s = null;
                // Monter sur la colonne en cours si elle est du même modèle et pas au plafond.
                if (dessous > 0 && modele == m && niveau < hauteur && f.entityPool[dessous].id == dessous)
                {
                    Vector3 v = pos + Maths.SphericalRotation(pos, 0) * ent.prefabDesc.lapJoint;
                    s = Batir(ent, v, dessous);
                    if (s != null) { niveau++; pos = v; }
                }
                for (; s == null && k < 200; k++)
                {
                    Vector3 v = depuis + est * (8f + 4f * (k % 8)) + nord * (4f * (k / 8));
                    v = p.aux.Snap(v.normalized * p.realRadius, true);
                    if (Chantier.Occupe(f, v, 2f, false) != null) continue;
                    s = Batir(ent, v, 0);
                    if (s != null) { niveau = 1; pos = v; modele = m; }
                }
                if (s == null)
                {
                    if (pris != null) pris[1]++; else j.package.AddItem(m, 1, 0, out inc, false); // pas de place : on le rend
                    return null;
                }
                Poses++;
                return s;
            }

            StorageComponent Batir(ItemProto ent, Vector3 v, int sur)
            {
                PrebuildData b = default(PrebuildData);
                b.protoId = (short)ent.ID;
                b.modelIndex = (short)ent.prefabDesc.modelIndex;
                b.pos = b.pos2 = v;
                b.rot = b.rot2 = Maths.SphericalRotation(v, 0);
                int id = f.AddPrebuildDataWithComponents(b);
                if (sur > 0) f.WriteObjectConn(-id, 14, false, sur, 15);
                f.BuildFinally(j, id, true, true);
                for (int e = f.entityCursor - 1; e > 0; e--)
                    if (f.entityPool[e].id == e && f.entityPool[e].protoId == ent.ID && (f.entityPool[e].pos - v).sqrMagnitude < 0.5f && f.entityPool[e].storageId > 0)
                    {
                        dessous = e;
                        return f.factoryStorage.storagePool[f.entityPool[e].storageId];
                    }
                return null;
            }
        }
    }
}
