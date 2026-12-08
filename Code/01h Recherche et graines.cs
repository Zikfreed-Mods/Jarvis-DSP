// « Où je produis », « où trouver », mes planètes, base principale, graines de la Nuée, et le « oui » qui suit une question.
// Lecture seule, sauf le repère de navigation, posé sur demande du joueur. Fil principal seulement. Jamais de pilotage.
using System;
using System.Collections.Generic;
using System.Linq;

namespace JarvisDSP
{
    // Aide à l'approche d'une graine. Ne touche à aucun objet du jeu : se teste à part.
    class Interception
    {
        public const double Portee = 3000;
        bool approche, portee;
        double dos = -1, derniere = -100, fuite = -1, fuiteDite = -100;

        // distance en mètres ; vitesse = vitesse de rapprochement (négative quand on s'éloigne) ;
        // devant = 1 si le vaisseau pointe droit vers elle, -1 si elle est dans notre dos.
        // Le nez du vaisseau, pas la direction du vol : en sortant de distorsion, la vieille vitesse de voile peut aller n'importe où.
        public void Suivre(double temps, double distance, double vitesse, double devant, bool distorsion, Action<int, string, string> dire)
        {
            if (temps < derniere) derniere = -100;
            if (temps < fuiteDite) fuiteDite = -100;
            if (vitesse > 100) approche = true;
            if (distance > 3 * Portee) portee = false;
            if (distorsion) return;
            if (!portee && distance < Portee) { portee = true; approche = false; derniere = temps; dire(161, "", ""); return; }
            // Elle avance elle aussi : s'éloigner ne veut pas dire dépassée, il faut qu'elle soit derrière nous.
            if (vitesse > -50 || devant < 0.5 || distance < Portee) fuite = -1;
            else if (fuite < 0 || temps < fuite) fuite = temps;
            else if (temps - fuite > 4 && temps - fuiteDite > 25) { fuiteDite = temps; dire(171, "", ""); }
            // Pas plus d'une fois toutes les 10 secondes.
            if (devant > -0.2) dos = -1; else if (dos < 0 || temps < dos) dos = temps;
            if (approche && vitesse < -50 && dos >= 0 && temps - dos >= 1 && distance > Portee && temps - derniere > 10) { approche = false; derniere = temps; dire(162, "", ""); }
        }
    }

    static partial class Rapport
    {
        // ---------- Question puis « oui » ----------
        static Func<string> proposition;
        static GameData propositionPour;
        static DateTime propositionFin;

        static string Proposer(int cap)
        {
            if (cap <= 0 || !RepereAutorise) return "";
            Player j = GameMain.mainPlayer;
            if (GameMain.localPlanet != null && GameMain.localPlanet.astroId == cap && !j.sailing) return "";
            propositionPour = GameMain.data;
            propositionFin = DateTime.Now.AddSeconds(40);
            proposition = delegate { return PoserCap(cap); };
            return T(". Je mets le cap ?");
        }

        static string PoserCap(int cap)
        {
            PlayerNavigation nav = GameMain.mainPlayer.navigation;
            int avant = nav.indicatorAstroId;
            nav.indicatorAstroId = cap;
            Retenir(delegate { nav.indicatorAstroId = avant; return avant > 0 ? T("Retour au cap précédent") : T("Itinéraire annulé"); });
            EtatVol e = LireVol();
            return T("Cap sur {0}", e == null || e.Cible == "" ? NomAstre(cap) : Copilote.Phrase(e));
        }

        // Question d'une extension (Jarvis Cortex) : « oui » lance f, « non » lance non (s'il y en a un).
        static Func<string> refus, refusDe;
        internal static void ProposerPublic(Func<string> f, Func<string> non)
        {
            propositionPour = GameMain.data;
            propositionFin = DateTime.Now.AddSeconds(40);
            proposition = f;
            refus = non; refusDe = f;
        }

