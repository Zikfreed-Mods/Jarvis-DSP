// RÉSERVE, SANS COMMANDE (Zikfreed, 10/12) : l'ancienne commande /plans est retirée (l'IA lit le jeu en direct),
// mais ce code est gardé ici, compilé, pour le jour où l'IA concevra ou modifiera des plans : il sait déjà
// fabriquer un plan du jeu (BlueprintData.CreateNew, BlueprintUtils.GenerateBlueprintData, CheckBuildingData,
// SaveBlueprintData), relever le relief et lire les sphères. Zikfreed efface parfois l'historique du projet :
// ne pas supprimer ce fichier. Idée qui s'en servira : « Suivi des versions.md », plan trop gros posé en deux fois.
// Ce qu'il fait si on le rebranche : le plan de la planète où l'on est, son relief, les plans des sphères de Dyson,
// une fiche d'implantation de chaque planète. Écrit seulement dans <Blueprint>\99 IA\<partie>. Fil principal seulement.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;

namespace JarvisCortex
{
    static class Plans
    {
        // Outils prêtés par Jarvis Voice Command.
        static string N(double v) { return JarvisDSP.JarvisApi.Nombre(v); }
        static string NomObjet(int id) { return JarvisDSP.JarvisApi.NomObjet(id); }
        static IEnumerable<PlanetFactory> Usines(string tout) { return JarvisDSP.JarvisApi.Usines(); }

        static string DossierPlans()
        {
            string partie = string.IsNullOrEmpty(GameMain.gameName) ? "sans nom" : GameMain.gameName;
            return Path.Combine(Path.Combine(GameConfig.blueprintFolder, "99 IA"), NomFichier(partie));
        }

        static string NomFichier(string s)
        {
            foreach (char c in Path.GetInvalidFileNameChars()) s = s.Replace(c, '_');
            return s.Trim();
        }

        // quoi = planete, spheres ou fiches ; vide = tout.
        internal static string Faire(string quoi)
        {
            string dossier = DossierPlans();
            Directory.CreateDirectory(dossier);
            StringBuilder b = new StringBuilder("PLANS POUR CLAUDE : " + dossier + "\n");
            if (quoi == "" || quoi == "planete") b.Append(PlanPlanete(dossier)).Append('\n');
            if (quoi == "" || quoi == "planete" || quoi == "relief")
            {
                // Le jeu garde aussi le sol des autres planètes du système où l'on est : leur relief au passage.
                PlanetData ici = GameMain.localPlanet;
                StarData etoile = ici != null ? ici.star : GameMain.localStar;
                if (etoile != null)
                    foreach (PlanetData autre in etoile.planets)
                        if (autre != null && autre != ici && autre.data != null && autre.type != EPlanetType.Gas) b.Append(Relief(autre, dossier)).Append('\n');
            }
            if (quoi == "" || quoi == "spheres") b.Append(PlansSpheres(dossier));
            if (quoi == "" || quoi == "fiches") b.Append(FichesImplantation(dossier));
            return b.ToString();
        }

        // Le jeu ne sait faire un plan que de la planète chargée (relief et collisions).
        static string PlanPlanete(string dossier)
        {
            PlanetData p = GameMain.localPlanet;
            if (p == null || p.factory == null || p.aux == null || p.physics == null)
                return "Plan du jeu : impossible ici. Il faut être posé sur une planète qui a des bâtiments.";
            PlanetFactory f = p.factory;
            List<int> ids = new List<int>();
            for (int i = 1; i < f.entityCursor; i++) if (f.entityPool[i].id == i) ids.Add(i);
            if (ids.Count == 0) return "Plan du jeu : aucun bâtiment sur " + p.displayName + ".\n" + Relief(p, dossier); // planète vierge : le relief sert quand même
            DateTime debut = DateTime.Now;
            BlueprintData bp = BlueprintData.CreateNew();
            BlueprintUtils.GenerateBlueprintData(bp, p, p.aux, ids.ToArray(), ids.Count, 0f, null, false);
            bp.CheckBuildingData();
            bp.shortDesc = p.displayName;
            bp.desc = "Toute la planète " + p.displayName + " (partie " + GameMain.gameName + "), " + ids.Count + " bâtiments. Fait par Jarvis pour l'IA le " + DateTime.Now.ToString("yyyy-MM-dd HH:mm") + ".";
            string fichier = Path.Combine(dossier, NomFichier(p.displayName) + ".txt");
            Exception ex;
            if (!bp.SaveBlueprintData(fichier, out ex))
                return "Plan du jeu : échec de l'enregistrement (" + (ex == null ? "inconnu" : ex.Message) + ").";
            int ms = (int)(DateTime.Now - debut).TotalMilliseconds;
            return "Plan du jeu : " + p.displayName + ", " + ids.Count + " bâtiments, " + bp.buildings.Length + " dans le plan, "
                 + ms + " ms -> " + Path.GetFileName(fichier) + "\n" + Relief(p, dossier);
        }

