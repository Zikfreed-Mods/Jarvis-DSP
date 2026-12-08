// Jarvis : la planète avant de construire (« Jarvis, exploite la planète »).
// Gisements (où, combien, exploités ou non, sous le courant ou non), courant, stations, foreuses vides, trous de bases rasées.
// Lecture seule. Fil principal seulement.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;

namespace JarvisDSP
{
    static class Planete
    {
        static string N(double v) { return JarvisDSP.JarvisApi.Nombre(v); }
        static string NomObjet(int id) { return JarvisDSP.JarvisApi.NomObjet(id); }

        const int ModeleTrouDeBase = 406; // trou laissé par une base de la Nuée des ombres rasée

        // nom = une planète exploitée (une partie du nom suffit) ; vide = celle où est Icarus.
        internal static string Decrire(string nom)
        {
            if (!JarvisDSP.JarvisApi.EnPartie()) return "Aucune partie en cours.";
            PlanetFactory f = Trouver(nom);
            if (f == null) return nom == "" ? "Icarus n'est pas sur une planète exploitée. Donne un nom : /planete?nom=..." : "Pas de planète exploitée qui s'appelle « " + nom + " ».";
            PlanetData p = f.planet;
            bool ici = GameMain.localPlanet == p && GameMain.mainPlayer != null;
            Vector3 moi = ici ? GameMain.mainPlayer.position : Vector3.zero;
            List<Vector3[]> courant = Couverture(f);

            StringBuilder b = new StringBuilder("PLANETE " + p.displayName + " (rayon " + N(p.realRadius) + " m, vent " + N(p.windStrength * 100) + " %, lumière " + N(p.luminosity * 100) + " %)");
            b.Append(ici ? ", Icarus en " + Position(moi) : ", Icarus ailleurs").Append('\n');
            b.Append("Positions : latitude N/S, longitude E/O, comme dans le jeu. « courant » = filons dans la zone d'un pylône ou d'un bâtiment qui distribue le courant.\n");

            // Gisements : groupes de filons du jeu, avec ce que les foreuses en prennent.
            Dictionary<int, int[]> parGroupe = new Dictionary<int, int[]>(); // filons, exploités, sous le courant, enterrés
            for (int i = 1; i < f.veinCursor; i++)
            {
                VeinData v = f.veinPool[i];
                if (v.id != i) continue;
                int[] c;
                if (!parGroupe.TryGetValue(v.groupIndex, out c)) parGroupe[v.groupIndex] = c = new int[4];
                c[0]++;
                if (v.minerCount > 0) c[1]++;
                if (Couvert(courant, v.pos)) c[2]++;
                if (Enterre(f, i)) c[3]++;
            }
            VeinGroup[] groupes = f.veinGroups ?? new VeinGroup[0];
            List<int> ordre = Enumerable.Range(0, groupes.Length).Where(i => groupes[i].count > 0 && groupes[i].type != EVeinType.None).ToList();
            if (ici) ordre = ordre.OrderBy(i => (groupes[i].pos * p.realRadius - moi).magnitude).ToList();
            b.Append("\n").Append(PasEncorePrevu(f));
            b.Append("\nGISEMENTS (" + ordre.Count + ")" + (ici ? ", du plus proche au plus loin" : "") + " :\n");
            foreach (int i in ordre)
            {
                VeinGroup g = groupes[i];
                Vector3 pos = g.pos.normalized * p.realRadius;
                int[] c;
                if (!parGroupe.TryGetValue(i, out c)) c = new int[4];
                b.Append("- ").Append(NomFilon(g.type)).Append(" n°").Append(i).Append(" en ").Append(Position(pos));
                if (ici) b.Append(", à ").Append(N((pos - moi).magnitude)).Append(" m");
                b.Append(" : ").Append(c[0]).Append(" filons, ").Append(c[1]).Append(" exploités, ");
                b.Append(g.type == EVeinType.Oil ? "pétrole" : "reste " + N(g.amount));
                b.Append(c[2] == 0 ? ", PAS de courant" : c[2] == c[0] ? ", courant partout" : ", courant sur " + c[2] + " filons");
                if (c[3] > 0) b.Append(c[3] == c[0] ? ", ENTERRÉ sous les fondations" : ", " + c[3] + " filons enterrés");
                b.Append('\n');
            }

            // Courant.
            PowerSystem ps = f.powerSystem;
            int poteaux = 0, reseaux = 0;
            Dictionary<string, int> sources = new Dictionary<string, int>();
            if (ps != null)
            {
                for (int i = 1; i < ps.nodeCursor; i++) if (ps.nodePool[i].id == i && ps.nodePool[i].coverRadius > 0) poteaux++;
                for (int i = 1; i < ps.netCursor; i++) if (ps.netPool[i] != null && ps.netPool[i].id == i) reseaux++;
                for (int i = 1; i < ps.genCursor; i++)
                {
                    PowerGeneratorComponent g = ps.genPool[i];
                    if (g.id != i) continue;
                    string t = g.photovoltaic ? "solaires" : g.wind ? "éoliennes" : g.geothermal ? "géothermiques" : g.gamma ? "récepteurs de rayons" : "à combustible";
                    int n;
                    sources.TryGetValue(t, out n);
                    sources[t] = n + 1;
                }
            }
            b.Append("\nCOURANT : ").Append(reseaux).Append(" réseau(x), ").Append(poteaux).Append(" bâtiments qui distribuent (pylônes...), centrales : ");
            b.Append(sources.Count == 0 ? "aucune" : string.Join(", ", sources.Select(x => x.Value + " " + x.Key).ToArray())).Append('\n');

            // Stations.
            int planetaires = 0, stellaires = 0, collecteurs = 0;
            PlanetTransport tr = f.transport;
            if (tr != null)
                for (int i = 1; i < tr.stationCursor; i++)
                {
                    StationComponent s = tr.stationPool[i];
                    if (s == null || s.id != i) continue;
                    if (s.isCollector) collecteurs++;
                    else if (s.isVeinCollector) continue; // grande foreuse : comptée avec les foreuses
                    else if (s.isStellar) stellaires++;
                    else planetaires++;
                }
            b.Append("STATIONS : ").Append(planetaires).Append(" planétaires, ").Append(stellaires).Append(" interstellaires");
            if (collecteurs > 0) b.Append(", ").Append(collecteurs).Append(" collecteurs orbitaux");
            b.Append('\n');

            // Foreuses qui n'ont plus rien à extraire : à déplacer.
            List<Vector3> vides = ForeusesVides(f);
            if (ici) vides = vides.OrderBy(x => (x - moi).magnitude).ToList();
            b.Append("FOREUSES VIDES : ").Append(vides.Count);
            foreach (Vector3 x in vides.Take(10)) b.Append("\n- en ").Append(Position(x)).Append(ici ? ", à " + N((x - moi).magnitude) + " m" : "");
            if (vides.Count > 10) b.Append("\n- et ").Append(vides.Count - 10).Append(" autres");
            b.Append('\n');

            // Trous de bases rasées : place pour la géothermie (les trous « actifs » se rebouchent avec /reboucher).
            HashSet<int> avecCentrale = new HashSet<int>();
            if (ps != null) for (int i = 1; i < ps.genCursor; i++) if (ps.genPool[i].id == i && ps.genPool[i].geothermal && ps.genPool[i].baseRuinId > 0) avecCentrale.Add(ps.genPool[i].baseRuinId);
            List<Vector3> libres = new List<Vector3>();
            int trous = 0;
            for (int i = 1; i < f.ruinCursor; i++)
            {
                RuinData r = f.ruinPool[i];
                if (r.id != i || r.modelIndex != ModeleTrouDeBase) continue;
                trous++;
                if (!avecCentrale.Contains(i)) libres.Add(r.pos);
            }
            if (ici) libres = libres.OrderBy(x => (x - moi).magnitude).ToList();
            b.Append("TROUS DE BASES RASÉES : ").Append(trous).Append(", dont ").Append(trous - libres.Count).Append(" avec une centrale géothermique");
            // Comment le jeu pose une centrale dans un trou (pour copier) : écart et hauteur entre la centrale et le trou.
            if (ps != null)
                for (int i = 1; i < ps.genCursor; i++)
                {
                    if (ps.genPool[i].id != i || !ps.genPool[i].geothermal || ps.genPool[i].baseRuinId <= 0) continue;
                    RuinData r = f.ruinPool[ps.genPool[i].baseRuinId];
                    EntityData e = f.entityPool[ps.genPool[i].entityId];
                    b.Append("\n- centrale dans un trou en ").Append(Position(e.pos)).Append(" : à ").Append(N(Vector3.ProjectOnPlane(e.pos - r.pos, r.pos.normalized).magnitude))
                     .Append(" m du centre du trou, hauteur centrale ").Append(N(e.pos.magnitude - p.realRadius)).Append(" m, trou ").Append(N(r.pos.magnitude - p.realRadius))
                     .Append(" m, angle entre les deux ").Append(N(Quaternion.Angle(e.rot, r.rot))).Append("°");
                }
            foreach (Vector3 x in libres.Take(10)) b.Append("\n- libre en ").Append(Position(x)).Append(", hauteur ").Append(N(x.magnitude - p.realRadius)).Append(" m").Append(ici ? ", à " + N((x - moi).magnitude) + " m" : "");
            if (libres.Count > 10) b.Append("\n- et ").Append(libres.Count - 10).Append(" autres libres");
            return b.Append('\n').ToString();
        }

