// « Cherche une planète qui a... », prévu contre réel, ce que les recherches montrent, planètes et systèmes nettoyés de la Nuée.
// Lecture seule (l'étude d'une planète est la même que celle lancée en ouvrant sa fiche). Fil principal seulement.
using System;
using System.Collections.Generic;
using System.Linq;

namespace JarvisDSP
{
    static partial class Rapport
    {
        // ---------- Ce que les recherches montrent ----------
        // Jarvis ne dit que ce que le joueur pourrait voir. Quand une info est cachée, il nomme la recherche qui manque.
        const int FonctionExploration = 23; // GameHistoryData.UnlockTechFunction : 23 = niveau d'exploration de l'univers

        // Nom de la recherche du jeu qui donne ce niveau d'exploration de l'univers, dans la langue du jeu.
        static string RechercheExploration(int niveau)
        {
            foreach (TechProto t in LDB.techs.dataArray)
            {
                if (t == null || t.UnlockFunctions == null || t.UnlockValues == null) continue;
                for (int i = 0; i < t.UnlockFunctions.Length && i < t.UnlockValues.Length; i++)
                    if (t.UnlockFunctions[i] == FonctionExploration && (int)Math.Round(t.UnlockValues[i]) == niveau)
                        return "« " + t.name + (t.name.Any(char.IsDigit) ? "" : " " + niveau) + " »";
            }
            return T("l'exploration de l'univers niveau {0}", niveau);
        }

        static int NiveauPourVoir(PlanetData p)
        {
            if (p.factory != null) return 1;
            return p == GameMain.localPlanet ? 1 : p.star == GameMain.localStar ? 2 : (p.star.uPosition - GameMain.mainPlayer.uPosition).magnitude < 14400000 ? 3 : 4;
        }

        // Même règle que la fiche d'une planète : niveau d'exploration de l'univers selon l'éloignement.
        static bool PlaneteVisible(PlanetData p)
        {
            return GameMain.history.universeObserveLevel >= NiveauPourVoir(p);
        }

        // ---------- Cherche une planète qui a... ----------
        static string ChercherRessource(string nom)
        {
            const string titre = "RESSOURCE\n";
            if (nom == "") return titre + T("Préciser ?nom=");
            string erreur;
            int id = IdObjet(nom, out erreur);
            if (id == 0) return titre + erreur;
            VeinProto[] filons = LDB.veins.dataArray.Where(v => v.MiningItem == id).ToArray();
            VectorLF3 moi = GameMain.mainPlayer.uPosition;
            List<PlanetData> toutes = GameMain.galaxy.stars.Where(s => s != null).SelectMany(s => s.planets).Where(p => p != null).OrderBy(p => (p.uPosition - moi).magnitude).ToList();
            List<PlanetData> visibles = toutes.Where(p => PlaneteVisible(p)).ToList();
            List<KeyValuePair<PlanetData, string>> l = new List<KeyValuePair<PlanetData, string>>();
            List<PlanetData> inconnues = new List<PlanetData>();
            foreach (PlanetData p in visibles)
            {
                if (p.gasItems != null && p.gasItems.Contains(id)) { l.Add(new KeyValuePair<PlanetData, string>(p, T("géante gazeuse"))); continue; }
                if (p.waterItemId == id) { l.Add(new KeyValuePair<PlanetData, string>(p, T("océan"))); continue; }
                if (filons.Length == 0 || p.type == EPlanetType.Gas) continue;
                if (!p.scanned) { inconnues.Add(p); continue; }
                int n = 0;
                VeinGroup[] g = p.runtimeVeinGroups;
                for (int i = 1; g != null && i < g.Length; i++) if (filons.Any(v => v.ID == (int)g[i].type)) n += g[i].count;
                if (n > 0) l.Add(new KeyValuePair<PlanetData, string>(p, T("{0} veines", n)));
            }
            // Planètes pas encore étudiées par le jeu : il le fait en arrière-plan, comme à l'ouverture de leur fiche.
            foreach (PlanetData p in inconnues.Take(20)) if (!p.scanning) p.RunScanThread();
            string suite = "";
            if (visibles.Count < toutes.Count)
            {
                int prochain = toutes.Where(p => !PlaneteVisible(p)).Min(p => NiveauPourVoir(p));
                suite = T(". {0} planètes cachées. Pour en voir plus, il faudrait {1}", toutes.Count - visibles.Count, RechercheExploration(prochain));
            }
            if (l.Count == 0)
                return titre + NomObjet(id) + ". " + (inconnues.Count > 0 ? T("J'étudie {0} planètes. Redemande dans une minute", Math.Min(20, inconnues.Count)) : T("Aucune planète connue n'en a")) + suite;
            PlanetData x = l[0].Key;
            bool ici = x == GameMain.localPlanet && !GameMain.mainPlayer.sailing;
            return titre + NomObjet(id) + ". " + (ici ? T("Ici même") : T("{0}, à {1}", x.displayName, Distance((x.uPosition - moi).magnitude))) + ", " + l[0].Value
                 + (l.Count > 1 ? (l.Count > 2 ? T(". {0} autres", l.Count - 1) : T(". {0} autre", l.Count - 1)) : "") + suite + Proposer(x.astroId)
                 + string.Join("", l.Skip(1).Take(8).Select(y => "\n- " + y.Key.displayName + ", " + Distance((y.Key.uPosition - moi).magnitude) + ", " + y.Value).ToArray());
        }

