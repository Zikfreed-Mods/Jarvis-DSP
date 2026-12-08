// Lecture du vol d'Icarus et repère de destination. À n'appeler que depuis le fil principal du jeu.
// Pose aussi le repère de navigation, le même que celui posé d'un clic sur la carte stellaire. Jamais de pilotage.
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace JarvisDSP
{
    static partial class Rapport
    {
        public static bool RepereAutorise = true;
        static int devinee; // étoile visée en distorsion quand aucun repère n'est posé

        static IEnumerable<KeyValuePair<int, string>> Lieux()
        {
            foreach (StarData s in GameMain.galaxy.stars)
            {
                if (s == null) continue;
                foreach (PlanetData p in s.planets) if (p != null) yield return new KeyValuePair<int, string>(p.astroId, p.displayName);
                yield return new KeyValuePair<int, string>(s.astroId, s.displayName);
            }
        }

        // Planètes et étoiles où le joueur a une usine, qu'il a renommées, ou du système où il se trouve : reconnues en priorité à la voix.
        static string ListeLieux()
        {
            HashSet<int> miens = new HashSet<int>(Usines("").Where(f => f.entityCount > 0).Select(f => f.planet.astroId)); // « ** » : mes planètes
            HashSet<int> connus = new HashSet<int>(Usines("").Select(f => f.planet.star.index));
            if (GameMain.localStar != null) connus.Add(GameMain.localStar.index);
            foreach (StarData s in GameMain.galaxy.stars)
                if (s != null && (!string.IsNullOrEmpty(s.overrideName) || s.planets.Any(p => p != null && !string.IsNullOrEmpty(p.overrideName)))) connus.Add(s.index);
            return "LIEUX\n" + string.Join("\n", Lieux().Select(x => (miens.Contains(x.Key) ? "**" : connus.Contains(x.Key / 100 - 1) ? "*" : "") + x.Value).Distinct().ToArray());
        }

        // ---------- Ruches ----------
        static readonly string[] Lettres = { "alpha", "bêta", "gamma", "delta", "epsilon", "zêta", "êta", "thêta", "iota", "kappa", "lambda", "mu" };
        static string NomRuche(EnemyDFHiveSystem h) { return T("la ruche {0}", Lettres[h.hiveOrbitIndex % Lettres.Length]); }
        static VectorLF3 PosRuche(EnemyDFHiveSystem h) { return GameMain.data.spaceSector.astros[h.hiveAstroId - 1000000].uPos; }

        static IEnumerable<EnemyDFHiveSystem> Ruches(StarData s)
        {
            EnemyDFHiveSystem[] t = GameMain.data.spaceSector.dfHives;
            if (s == null || t == null || s.index >= t.Length) yield break;
            for (EnemyDFHiveSystem h = t[s.index]; h != null; h = h.nextSibling) yield return h;
        }

        static Astre NouvelAstre(int genre, int id, VectorLF3 pos, double rayon)
        {
            VectorLF3 d = pos - GameMain.mainPlayer.uPosition;
            Astre a = new Astre();
            a.Genre = genre; a.Id = id; a.X = d.x; a.Y = d.y; a.Z = d.z; a.Rayon = rayon;
            return a;
        }

        static void AjouterSysteme(EtatVol e, StarData s)
        {
            if (s == null) return;
            e.Astres.Add(NouvelAstre(0, s.astroId, s.uPosition, 0));
            foreach (PlanetData p in s.planets) if (p != null) e.Astres.Add(NouvelAstre(1, p.astroId, p.uPosition, p.realRadius));
            foreach (EnemyDFHiveSystem h in Ruches(s))
            {
                Astre a = NouvelAstre(2, h.hiveAstroId, PosRuche(h), 0);
                a.Nom = NomRuche(h);
                // Rasée (plus de noyau ni de tourelle) : elle ne menace plus personne, même si le jeu la compte encore.
                a.Vivante = h.isAlive && !(h.realized && h.pbuilders[1].instId == 0 && h.turrets.count == 0);
                e.Astres.Add(a);
            }
        }

        public static string NomAstre(int id)
        {
            if (id > 1000000)
            {
                EnemyDFHiveSystem h = GameMain.data.spaceSector.GetHiveByAstroId(id);
                return h == null ? "" : NomRuche(h);
            }
            if (id <= 0 || id == 1000000) return "";
            PlanetData p = id % 100 != 0 ? GameMain.galaxy.PlanetById(id) : null;
            StarData s = p == null ? GameMain.galaxy.StarById(id / 100) : null;
            return p != null ? p.displayName : s != null ? s.displayName : "";
        }

        public static EtatVol LireVol()
        {
            Player j = GameMain.mainPlayer;
            if (j == null || j.mecha == null || j.controller == null || j.controller.actionSail == null) return null;
            Mecha m = j.mecha;
            PlayerMove_Sail voile = j.controller.actionSail;
            EtatVol e = new EtatVol();
            e.Temps = GameMain.gameTick / 60.0;
            e.EnVol = j.sailing;
            e.Distorsion = j.sailing && j.warping;
            e.Systeme = GameMain.localStar != null ? GameMain.localStar.displayName : "";
            e.DistorsionPossible = m.thrusterLevel >= 3;
            VectorLF3 v = j.uVelocity + voile.currentWarpVelocity;
            e.Vitesse = e.EnVol ? j.uVelocity.magnitude : 0;
            e.VMaxVoile = m.maxSailSpeed;

            double vl = v.magnitude;
            if (e.EnVol && vl > 1) { e.VX = v.x / vl; e.VY = v.y / vl; e.VZ = v.z / vl; }

            UnityEngine.Vector3 nez = Maths.Forward(j.uRotation);
            e.FX = nez.x; e.FY = nez.y; e.FZ = nez.z;

            // Réglage de vitesse en distorsion choisi par le joueur : il change la vitesse et la consommation.
            e.Reglage = e.Distorsion ? Math.Max(0.05, Math.Min(1, voile.warpSpeedControl)) : 1;
            e.VDistorsion = m.maxWarpSpeed;
            e.EtatDistorsion = j.warpState;
            double ratio = voile.energy_scale * m.reactorPowerConsRatio;
            e.ConsoDistorsion = m.warpKeepingPowerPerSpeed * m.maxWarpSpeed * e.Reglage * ratio;
            e.CoutDepart = m.warpStartPowerPerSpeed * m.maxWarpSpeed;
            e.CoutVitesse = m.thrustPowerPerAcc * 3 * ratio;
            e.Energie = m.coreEnergy;
            e.Capacite = m.coreEnergyCap;
            double reserve = m.reactorEnergy;
            if (m.reactorStorage != null)
                foreach (StorageComponent.GRID g in m.reactorStorage.grids)
                {
                    ItemProto p = g.itemId > 0 && g.count > 0 ? LDB.items.Select(g.itemId) : null;
                    if (p != null) reserve += (double)p.HeatValue * g.count;
                }
            e.Autonomie = reserve / Math.Max(1, m.reactorPowerGen);
            e.Recharge = m.corePowerGen + (reserve > 0 ? m.reactorPowerGenEnhanced : 0);
            if (m.warpStorage != null) e.Distorseurs = m.warpStorage.grids.Where(g => g.itemId == 1210).Sum(g => g.count);

            if (VolVersGraine(e, v)) { devinee = 0; AjouterSysteme(e, GameMain.localStar); return e; }
            int id = j.navigation.indicatorAstroId;
            if (NomAstre(id) == "")
            {
                if (!e.Distorsion) devinee = 0;
                else if (devinee == 0) devinee = EtoileDevant(j.uPosition, v, 2);
                id = devinee;
            }
            else devinee = 0;
            e.Cible = NomAstre(id);
            AjouterSysteme(e, GameMain.localStar);
            if (e.Cible == "") return e;
            StarData sc = id > 1000000 ? GameMain.data.spaceSector.GetHiveByAstroId(id).starData : GameMain.galaxy.StarById(id / 100);
            if (sc != GameMain.localStar) AjouterSysteme(e, sc);
            e.CibleId = id;
            e.CibleGenre = id > 1000000 ? 2 : id % 100 == 0 ? 0 : 1;
            AstroData a = id > 1000000 ? GameMain.data.spaceSector.astros[id - 1000000] : GameMain.spaceSector.galaxyAstros[id];
            VectorLF3 d = a.uPos - j.uPosition;
            double longueur = Math.Max(1, d.magnitude);
            e.CX = d.x; e.CY = d.y; e.CZ = d.z;
            e.CibleRayon = a.uRadius;
            e.Distance = Math.Max(0, longueur - a.uRadius);
            VectorLF3 r = v - (a.uPosNext - a.uPos) * 60.0;
            e.Approche = e.EnVol ? (r.x * d.x + r.y * d.y + r.z * d.z) / longueur : 0;
            e.MemeSysteme = sc != null && sc == GameMain.localStar;
            return e;
        }

        // Étoile la plus proche du cap, à quelques degrés près.
        static int EtoileDevant(VectorLF3 pos, VectorLF3 v, double degres)
        {
            double vl = v.magnitude, mieux = Math.Cos(degres * Math.PI / 180);
            int id = 0;
            if (vl < 1) return 0;
            foreach (StarData s in GameMain.galaxy.stars)
            {
                if (s == null || s == GameMain.localStar) continue;
                VectorLF3 d = s.uPosition - pos;
                double c = (d.x * v.x + d.y * v.y + d.z * v.z) / Math.Max(1, d.magnitude) / vl;
                if (c > mieux) { mieux = c; id = s.astroId; }
            }
            return id;
        }

        // Base au sol numéro n (le « #8 » de l'écran des menaces) : celle de la planète où l'on est, sinon la plus menaçante (le même numéro existe sur plusieurs planètes).
        static int PlaneteDeLaBase(int n)
        {
            PlanetFactory f = Usines("").Where(x => x.enemySystem != null && x.entityCount > 0 && n < x.enemySystem.bases.cursor && x.enemySystem.bases.buffer[n] != null && x.enemySystem.bases.buffer[n].id == n)
                .OrderByDescending(x => x.planet == GameMain.localPlanet ? 100 : (double)x.enemySystem.bases.buffer[n].evolve.threat / Math.Max(1, x.enemySystem.bases.buffer[n].evolve.maxThreat)).FirstOrDefault();
            return f == null ? 0 : f.planet.astroId;
        }

        // Menace la plus grave de toutes : attaque en cours d'abord, puis jauge la plus remplie. Ruche -> la ruche, base au sol -> sa planète.
        static int PireMenace(out string quoi)
        {
            int id = 0;
            double pire = -1;
            string nom = "";
            foreach (StarData s in Usines("").Select(f => f.planet.star).Distinct())
                foreach (EnemyDFHiveSystem h in Ruches(s))
                {
                    if (!h.isAlive) continue;
                    double g = (double)h.evolve.threat / Math.Max(1, h.evolve.maxThreat) + (h.hasAssaultingUnit || h.hasIncomingAssaultingUnit ? 10 : 0);
                    if (g > pire) { pire = g; id = h.hiveAstroId; nom = T("Ruche du système {0}", s.displayName); }
                }
            foreach (PlanetFactory f in Usines(""))
            {
                // Comme l'écran des menaces : pas les planètes où le joueur n'a rien construit.
                if (f.enemySystem == null || f.entityCount == 0) continue;
                for (int i = 1; i < f.enemySystem.bases.cursor; i++)
                {
                    DFGBaseComponent x = f.enemySystem.bases.buffer[i];
                    if (x == null || x.id != i || BaseRasee(f, x)) continue;
                    double g = (double)x.evolve.threat / Math.Max(1, x.evolve.maxThreat) + (x.hasAssaultingUnit || x.hasIncomingAssaultingUnit ? 10 : 0);
                    if (g > pire) { pire = g; id = f.planet.astroId; nom = T("Base numéro {0}", i); }
                }
            }
            quoi = id == 0 ? "" : nom + (pire >= 10 ? T(", attaque en cours") : T(", menace à {0}", Pct(pire)));
            return id;
        }

        // « proche », ou la lettre d'une ruche (celle du système, sinon la plus proche de ce nom).
        static int RucheDemandee(string nom)
        {
            VectorLF3 pos = GameMain.mainPlayer.uPosition;
            EnemyDFHiveSystem r = GameMain.galaxy.stars.SelectMany(s => Ruches(s)).Where(h => h.isAlive && (nom == "proche" || Simple(Lettres[h.hiveOrbitIndex % Lettres.Length]) == Simple(nom)))
                .OrderBy(h => (PosRuche(h) - pos).magnitude).FirstOrDefault();
            return r == null ? 0 : r.hiveAstroId;
        }

        static string Itineraire(Dictionary<string, string> a)
        {
            const string titre = "ITINÉRAIRE\n";
            PlayerNavigation nav = GameMain.mainPlayer.navigation;
            if (Arg(a, "balise", "") != "" && RepereAutorise) return titre + ItineraireBalise(Arg(a, "balise", ""));
            string vers = Arg(a, "vers", ""), ruche = Arg(a, "ruche", "");
            bool dernier = Arg(a, "dernier", "") != "", principale = Arg(a, "base", "") != "";
            int numero = Entier(a, "menace", 0), avant = nav.indicatorAstroId, choisi = 0;
            bool devant = Arg(a, "devant", "") != "", grave = Arg(a, "menace", "") == "pire";
            string quoi = numero > 0 ? T("Menace {0}", numero) : "";
            if ((vers != "" || ruche != "" || numero > 0 || grave || devant || dernier || principale || Arg(a, "annule", "") != "") && !RepereAutorise)
                return titre + T("Le repère de navigation est désactivé dans la configuration du mod");
            if (Arg(a, "annule", "") != "")
            {
                nav.indicatorAstroId = 0;
                baliseVisee = 0;
                Retenir(delegate { nav.indicatorAstroId = avant; return avant > 0 ? T("Itinéraire remis") : T("Itinéraire annulé"); });
                return titre + T("Itinéraire annulé");
            }
            if (vers != "")
            {
                List<KeyValuePair<int, string>> l = Lieux().ToList();
                int id = l.Where(x => Simple(x.Value) == Simple(vers)).Select(x => x.Key).FirstOrDefault();
                if (id == 0) id = l.Where(x => Contient(x.Value, vers)).OrderBy(x => x.Value.Length).Select(x => x.Key).FirstOrDefault();
                if (id == 0) return titre + T("Je ne connais pas de planète ou d'étoile de ce nom : {0}", vers);
                // Nom d'une étoile où le joueur n'a qu'une planète : c'est là qu'il veut aller (sauf s'il y est déjà).
                if (id % 100 == 0)
                {
                    List<PlanetFactory> f = Usines("").Where(x => x.entityCount > 0 && x.planet.star.astroId == id).ToList();
                    if (f.Count == 1 && f[0].planet != GameMain.localPlanet) id = f[0].planet.astroId;
                }
                if (GameMain.localPlanet != null && GameMain.localPlanet.astroId == id && !GameMain.mainPlayer.sailing)
                    return titre + T("Tu es déjà sur {0}", GameMain.localPlanet.displayName);
                choisi = id;
            }
            else if (principale)
            {
                int n;
                PlanetFactory b = BasePrincipale(out n);
                if (b == null) return titre + T("Tu n'as encore aucune usine");
                choisi = b.planet.astroId;
                if (GameMain.localPlanet != null && GameMain.localPlanet.astroId == choisi && !GameMain.mainPlayer.sailing) return titre + T("Tu es déjà dessus");
            }
            else if (dernier)
            {
                choisi = DernierePlanete();
                if (choisi == 0) return titre + T("Je ne connais pas encore ta dernière planète");
                if (GameMain.localPlanet != null && GameMain.localPlanet.astroId == choisi && !GameMain.mainPlayer.sailing) return titre + T("Tu es déjà dessus");
            }
            else if (numero > 0)
            {
                choisi = PlaneteDeLaBase(numero);
                if (choisi == 0) return titre + T("Je ne trouve pas la menace numéro {0}", numero);
            }
            else if (grave)
            {
                choisi = PireMenace(out quoi);
                if (choisi == 0) return titre + T("Aucune menace dans tes systèmes");
            }
            else if (ruche != "")
            {
                choisi = RucheDemandee(ruche);
                if (choisi == 0) return titre + T("Je ne trouve pas cette ruche");
            }
            else if (devant)
            {
                Player j = GameMain.mainPlayer;
                if (!j.sailing) return titre + T("Il faut être en vol dans l'espace");
                choisi = EtoileDevant(j.uPosition, j.uRotation * Vector3.forward, 10);
                if (choisi == 0) return titre + T("Aucune étoile droit devant");
            }
            if (choisi != 0)
            {
                nav.indicatorAstroId = choisi;
                baliseVisee = 0;
                Retenir(delegate { nav.indicatorAstroId = avant; return avant > 0 && NomAstre(avant) != "" ? T("Retour au cap précédent, {0}", NomAstre(avant)) : T("Itinéraire annulé"); });
            }
            EtatVol e = LireVol();
            if (e == null || e.Cible == "") return titre + T("Aucun itinéraire en cours");
            return titre + (quoi != "" ? quoi + ". " : "") + (choisi != 0 ? T("Cap sur {0}", Copilote.Phrase(e)) : Copilote.Phrase(e));
        }
    }
}
