// Bataille : scan d'une ruche ou des bases, attaque par type de bâtiment, rapport court, évasion.
// Les ordres passent par les mêmes fonctions du jeu que ses boutons. Fil principal seulement, et seulement sur demande du joueur.
using System;
using System.Collections.Generic;
using System.Linq;

namespace JarvisDSP
{
    static partial class Rapport
    {
        // Type de cible. Champ du jeu à regarder dans l'espace, puis au sol ; null = n'existe pas à cet endroit.
        class TypeCible
        {
            public string Cle;
            readonly Func<string> un, plusieurs;
            public string Un { get { return un(); } }                 // dans la langue des réponses
            public string Plusieurs { get { return plusieurs(); } }
            public bool Feminin;
            public Func<EnemyData, bool> Espace, Sol;
            public TypeCible(string cle, Func<string> un, Func<string> plusieurs, bool feminin, Func<EnemyData, bool> espace, Func<EnemyData, bool> sol)
            { Cle = cle; this.un = un; this.plusieurs = plusieurs; Feminin = feminin; Espace = espace; Sol = sol; }
        }

        static readonly TypeCible[] Types =
        {
            new TypeCible("noyau", () => T("noyau"), () => T("noyaux"), false, x => x.dfSCoreId > 0, x => x.dfGBaseId > 0),
            new TypeCible("usines", () => T("usine"), () => T("usines"), true, x => x.dfSReplicatorId > 0, x => x.dfGReplicatorId > 0),
            new TypeCible("tourelles", () => T("tourelle"), () => T("tourelles"), true, x => x.dfSTurretId > 0, x => x.dfGTurretId > 0),
            new TypeCible("recepteurs", () => T("récepteur"), () => T("récepteurs"), false, x => x.dfSGammaId > 0, null),
            new TypeCible("boucliers", () => T("bouclier"), () => T("boucliers"), false, null, x => x.dfGShieldId > 0),
            new TypeCible("ponts", () => T("pont"), () => T("ponts"), false, x => x.dfSConnectorId > 0, x => x.dfGConnectorId > 0),
            new TypeCible("flotte", () => T("vaisseau"), () => T("vaisseaux"), false, x => x.unitId > 0, x => x.unitId > 0)
        };

        static TypeCible TypeDe(string cle) { return Types.FirstOrDefault(t => t.Cle == cle); }
        static string Nombre(TypeCible t, int n) { return n + " " + (n > 1 ? t.Plusieurs : t.Un); }

        // Un lieu de bataille : une ruche (id > 1 000 000) ou une planète.
        class Bilan
        {
            public int Lieu;
            public double Temps;
            public Dictionary<string, int> Depart = new Dictionary<string, int>();
        }
        static Bilan bilan;
        static GameData bilanPour;
        static readonly Dictionary<int, VectorLF3> centres = new Dictionary<int, VectorLF3>(); // place du noyau de chaque ruche, vue avant sa destruction

        static bool AuSol(Player j) { return !j.sailing && j.factory != null; }

        // Une base rasée reste dans la liste du jeu (« Noyau détruit ») tant que son trou n'est pas rebouché ou couvert d'une géothermique.
        static bool NoyauDebout(PlanetFactory f, int b)
        {
            DFGBaseComponent x = f.enemySystem.bases.buffer[b];
            return x != null && x.id == b && f.enemySystem.builders.buffer[x.builderId].sp > 0;
        }

        // Plus de noyau, plus de bâtiment, plus de relais pour la rebâtir.
        static bool BaseRasee(PlanetFactory f, DFGBaseComponent x) { return x.relayId <= 0 && f.enemySystem.CanEraseBase(x); }

        static int Rasees(PlanetFactory f)
        {
            int n = 0;
            for (int i = 1; f.enemySystem != null && i < f.enemySystem.bases.cursor; i++)
            {
                DFGBaseComponent x = f.enemySystem.bases.buffer[i];
                if (x != null && x.id == i && BaseRasee(f, x)) n++;
            }
            return n;
        }