        // ---------- Prévu contre réel ----------
        // Prévu = vitesse de référence du jeu. On ne garde que ce qui manque vraiment : un producteur plein n'est pas un problème.
        static string PrevuReel()
        {
            List<Objet> l = Analyser("").Values.Where(x => x.Total > 0 && x.RefProd > 0 && x.Prod[1] < 0.9 * x.RefProd && (x.Attendu > 0 || x.Manque > x.Plein))
                .OrderByDescending(x => x.Attendu).ThenBy(x => x.Prod[1] / x.RefProd).ToList();
            if (l.Count == 0) return "PRÉVU CONTRE RÉEL\n" + T("Tout ce qui est demandé tourne comme prévu");
            return "PRÉVU CONTRE RÉEL\n" + string.Join("\n", l.Take(10).Select(x => "- " + T("{0} : {1} du prévu, {2} sur {3} par minute", x.Nom, Pct(x.Prod[1] / x.RefProd), N(x.Prod[1]), N(x.RefProd))).ToArray());
        }

        // ---------- Planète ou système nettoyé ----------
        class Occupation { public int Relais, Bases; }
        static readonly Dictionary<int, Occupation> occupees = new Dictionary<int, Occupation>(); // par planète
        static readonly HashSet<int> sales = new HashSet<int>();                                   // systèmes où il restait quelque chose
        static GameData occupeesPour;
        static double occupeesTemps;
        static int tourNettoyage;

        static int BasesDe(PlanetData p)
        {
            if (p.factory == null || p.factory.enemySystem == null) return 0;
            int n = 0;
            for (int i = 1; i < p.factory.enemySystem.bases.cursor; i++)
            {
                DFGBaseComponent b = p.factory.enemySystem.bases.buffer[i];
                if (b != null && b.id == i && !BaseRasee(p.factory, b)) n++;
            }
            return n;
        }

        // Relais posés sur chaque planète du système (2 = posé sur sa base), et nombre total de relais, en vol compris.
        static Dictionary<int, int> RelaisPoses(IEnumerable<EnemyDFHiveSystem> ruches, out int relais)
        {
            Dictionary<int, int> poses = new Dictionary<int, int>();
            relais = 0;
            foreach (EnemyDFHiveSystem h in ruches)
                for (int i = 1; i < h.relays.cursor; i++)
                {
                    DFRelayComponent r = h.relays.buffer[i];
                    if (r == null || r.id != i) continue;
                    relais++;
                    if (r.stage != 2) continue;
                    int v;
                    poses.TryGetValue(r.targetAstroId, out v);
                    poses[r.targetAstroId] = v + 1;
                }
            return poses;
        }

