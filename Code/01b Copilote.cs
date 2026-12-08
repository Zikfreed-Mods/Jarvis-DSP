// Copilote de vol : estimations de trajet et annonces (distorsion, arrivée, recharge, ruche sur la route, combustible).
// Ne pilote jamais. Ce fichier ne touche à AUCUN objet du jeu : il reçoit un état et se teste sans le jeu.
using System;
using System.Collections.Generic;
using System.Globalization;

namespace JarvisDSP
{
    // Astre qui freine la distorsion. Position relative à Icarus. Genre : 0 étoile, 1 planète, 2 ruche.
    // Dans la liste, chaque étoile précède ses planètes et ses ruches.
    class Astre
    {
        public int Genre, Id;
        public double X, Y, Z, Rayon;
        public string Nom = "";
        public bool Vivante; // ruche active
    }

    // Photo du vol à un instant donné. Distances en mètres du jeu, énergies en joules, puissances en watts.
    class EtatVol
    {
        public double Temps;               // secondes
        public bool EnVol, Distorsion, MemeSysteme, DistorsionPossible;
        public string Cible = "", Systeme = "";
        public int CibleId, CibleGenre;    // 0 étoile, 1 planète, 2 ruche, 3 graine
        public double CX, CY, CZ, CibleRayon; // position de la cible relative à Icarus
        public double VX, VY, VZ;          // direction du vol
        public double FX, FY, FZ;          // direction du nez du vaisseau
        public double Distance, Approche;  // vers la cible
        public double Vitesse, VMaxVoile;
        public double VDistorsion;         // vitesse maximale du moteur de distorsion
        public double Reglage = 1;         // vitesse choisie par le joueur, 0 à 1
        public double EtatDistorsion;      // montée en régime, 0 à 1
        public double Energie, Capacite, Recharge;       // cœur du mécha
        public double ConsoDistorsion, CoutDepart;       // puissance en distorsion ; énergie pour y entrer
        public double CoutVitesse;                       // énergie par m/s de changement de vitesse
        public int Distorseurs;
        public double Autonomie;           // secondes de combustible à pleine puissance du réacteur
        public List<Astre> Astres = new List<Astre>();
    }

    class Trajet
    {
        public double Temps, Recharge;   // secondes ; Recharge = total des temps d'attente
        public int Arrets;               // -1 = impossible avec ce cœur
        public bool Distorsion, ManqueDistorseurs;
    }

    static class Copilote
    {
        public const double UA = 40000, AL = 2400000;

        static double Borne(double x) { return x < 0 ? 0 : x > 1 ? 1 : x; }
        static double Pleine(EtatVol e) { return Math.Max(1, e.VDistorsion * (Math.Pow(1001, e.Reglage) - 1) / 1000); }