        // « 15 bases rasées, trous ouverts »
        static string Trous(PlanetFactory f)
        {
            int n = Rasees(f);
            return n == 0 ? "" : n > 1 ? T("{0} bases rasées, trous ouverts", n) : T("1 base rasée, trou ouvert");
        }

        static Dictionary<string, int> Compter(int lieu)
        {
            Dictionary<string, int> n = Types.ToDictionary(t => t.Cle, t => 0);
            bool espace = lieu > 1000000;
            PlanetFactory f = espace ? null : GameMain.galaxy.PlanetById(lieu).factory;
            if (!espace && f == null) return n;
            SpaceSector sec = GameMain.data.spaceSector;
            EnemyData[] pool = espace ? sec.enemyPool : f.enemyPool;
            int fin = espace ? sec.enemyCursor : f.enemyCursor;
            for (int i = 1; i < fin; i++)
            {
                if (pool[i].id != i || (espace && pool[i].originAstroId != lieu)) continue;
                foreach (TypeCible t in Types)
                {
                    Func<EnemyData, bool> est = espace ? t.Espace : t.Sol;
                    if (est == null || !est(pool[i])) continue;
                    if (!espace && t.Cle == "noyau" && !NoyauDebout(f, pool[i].dfGBaseId)) break;
                    n[t.Cle]++;
                    if (espace && t.Cle == "noyau") centres[lieu] = pool[i].pos;
                    break;
                }
            }
            return n;
        }

        // Chiffres de départ du rapport : pris au scan ou au premier ordre d'attaque, gardés tant que le combat dure.
        static Dictionary<string, int> Noter(int lieu, bool neuf)
        {
            Dictionary<string, int> n = Compter(lieu);
            double temps = GameMain.gameTick / 60.0;
            if (bilanPour != GameMain.data) centres.Clear();
            if (bilan == null || bilanPour != GameMain.data || bilan.Lieu != lieu || temps < bilan.Temps || neuf)
            {
                Compter(lieu); // remet la place du noyau si les centres viennent d'être vidés
                bilan = new Bilan();
                bilan.Lieu = lieu;
                bilan.Depart = n;
                bilanPour = GameMain.data;
            }
            bilan.Temps = temps;
            return n;
        }

        // Ruche demandée : sa lettre, sinon celle qu'on attaque déjà, sinon celle de l'itinéraire, sinon la plus proche. Toujours dans le système.
        static EnemyDFHiveSystem RucheVisee(string lettre)
        {
            List<EnemyDFHiveSystem> l = Ruches(GameMain.localStar).Where(x => x.isAlive).ToList();
            if (lettre != "") return l.FirstOrDefault(x => Simple(Lettres[x.hiveOrbitIndex % Lettres.Length]) == Simple(lettre));
            int cap = GameMain.mainPlayer.navigation.indicatorAstroId;
            return l.OrderBy(x => poursuite != "" && !poursuiteSol && x.hiveAstroId == poursuiteRuche ? 0 : x.hiveAstroId == cap ? 1 : 2)
                .ThenBy(x => (PosRuche(x) - GameMain.mainPlayer.uPosition).magnitude).FirstOrDefault();
        }

        static int RelaisDe(EnemyDFHiveSystem h, out int planete)
        {
            Dictionary<int, int> l = new Dictionary<int, int>();
            int n = 0;
            for (int i = 1; i < h.relays.cursor; i++)
            {
                DFRelayComponent r = h.relays.buffer[i];
                if (r == null || r.id != i) continue;
                n++;
                int v;
                l.TryGetValue(r.targetAstroId, out v);
                l[r.targetAstroId] = v + 1;
            }
            planete = l.Where(x => x.Key > 0).OrderByDescending(x => x.Value).Select(x => x.Key).FirstOrDefault();
            return n;
        }

