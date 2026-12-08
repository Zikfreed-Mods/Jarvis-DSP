// Ordres vocaux : mode combat, flotte, annuler, et touches du clavier. À n'appeler que depuis le fil principal du jeu.
// Chaque ordre passe par les mêmes fonctions du jeu que ses boutons. Rien ne part sans une demande du joueur.
using System;
using System.Collections.Generic;
using System.Linq;

namespace JarvisDSP
{
    static partial class Rapport
    {
        public static bool CombatAutorise = true;
        static Func<string> defaire;        // annule le dernier ordre
        static GameData defairePour;        // partie concernée : jamais d'annulation dans une autre partie

        static void Retenir(Func<string> f) { defaire = f; defairePour = GameMain.data; }

        static string Annuler()
        {
            Func<string> f = defairePour == GameMain.data ? defaire : null;
            defaire = null;
            return "ANNULER\n" + (f == null ? T("Rien à annuler") : f());
        }

        // ---------- Combat ----------
        static string Combat(Dictionary<string, string> a)
        {
            const string titre = "COMBAT\n";
            if (!CombatAutorise) return titre + T("Les ordres de combat sont désactivés (fenêtre de réglage de la voix)");
            Player j = GameMain.mainPlayer;
            if (!j.isAlive) return titre + T("Le mécha est détruit");
            switch (Arg(a, "ordre", ""))
            {
                case "mode":
                {
                    if (j.warping) return titre + T("Impossible en distorsion");
                    bool deja = j.combatState;
                    if (!deja) UIRoot.instance.uiGame.On_Z_Switch();
                    if (!j.combatState) return titre + T("Ferme d'abord la fenêtre ouverte");
                    string r = Lancer(j);
                    Retenir(delegate { Rentrer(); QuitterCombat(); return T("Mode combat annulé, la flotte rentre"); });
                    return titre + T("Mode combat. {0}", r);
                }
                case "quitter": QuitterCombat(); return titre + T("Fin du mode combat");
                case "lancer":
                {
                    CombatModuleComponent c = Module(j, Arg(a, "unites", ""));
                    List<int> cochees = new List<int>();
                    // « deux » : celle au sol et celle de l'espace.
                    string r = Arg(a, "unites", "") != "deux" ? Lancer(j, Arg(a, "unites", ""), cochees)
                        : (j.sailing ? "" : T("Au sol : {0}. ", Lancer(j))) + T("Dans l'espace : {0}", Lancer(j, "spatiale", cochees));
                    // Décocher une unité la fait rentrer toute seule : le jeu s'en charge.
                    Retenir(delegate { string x = Rentrer(); foreach (int i in cochees) c.moduleFleets[i].fleetEnabled = false; return x; });
                    return titre + r;
                }
                case "etat": return titre + (j.sailing ? "" : EtatFlotte(j, j.mecha.groundCombatModule, T("Flotte au sol")) + ". ") + EtatFlotte(j, j.mecha.spaceCombatModule, T("Flotte spatiale"));
                // Pas de rapport ici : réponses courtes en plein combat. Il arrive tout seul à la fin.
                case "rappeler": evasion = 0; return titre + Rappeler();
                case "rentrer":
                {
                    string r = Rentrer();
                    if (r == T("La flotte rentre")) AttendreFlotte(3);
                    return titre + r;
                }
                case "evasion": return titre + Evasion(j);
                case "scan": return titre + Scanner(j, Arg(a, "ruche", ""), Arg(a, "lieu", "") == "sol");
                case "reserves": return titre + Reserves(Arg(a, "ruche", ""));
                case "rapport": return titre + RapportCourt();
                case "pertes": return titre + RapportDemande();
                case "attaquer": return titre + Attaquer(j, Arg(a, "cible", "ruche"), Arg(a, "ruche", ""), Arg(a, "lieu", ""));
                default: return titre + T("Ordres : mode, quitter, lancer, rappeler, rentrer, evasion, scan, reserves, rapport, pertes, attaquer, etat");
            }
        }

        static void QuitterCombat()
        {
            if (GameMain.mainPlayer.combatState) UIRoot.instance.uiGame.On_Z_Switch();
        }

        // « spatiale » : la flotte spatiale, même avec le mécha au sol (le jeu le permet).
        static CombatModuleComponent Module(Player j, string unites) { return j.sailing || unites == "spatiale" ? j.mecha.spaceCombatModule : j.mecha.groundCombatModule; }
        static string Unite(int i) { return ((char)('A' + i)).ToString(); }