        // Comme la fenêtre de la planète du jeu, choix « Pas encore prévue » : filons qu'aucune foreuse CONSTRUITE ET SOUS COURANT ne prend
        // (les fantômes et les foreuses sans courant n'y comptent pas). Le but du joueur : tout à 0.
        internal static string PasEncorePrevu(PlanetFactory f)
        {
            HashSet<int> pris = new HashSet<int>();
            FactorySystem fs = f.factorySystem;
            PowerSystem ps = f.powerSystem;
            if (fs != null)
                for (int i = 1; i < fs.minerCursor; i++)
                {
                    MinerComponent m = fs.minerPool[i];
                    if (m.id != i || m.veins == null) continue;
                    if (ps != null && (m.pcId <= 0 || ps.consumerPool[m.pcId].networkId <= 0)) continue;
                    for (int k = 0; k < m.veinCount && k < m.veins.Length; k++) pris.Add(m.veins[k]);
                }
            Dictionary<int, long> reste = new Dictionary<int, long>();
            Dictionary<int, int> filons = new Dictionary<int, int>(), enterres = new Dictionary<int, int>();
            for (int i = 1; i < f.veinCursor; i++)
            {
                VeinData v = f.veinPool[i];
                if (v.id != i || v.amount <= 0 || pris.Contains(i)) continue;
                long a; int n;
                reste.TryGetValue(v.productId, out a); reste[v.productId] = a + v.amount;
                filons.TryGetValue(v.productId, out n); filons[v.productId] = n + 1;
                if (Enterre(f, i)) { enterres.TryGetValue(v.productId, out n); enterres[v.productId] = n + 1; }
            }
            if (reste.Count == 0) return "PAS ENCORE PRÉVU (fenêtre de la planète) : tout est à 0, tout est exploité.\n";
            StringBuilder b = new StringBuilder("PAS ENCORE PRÉVU (fenêtre de la planète, but = tout à 0 ; fantômes et foreuses sans courant non comptés) :\n");
            foreach (KeyValuePair<int, long> x in reste.OrderByDescending(k => k.Value))
            {
                int e;
                enterres.TryGetValue(x.Key, out e);
                b.Append("- ").Append(NomObjet(x.Key)).Append(" : ").Append(N(x.Value)).Append(" en ").Append(filons[x.Key]).Append(" filons").Append(e > 0 ? ", dont " + e + " enterrés" : "").Append('\n');
            }
            return b.ToString();
        }