        // ---------- Scan, ou plan de bataille ----------
        // Ruche rasée mais encore vivante pour le jeu : ce qui la maintient (EnemyDFHiveSystem.isAlive).
        static string Survie(int ruche)
        {
            EnemyDFHiveSystem h = GameMain.data.spaceSector.GetHiveByAstroId(ruche);
            if (h == null || !h.isAlive) return T(". Elle est morte");
            EnemyData[] pool = GameMain.data.spaceSector.enemyPool;
            int morceaux = 0, plans = 0;
            for (int i = 1; i < GameMain.data.spaceSector.enemyCursor; i++)
                if (pool[i].id == i && pool[i].originAstroId == ruche && !pool[i].dynamic) morceaux++;
            for (int i = 1; i < h.pbuilders.Length; i++) if (h.pbuilders[i].instId > 0) plans++;
            string r = (morceaux > 0 ? T(", {0} autres morceaux debout", morceaux) : "") + (h.tinderCount > 0 ? (h.tinderCount > 1 ? T(", {0} graines", h.tinderCount) : T(", {0} graine", h.tinderCount)) : "");
            return T(", mais le jeu la compte encore vivante") + (r == "" ? "" : " :" + r.TrimStart(',')) + "\n" + T("racine {0}, relais {1}, graines {2}, bâtiments {3}, morceaux {4}", h.rootEnemyId, h.relayCount, h.tinderCount, plans, morceaux);
        }
        static string Scanner(Player j, string lettre, bool sol)
        {
            int lieu;
            string nom, fin = "";
            if (sol)
            {
                if (!AuSol(j)) return T("Il faut être sur la planète");
                lieu = j.factory.planetId;
                nom = T("Bases de {0}", j.factory.planet.displayName);
            }
            else
            {
                if (GameMain.localStar == null) return T("Aucune ruche ici, on est entre deux étoiles");
                EnemyDFHiveSystem h = RucheVisee(lettre);
                if (h == null) return lettre == "" ? T("Aucune ruche active dans ce système") : T("Pas de ruche {0} active dans ce système", lettre);
                if (!h.realized) return T("{0} est trop loin pour un scan", NomRuche(h));
                lieu = h.hiveAstroId;
                nom = T("{0}, niveau {1}", NomRuche(h), h.evolve.level);
                int planete;
                int relais = RelaisDe(h, out planete);
                if (relais > 0) fin = T(", {0} relais", relais);
            }
            Dictionary<string, int> n = Noter(lieu, !EnCombat());
            string[] l = Types.Where(t => n[t.Cle] > 0 && t.Cle != "noyau").Select(t => Nombre(t, n[t.Cle])).ToArray();
            if (l.Length == 0 && n["noyau"] == 0) return nom + T(". Plus rien à détruire") + (fin == "" ? "" : T(", sauf") + fin.TrimStart(',')) + (!sol ? Survie(lieu) : Rasees(j.factory) == 0 ? "" : ". " + Trous(j.factory));
            string r = nom + ". " + (sol ? Nombre(TypeDe("noyau"), n["noyau"]) : n["noyau"] > 0 ? T("Noyau actif") : T("Noyau détruit")) + (l.Length == 0 ? "" : ", " + string.Join(", ", l)) + fin;
            CombatModuleComponent c = sol ? j.mecha.groundCombatModule : j.mecha.spaceCombatModule;
            if (c != null && !c.autoReplenishFleet) r += T(". Attention, le remplissage automatique de la flotte est coupé");
            return r + T(". On attaque quoi ?");
        }

        // Matière et énergie en réserve dans les bâtiments de la ruche. Pas de la triche : le jeu les montre au survol de la ruche.
        static string Reserves(string lettre)
        {
            EnemyDFHiveSystem h = GameMain.localStar == null ? null : RucheVisee(lettre);
            if (h == null) return T("Aucune ruche active dans ce système");
            if (!h.realized) return T("{0} est trop loin pour un scan", NomRuche(h));
            double m = 0, mm = 0, e = 0, em = 0;
            for (int i = 1; i < h.builders.cursor; i++)
            {
                EnemyBuilderComponent b = h.builders.buffer[i];
                if (b.id != i) continue;
                m += b.matter; mm += b.maxMatter; e += b.energy; em += b.maxEnergy;
            }
            return T("Réserves de {0}. Matière {1}, énergie {2}", NomRuche(h), Pct(m / Math.Max(1, mm)), Pct(e / Math.Max(1, em)))
                 + "\n" + T("matière {0}/{1}, énergie {2}/{3}, matière produite {4}, dépensée {5}", m, mm, e, em, h.matterProduction, h.matterConsumption);
        }