        static string Repondre(bool oui)
        {
            Func<string> f = propositionPour == GameMain.data && DateTime.Now < propositionFin ? proposition : null;
            Func<string> n = f != null && f == refusDe ? refus : null;
            proposition = null; refus = null; refusDe = null;
            return (oui ? "OUI\n" : "NON\n") + (f == null ? T("Je n'ai rien demandé") : oui ? f() : n != null ? n() : T("D'accord"));
        }

        // ---------- Où je produis, où trouver ----------
        static int IdObjet(string nom, out string erreur)
        {
            erreur = "";
            List<ItemProto> l = LDB.items.dataArray.Where(p => Simple(NomObjet(p.ID)) == Simple(nom)).ToList();
            if (l.Count == 0) l = LDB.items.dataArray.Where(p => Simple(p.name) == Simple(nom)).ToList();
            if (l.Count == 0) l = LDB.items.dataArray.Where(p => Contient(NomObjet(p.ID), nom)).ToList();
            if (l.Count == 0) erreur = T("Objet introuvable : {0}", nom);
            else if (l.Count > 1) erreur = T("Plusieurs objets : {0}", string.Join(", ", l.Take(5).Select(p => NomObjet(p.ID)).ToArray()));
            return l.Count == 1 ? l[0].ID : 0;
        }

        static string Ou(Dictionary<string, string> a)
        {
            const string titre = "OÙ\n";
            string produit = Arg(a, "produit", ""), trouve = Arg(a, "trouve", ""), erreur;
            if (produit == "" && trouve == "") return titre + T("Préciser ?produit= ou ?trouve=");
            int id = IdObjet(produit != "" ? produit : trouve, out erreur);
            if (id == 0) return titre + erreur;
            return titre + NomObjet(id) + ". " + (produit != "" ? OuProduit(id) : OuTrouver(id));
        }

        static string OuProduit(int id)
        {
            List<KeyValuePair<PlanetFactory, Objet>> l = new List<KeyValuePair<PlanetFactory, Objet>>();
            foreach (PlanetFactory f in Usines(""))
            {
                Objet x;
                if (Analyser(new List<PlanetFactory> { f }, false).TryGetValue(id, out x) && (x.Prod[1] > 0 || x.Total > 0)) l.Add(new KeyValuePair<PlanetFactory, Objet>(f, x));
            }
            if (l.Count == 0) return T("Tu n'en produis nulle part");
            l = l.OrderByDescending(x => x.Value.Prod[1]).ThenByDescending(x => x.Value.Total).ToList();
            Objet o = l[0].Value;
            return T("Sur {0}", NomPlanete(l[0].Key)) + (o.Prod[1] > 0 ? T(", {0} par minute", N(o.Prod[1])) : T(", à l'arrêt")) + (o.Stock > 0 ? T(", {0} en stock", N(o.Stock)) : "")
                 + (l.Count > 1 ? T(". Aussi sur {0}", string.Join(", ", l.Skip(1).Take(2).Select(x => NomPlanete(x.Key)).ToArray())) : "") + Proposer(l[0].Key.planet.astroId);
        }

        // Station la plus proche qui en a au moins 100 ; sinon la mieux fournie.
        static string OuTrouver(int id)
        {
            Player j = GameMain.mainPlayer;
            PlanetFactory ici = !j.sailing ? j.factory : null, mieux = null;
            double note = double.MaxValue;
            int station = 0, nombre = 0, max = 0;
            string plein = "";
            foreach (PlanetFactory f in Usines(""))
                foreach (StationComponent s in StationsDe(f))
                    foreach (StationStore e in s.storage)
                    {
                        if (e.itemId != id || e.count <= 0) continue;
                        double d = f == ici ? ((VectorLF3)j.position - (VectorLF3)f.entityPool[s.entityId].pos).magnitude : 10000 + (f.planet.uPosition - j.uPosition).magnitude;
                        bool assez = e.count >= 100;
                        if (max >= 100 ? !assez || d >= note : !assez && e.count <= max) continue;
                        note = d; mieux = f; station = s.id; nombre = e.count; max = assez ? 100 : e.count;
                        plein = f == ici ? T(", à {0} mètres", N(d)) : "";
                    }
            if (mieux == null) return T("Aucune station n'en a");
            return (mieux == ici ? T("Ici même") : T("Sur {0}", NomPlanete(mieux))) + T(", station {0}", station) + plein + T(", {0} dedans", N(nombre)) + ProposerStation(mieux, station);
        }