        // Trajet en ligne droite avec les formules du jeu : montée en régime de 3 s, freinage près des étoiles, planètes et ruches,
        // sortie automatique près d'une planète. Étoile : fin à 2 UA. Ruche : fin au bord de sa zone de freinage.
        // Graine : fin au moment exact où couper, car rien ne freine en plein vide.
        public static double Simuler(EtatVol e, out double energie)
        {
            double cx = e.CX, cy = e.CY, cz = e.CZ, l = Math.Sqrt(cx * cx + cy * cy + cz * cz);
            if (l < 1) { cx = l = e.Distance + e.CibleRayon; cy = cz = 0; }
            if (l < 1) { energie = 0; return 0; }
            double ux = cx / l, uy = cy / l, uz = cz / l, s = 0, t = 0, regime = e.Distorsion ? e.EtatDistorsion : 0;
            const double dt = 0.05;
            energie = 0;
            for (int n = 0; n < 12000; n++)
            {
                double frein = 0, libre = l - s - 1.8e6;
                bool systeme = false, dedans = false;
                foreach (Astre a in e.Astres)
                {
                    double x = a.X - ux * s, y = a.Y - uy * s, z = a.Z - uz * s;
                    if (a.Genre != 0 && !systeme) continue;
                    double d = Math.Max(1, Math.Sqrt(x * x + y * y + z * z)), face = (x * ux + y * uy + z * uz) / d, f;
                    if (a.Genre == 0)
                    {
                        systeme = d < 1.8e6;
                        dedans |= systeme;
                        if (face > 0) libre = Math.Min(libre, d - 1.8e6);
                        if (!systeme) continue;
                        f = Math.Pow(Borne(1 - (d - 80000) / 2400000), 2) * 0.36 * Borne(face + 0.7);
                    }
                    else if (a.Genre == 1) f = Math.Pow(Borne(1 - (d - a.Rayon - 3000) / 160000), 2.5) * 0.68 * Borne(face + 2);
                    else f = Math.Pow(Borne(1 - (d - 7500) / 40000), 2.5) * 0.68 * Borne(face + 0.5);
                    if (f > frein) frein = f;
                }
                double v = e.VDistorsion * (Math.Pow(1001, regime * (1 - frein) * e.Reglage) - 1) / 1000 + Math.Max(1, e.Vitesse);
                double fin = e.CibleGenre == 1 ? e.CibleRayon + Math.Min(500 + 0.1 * v, 4000) : e.CibleGenre == 2 ? 47500 : 80000;
                if (e.CibleGenre == 3)
                {
                    fin = Arret(e, regime * (1 - frein));
                    if (l - s - fin < v * dt) return t + Math.Max(0, l - s - fin) / v;
                    libre = Math.Min(libre, l - s - fin - v * dt);
                }
                if (l - s <= fin) return t;
                if (regime >= 1 && !dedans && libre > v * dt)
                {
                    // Plein régime entre deux étoiles : d'un seul pas.
                    t += libre / v;
                    energie += e.ConsoDistorsion * libre / v;
                    s += libre + 1;
                    continue;
                }
                s += v * dt;
                t += dt;
                energie += e.ConsoDistorsion * regime * (1 - frein) * dt;
                regime = Math.Min(1, regime + 0.334 * dt);
            }
            return t + Math.Max(0, l - s) / Pleine(e);
        }

        // Distance encore parcourue après avoir coupé : le régime tombe de 1 à 0 en 15 images.
        static double Arret(EtatVol e, double regime)
        {
            double m = 0;
            for (; regime > 0; regime -= 0.0667) m += e.VDistorsion * (Math.Pow(1001, regime * e.Reglage) - 1) / 1000 / 60;
            return m;
        }

        // ---------- Compte à rebours vers une graine : trois bips courts, couper au bip long ----------
        const double Rythme = 0.6, Avance = 0.12; // Avance : retard du son, et mieux vaut s'arrêter juste avant que juste après
        static double coupe = -1;                  // instant où couper, -1 = aucun
        static int bips;
        static bool pointee, viseeDite;            // on a déjà visé la graine pendant ce saut ; « recentre » déjà dit

        // Couper au plus près d'elle, même si on passe à côté : on compte la distance le long de notre route.
        static double TempsCoupe(EtatVol e, double devant)
        {
            double x = e.CX, y = e.CY, z = e.CZ, d = e.Distance, depense, long_ = Math.Max(1, devant);
            e.CX = e.VX * long_; e.CY = e.VY * long_; e.CZ = e.VZ * long_; e.Distance = long_;
            double t = Simuler(e, out depense);
            e.CX = x; e.CY = y; e.CZ = z; e.Distance = d;
            return t;
        }

        // Pour le journal technique : secondes avant le bip long.
        public static double AvantBip(double temps) { return coupe < 0 ? -1 : coupe - temps; }

        // Appelé à chaque image. 0 rien, 1 bip court, 2 bip long.
        public static int Bip(double temps)
        {
            while (coupe >= 0 && bips < 4)
            {
                double retard = temps - (coupe - (3 - bips) * Rythme);
                if (retard < 0) return 0;
                bips++;
                if (bips == 4) { sortieTemps = temps; return 2; }
                if (retard < 0.2) return 1; // trop tard pour ce bip court : au suivant
            }
            return 0;
        }