        // ---------- Rapport court, pendant le combat ----------
        static string RapportCourt()
        {
            if (bilan == null || bilanPour != GameMain.data) return T("Aucun combat suivi. Dis d'abord : scanne la ruche");
            Dictionary<string, int> n = Compter(bilan.Lieu);
            List<string> l = new List<string>();
            bool ruche = bilan.Lieu > 1000000;
            if (ruche && bilan.Depart["noyau"] > 0) l.Add(n["noyau"] > 0 ? T("Noyau actif") : T("Noyau détruit"));
            foreach (TypeCible t in Types)
            {
                int depart = bilan.Depart[t.Cle];
                if (depart == 0 || t.Cle == "flotte" || t.Cle == "ponts" || (ruche && t.Cle == "noyau")) continue;
                // Compté sur ce qui est debout : une reconstruction ne fausse pas le calcul.
                l.Add(T("{0} sur {1}", Nombre(t, Math.Max(0, depart - n[t.Cle])), depart));
            }
            return l.Count == 0 ? T("Rien à compter ici") : string.Join(". ", l.ToArray());
        }

        // Après le combat seulement : ce qui permettrait à la ruche de revenir.
        static string Restes()
        {
            if (bilan == null || bilanPour != GameMain.data || bilan.Lieu < 1000000) return "";
            EnemyDFHiveSystem h = GameMain.data.spaceSector.GetHiveByAstroId(bilan.Lieu);
            if (h == null || !h.realized || Compter(bilan.Lieu)["noyau"] > 0) return "";
            int planete;
            int n = RelaisDe(h, out planete);
            string nom = NomAstre(planete);
            return n == 0 ? "" : T("Noyau de {0} détruit, mais il reste {1} relais", NomRuche(h), n) + (nom == "" ? "." : (n > 1 ? T(", surtout vers {0}", nom) : T(", vers {0}", nom)) + (Proposer(planete) == "" ? "." : T(". Je mets le cap ?")));
        }

        // ---------- Attaque : la flotte enchaîne les cibles jusqu'à « rappelle la flotte » ----------
        const double PorteeEspace = 72000;  // au-delà de 80 000 m (2 UA) du mécha, le jeu annule l'ordre et la flotte fait demi-tour
        static string poursuite = "";       // "", tout, relais, ou un type de cible
        // Le jeu retire du commandement chaque unité à plus de 80 000 m du mécha. On note celles-là, pour les reprendre quand elles se rapprochent
        // (pas celles que le joueur a lui-même retirées).
        static readonly HashSet<int> semees = new HashSet<int>();
        static bool tropLoinDit, horsPortee;
        static bool poursuiteSol, poursuiteCentre;
        static int poursuiteRuche;
        static GameData poursuitePour;

        static string Plus(TypeCible t)
        {
            if (Langue != "fr") return T("Plus de {0}", t.Plusieurs);
            return "Plus " + ("aeiouyéèê".IndexOf(char.ToLowerInvariant(t.Plusieurs[0])) >= 0 ? "d'" : "de ") + t.Plusieurs;
        }

        static double Portee(bool sol) { return sol ? Configs.freeMode.mechaCommandGroundFleetRange : PorteeEspace; }