        // Relief de la planète chargée : hauteur du sol (fondations comprises) tous les 4 degrés, en mètres par rapport au rayon.
        static string Relief(PlanetData p, string dossier)
        {
            if (p.data == null) return "Relief de " + p.displayName + " : données du sol absentes.";
            // waterHeight se compte depuis le rayon : 0 = la mer est au niveau 0 (vérifié sur NTR, lacs à -1,6 m, 2026-12-05).
            bool eau = p.waterItemId != 0;
            float mer = p.realRadius + p.waterHeight;
            StringBuilder b = new StringBuilder("RELIEF de " + p.displayName + " : rayon " + N(p.realRadius) + " m, "
                + (eau ? "liquide « " + NomObjet(p.waterItemId) + " », niveau " + p.waterHeight.ToString("0.#") + " m" : "sans liquide") + "\n"
                + "Hauteur du sol en mètres (fondations comprises), une ligne par latitude (de 88° N à 88° S, tous les 4°), une valeur par longitude (de 180° O à 176° E, tous les 4°). ~ = sous le liquide.\n");
            float min = float.MaxValue, max = float.MinValue; double somme = 0; int n = 0, sous = 0, modifie = 0;
            for (int lat = 88; lat >= -88; lat -= 4)
            {
                b.Append(lat >= 0 ? lat + "N" : -lat + "S").Append(" :");
                for (int lon = -180; lon < 180; lon += 4)
                {
                    double la = lat * Math.PI / 180, lo = lon * Math.PI / 180;
                    Vector3 dir = new Vector3((float)(Math.Cos(la) * Math.Sin(lo)), (float)Math.Sin(la), (float)(-Math.Cos(la) * Math.Cos(lo)));
                    float h = p.data.QueryModifiedHeight(dir * p.realRadius);
                    if (Math.Abs(h - p.data.QueryHeight(dir * p.realRadius)) > 0.05f) modifie++; // fondations ou terrassement
                    bool noye = eau && h < mer;
                    float r = h - p.realRadius;
                    b.Append(' ').Append(noye ? "~" : "").Append(r.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture));
                    min = Math.Min(min, r); max = Math.Max(max, r); somme += r; n++; if (noye) sous++;
                }
                b.Append('\n');
            }
            b.Insert(0, "Résumé : sol de " + min.ToString("0.#") + " à " + max.ToString("0.#") + " m, moyenne " + (somme / n).ToString("0.#") + " m, " + (100 * sous / n) + " % sous le liquide, "
                + (100 * modifie / n) + " % modifié (fondations, terrassement ou trous de la Nuée)\n");
            File.WriteAllText(Path.Combine(dossier, "Relief - " + NomFichier(p.displayName) + ".txt"), b.ToString(), new UTF8Encoding(true));
            return "Relief de " + p.displayName + " : sol de " + Math.Round(min) + " à " + Math.Round(max) + " m, " + (100 * sous / n) + " % sous le liquide, " + (100 * modifie / n) + " % modifié -> Relief - " + NomFichier(p.displayName) + ".txt";
        }