        static string EtatFlotte(Player j, CombatModuleComponent c, string nom)
        {
            if (c == null || c.fleetCount == 0) return T("{0} indisponible", nom);
            List<string> dehors = new List<string>(), pretes = new List<string>(), arret = new List<string>(), vides = new List<string>();
            for (int i = 0; i < c.fleetCount; i++)
                (!c.moduleFleets[i].fleetEnabled ? arret : !c.FleetHasFighter(i) ? vides : c.moduleFleets[i].fleetId > 0 ? dehors : pretes).Add(Unite(i));
            if (dehors.Count == c.fleetCount) return T("{0} : toutes dehors", nom);
            if (pretes.Count == c.fleetCount) return T("{0} : toutes prêtes", nom);
            Func<string, List<string>, string> dire = (t, l) => l.Count == 0 ? "" : ". " + t + " : " + string.Join(", ", l.ToArray());
            return nom + dire(T("Dehors"), dehors) + (pretes.Count > 3 ? T(". Prêtes : {0}", pretes.Count) : dire(T("Prêtes"), pretes)) + dire(T("Décochées"), arret) + dire(T("Sans vaisseau"), vides);
        }

        static string Lancer(Player j) { return Lancer(j, "", new List<int>()); }

        // Comme le bouton « tout déployer » : flotte spatiale en vol, flotte au sol sinon.
        // unites : vide = celles qui sont cochées ; toutes = coche aussi les autres ; moitie ; ou la lettre d'une unité.
        static string Lancer(Player j, string unites, List<int> cochees)
        {
            if (j.warping) return T("Pas de flotte en distorsion");
            CombatModuleComponent c = Module(j, unites);
            bool espace = c == j.mecha.spaceCombatModule;
            if (c == null || c.fleetCount == 0) return T("Aucune flotte disponible");
            if (!c.moduleEnabled) return T("La flotte est désactivée dans l'écran de combat");
            if (!j.mecha.CheckLaunchFleetCondition(espace)) return T("Impossible de sortir la flotte ici");
            int lancees = 0, dehors = 0, seule = unites.Length == 1 ? char.ToUpperInvariant(unites[0]) - 'A' : -1;
            int maximum = unites == "moitie" ? (c.fleetCount + 1) / 2 : c.fleetCount;
            if (unites.Length == 1 && (seule < 0 || seule >= c.fleetCount)) return T("Je ne connais pas l'unité {0}", unites);
            List<string> decochees = new List<string>();
            for (int i = 0; i < c.fleetCount && lancees + dehors < maximum; i++)
            {
                if ((seule >= 0 && i != seule) || !c.FleetHasFighter(i)) continue;
                if (!c.moduleFleets[i].fleetEnabled)
                {
                    if (unites != "toutes" && seule < 0) { decochees.Add(Unite(i)); continue; }
                    c.moduleFleets[i].fleetEnabled = true;
                    cochees.Add(i);
                }
                if (c.moduleFleets[i].fleetId > 0) { dehors++; c.moduleFleets[i].inCommand = true; continue; }
                if (j.mecha.EnergyNearEmpty()) return T("Énergie du mécha trop basse");
                c.LaunchFleet(i, espace ? null : j.factory, j);
                c.moduleFleets[i].inCommand = true;
                lancees++;
            }
            string reste = decochees.Count == 0 || unites == "moitie" ? "" : T(". Unité décochée : {0}", string.Join(", ", decochees.ToArray()));
            if (lancees == 0) return (dehors > 0 ? (seule >= 0 ? T("L'unité {0} est déjà dehors", Unite(seule)) : T("La flotte est déjà dehors")) : T("Aucun vaisseau prêt")) + reste;
            return (seule >= 0 ? T("Unité {0} lancée", Unite(seule)) : lancees == 1 ? T("Une unité lancée") : T("{0} unités lancées", lancees)) + reste;
        }

        // Arrête l'attaque : la flotte reste dehors, en formation autour du mécha.
        static string Rappeler()
        {
            Mecha m = GameMain.mainPlayer.mecha;
            poursuite = "";
            int n = 0;
            foreach (CombatModuleComponent c in new CombatModuleComponent[] { m.spaceCombatModule, m.groundCombatModule })
            {
                if (c == null) continue;
                for (int i = 0; i < c.fleetCount; i++)
                    if (c.moduleFleets[i].fleetId > 0) { c.CancelFleetOrder(i); c.moduleFleets[i].inCommand = true; n++; }
            }
            return n == 0 ? T("Aucune flotte dehors") : T("La flotte revient");
        }