        // Meilleure cible à portée du mécha : la plus proche de « depuis », ou de l'ancien noyau (creuser de l'intérieur).
        // Rien à portée : la plus proche du mécha, avec sa distance. Positions « du ciel » dans l'espace, locales au sol.
        static bool ChercherCible(Player j, bool sol, string quoi, int ruche, bool centre, VectorLF3 depuis, out SkillTarget t, out double distance)
        {
            t = new SkillTarget();
            t.type = ETargetType.Enemy;
            distance = double.MaxValue;
            if (sol && j.factory == null) return false;
            SpaceSector sec = GameMain.data.spaceSector;
            EnemyData[] pool = sol ? j.factory.enemyPool : sec.enemyPool;
            int fin = sol ? j.factory.enemyCursor : sec.enemyCursor;
            TypeCible type = TypeDe(quoi);
            Func<EnemyData, bool> est = type == null ? null : sol ? type.Sol : type.Espace;
            if (type != null && est == null) return false;
            VectorLF3 moi = sol ? (VectorLF3)j.position : j.uPosition, milieu = new VectorLF3(0, 0, 0);
            centre = centre && !sol && centres.TryGetValue(ruche, out milieu);
            double portee = Portee(sol), mieux = double.MaxValue;
            bool aPortee = false;
            // Seulement les graines parties de leur ruche et que le joueur a le droit de voir.
            HashSet<int> graines = quoi == "graine" ? new HashSet<int>(Graines().Select(g => g.Ennemi)) : null;
            for (int i = 1; i < fin; i++)
            {
                EnemyData x = pool[i];
                if (x.id != i || x.isInvincible) continue;
                if (graines != null ? !graines.Contains(i) : quoi == "relais" ? x.dfRelayId <= 0 : !sol && x.originAstroId != ruche) continue;
                if (est != null ? !est(x) : graines == null && quoi != "relais" && x.dynamic) continue;
                VectorLF3 u = x.pos;
                if (!sol) sec.TransformFromAstro(x.astroId, out u, x.pos);
                double d = (u - moi).magnitude;
                if (!sol && d > 60 * Copilote.UA) continue; // autre système
                bool dedans = d <= portee;
                if (aPortee && !dedans) continue;
                double note = !dedans ? d : centre && x.astroId == ruche ? (x.pos - milieu).magnitude : (u - depuis).magnitude;
                if (dedans == aPortee && note >= mieux) continue;
                aPortee = dedans;
                mieux = note;
                distance = d;
                t.id = i;
                t.astroId = sol ? j.factory.planetId : x.originAstroId;
            }
            return t.id > 0;
        }

        static CombatModuleComponent ModuleDe(Player j, bool sol) { return sol ? j.mecha.groundCombatModule : j.mecha.spaceCombatModule; }
        static FleetComponent[] Flottes(Player j, bool sol) { return sol ? j.factory.combatGroundSystem.fleets.buffer : GameMain.data.spaceSector.combatSpaceSystem.fleets.buffer; }

        static VectorLF3 PosFlotte(Player j, bool sol, int flotte)
        {
            int c = Flottes(j, sol)[flotte].craftId;
            if (sol) return j.factory.craftPool[c].pos;
            SpaceSector sec = GameMain.data.spaceSector;
            VectorLF3 u;
            sec.TransformFromAstro(sec.craftPool[c].astroId, out u, sec.craftPool[c].pos);
            return u;
        }

        // Donne la cible aux unités commandées ; seulement à celles qui n'en ont plus si « libres ».
        static int Viser(Player j, bool sol, SkillTarget t, bool libres)
        {
            CombatModuleComponent c = ModuleDe(j, sol);
            FleetComponent[] flottes = Flottes(j, sol);
            int n = 0;
            for (int i = 0; i < c.fleetCount; i++)
            {
                int f = c.moduleFleets[i].fleetId;
                if (f <= 0 || !c.moduleFleets[i].inCommand || (libres && flottes[f].target.id > 0)) continue;
                flottes[f].GiveAttackTargetOrder(ref t);
                n++;
            }
            return n;
        }