        // Plans des sphères (à coller dans l'éditeur de sphère) et leur état : prévu contre construit.
        static string PlansSpheres(string dossier)
        {
            StringBuilder etat = new StringBuilder("SPHÈRES DE DYSON, partie " + GameMain.gameName + " (" + DateTime.Now.ToString("yyyy-MM-dd HH:mm") + ")\n");
            int n = 0;
            foreach (DysonSphere s in GameMain.data.dysonSpheres)
            {
                if (s == null || s.starData == null) continue;
                int orbites = s.swarm == null ? 0 : s.swarm.orbits.Take(s.swarm.orbitCursor).Count(o => o.id > 0);
                if (s.layerCount == 0 && orbites == 0) continue;
                n++;
                string etoile = s.starData.displayName;
                etat.Append("\n== ").Append(etoile).Append(" : ").Append(s.layerCount).Append(" couche(s), ").Append(orbites).Append(" orbite(s) de voiles, ")
                    .Append(s.swarm == null ? 0 : s.swarm.sailCursor - s.swarm.sailRecycleCursor).Append(" voiles en vol (environ)\n");
                foreach (DysonSphereLayer l in s.layersIdBased)
                {
                    if (l == null || l.id == 0) continue;
                    long ns = 0, nsMax = 0, fs = 0, fsMax = 0, cp = 0, cpMax = 0;
                    int nn = 0, nf = 0, nc = 0;
                    for (int i = 1; i < l.nodeCursor; i++) { DysonNode x = l.nodePool[i]; if (x == null || x.id != i) continue; nn++; ns += x.sp; nsMax += x.spMax; }
                    for (int i = 1; i < l.frameCursor; i++) { DysonFrame x = l.framePool[i]; if (x == null || x.id != i) continue; nf++; fs += x.spA + x.spB; fsMax += 2L * x.spMax; }
                    for (int i = 1; i < l.shellCursor; i++)
                    {
                        DysonShell x = l.shellPool[i]; if (x == null || x.id != i) continue; nc++;
                        if (x.nodecps != null) foreach (int c in x.nodecps) cp += c;
                        cpMax += (long)x.vertexCount * x.cpPerVertex;
                    }
                    etat.Append("- couche ").Append(l.id).Append(" : rayon ").Append(N(l.orbitRadius / 1000.0)).Append(" km, ")
                        .Append(nn).Append(" nœuds (structure ").Append(Pct2(ns, nsMax)).Append("), ")
                        .Append(nf).Append(" cadres (").Append(Pct2(fs, fsMax)).Append("), ")
                        .Append(nc).Append(" coques (cellules ").Append(Pct2(cp, cpMax)).Append(")\n");
                }
                DysonBlueprintData d = DysonBlueprintData.CreateNew();
                if (d.GenerateBlueprintCode(EDysonBlueprintType.DysonSphere, s, null))
                {
                    File.WriteAllText(Path.Combine(dossier, "Sphère - " + NomFichier(etoile) + ".txt"), d.ToBase64String());
                    etat.Append("  plan : Sphère - ").Append(NomFichier(etoile)).Append(".txt\n");
                }
                d.Free();
            }
            File.WriteAllText(Path.Combine(dossier, "Sphères - état.txt"), etat.ToString(), new UTF8Encoding(true));
            return "Sphères : " + n + ", état dans « Sphères - état.txt »\n";
        }

        static string Pct2(long a, long b) { return b <= 0 ? "-" : (100.0 * a / b).ToString("0.#") + " %"; }

        static string LatLong(Vector3 pos)
        {
            Vector3 v = pos.normalized;
            double lat = Math.Asin(Mathf.Clamp(v.y, -1f, 1f)) * 180 / Math.PI, lon = Math.Atan2(v.x, -v.z) * 180 / Math.PI;
            return Math.Abs(Math.Round(lat)) + "° " + (lat >= 0 ? "N" : "S") + " " + Math.Abs(Math.Round(lon)) + "° " + (lon >= 0 ? "E" : "O");
        }

        static string Logique(object l) { string s = l.ToString(); return s == "Supply" ? "fournit" : s == "Demand" ? "demande" : ""; }