        // Les filons d'un gisement de la planète où est Icarus, en degrés décimaux (ceux qu'attend /fantome).
        internal static string Gisement(int n)
        {
            if (!JarvisDSP.JarvisApi.EnPartie()) return "Aucune partie en cours.";
            PlanetFactory f = Trouver("");
            if (f == null) return "Icarus n'est pas sur une planète exploitée.";
            StringBuilder b = new StringBuilder();
            int c = 0;
            for (int i = 1; i < f.veinCursor; i++)
            {
                VeinData v = f.veinPool[i];
                if (v.id != i || v.groupIndex != n) continue;
                if (c++ == 0) b.Append("GISEMENT n°" + n + " (" + NomFilon(v.type) + ") sur " + f.planet.displayName + " : lat et lon en degrés, nord et est positifs\n");
                b.Append("- filon ").Append(i).Append(" : ").Append(Decimal(v.pos)).Append(", reste ").Append(N(v.amount)).Append(v.minerCount > 0 ? ", exploité" : "").Append(Enterre(f, i) ? ", ENTERRÉ" : "").Append('\n');
            }
            return c == 0 ? "Pas de gisement n°" + n + " ici (voir /planete)." : b.ToString();
        }

        // Filon enfoui sous les fondations (le jeu le descend sous la surface) : aucune foreuse ne le prend.
        internal static bool Enterre(PlanetFactory f, int i)
        {
            return f.veinPool[i].pos.magnitude < f.planet.realRadius - 20; // enfoui : plusieurs dizaines de mètres plus bas (50 m sur NTR)
        }