        // quoi : ruche, bases, relais, ou un type (noyau, usines, tourelles...). lieu : espace = la ruche, même depuis une planète.
        static string Attaquer(Player j, string quoi, string lettre, string lieu)
        {
            // « Attaque » tout court, à côté de la graine suivie : c'est elle.
            if (quoi == "proche") quoi = suivie > 0 && suivieDistance < Portee(false) && !AuSol(j) ? "graine" : "ruche";
            bool sol = quoi == "bases" || (TypeDe(quoi) != null && lieu != "espace" && lettre == "" && AuSol(j));
            TypeCible type = TypeDe(quoi);
            int ruche = 0;
            string nom = quoi == "relais" ? T("les relais") : quoi == "graine" ? T("la graine") : T("les bases"), avant = "";
            if (sol)
            {
                if (!AuSol(j)) return T("Il faut être sur la planète");
                if (type != null && type.Sol == null) return T("Il n'y en a pas au sol");
                if (type != null) nom = quoi == "flotte" ? T("les {0} ennemis", type.Plusieurs) : T("les {0} des bases", type.Plusieurs);
            }
            else if (quoi == "graine") { if (AuSol(j)) return T("Il faut être dans l'espace"); }
            else if (GameMain.localStar == null) return T("Rien à attaquer ici, on est entre deux étoiles");
            else if (quoi != "relais")
            {
                if (type != null && type.Espace == null) return T("Il n'y en a pas sur une ruche");
                EnemyDFHiveSystem h = RucheVisee(lettre);
                if (h == null) return lettre == "" ? T("Aucune ruche active dans ce système") : T("Pas de ruche {0} active dans ce système", lettre);
                ruche = h.hiveAstroId;
                nom = quoi == "noyau" ? T("le noyau de {0}", NomRuche(h)) : type != null ? T("les {0} de {1}", type.Plusieurs, NomRuche(h)) : NomRuche(h);
            }
            string cle = type == null && quoi != "relais" && quoi != "graine" ? "tout" : quoi;
            bool centre = quoi == "noyau" && !sol, nouveau = !EnCombat();
            int ici = sol ? j.factory.planetId : ruche;
            // Scan récent (10 minutes) : on garde ses chiffres.
            Dictionary<string, int> n = ici == 0 ? null : Noter(ici, nouveau && (bilan == null || bilan.Lieu != ici || GameMain.gameTick / 60.0 - bilan.Temps > 600));
            SkillTarget t;
            double d;
            VectorLF3 moi = sol ? (VectorLF3)j.position : j.uPosition;
            bool trouve = ChercherCible(j, sol, cle, ruche, false, moi, out t, out d);
            if (!trouve && type != null)
            {
                if (n != null && n[quoi] > 0) return T("Ces cibles sont encore protégées. Détruis le reste d'abord");
                if (quoi != "noyau" || sol) return T("{0} ici", Plus(type));
                // Noyau déjà détruit : on creuse autour.
                avant = T("Noyau déjà détruit. ");
                nom = T("ce qui l'entourait");
                cle = "tout";
                trouve = ChercherCible(j, sol, cle, ruche, true, moi, out t, out d);
            }
            if (!trouve) return quoi == "graine" ? T("Aucune graine dans le coin") : quoi == "relais" ? T("Aucun relais dans ce système") : sol ? T("Aucune base sur cette planète") : T("Je ne trouve aucune cible sur {0}", nom);
            if (d > Portee(sol))
                return sol ? T("La cible la plus proche est à {0} mètres, trop loin pour la flotte. Rapproche-toi, chef", N(d))
                           : T("Cible à {0} unités astronomiques. La flotte fait demi-tour à 2. Rapproche-toi, chef", N(d / Copilote.UA));
            CombatModuleComponent c = ModuleDe(j, sol);
            bool dehors = false;
            for (int i = 0; i < c.fleetCount; i++) dehors |= c.moduleFleets[i].fleetId > 0;
            string r = Lancer(j, sol ? "" : "spatiale", new List<int>());
            if (Viser(j, sol, t, false) == 0) return r;
            evasion = 0;
            poursuite = cle;
            poursuiteSol = sol;
            poursuiteCentre = centre;
            poursuiteRuche = ruche;
            poursuitePour = GameMain.data;
            semees.Clear();
            tropLoinDit = horsPortee = false;
            // Sans ces cases, les chasseurs ignorent les bâtiments (ou les relais) et reviennent vers le mécha.
            bool structures = c.attackBuilding, relais = c.attackRelay;
            if (quoi != "flotte") c.attackBuilding = true;
            if (quoi == "relais") c.attackRelay = true;
            string coche = !structures && c.attackBuilding ? T(". J'ai coché « Attaquer les structures »") : !relais && c.attackRelay ? T(". J'ai coché l'attaque des relais") : "";
            Retenir(delegate { c.attackBuilding = structures; c.attackRelay = relais; return dehors ? Rappeler() : Rentrer(); });
            return avant + T("La flotte attaque {0}", nom) + coche;
        }