        // ---------- Mes planètes, base principale ----------
        // Les joueurs alignent souvent la fabrication de tous les bâtiments au même endroit : la base principale est celle qui en fabrique le plus de sortes.
        static int SortesDeBatiments(PlanetFactory f)
        {
            HashSet<int> l = new HashSet<int>();
            for (int i = 1; i < f.factorySystem.assemblerCursor; i++)
            {
                if (f.factorySystem.assemblerPool[i].id != i || f.factorySystem.assemblerPool[i].recipeId <= 0) continue;
                RecipeProto r = LDB.recipes.Select(f.factorySystem.assemblerPool[i].recipeId);
                if (r == null) continue;
                foreach (int x in r.Results)
                {
                    ItemProto p = LDB.items.Select(x);
                    if (p != null && p.CanBuild) l.Add(x);
                }
            }
            return l.Count;
        }

        static PlanetFactory BasePrincipale(out int sortes)
        {
            var l = Usines("").Where(f => f.entityCount > 0).Select(f => new { F = f, N = SortesDeBatiments(f) }).OrderByDescending(x => x.N).ThenByDescending(x => x.F.entityCount).FirstOrDefault();
            sortes = l == null ? 0 : l.N;
            return l == null ? null : l.F;
        }

        static string MesPlanetes(bool principale)
        {
            const string titre = "MES PLANÈTES\n";
            int n;
            PlanetFactory b = BasePrincipale(out n);
            if (b == null) return titre + T("Tu n'as encore aucune usine");
            string p = T("Base principale : {0}", NomPlanete(b)) + (n > 0 ? T(", elle fabrique {0} sortes de bâtiments", n) : "");
            if (principale) return titre + p + Proposer(b.planet.astroId);
            List<PlanetFactory> l = Usines("").Where(f => f.entityCount > 0).OrderByDescending(f => f.entityCount).ToList();
            return titre + (l.Count > 1 ? T("{0} planètes avec des bâtiments. Les plus grosses : {1}", l.Count, string.Join(", ", l.Take(5).Select(f => NomPlanete(f)).ToArray()))
                                        : T("{0} planète avec des bâtiments. Les plus grosses : {1}", l.Count, string.Join(", ", l.Take(5).Select(f => NomPlanete(f)).ToArray()))) + ". " + p
                 + "\n" + string.Join("\n", l.Select(f => "- " + T("{0} ({1}) : {2} bâtiments", NomPlanete(f), f.planet.star.displayName, f.entityCount)).ToArray());
        }

        // ---------- Graines ----------
        const double VitesseGraine = 1200;   // vitesse maximale dans le code du jeu
        const int NiveauExploration = 3;     // niveau d'exploration de l'univers demandé par le jeu pour surveiller la Nuée dans un autre système

        class Graine
        {
            public int Ennemi, Cible, Etape;
            public VectorLF3 Pos;
            public UnityEngine.Vector3 Vitesse;
            public EnemyDFHiveSystem Vers;
            public double Arrivee; // secondes
        }

        // Anti-triche : sans la recherche, seulement ce qui se passe dans le système où l'on est.
        static bool SystemeVisible(StarData s) { return s == GameMain.localStar || GameMain.history.universeObserveLevel >= NiveauExploration; }