        // ---------- Purge du système ----------
        // Jarvis ne pilote pas : il dit par où commencer, pose le repère sur « oui », puis propose la cible suivante.
        const int NiveauJeune = 5;          // ruche à abattre avant qu'elle monte de niveau
        static int purgeSysteme = -1, purgeCible;   // purgeCible : astroId de la planète ou de la ruche visée
        static GameData purgePour;

        class Sale { public PlanetData Planete; public int Bases, Relais; public int Total { get { return Bases + Relais; } } }

        static List<Sale> PlanetesSales(StarData s, Dictionary<int, int> poses)
        {
            List<Sale> l = new List<Sale>();
            foreach (PlanetData p in s.planets)
            {
                if (p == null) continue;
                Sale x = new Sale();
                x.Planete = p;
                x.Bases = BasesDe(p);
                poses.TryGetValue(p.astroId, out x.Relais);
                if (x.Total > 0) l.Add(x);
            }
            VectorLF3 moi = GameMain.mainPlayer.uPosition;
            PlanetData ici = GameMain.mainPlayer.sailing ? null : GameMain.localPlanet;
            return l.OrderBy(x => x.Planete == ici ? -1 : (x.Planete.uPosition - moi).magnitude).ToList();
        }

        static string Purge(string depart, bool fin)
        {
            const string titre = "PURGE\n";
            if (fin) { purgeSysteme = -1; return titre + T("Purge arrêtée"); }
            StarData s = GameMain.localStar;
            if (s == null) return titre + T("Il faut être dans un système");
            if (!GameMain.data.spaceSector.isCombatMode) return titre + T("La Nuée des ombres est désactivée dans cette partie");
            List<EnemyDFHiveSystem> ruches = Ruches(s).ToList(), vivantes = ruches.Where(h => h.isAlive).ToList();
            int relais;
            List<Sale> sales = PlanetesSales(s, RelaisPoses(ruches, out relais));
            if (vivantes.Count == 0 && sales.Count == 0 && relais == 0) { purgeSysteme = -1; return titre + T("Système {0} déjà propre", s.displayName); }
            purgeSysteme = s.index;
            purgePour = GameMain.data;

            List<string> etat = new List<string>();
            foreach (EnemyDFHiveSystem h in vivantes) etat.Add(T("{0} niveau {1}", NomRuche(h), h.evolve.level));
            if (relais > 0) etat.Add(T("{0} relais", relais));
            if (sales.Count > 0) etat.Add(sales.Count > 1 ? T("{0} planètes occupées", sales.Count) : T("{0} planète occupée", sales.Count));

            // Par où commencer : la planète où l'on est, sinon une jeune ruche avant qu'elle grandisse, sinon les planètes.
            EnemyDFHiveSystem jeune = vivantes.OrderBy(h => h.evolve.level).FirstOrDefault();
            PlanetData ici = GameMain.mainPlayer.sailing ? null : GameMain.localPlanet;
            bool surPlace = sales.Count > 0 && sales[0].Planete == ici;
            bool ruche = depart == "ruche" ? jeune != null
                       : depart == "planetes" ? sales.Count == 0 && jeune != null
                       : !surPlace && jeune != null && (jeune.evolve.level <= NiveauJeune || sales.Count == 0);
            string r = titre + T("Purge de {0}. ", s.displayName) + string.Join(", ", etat.ToArray()) + ". ";
            if (ruche)
            {
                purgeCible = jeune.hiveAstroId;
                return r + (depart == "" && jeune.evolve.level <= NiveauJeune ? T("Elle est jeune : on commence par {0}", NomRuche(jeune)) : T("On commence par {0}", NomRuche(jeune))) + Proposer(jeune.hiveAstroId);
            }
            if (sales.Count == 0) return r + T("Il ne reste que des relais en vol");
            Sale c = sales[0];
            purgeCible = c.Planete.astroId;
            string raison = depart != "" || surPlace ? "" : jeune != null ? T("{0} est trop forte pour l'instant. ", NomRuche(jeune)) : "";
            return r + raison + (surPlace ? T("On commence ici, {0} : {1}", c.Planete.displayName, Cibles(c)) : T("On commence par {0} : {1}", c.Planete.displayName, Cibles(c))) + Proposer(c.Planete.astroId);
        }