        // Chaque seconde : cible suivante pour les unités qui ont fini. S'arrête de lui-même et dit pourquoi.
        public static void ContinuerAttaque(Action<int, string, string> dire)
        {
            if (poursuite == "") return;
            Player j = GameMain.mainPlayer;
            bool sol = poursuiteSol;
            if (poursuitePour != GameMain.data || !j.isAlive || !CombatAutorise || (sol && j.factory == null)) { poursuite = ""; return; }
            CombatModuleComponent c = ModuleDe(j, sol);
            int dehors = 0, commandees = 0, libre = 0;
            for (int i = 0; i < c.fleetCount; i++)
            {
                if (c.moduleFleets[i].fleetId <= 0) { semees.Remove(i); continue; }
                dehors++;
                if (!sol && !c.moduleFleets[i].inCommand)
                {
                    double loin = (PosFlotte(j, sol, c.moduleFleets[i].fleetId) - j.uPosition).magnitude;
                    if (loin > 70000) semees.Add(i);
                    else if (loin < 62000 && semees.Remove(i)) c.moduleFleets[i].inCommand = true;
                }
                if (c.moduleFleets[i].inCommand) commandees++;
            }
            if (dehors == 0) { poursuite = ""; return; }
            if (commandees == 0)
            {
                if (semees.Count == 0) { poursuite = ""; return; } // le joueur a repris la main
                // Toutes trop loin du mécha : l'ordre tient toujours, il suffit de se rapprocher.
                if (!tropLoinDit) { tropLoinDit = true; dire(151, "", ""); }
                return;
            }
            tropLoinDit = false;
            FleetComponent[] flottes = Flottes(j, sol);
            for (int i = 0; i < c.fleetCount && libre == 0; i++)
                if (c.moduleFleets[i].fleetId > 0 && c.moduleFleets[i].inCommand && flottes[c.moduleFleets[i].fleetId].target.id <= 0) libre = c.moduleFleets[i].fleetId;
            if (libre == 0) return;
            if (j.mecha.EnergyIsLow()) { poursuite = ""; dire(152, "", ""); return; }
            SkillTarget t;
            double d;
            VectorLF3 depuis = PosFlotte(j, sol, libre);
            bool trouve = ChercherCible(j, sol, poursuite, poursuiteRuche, poursuiteCentre, depuis, out t, out d);
            TypeCible type = TypeDe(poursuite);
            if (!trouve && type != null)
            {
                // Type terminé : on le dit, et la flotte continue sur le plus proche en attendant l'ordre suivant.
                if (Compter(sol ? j.factory.planetId : poursuiteRuche)[poursuite] == 0)
                {
                    // Le jeu annonce déjà la perte d'un noyau (codes 18 et 19).
                    if (type.Cle == "noyau") dire(159, "", ""); else dire(156, "", Plus(type));
                }
                poursuite = "tout";
                if (!sol) c.attackBuilding = true;
                trouve = ChercherCible(j, sol, poursuite, poursuiteRuche, poursuiteCentre, depuis, out t, out d);
            }
            // La mort de la graine est déjà annoncée ; la suivante est toujours très loin.
            if (poursuite == "graine" && (!trouve || d > 5 * Portee(false))) { poursuite = ""; return; }
            if (!trouve) { poursuite = ""; dire(153, "", ""); return; }
            if (d > Portee(sol))
            {
                if (sol) { poursuite = ""; dire(151, "", ""); return; }
                if (!horsPortee) { horsPortee = true; dire(151, "", ""); }
                return;
            }
            horsPortee = false;
            Viser(j, sol, t, true);
        }

