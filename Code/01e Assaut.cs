// Décompte des vagues spatiales de la Nuée des ombres : « arrivée dans 1 minute », « 30 secondes »...
// La classe Assaut ne touche à aucun objet du jeu et se teste à part. La lecture du jeu est en bas, sur le fil principal.
using System;
using System.Collections.Generic;
using System.Globalization;

namespace JarvisDSP
{
    class Assaut
    {
        static readonly double[] Paliers = { 120, 60, 30, 10 };
        const double Arrivee = 3000; // distance à la surface où l'on considère la vague arrivée

        public string Lieu = "";
        double debut, dernierTemps, derniereDistance = -1, vitesse, mini = double.MaxValue;
        int palier, stables;
        bool annonce, arrivee;

        // À appeler environ chaque seconde. distance = vaisseau le plus proche de la surface visée.
        public void Suivre(double temps, double distance, int vaisseaux, Action<int, string, string> dire)
        {
            if (derniereDistance < 0) debut = temps;
            else if (temps > dernierTemps)
            {
                double v = (derniereDistance - distance) / (temps - dernierTemps);
                // Moyenne glissante ; un changement de vaisseau de tête ne doit pas fausser l'estimation.
                stables = vitesse > 0 && Math.Abs(v - vitesse) < 0.02 * vitesse ? stables + 1 : 0;
                vitesse = vitesse == 0 ? v : vitesse * 0.7 + v * 0.3;
            }
            else return; // partie en pause
            derniereDistance = distance;
            dernierTemps = temps;
            mini = Math.Min(mini, distance);
            if (arrivee) return;
            if (distance < Arrivee) { arrivee = true; dire(142, Lieu, ""); return; }
            if (temps - debut < 4 || vitesse < 20) return; // pas encore vraiment en route
            double reste = (distance - Arrivee) / vitesse;
            if (!annonce)
            {
                // Ils accélèrent encore : le temps serait faux (11 minutes, puis 2). On attend, sauf si c'est proche.
                if (stables < 5 && reste > Paliers[0]) return;
                annonce = true;
                while (palier < Paliers.Length && Paliers[palier] >= reste * 0.8) palier++; // paliers déjà passés ou trop proches de cette annonce
                dire(140, Lieu, "vaisseaux=" + vaisseaux + ",temps=" + Secondes(reste));
                return;
            }
            if (palier >= Paliers.Length || reste > Paliers[palier]) return;
            while (palier + 1 < Paliers.Length && Paliers[palier + 1] >= reste) palier++; // un seul message si l'estimation saute
            dire(141, Lieu, "temps=" + Secondes(Paliers[palier]));
            palier++;
        }

        // Plus aucun vaisseau en route : détruits avant l'arrivée, ou attaque finie.
        public void Finir(Action<int, string, string> dire)
        {
            if (annonce || arrivee) dire(arrivee ? 144 : 143, Lieu, "");
        }

        static string Secondes(double s) { return Math.Round(Math.Max(1, s)).ToString(CultureInfo.InvariantCulture); }
    }

    static partial class Rapport
    {
        static readonly Dictionary<int, Assaut> assauts = new Dictionary<int, Assaut>(); // par ruche
        static GameData assautsPour;
        static double tempsAssauts;

        // Combat en cours : vague ennemie en route, ou une de nos flottes dehors.
        public static bool EnCombat()
        {
            if (assauts.Count > 0) return true;
            Mecha m = GameMain.mainPlayer.mecha;
            foreach (CombatModuleComponent c in new CombatModuleComponent[] { m.spaceCombatModule, m.groundCombatModule })
                for (int i = 0; c != null && i < c.fleetCount; i++)
                    if (c.moduleFleets[i].fleetId > 0) return true;
            return false;
        }

        public static void SuivreAssauts(Action<int, string, string> dire)
        {
            double temps = GameMain.gameTick / 60.0;
            // Autre partie, ou même partie rechargée plus tôt : on oublie tout, sans annonce.
            if (assautsPour != GameMain.data || temps < tempsAssauts) { assauts.Clear(); assautsPour = GameMain.data; }
            tempsAssauts = temps;
            SpaceSector sec = GameMain.data.spaceSector;
            if (sec == null || !sec.isCombatMode) return;
            HashSet<int> actives = new HashSet<int>(), etoiles = new HashSet<int>();
            foreach (PlanetFactory f in Usines(""))
            {
                if (!etoiles.Add(f.planet.star.index)) continue;
                foreach (EnemyDFHiveSystem h in Ruches(f.planet.star))
                {
                    if (!h.isAlive) continue;
                    int n = 0, cible = 0;
                    double mini = double.MaxValue;
                    for (int i = 1; i < h.units.cursor; i++)
                    {
                        EnemyUnitComponent u = h.units.buffer[i];
                        if (u.id != i || u.enemyId <= 0) continue;
                        EnemyData x = sec.enemyPool[u.enemyId];
                        if (x.id != u.enemyId || !x.isAssaultingUnit) continue;
                        int id = u.assaults.targetAstroId;
                        PlanetData p = id > 0 && id < 1000000 && id % 100 != 0 ? GameMain.galaxy.PlanetById(id) : null;
                        if (p == null) continue;
                        VectorLF3 pos;
                        sec.TransformFromAstro(x.astroId, out pos, x.pos);
                        n++;
                        double d = Math.Max(0, (pos - p.uPosition).magnitude - p.realRadius);
                        if (d < mini) { mini = d; cible = id; }
                    }
                    if (n == 0) continue;
                    actives.Add(h.hiveAstroId);
                    Assaut a;
                    if (!assauts.TryGetValue(h.hiveAstroId, out a)) assauts[h.hiveAstroId] = a = new Assaut();
                    a.Lieu = NomAstre(cible);
                    a.Suivre(temps, mini, n, dire);
                }
            }
            foreach (int id in new List<int>(assauts.Keys))
                if (!actives.Contains(id)) { assauts[id].Finir(dire); assauts.Remove(id); }
        }
    }
}