        // Une fiche par planète : stations (ce qu'elles échangent) et machines rattachées à la station la plus proche = un bloc.
        static string FichesImplantation(string dossier)
        {
            int n = 0;
            StringBuilder resume = new StringBuilder();
            foreach (PlanetFactory f in Usines(""))
            {
                PlanetData p = f.planet;
                StringBuilder b = new StringBuilder("IMPLANTATION de " + p.displayName + " (" + (p.star == null ? "?" : p.star.displayName) + "), partie " + GameMain.gameName
                    + ", " + DateTime.Now.ToString("yyyy-MM-dd HH:mm") + "\n");
                Dictionary<int, int> parType = new Dictionary<int, int>();
                int total = 0;
                for (int i = 1; i < f.entityCursor; i++)
                {
                    EntityData e = f.entityPool[i]; if (e.id != i) continue;
                    total++; int c; parType.TryGetValue(e.protoId, out c); parType[e.protoId] = c + 1;
                }
                if (total == 0) continue; // planète visitée sans aucun bâtiment
                b.Append(total).Append(" bâtiments. Par type : ").Append(string.Join(", ", parType.OrderByDescending(x => x.Value).Select(x => NomObjet(x.Key) + " " + x.Value).ToArray())).Append("\n\n");

                // Stations = centres des blocs.
                List<StationComponent> stations = new List<StationComponent>();
                if (f.transport != null)
                    for (int i = 1; i < f.transport.stationCursor; i++) { StationComponent s = f.transport.stationPool[i]; if (s != null && s.id == i) stations.Add(s); }
                Dictionary<int, Dictionary<string, int>> blocs = new Dictionary<int, Dictionary<string, int>>();
                Dictionary<string, int> horsBloc = new Dictionary<string, int>();
                for (int i = 1; i < f.entityCursor; i++)
                {
                    EntityData e = f.entityPool[i]; if (e.id != i) continue;
                    string quoi = null;
                    if (e.assemblerId > 0) { int r = f.factorySystem.assemblerPool[e.assemblerId].recipeId; RecipeProto rp = r > 0 ? LDB.recipes.Select(r) : null; quoi = NomObjet(e.protoId) + " : " + (rp == null ? "sans recette" : rp.name); }
                    else if (e.labId > 0) { LabComponent lab = f.factorySystem.labPool[e.labId]; RecipeProto rp = lab.recipeId > 0 ? LDB.recipes.Select(lab.recipeId) : null; quoi = "Labo : " + (lab.researchMode ? "recherche" : rp == null ? "vide" : rp.name); }
                    else if (e.fractionatorId > 0) quoi = NomObjet(e.protoId);
                    else if (e.ejectorId > 0 || e.siloId > 0) quoi = NomObjet(e.protoId);
                    if (quoi == null) continue;
                    int proche = 0; float dmin = 120f * 120f;
                    foreach (StationComponent s in stations)
                    {
                        if (s.isCollector || s.isVeinCollector) continue;
                        float d = (f.entityPool[s.entityId].pos - e.pos).sqrMagnitude;
                        if (d < dmin) { dmin = d; proche = s.id; }
                    }
                    Dictionary<string, int> cible = horsBloc;
                    if (proche > 0 && !blocs.TryGetValue(proche, out cible)) { cible = new Dictionary<string, int>(); blocs[proche] = cible; }
                    int k; cible.TryGetValue(quoi, out k); cible[quoi] = k + 1;
                }
                foreach (StationComponent s in stations.OrderByDescending(x => f.entityPool[x.entityId].pos.normalized.y))
                {
                    string type = s.isCollector ? "Collecteur orbital" : s.isVeinCollector ? "Station d'extraction" : s.isStellar ? "Station interstellaire" : "Station planétaire";
                    b.Append("[").Append(type).Append(" ").Append(s.id).Append("] ").Append(LatLong(f.entityPool[s.entityId].pos)).Append('\n');
                    List<string> echanges = new List<string>();
                    if (s.storage != null)
                        foreach (StationStore st in s.storage)
                        {
                            if (st.itemId <= 0) continue;
                            string lo = Logique(st.localLogic), re = s.isStellar ? Logique(st.remoteLogic) : "";
                            echanges.Add(NomObjet(st.itemId) + (lo == "" && re == "" ? " (stock)" : " (" + (lo != "" ? "planète : " + lo : "") + (lo != "" && re != "" ? ", " : "") + (re != "" ? "galaxie : " + re : "") + ")"));
                        }
                    if (echanges.Count > 0) b.Append("  échange : ").Append(string.Join(" ; ", echanges.ToArray())).Append('\n');
                    Dictionary<string, int> m;
                    if (blocs.TryGetValue(s.id, out m))
                        b.Append("  machines autour : ").Append(string.Join(", ", m.OrderByDescending(x => x.Value).Select(x => x.Key + " x" + x.Value).ToArray())).Append('\n');
                }
                if (horsBloc.Count > 0)
                    b.Append("[Hors bloc : à plus de 120 m d'une station]\n  ").Append(string.Join(", ", horsBloc.OrderByDescending(x => x.Value).Select(x => x.Key + " x" + x.Value).ToArray())).Append('\n');
                File.WriteAllText(Path.Combine(dossier, "Fiche - " + NomFichier(p.displayName) + ".txt"), b.ToString(), new UTF8Encoding(true));
                n++;
            }
            return "Fiches d'implantation : " + n + " planètes\n";
        }
    }
}