        // ---------- Dernière planète, retour de la flotte et évasion ----------
        static int dernierePlanete, planetePrecedente;
        static GameData dernierePour;
        static int evasion;          // 0 rien ; 1 la flotte revient vers le mécha ; 2 elle rentre, le joueur attend pour sauter ; 3 elle rentre, sans saut prévu
        static int evasionSecondes;
        static GameData evasionPour;

        // Dernière planète où le joueur a posé le pied ; s'il est encore dessus, celle d'avant (Zikfreed, 9/12 :
        // « retour vers la dernière planète » depuis une planète = celle d'avant). Sinon la plus proche où il a une usine.
        static int DernierePlanete()
        {
            Player j = GameMain.mainPlayer;
            int ici = !j.sailing && GameMain.localPlanet != null ? GameMain.localPlanet.astroId : 0;
            if (dernierePour == GameMain.data)
            {
                if (dernierePlanete > 0 && dernierePlanete != ici) return dernierePlanete;
                if (planetePrecedente > 0 && planetePrecedente != ici) return planetePrecedente;
            }
            VectorLF3 pos = j.uPosition;
            return Usines("").Where(f => f.entityCount > 0 && f.planet.astroId != ici).OrderBy(f => (f.planet.uPosition - pos).magnitude).Select(f => f.planet.astroId).FirstOrDefault();
        }

        static int FlottesDehors(out double distance)
        {
            Player j = GameMain.mainPlayer;
            int n = 0;
            distance = 0;
            foreach (bool sol in new bool[] { false, true })
            {
                if (sol && j.factory == null) continue;
                CombatModuleComponent c = ModuleDe(j, sol);
                for (int i = 0; c != null && i < c.fleetCount; i++)
                {
                    if (c.moduleFleets[i].fleetId <= 0) continue;
                    n++;
                    if (!sol) distance = Math.Max(distance, (PosFlotte(j, false, c.moduleFleets[i].fleetId) - j.uPosition).magnitude);
                }
            }
            return n;
        }

        static void AttendreFlotte(int etape) { evasion = etape; evasionSecondes = 0; evasionPour = GameMain.data; }

        static string Evasion(Player j)
        {
            double d;
            bool flotte = FlottesDehors(out d) > 0;
            PlayerNavigation nav = j.navigation;
            int avant = nav.indicatorAstroId, cap = DernierePlanete();
            if (flotte) { Rappeler(); AttendreFlotte(1); }
            string r = T("Évasion");
            if (cap > 0 && RepereAutorise && (GameMain.localPlanet == null || j.sailing))
            {
                nav.indicatorAstroId = cap;
                r += T(". Cap sur {0}", NomAstre(cap));
                EtatVol e = LireVol();
                Astre a = e == null ? null : Copilote.RucheSurTrajet(e);
                if (a != null) r += T(". Attention, {0} est sur la route", a.Nom);
            }
            Retenir(delegate { evasion = 0; nav.indicatorAstroId = avant; return T("Évasion annulée"); });
            return r + (flotte ? T(". La flotte revient") : "");
        }

        // Chaque seconde.
        public static void SuivreRetour(Action<int, string, string> dire)
        {
            Player j = GameMain.mainPlayer;
            if (!j.sailing && GameMain.localPlanet != null && (dernierePour != GameMain.data || dernierePlanete != GameMain.localPlanet.astroId))
            {
                planetePrecedente = dernierePour == GameMain.data ? dernierePlanete : 0;
                dernierePlanete = GameMain.localPlanet.astroId; dernierePour = GameMain.data;
            }
            if (evasion == 0) return;
            if (evasionPour != GameMain.data || !j.isAlive || ++evasionSecondes > 120) { evasion = 0; return; }
            double d;
            int n = FlottesDehors(out d);
            if (evasion == 1 && n > 0)
            {
                // Toute proche, trop longue à revenir, ou joueur déjà en distorsion : on la fait rentrer.
                if (d > 2000 && evasionSecondes < 20 && !j.warping) return;
                Rentrer();
                evasion = 2;
                return;
            }
            if (n > 0) return;
            dire(evasion == 3 || j.warping ? 157 : 158, "", "");
            evasion = 0;
        }
    }
}