        public static Trajet Estimer(EtatVol e)
        {
            Trajet t = new Trajet();
            t.Distorsion = e.Distorsion || (!e.MemeSysteme && e.DistorsionPossible);
            if (!t.Distorsion)
            {
                // Accélérer puis freiner. Sans frottement, une panne d'énergie n'arrête pas : on va juste moins vite.
                double max = Math.Max(1, e.VMaxVoile);
                double cout = Math.Max(0, 2 * max - e.Vitesse) * e.CoutVitesse;
                if (cout > e.Energie && e.Recharge > 0) t.Recharge = (Math.Min(cout, e.Capacite) - e.Energie) / e.Recharge;
                t.Temps = e.Distance / max;
                return t;
            }
            double energie;
            t.Temps = Simuler(e, out energie);
            double manque = energie - e.Recharge * t.Temps + (e.Distorsion ? 0 : e.CoutDepart) - e.Energie;
            if (manque > 0)
            {
                double plein = e.Capacite - e.CoutDepart;
                if (plein <= 0 || e.Recharge <= 0) { t.Arrets = -1; return t; }
                t.Arrets = (int)Math.Ceiling(manque / plein);
                t.Recharge = (manque + t.Arrets * e.CoutDepart) / e.Recharge;
            }
            t.ManqueDistorseurs = t.Arrets + (e.Distorsion ? 0 : 1) > e.Distorseurs;
            return t;
        }

        // Énergie à avoir avant de repartir : de quoi finir, ou un cœur presque plein.
        static double Besoin(EtatVol e)
        {
            double energie, t = Simuler(e, out energie);
            return Math.Min(e.CoutDepart + Math.Max(0, energie - e.Recharge * t), e.Capacite * 0.98);
        }

        // Ruche active dont la zone de freinage (47 500 m) coupe la route. La ruche visée elle-même ne compte pas.
        public static Astre RucheSurTrajet(EtatVol e)
        {
            double x = e.CX, y = e.CY, z = e.CZ, l = Math.Sqrt(x * x + y * y + z * z);
            if (l < 1) { x = e.VX; y = e.VY; z = e.VZ; l = Math.Sqrt(x * x + y * y + z * z); if (l < 0.01) return null; x /= l; y /= l; z /= l; l = AL; }
            else { x /= l; y /= l; z /= l; }
            Astre pire = null;
            double mini = 50000;
            foreach (Astre a in e.Astres)
            {
                if (a.Genre != 2 || !a.Vivante || a.Id == e.CibleId) continue;
                double s = a.X * x + a.Y * y + a.Z * z;
                if (s <= 0) continue; // derrière nous
                s = Math.Min(s, l);
                double dx = a.X - x * s, dy = a.Y - y * s, dz = a.Z - z * s, d = Math.Sqrt(dx * dx + dy * dy + dz * dz);
                if (d < mini) { mini = d; pire = a; }
            }
            return pire;
        }

        static string Secondes(double s) { return Math.Round(Math.Max(1, s)).ToString(CultureInfo.InvariantCulture); }

        // ---------- Annonces pendant le vol ----------
        static string cible = "", systemeDepart = "";
        static bool distorsion, entreeDite, sortieDite, recharge, arriveeDite, croisiereDite;
        static double debut, sortieTemps = -100;
        static int rucheDite;
        // Temps perdu entre l'événement et la fin de la phrase : on parle d'autant plus tôt.
        const double Parole = 2;