        static string Cibles(Sale c)
        {
            List<string> l = new List<string>();
            if (c.Bases > 0) l.Add(c.Bases > 1 ? T("{0} bases", c.Bases) : T("{0} base", c.Bases));
            if (c.Relais > 0) l.Add(T("{0} relais", c.Relais));
            return string.Join(" et ", l.ToArray());
        }

        // Cible tombée : on propose la suivante (annonces 175 à 177). La fin est déjà annoncée par 168.
        static void SuivrePurge(StarData s, List<EnemyDFHiveSystem> vivantes, List<Sale> sales, Action<int, string, string> dire)
        {
            if (purgeSysteme != s.index || purgePour != GameMain.data) return;
            if (vivantes.Count == 0 && sales.Count == 0) { purgeSysteme = -1; return; }
            bool tombee = purgeCible >= 1000000 ? !vivantes.Any(h => h.hiveAstroId == purgeCible) : !sales.Any(x => x.Planete.astroId == purgeCible);
            if (!tombee) return;
            EnemyDFHiveSystem jeune = vivantes.OrderBy(h => h.evolve.level).FirstOrDefault();
            if (sales.Count == 0 || (jeune != null && jeune.evolve.level <= NiveauJeune && sales[0].Planete != (GameMain.mainPlayer.sailing ? null : GameMain.localPlanet)))
            {
                if (jeune == null) return;
                purgeCible = jeune.hiveAstroId;
                Proposer(purgeCible);
                dire(177, NomRuche(jeune), "nombre=" + jeune.evolve.level);
                return;
            }
            purgeCible = sales[0].Planete.astroId;
            dire(Proposer(purgeCible) == "" ? 176 : 175, sales[0].Planete.displayName, "nombre=" + sales[0].Total);
        }

        // Appelé chaque seconde, travaille une fois sur cinq. Seulement le système où l'on est : on a tout sous les yeux.
        public static void SuivreNettoyage(Action<int, string, string> dire)
        {
            if (++tourNettoyage % 5 != 0) return;
            double temps = GameMain.gameTick / 60.0;
            if (occupeesPour != GameMain.data || temps < occupeesTemps) { occupees.Clear(); sales.Clear(); occupeesPour = GameMain.data; }
            occupeesTemps = temps;
            StarData s = GameMain.localStar;
            if (s == null || !GameMain.data.spaceSector.isCombatMode) return;
            List<EnemyDFHiveSystem> ruches = Ruches(s).ToList();
            int relais, total = 0;
            Dictionary<int, int> poses = RelaisPoses(ruches, out relais);
            List<EnemyDFHiveSystem> vivantes = ruches.Where(h => h.isAlive).ToList();
            foreach (PlanetData p in s.planets)
            {
                if (p == null) continue;
                Occupation o = new Occupation(), avant;
                poses.TryGetValue(p.astroId, out o.Relais);
                o.Bases = BasesDe(p);
                total += o.Relais + o.Bases;
                if (occupees.TryGetValue(p.astroId, out avant))
                {
                    if (avant.Relais > 0 && o.Relais == 0 && o.Bases > 0) dire(165, p.displayName, "nombre=" + o.Bases);
                    else if (avant.Relais + avant.Bases > 0 && o.Relais + o.Bases == 0) dire(166, p.displayName, "");
                }
                occupees[p.astroId] = o;
            }
            // Après « X est nettoyée » : la cible suivante.
            if (purgeSysteme == s.index) SuivrePurge(s, vivantes, PlanetesSales(s, poses), dire);
            if (total > 0 || relais > 0 || vivantes.Count > 0)
            {
                // Plus rien sur les planètes, mais une ruche vit encore : elle ne reçoit plus rien.
                if (total == 0 && vivantes.Count > 0 && sales.Contains(s.index)) { sales.Remove(s.index); dire(167, NomRuche(vivantes[0]), ""); }
                else if (total > 0) sales.Add(s.index);
                sales.Add(1000 + s.index);
                return;
            }
            sales.Remove(s.index);
            if (sales.Remove(1000 + s.index)) dire(168, s.displayName, "");
        }
    }
}