        static List<Graine> Graines()
        {
            List<Graine> l = new List<Graine>();
            SpaceSector sec = GameMain.data.spaceSector;
            if (sec == null || !sec.isCombatMode) return l;
            foreach (StarData s in GameMain.galaxy.stars)
                foreach (EnemyDFHiveSystem h in Ruches(s))
                {
                    if (h.tinders == null) continue;
                    for (int i = 1; i < h.tinders.cursor; i++)
                    {
                        DFTinderComponent t = h.tinders.buffer[i];
                        // direction 0 = rangée dans sa ruche
                        if (t.id != i || t.direction == 0 || t.enemyId <= 0 || sec.enemyPool[t.enemyId].id != t.enemyId) continue;
                        Graine g = new Graine();
                        g.Vers = t.targetHiveAstroId > 1000000 ? sec.GetHiveByAstroId(t.targetHiveAstroId) : null;
                        if (g.Vers == null) continue;
                        g.Ennemi = t.enemyId;
                        g.Cible = t.targetHiveAstroId;
                        g.Etape = t.stage;
                        g.Vitesse = sec.enemyPool[t.enemyId].vel;
                        sec.TransformFromAstro(sec.enemyPool[t.enemyId].astroId, out g.Pos, sec.enemyPool[t.enemyId].pos);
                        if (!SystemeVisible(g.Vers.starData) && (GameMain.localStar == null || (g.Pos - GameMain.localStar.uPosition).magnitude > 60 * Copilote.UA)) continue;
                        g.Arrivee = (PosRuche(g.Vers) - g.Pos).magnitude / VitesseGraine;
                        l.Add(g);
                    }
                }
            return l;
        }

        static string Distance(double d) { return d >= Copilote.AL / 10 ? T("{0} années-lumière", N(d / Copilote.AL)) : d >= Copilote.UA / 2 ? T("{0} unités astronomiques", N(d / Copilote.UA)) : T("{0} kilomètres", N(d / 1000)); }
        static string Temps(double s) { return s < 90 ? T("{0} secondes", Math.Round(s)) : s < 5400 ? T("{0} minutes", Math.Round(s / 60)) : T("{0} heures", N(s / 3600)); }

        static string PhraseGraine(Graine g, VectorLF3 moi, bool detail) { return T("vers {0}, à {1}", g.Vers.starData.displayName, Distance((g.Pos - moi).magnitude)) + EnDistorsion(g.Pos) + (detail ? T(". Elle se plantera dans {0}", Temps(g.Arrivee)) : ""); }

        // Temps de NOTRE trajet jusqu'à ce point, départ arrêté. Vide si c'est tout près ou sans distorsion.
        static string EnDistorsion(VectorLF3 but)
        {
            EtatVol e = LireVol();
            VectorLF3 d = but - GameMain.mainPlayer.uPosition;
            if (e == null || !e.DistorsionPossible || d.magnitude < Copilote.UA) return "";
            e.CibleGenre = 3;
            e.CibleRayon = 0;
            e.CX = d.x; e.CY = d.y; e.CZ = d.z;
            e.Distance = d.magnitude;
            if (!e.Distorsion) e.EtatDistorsion = 0;
            double energie;
            return T(", {0} en distorsion", Temps(Math.Max(1, Copilote.Simuler(e, out energie))));
        }

        static string ProposerGraine(Graine g, string question)
        {
            int ennemi = g.Ennemi, cible = g.Cible;
            propositionPour = GameMain.data;
            propositionFin = DateTime.Now.AddSeconds(40);
            proposition = delegate { return CapGraine(ennemi, cible); };
            return question;
        }