        // dire(code, lieu, détails) ; détails = « clé=valeur,clé=valeur », durées en secondes.
        public static void Suivre(EtatVol e, Action<int, string, string> dire)
        {
            if (e.Temps < sortieTemps) sortieTemps = -100; // partie rechargée
            coupe = -1;
            if (!e.EnVol)
            {
                distorsion = recharge = arriveeDite = croisiereDite = false;
                return;
            }
            if (e.Cible != cible) { cible = e.Cible; arriveeDite = croisiereDite = false; }

            // Ruche toute proche et droit devant, distorsion ou non. Une fois par ruche, jusqu'à ce qu'on s'éloigne.
            foreach (Astre a in e.Astres)
            {
                if (a.Genre != 2) continue;
                double d = Math.Sqrt(a.X * a.X + a.Y * a.Y + a.Z * a.Z);
                if (a.Id == rucheDite && d > 150000) rucheDite = 0;
                if (a.Vivante && a.Id != rucheDite && a.Id != e.CibleId && d < 70000 && a.X * e.VX + a.Y * e.VY + a.Z * e.VZ > 0.3 * d) { rucheDite = a.Id; dire(123, a.Nom, ""); }
            }

            if (e.Distorsion)
            {
                if (!distorsion)
                {
                    distorsion = true;
                    debut = e.Temps;
                    systemeDepart = e.Systeme;
                    entreeDite = sortieDite = recharge = false;
                    bips = 0;
                    pointee = viseeDite = false;
                }
                if (e.CibleGenre == 3)
                {
                    double devant = e.CX * e.VX + e.CY * e.VY + e.CZ * e.VZ;
                    pointee |= devant > 0.95 * e.Distance;
                    if (pointee)
                    {
                        double reste = TempsCoupe(e, devant);
                        coupe = e.Temps + reste - Avance;
                        // Un degré d'écart à 150 unités astronomiques = on passe à 3 unités de la graine.
                        if (!viseeDite && reste > 4 && reste < 10 && e.Distance * e.Distance - devant * devant > 9 * UA * UA) { viseeDite = true; dire(174, "", ""); }
                    }
                }
                double depuis = e.Temps - debut;
                if (!entreeDite && depuis >= 1) // le temps que la direction soit stable
                {
                    entreeDite = true;
                    Trajet t = cible == "" ? null : Estimer(e);
                    if (t == null) dire(112, "", "");
                    else if (t.Arrets < 0) dire(118, cible, "temps=" + Secondes(t.Temps));
                    else if (t.Arrets > 0) dire(111, cible, "temps=" + Secondes(t.Temps) + ",arrets=" + t.Arrets + ",recharge=" + Secondes(t.Recharge));
                    // Graine : les bips diront quand couper. Rien à dire sur un petit saut.
                    else if (e.CibleGenre == 3) { if (t.Temps > 8) dire(173, cible, "temps=" + Secondes(t.Temps - Parole)); }
                    // Petit saut dans un système : l'arrivée serait déjà là à la fin d'une longue phrase.
                    else if (!e.MemeSysteme) dire(110, cible, "temps=" + Secondes(t.Temps));
                    else if (t.Temps > 8) dire(125, cible, "temps=" + Secondes(t.Temps - Parole));
                    Astre r = RucheSurTrajet(e);
                    if (r != null) dire(122, r.Nom, "");
                }
                if (entreeDite && !sortieDite && (depuis >= 3 || e.MemeSysteme))
                {
                    double energie = 0, conso = e.ConsoDistorsion - e.Recharge;
                    // Devant une planète, le jeu coupe la distorsion tout seul ; près d'une étoile ou d'une ruche, c'est au joueur.
                    // Petit saut vers une planète : rien avant, « sortie » sera dit en sortant.
                    bool petit = e.MemeSysteme && e.CibleGenre == 1 && systemeDepart == e.Systeme;
                    double reste = cible != "" && e.CibleGenre != 3 && e.Approche > 0 && !petit ? Simuler(e, out energie) : 1e9;
                    if (reste < 5 + Parole) { sortieDite = true; sortieTemps = e.Temps; dire(e.CibleGenre == 1 ? 113 : 119, cible, "temps=" + Secondes(reste - Parole)); }
                    else if (conso > 0 && e.Energie / conso < 8) { sortieDite = true; sortieTemps = e.Temps; dire(114, cible, ""); }
                }
                return;
            }

            if (distorsion)
            {
                distorsion = false;
                arriveeDite = croisiereDite = false;
                double besoin = cible == "" || e.MemeSysteme || !e.DistorsionPossible ? 0 : Besoin(e);
                if (besoin > e.Energie && e.Recharge > 0)
                {
                    recharge = true;
                    dire(116, cible, "recharge=" + Secondes((besoin - e.Energie) / e.Recharge));
                }
                // Saut à l'intérieur d'un système : pas de « bienvenue », et rien si la sortie vient d'être annoncée.
                else if (e.CibleGenre == 3) { } // chasse à la graine : le moins de phrases possible
                else if (e.Systeme == "" || e.Systeme != systemeDepart) dire(115, e.Systeme, "");
                // « Sortie » note son heure : sinon « Arrivée. Freine. » suivait à la même seconde (Sargas, 7/12), et pas deux « Sortie » en 10 s.
                else if (!sortieDite && e.Temps - sortieTemps > 10) { sortieTemps = e.Temps; dire(124, "", ""); }
            }
            if (recharge && (cible == "" || e.MemeSysteme)) recharge = false;
            if (recharge && e.Energie >= Besoin(e)) { recharge = false; dire(117, cible, ""); }

            if (cible == "" || e.Approche < 20) return;
            double eta = e.Distance / e.Approche;
            if (!arriveeDite && eta < 10 + Parole)
            {
                arriveeDite = true;
                if (e.Temps - sortieTemps > 6) dire(120, cible, ""); // la sortie vient d'être annoncée : une seule des deux
            }
            else if (!arriveeDite && !croisiereDite && e.CibleGenre != 3 && e.MemeSysteme && eta > 30 && e.Vitesse > 0.9 * e.VMaxVoile)
            {
                croisiereDite = true;
                dire(121, cible, "temps=" + Secondes(eta));
            }
        }