        internal static string Decimal(Vector3 pos)
        {
            int latd, latf, logd, logf;
            bool nord, sud, ouest, est;
            Maths.GetLatitudeLongitude(pos, out latd, out latf, out logd, out logf, out nord, out sud, out ouest, out est);
            double lat = (latd + latf / 60.0) * (sud ? -1 : 1), lon = (logd + logf / 60.0) * (ouest ? -1 : 1);
            return "lat " + lat.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) + " lon " + lon.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture);
        }

        static PlanetFactory Trouver(string nom)
        {
            if (nom == "") return GameMain.localPlanet == null ? null : GameMain.localPlanet.factory;
            string n = nom.ToLowerInvariant();
            PlanetFactory meilleure = null;
            foreach (PlanetFactory f in JarvisDSP.JarvisApi.Usines())
            {
                string d = f.planet.displayName.ToLowerInvariant();
                if (d == n) return f;
                if (meilleure == null && d.Contains(n)) meilleure = f;
            }
            return meilleure;
        }

        static string NomFilon(EVeinType t)
        {
            VeinProto v = LDB.veins.Select((int)t);
            return v != null && v.MiningItem > 0 ? NomObjet(v.MiningItem) : t.ToString();
        }

        // Latitude et longitude, à la façon du jeu (12°34' N 45°06' E).
        static string Position(Vector3 pos)
        {
            int latd, latf, logd, logf;
            bool nord, sud, ouest, est;
            Maths.GetLatitudeLongitude(pos, out latd, out latf, out logd, out logf, out nord, out sud, out ouest, out est);
            return latd + "°" + latf.ToString("00") + "' " + (nord ? "N" : sud ? "S" : "") + " " + logd + "°" + logf.ToString("00") + "' " + (est ? "E" : ouest ? "O" : "");
        }

        // Zones de courant : centre et rayon de chaque bâtiment qui distribue le courant.
        static List<Vector3[]> Couverture(PlanetFactory f)
        {
            List<Vector3[]> l = new List<Vector3[]>();
            PowerSystem ps = f.powerSystem;
            if (ps == null) return l;
            for (int i = 1; i < ps.nodeCursor; i++)
            {
                PowerNodeComponent n = ps.nodePool[i];
                if (n.id != i || n.coverRadius <= 0 || n.entityId <= 0) continue;
                l.Add(new[] { f.entityPool[n.entityId].pos, new Vector3(n.coverRadius, 0, 0) });
            }
            return l;
        }

        static bool Couvert(List<Vector3[]> zones, Vector3 pos)
        {
            foreach (Vector3[] z in zones) if ((z[0] - pos).magnitude <= z[1].x) return true;
            return false;
        }

        static List<Vector3> ForeusesVides(PlanetFactory f)
        {
            List<Vector3> r = new List<Vector3>();
            FactorySystem fs = f.factorySystem;
            if (fs == null) return r;
            for (int i = 1; i < fs.minerCursor; i++)
            {
                MinerComponent m = fs.minerPool[i];
                if (m.id != i || m.type != EMinerType.Vein || m.entityId <= 0) continue;
                bool vide = true;
                if (m.veins != null)
                    for (int j = 0; j < m.veinCount && j < m.veins.Length; j++)
                    {
                        int v = m.veins[j];
                        if (v > 0 && v < f.veinCursor && f.veinPool[v].id == v && f.veinPool[v].amount > 0) { vide = false; break; }
                    }
                if (vide) r.Add(f.entityPool[m.entityId].pos);
            }
            return r;
        }
    }
}