        static string RapportGraines(bool cap)
        {
            const string titre = "GRAINES\n";
            VectorLF3 moi = GameMain.mainPlayer.uPosition;
            List<Graine> l = Graines().Where(g => g.Etape <= 0).OrderBy(g => (g.Pos - moi).magnitude).ToList();
            string limite = GameMain.history.universeObserveLevel >= NiveauExploration ? "" : T(". Je ne vois que ce système. Il faudrait {0}", RechercheExploration(NiveauExploration));
            if (l.Count == 0) return titre + T("Aucune graine en vue") + limite;
            Func<Graine, string> phrase = g => PhraseGraine(g, moi, !cap);
            if (cap) return titre + CapGraine(l[0].Ennemi, l[0].Cible) + " " + phrase(l[0]);
            string r = (l.Count > 1 ? T("{0} graines en route. La plus proche va {1}", l.Count, phrase(l[0])) : T("Une graine {0}", phrase(l[0]))) + limite;
            if (RepereAutorise) r += ProposerGraine(l[0], T(". Je mets le cap dessus ?"));
            return titre + r + string.Join("", l.Skip(1).Select(g => "\n- " + T("Graine {0}", phrase(g))).ToArray());
        }

        // Le même repère que celui posé d'un clic sur la graine dans la carte stellaire.
        static string CapGraine(int ennemi, int cible)
        {
            if (!RepereAutorise) return T("Le repère de navigation est désactivé dans la configuration du mod");
            PlayerNavigation nav = GameMain.mainPlayer.navigation;
            int avant = nav.indicatorAstroId;
            nav.indicatorEnemyId = ennemi;
            if (nav.indicatorEnemyId != ennemi) return T("Elle n'est plus là");
            suivie = ennemi;
            suivieCible = cible;
            suiviePour = GameMain.data;
            interception = new Interception();
            Retenir(delegate { nav.indicatorAstroId = avant; return T("Cap sur la graine annulé"); });
            return T("Cap sur la graine");
        }

        static int suivie, suivieCible;
        static GameData suiviePour;
        static double suivieDistance;
        static DateTime chasse; // dernière fois près d'une graine suivie : pas de rapport de combat pour elle
        static Interception interception = new Interception();

        // Repère posé sur une graine (par Jarvis, ou par le joueur dans la carte). Appelé par LireVol.
        static bool VolVersGraine(EtatVol e, VectorLF3 v)
        {
            Player j = GameMain.mainPlayer;
            int id = j.navigation.indicatorEnemyId;
            SpaceSector sec = GameMain.data.spaceSector;
            if (id <= 0 || sec == null || id >= sec.enemyCursor || sec.enemyPool[id].id != id || sec.enemyPool[id].dfTinderId <= 0) return false;
            VectorLF3 u;
            sec.TransformFromAstro(sec.enemyPool[id].astroId, out u, sec.enemyPool[id].pos);
            VectorLF3 d = u - j.uPosition;
            double l = Math.Max(1, d.magnitude);
            e.Cible = T("la graine");
            e.CibleId = -id;
            e.CibleGenre = 3;
            e.CX = d.x; e.CY = d.y; e.CZ = d.z;
            e.Distance = l;
            VectorLF3 r = sec.enemyPool[id].astroId == 0 ? v - (VectorLF3)sec.enemyPool[id].vel : v;
            e.Approche = e.EnVol ? (r.x * d.x + r.y * d.y + r.z * d.z) / l : 0;
            e.MemeSysteme = l < 40 * Copilote.UA; // assez près pour y aller en voile
            return true;
        }