        // ---------- Combustible (en vol ou au sol) ----------
        static bool basDit, videDit;
        static double rappel;

        public static void Carburant(EtatVol e, Action<int, string, string> dire)
        {
            if (e.Temps < rappel - 700) rappel = 0; // autre partie chargée
            if (e.Autonomie <= 0)
            {
                // Rappel toutes les 10 minutes tant que c'est vide.
                if (!videDit || e.Temps >= rappel) { videDit = basDit = true; rappel = e.Temps + 600; dire(130, "", ""); }
                return;
            }
            videDit = false;
            if (e.Autonomie > 240) basDit = false;
            else if (e.Autonomie < 120 && !basDit) { basDit = true; dire(131, "", "temps=" + Secondes(e.Autonomie)); }
        }

        // ---------- Réponse à « itinéraire » et « on arrive quand » ----------
        public static string Phrase(EtatVol e)
        {
            string d = e.Distance >= AL / 10 ? Rapport.T("{0} années-lumière", Rapport.N(e.Distance / AL)) : Rapport.T("{0} unités astronomiques", Rapport.N(e.Distance / UA));
            Trajet t = Estimer(e);
            string s = e.Cible + ", " + d + ". ";
            Astre r = RucheSurTrajet(e);
            string alerte = r == null ? "" : Rapport.T(". Attention, {0} est sur la route. Fais un détour", r.Nom);
            // Déjà lancé vers la cible : on donne le temps réel, pas le théorique.
            double temps = !t.Distorsion && e.Approche > 0.5 * e.VMaxVoile ? e.Distance / e.Approche : t.Temps;
            if (t.Arrets < 0) return s + Rapport.T("Distorsion impossible jusque là : pas assez d'énergie ni de recharge. Mets du combustible dans le mécha") + alerte;
            s += t.Distorsion ? Rapport.T("Environ {0} en distorsion", Duree(temps)) : Rapport.T("Environ {0} à vitesse maximale", Duree(temps));
            if (t.Arrets > 0) s += t.Arrets > 1 ? Rapport.T(", {0} arrêts et {1} de recharge", t.Arrets, Duree(t.Recharge)) : Rapport.T(", {0} arrêt et {1} de recharge", t.Arrets, Duree(t.Recharge));
            else if (t.Recharge > 5) s += Rapport.T(", mais il faut {0} de recharge pour l'atteindre", Duree(t.Recharge));
            if (t.ManqueDistorseurs) s += Rapport.T(". Attention, pas assez de propulseurs de distorsion : {0} pour {1}", e.Distorseurs, t.Arrets + (e.Distorsion ? 0 : 1));
            if (!t.Distorsion && !e.MemeSysteme) s += Rapport.T(". Sans distorsion, c'est très long");
            return s + alerte;
        }

        static string Duree(double s)
        {
            if (s < 90) return Rapport.T("{0} secondes", Math.Round(Math.Max(1, s)));
            return s < 5400 ? Rapport.T("{0} minutes", Math.Round(s / 60)) : Rapport.T("{0} heures", Rapport.N(s / 3600));
        }
    }
}