        // Retour au hangar du mécha, comme le clic droit sur l'unité.
        static string Rentrer()
        {
            Mecha m = GameMain.mainPlayer.mecha;
            poursuite = "";
            int n = 0;
            foreach (CombatModuleComponent c in new CombatModuleComponent[] { m.spaceCombatModule, m.groundCombatModule })
            {
                if (c == null) continue;
                for (int i = 0; i < c.fleetCount; i++)
                    if (c.moduleFleets[i].fleetId > 0) { c.RecycleFleet(i); n++; }
            }
            return n == 0 ? T("Aucune flotte dehors") : T("La flotte rentre");
        }

        // ---------- Défense de la planète où l'on est ----------
        // Les deux chiffres du jeu : « couverture » = part de la planète protégée. « Remplissage » n'est pas dit, pour rester court.
        static string Couverture(PlanetATField b)
        {
            if (b.physicsArgs == null || b.physicsMeshVertsOriginal == null) return "";
            return b.generatorCount > 1 ? T(", couvre {0} de la planète avec {1} générateurs", Pct(b.globeDefenceCoveryRatio), b.generatorCount)
                                        : T(", couvre {0} de la planète avec {1} générateur", Pct(b.globeDefenceCoveryRatio), b.generatorCount);
        }

        static string Defense()
        {
            const string titre = "DÉFENSE\n";
            PlanetFactory f = GameMain.mainPlayer.factory;
            if (f == null) return titre + T("Il faut être sur une planète");
            int tourelles = 0, vides = 0, bases = 0, pire = 0, attaques = 0;
            for (int i = 1; i < f.defenseSystem.turrets.cursor; i++)
            {
                TurretComponent t = f.defenseSystem.turrets.buffer[i];
                if (t.id != i) continue;
                tourelles++;
                if (t.type != ETurretType.Laser && t.itemCount <= 0 && t.bulletCount <= 0) vides++;
            }
            double max = -1;
            for (int i = 1; f.enemySystem != null && i < f.enemySystem.bases.cursor; i++)
            {
                DFGBaseComponent x = f.enemySystem.bases.buffer[i];
                if (x == null || x.id != i || BaseRasee(f, x)) continue;
                bases++;
                if (x.hasAssaultingUnit || x.hasIncomingAssaultingUnit) attaques++;
                double g = (double)x.evolve.threat / Math.Max(1, x.evolve.maxThreat);
                if (g > max) { max = g; pire = i; }
            }
            PlanetATField b = f.planetATField;
            return titre + f.planet.displayName + ". " + (attaques > 0 ? T("Attaque en cours. ") : "")
                 + (vides > 0 ? T("{0} tourelles, {1} sans munitions", tourelles, vides) : T("{0} tourelles, toutes armées", tourelles)) + ". "
                 + (b == null || b.energyMax <= 0 ? T("Pas de bouclier") : T("Bouclier chargé à {0}", Pct((double)b.energy / b.energyMax)) + Couverture(b)) + ". "
                 + (bases == 0 ? T("Aucune base ennemie active") : bases > 1 ? T("{0} bases ennemies, la plus menaçante est la numéro {1}, à {2}", bases, pire, Pct(max)) : T("{0} base ennemie, la numéro {1}, à {2}", bases, pire, Pct(max)))
                 + (Rasees(f) == 0 ? "" : ". " + Trous(f));
        }

        // ---------- Touches du clavier, avec les réglages du joueur ----------
        static string ToucheDe(BuiltinKey k)
        {
            CombineKey[] perso = VFInput.override_keys;
            bool change = perso != null && k.id >= 0 && k.id < perso.Length && !perso[k.id].IsNull();
            return (change ? perso[k.id] : k.key).ToString().Trim();
        }

        static string Touches()
        {
            return "TOUCHES\n" + string.Join("\n", DSPGame.key.builtinKeys.Select(k => k.id + "|" + TouchesJarvis.Nom(k) + "|" + ToucheDe(k)).ToArray());
        }

        static string Touche(int id)
        {
            foreach (BuiltinKey k in DSPGame.key.builtinKeys)
                if (k.id == id) return "TOUCHE\n" + TouchesJarvis.Nom(k) + " : " + ToucheDe(k);
            return "TOUCHE\n" + T("Je ne connais pas cette touche");
        }
    }
}
