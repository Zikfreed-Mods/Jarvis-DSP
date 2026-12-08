// Balises holographiques du joueur : liste, itinéraire vers la planète de la balise, puis distance et côté une fois sur place.
// Le repère du jeu ne vise que des astres : la fin du trajet se fait donc à la voix. Lecture seule, sauf ce repère. Fil principal seulement.
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace JarvisDSP
{
    static partial class Rapport
    {
        const double BaliseAtteinte = 40; // mètres
        static int baliseVisee;           // numéro de la balise dans la partie, 0 = aucune
        static GameData baliseVueDans;
        static bool baliseAnnoncee;

        static IEnumerable<MarkerComponent> Balises()
        {
            GalacticDigitalSystem g = GameMain.data.galacticDigital;
            if (g == null || g.markerPool == null) yield break;
            for (int i = 1; i < g.markerCursor; i++)
            {
                MarkerComponent m = g.markerPool[i];
                if (m != null && m.gid == i && PlaneteBalise(m) != null) yield return m;
            }
        }

        // À n'utiliser que sur place (usine chargée).
        static Vector3 PosBalise(MarkerComponent m) { return PlaneteBalise(m).factory.entityPool[m.entityId].pos; }

        static PlanetData PlaneteBalise(MarkerComponent m) { return m.astroId > 0 && m.astroId % 100 != 0 ? GameMain.galaxy.PlanetById(m.astroId) : null; }

        // Texte écrit par le joueur : sans les caractères réservés aux échanges avec la voix.
        static string Propre(string s) { return string.Join(" ", (s ?? "").Split("|=;*\t\r\n".ToCharArray(), StringSplitOptions.RemoveEmptyEntries)).Trim(); }

        static string NomBalise(MarkerComponent m)
        {
            string n = Propre(m.name);
            if (n == "") n = Propre(m.word);
            return n != "" ? n : T("numéro {0}", m.id);
        }

        static bool SurPlace(MarkerComponent m) { return SurPlace(m.astroId); }
        static bool SurPlace(int astre) { return GameMain.localPlanet != null && GameMain.localPlanet.astroId == astre && GameMain.localPlanet.factory != null && !GameMain.mainPlayer.sailing; }

        // Distance le long du sol, en mètres.
        static double DistanceSol(MarkerComponent m) { return DistanceSol(PosBalise(m)); }
        static double DistanceSol(Vector3 p)
        {
            return Vector3.Angle(GameMain.mainPlayer.position, p) * Math.PI / 180 * GameMain.localPlanet.realRadius;
        }

        static double EloignementBalise(MarkerComponent m)
        {
            return SurPlace(m) ? DistanceSol(m) : 100000 + (PlaneteBalise(m).uPosition - GameMain.mainPlayer.uPosition).magnitude;
        }

        // Angle en degrés par rapport au regard : positif à droite.
        public static string Cote(double angle)
        {
            double a = Math.Abs(angle);
            string cote = angle > 0 ? T("à droite") : T("à gauche");
            return a < 25 ? T("droit devant") : a < 65 ? T("devant, {0}", cote) : a < 115 ? cote : a < 155 ? T("derrière, {0}", cote) : T("derrière toi");
        }

        // « à 340 mètres, devant, à droite » selon ce que montre la caméra.
        static string Direction(MarkerComponent m) { return Direction(PosBalise(m)); }
        static string Direction(Vector3 cible)
        {
            Vector3 moi = GameMain.mainPlayer.position, haut = moi.normalized;
            string d = T("à {0} mètres", N(Math.Max(10, Math.Round(DistanceSol(cible) / 10) * 10)));
            if (GameCamera.main == null) return d;
            Transform c = GameCamera.main.transform;
            Vector3 regard = Vector3.ProjectOnPlane(c.forward, haut), vers = Vector3.ProjectOnPlane(cible - moi, haut);
            if (regard.magnitude < 0.2f) regard = Vector3.ProjectOnPlane(c.up, haut); // vue du dessus : le haut de l'écran
            double angle = Vector3.Angle(regard, vers);
            if (Vector3.Dot(Vector3.Cross(regard, vers), haut) < 0) angle = -angle;
            return d + ", " + Cote(angle);
        }

        // Nom exact d'abord, puis nom approchant ; plusieurs balises du même nom : la plus proche.
        static MarkerComponent ChercherBalise(string nom)
        {
            List<MarkerComponent> l = Balises().OrderBy(m => EloignementBalise(m)).ToList();
            if (nom == "proche") return l.FirstOrDefault();
            return l.FirstOrDefault(m => Simple(NomBalise(m)) == Simple(nom) || Propre(m.word) != "" && Simple(Propre(m.word)) == Simple(nom))
                ?? l.FirstOrDefault(m => Contient(NomBalise(m), nom));
        }

        static string Commentaire(MarkerComponent m)
        {
            string s = m.todo == null ? "" : Propre(m.todo.content);
            return s.Length > 150 ? s.Substring(0, 150) : s;
        }

        static string ListeBalises(Dictionary<string, string> a)
        {
            List<MarkerComponent> l = Balises().ToList();
            if (Arg(a, "noms", "") != "")
                return "BALISES\n" + string.Join("\n", l.SelectMany(m => new string[] { NomBalise(m), Propre(m.word) == "" ? "" : Propre(m.word) + "|" + NomBalise(m) }).Where(x => x != "").Distinct().ToArray());
            const string titre = "BALISES\n";
            if (l.Count == 0) return titre + T("Tu n'as aucune balise holographique");
            string ou = Arg(a, "ou", "");
            if (ou != "")
            {
                MarkerComponent m = ou == "visee" ? (baliseVueDans == GameMain.data ? GameMain.data.galacticDigital.GetMarker(baliseVisee) : null) ?? ChercherBalise("proche") : ChercherBalise(ou);
                if (m == null) return titre + T("Je ne connais pas de balise de ce nom : {0}", ou);
                string c = Commentaire(m);
                return titre + T("Balise {0}", NomBalise(m)) + (SurPlace(m) ? ", " + Direction(m) : T(", sur {0}", PlaneteBalise(m).displayName)) + (c == "" ? "" : ". " + c) + (SurPlace(m) ? "" : ProposerBalise(m));
            }
            List<string> pieges = l.Where(m => m.attractsDFRelay).Select(m => NomBalise(m)).ToList();
            return titre + (l.Count > 1 ? T("{0} balises. ", l.Count) : T("{0} balise. ", l.Count))
                 + string.Join(". ", l.GroupBy(m => m.astroId).OrderByDescending(g => g.Count()).Select(g => T("Sur {0} : {1}", PlaneteBalise(g.First()).displayName, string.Join(", ", g.Select(m => NomBalise(m)).Take(8).ToArray())) + (g.Count() > 8 ? T(" et {0} autres", g.Count() - 8) : "")).Take(4).ToArray())
                 + (pieges.Count == 0 ? "" : T(". Attention, réglée pour attirer les relais : {0}", string.Join(", ", pieges.ToArray())));
        }

        static string ProposerBalise(MarkerComponent m)
        {
            int gid = m.gid;
            string question = Proposer(m.astroId);
            if (question != "") proposition = delegate { return CapBalise(gid); };
            return question;
        }

        static string CapBalise(int gid)
        {
            MarkerComponent m = GameMain.data.galacticDigital.GetMarker(gid);
            if (m == null) return T("Cette balise n'existe plus");
            baliseVisee = gid;
            baliseVueDans = GameMain.data;
            baliseAnnoncee = SurPlace(m);
            if (SurPlace(m))
            {
                Retenir(delegate { baliseVisee = 0; return T("Je laisse tomber la balise"); });
                return T("Balise {0}", NomBalise(m)) + ", " + Direction(m);
            }
            int avant = GameMain.mainPlayer.navigation.indicatorAstroId;
            string r = T("Balise {0}", NomBalise(m)) + ". " + PoserCap(m.astroId);
            Retenir(delegate { baliseVisee = 0; GameMain.mainPlayer.navigation.indicatorAstroId = avant; return avant > 0 ? T("Retour au cap précédent") : T("Itinéraire annulé"); });
            return r;
        }

        static string ItineraireBalise(string nom)
        {
            MarkerComponent m = ChercherBalise(nom);
            if (m != null) return CapBalise(m.gid);
            return Balises().Any() ? T("Je ne connais pas de balise de ce nom : {0}", nom) : T("Tu n'as aucune balise holographique");
        }

        // Appelé chaque seconde : une annonce en arrivant sur la planète, une autre devant la balise.
        public static void SuivreBalise(Action<int, string, string> dire)
        {
            SuivreStation(dire);
            if (baliseVisee == 0) return;
            MarkerComponent m = baliseVueDans == GameMain.data ? GameMain.data.galacticDigital.GetMarker(baliseVisee) : null;
            int cap = GameMain.mainPlayer.navigation.indicatorAstroId;
            // Balise détruite, autre partie, ou le joueur a choisi ou annulé un cap en plein vol : on oublie.
            if (m == null || PlaneteBalise(m) == null || GameMain.mainPlayer.sailing && cap != m.astroId && (GameMain.localPlanet == null || GameMain.localPlanet.astroId != m.astroId)) { baliseVisee = 0; return; }
            if (!SurPlace(m)) return;
            if (DistanceSol(m) < BaliseAtteinte)
            {
                string c = Commentaire(m);
                baliseVisee = 0;
                dire(170, "", NomBalise(m) + (c == "" ? "" : ". " + c));
            }
            else if (!baliseAnnoncee) { baliseAnnoncee = true; dire(169, "", NomBalise(m) + ", " + Direction(m)); }
        }

        // ---------- Station trouvée par « où trouver » : même guidage que pour une balise (annonces 180 et 181) ----------
        const double StationAtteinte = 40;   // mètres
        const double RappelStation = 15;     // secondes au moins entre deux indications...
        const double EcartStation = 50;      // ... et seulement si l'on s'est déplacé d'autant de mètres
        static int stationAstre, stationVisee;
        static GameData stationVueDans;
        static bool stationAnnoncee;
        static DateTime stationRappel;
        static double stationDistance;

        static StationComponent StationVisee(out PlanetFactory f)
        {
            PlanetData p = stationVueDans == GameMain.data ? GameMain.galaxy.PlanetById(stationAstre) : null;
            f = p != null ? p.factory : null;
            if (f == null || f.transport == null || stationVisee <= 0 || stationVisee >= f.transport.stationCursor) return null;
            StationComponent s = f.transport.stationPool[stationVisee];
            return s != null && s.id == stationVisee ? s : null;
        }

        static Vector3 PosStation(PlanetFactory f, StationComponent s) { return f.entityPool[s.entityId].pos; }

        // « oui » : cap sur la planète de la station puis guidage, ou guidage tout de suite si l'on y est.
        static string ProposerStation(PlanetFactory f, int station)
        {
            int astre = f.planet.astroId;
            string question = Proposer(astre);
            if (question == "")
            {
                if (!SurPlace(astre)) return "";
                propositionPour = GameMain.data;
                propositionFin = DateTime.Now.AddSeconds(40);
                question = T(". Je te guide ?");
            }
            proposition = delegate { return CapStation(astre, station); };
            return question;
        }

        static string CapStation(int astre, int station)
        {
            stationAstre = astre; stationVisee = station; stationVueDans = GameMain.data;
            PlanetFactory f;
            StationComponent s = StationVisee(out f);
            if (s == null) { stationVisee = 0; return T("Cette station n'existe plus"); }
            stationAnnoncee = SurPlace(astre);
            if (stationAnnoncee)
            {
                stationRappel = DateTime.Now.AddSeconds(RappelStation);
                stationDistance = DistanceSol(PosStation(f, s));
                Retenir(delegate { stationVisee = 0; return T("Je laisse tomber la station"); });
                return T("Station {0}", station) + ", " + Direction(PosStation(f, s));
            }
            int avant = GameMain.mainPlayer.navigation.indicatorAstroId;
            string r = T("Station {0}", station) + ". " + PoserCap(astre);
            Retenir(delegate { stationVisee = 0; GameMain.mainPlayer.navigation.indicatorAstroId = avant; return avant > 0 ? T("Retour au cap précédent") : T("Itinéraire annulé"); });
            return r;
        }

        // Chaque seconde : en arrivant sur la planète, puis au plus toutes les 15 s si l'on a bougé, et devant la station.
        static void SuivreStation(Action<int, string, string> dire)
        {
            if (stationVisee == 0) return;
            if (stationVueDans != GameMain.data) { stationVisee = 0; return; }
            int cap = GameMain.mainPlayer.navigation.indicatorAstroId;
            // Autre cap choisi ou cap annulé en plein vol : on oublie.
            if (GameMain.mainPlayer.sailing && cap != stationAstre && (GameMain.localPlanet == null || GameMain.localPlanet.astroId != stationAstre)) { stationVisee = 0; return; }
            if (!SurPlace(stationAstre)) return;
            PlanetFactory f;
            StationComponent s = StationVisee(out f);
            if (s == null) { stationVisee = 0; return; }
            int n = stationVisee;
            Vector3 p = PosStation(f, s);
            double d = DistanceSol(p);
            if (d < StationAtteinte) { stationVisee = 0; dire(181, "", n.ToString()); return; }
            if (stationAnnoncee && (DateTime.Now < stationRappel || Math.Abs(d - stationDistance) < EcartStation)) return;
            stationAnnoncee = true;
            stationRappel = DateTime.Now.AddSeconds(RappelStation);
            stationDistance = d;
            dire(180, "", n + ", " + Direction(p));
        }
    }
}