        // Quatre fois par seconde, en vol.
        public static void SuivreInterception(EtatVol e, Action<int, string, string> dire)
        {
            if (e.CibleGenre == 3)
            {
                if (suivie != -e.CibleId || suiviePour != GameMain.data)
                {
                    suivie = -e.CibleId;
                    suiviePour = GameMain.data;
                    Graine g = Graines().FirstOrDefault(x => x.Ennemi == suivie);
                    suivieCible = g == null ? 0 : g.Cible;
                    interception = new Interception();
                }
                suivieDistance = e.Distance;
                if (e.Distance < 60000) chasse = DateTime.Now;
                if (e.EnVol) interception.Suivre(e.Temps, e.Distance, e.Approche, (e.CX * e.FX + e.CY * e.FY + e.CZ * e.FZ) / Math.Max(1, e.Distance), e.Distorsion, dire);
                return;
            }
            if (suivie == 0) return;
            SpaceSector sec = GameMain.data.spaceSector;
            bool partie = suiviePour != GameMain.data || sec.enemyPool[suivie].id != suivie || sec.enemyPool[suivie].dfTinderId <= 0;
            // Disparue près de nous alors que sa cible n'est pas devenue une ruche : détruite.
            if (partie && suiviePour == GameMain.data && suivieDistance < 60000)
            {
                EnemyDFHiveSystem h = suivieCible > 0 ? sec.GetHiveByAstroId(suivieCible) : null;
                if (h == null || !h.isAlive || (PosRuche(h) - GameMain.mainPlayer.uPosition).magnitude > 200000)
                {
                    dire(163, "", "");
                    // Demande du joueur : après une graine, et seulement là, la flotte dehors rentre toute seule, ordre d'attaque ou non.
                    // Sauf si elle est en train d'attaquer autre chose sur ordre.
                    if (CombatAutorise && (poursuite == "" || poursuite == "graine") && Rentrer() == T("La flotte rentre")) AttendreFlotte(3);
                    VectorLF3 moi = GameMain.mainPlayer.uPosition;
                    Graine g = Graines().Where(x => x.Etape <= 0).OrderBy(x => (x.Pos - moi).magnitude).FirstOrDefault();
                    if (g != null && RepereAutorise) dire(172, "", PhraseGraine(g, moi, false) + ProposerGraine(g, T(". On y va ?")));
                }
            }
            suivie = 0;
        }

        // ---------- Alertes : graine qui vise un de nos systèmes, jeune ruche ----------
        static readonly Dictionary<int, int> grainesVues = new Dictionary<int, int>(); // ennemi -> ruche visée
        static readonly HashSet<int> ciblesVides = new HashSet<int>();                  // ruches visées qui n'existaient pas encore
        static GameData grainesPour;
        static double grainesTemps;
        static int tourGraines;

        // Appelé chaque seconde, travaille une fois sur cinq.
        public static void SuivreGraines(Action<int, string, string> dire)
        {
            if (++tourGraines % 5 != 0) return;
            double temps = GameMain.gameTick / 60.0;
            bool debut = grainesPour != GameMain.data || temps < grainesTemps; // partie ouverte ou rechargée : on regarde sans rien dire
            if (debut) { grainesVues.Clear(); ciblesVides.Clear(); grainesPour = GameMain.data; }
            grainesTemps = temps;
            List<Graine> l = Graines();
            HashSet<int> systemes = new HashSet<int>(Usines("").Where(f => f.entityCount > 0).Select(f => f.planet.star.index));
            foreach (Graine g in l)
            {
                if (!g.Vers.isAlive) ciblesVides.Add(g.Cible);
                if (grainesVues.ContainsKey(g.Ennemi)) continue;
                grainesVues[g.Ennemi] = g.Cible;
                if (!debut && systemes.Contains(g.Vers.starData.index)) dire(160, g.Vers.starData.displayName, "temps=" + Math.Round(g.Arrivee));
            }
            foreach (int id in ciblesVides.ToList())
            {
                EnemyDFHiveSystem h = GameMain.data.spaceSector.GetHiveByAstroId(id);
                if (h != null && h.isAlive) { ciblesVides.Remove(id); if (SystemeVisible(h.starData)) dire(164, h.starData.displayName, ""); }
                else if (!l.Any(g => g.Cible == id)) ciblesVides.Remove(id); // la graine a été détruite ou n'est plus visible
            }
            foreach (int id in grainesVues.Keys.ToList()) if (!l.Any(g => g.Ennemi == id)) grainesVues.Remove(id);
        }
    }
}
