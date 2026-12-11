// Jarvis : la lave dans la ferme solaire (Zikfreed, 9/12, Gamma Pegasi I : « des panneaux partout, sauf sur les rivières de lave,
// où on mettra de la géothermie »). Le jeu (PowerSystem.CalculateGeothermalStrength) : une centrale géothermique ne produit que
// sur une planète à océan de lave (waterItemId = -1) ; sa force vient de la profondeur du sol sous elle (sous 196 m, à trois
// distances autour de points de détection), de 1 + des bonus ou malus. Lecture seule : on peut la mesurer partout avant de poser.
// Le béton relève le sol (FlattenTerrainReform recalcule la force) : jamais de fondations sur la lave ; « restaurer le terrain »
// rend la lave. Une place à 39 % vaut quand même mieux que rien : rien d'autre ne tient sur la lave.
// /geothermie (Cortex, lecture seule) : les centrales de la planète (force réelle et force recalculée) et la carte de la lave.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;

namespace JarvisDSP
{
    static partial class Exploiter
    {
        const float SeuilLave = 0.1f;          // en dessous, on ne pose pas (rien ne tient sur la lave de toute façon)
        static float EcartLave = EcartGeothermie;   // réglable par /exploiter?ecartlave= pour les essais

        static bool PlaneteDeLave(PlanetData p) { return p != null && p.waterItemId == -1 && p.data != null; }

        // Toutes les places de la lave, les plus fortes d'abord, chacune avec sa meilleure orientation (0, 90, 180, 270°).
        static List<KeyValuePair<Vector3, float>> PlacesLave(PlanetFactory f, PlanetData p, out List<int> angles)
        {
            List<KeyValuePair<Vector3, float>> l = new List<KeyValuePair<Vector3, float>>();
            angles = new List<int>();
            if (!PlaneteDeLave(p) || f.powerSystem == null) return l;
            float R = p.realRadius, pas = 3f; // grille fine : le meilleur point d'un creux, puis l'écart entre centrales
            List<KeyValuePair<Vector3, float>> tous = new List<KeyValuePair<Vector3, float>>();
            List<int> ang = new List<int>();
            int anneaux = Mathf.FloorToInt(Mathf.PI * R / pas);
            for (int k = 0; k <= anneaux; k++)
            {
                float t = k * pas / R;
                int n = Mathf.Max(1, Mathf.FloorToInt(2 * Mathf.PI * R * Mathf.Sin(t) / pas));
                for (int j = 0; j < n; j++)
                {
                    Vector3 v = Maths.GetPosByLatitudeAndLongitude(90f - t * Mathf.Rad2Deg, (j + 0.5f * (k % 2)) * 360f / n - 180f, R);
                    float h = p.data.QueryModifiedHeight(v);
                    if (h >= Mer(p) - 0.1f) continue; // pas dans la lave
                    Vector3 q = v.normalized * Mer(p);
                    float mieux = 0; int a = 0;
                    for (int y = 0; y < 360; y += 90)
                    {
                        float s = f.powerSystem.CalculateGeothermalStrength(q, Maths.SphericalRotation(q, y), 0);
                        if (s > mieux) { mieux = s; a = y; }
                    }
                    if (mieux < SeuilLave) continue;
                    tous.Add(new KeyValuePair<Vector3, float>(q, mieux));
                    ang.Add(a);
                }
            }
            // Les plus fortes d'abord, puis l'écart du jeu entre deux centrales (et avec celles déjà là).
            List<Vector3> deja = new List<Vector3>();
            for (int i = 1; i < f.powerSystem.genCursor; i++)
                if (f.powerSystem.genPool[i].id == i && f.powerSystem.genPool[i].geothermal) deja.Add(f.entityPool[f.powerSystem.genPool[i].entityId].pos);
            for (int i = 1; i < f.prebuildCursor; i++)
                if (f.prebuildPool[i].id == i && f.prebuildPool[i].protoId == CentraleGeothermique) deja.Add(f.prebuildPool[i].pos);
            float e2 = EcartLave * EcartLave;
            foreach (int i in Enumerable.Range(0, tous.Count).OrderByDescending(i => tous[i].Value))
            {
                Vector3 q = tous[i].Key;
                if (deja.Any(x => (x - q).sqrMagnitude < e2) || l.Any(x => (x.Key - q).sqrMagnitude < e2)) continue;
                l.Add(tous[i]);
                angles.Add(ang[i]);
            }
            return l;
        }

        static List<KeyValuePair<Vector3, float>> laveCalculee; static List<int> laveAngles; static PlanetData lavePour;

        static float MwLave(PlanetFactory f, PlanetData p)
        {
            laveCalculee = PlacesLave(f, p, out laveAngles); lavePour = p;
            ItemProto c = LDB.items.Select(CentraleGeothermique);
            return laveCalculee.Sum(x => x.Value) * c.prefabDesc.genEnergyPerTick * 60f / 1e6f;
        }

        // Pose les centrales sur la lave (fantômes). Renvoie le nombre posé.
        static int PoserLave(PlanetFactory f, PlanetData p, Socle socle, StringBuilder b, Bilan bl)
        {
            if (!PlaneteDeLave(p)) return 0;
            if (lavePour != p || laveCalculee == null) MwLave(f, p);
            ItemProto c = LDB.items.Select(CentraleGeothermique);
            int n = 0; float force = 0, mini = 9, maxi = 0;
            for (int i = 0; i < laveCalculee.Count; i++)
            {
                Vector3 q = laveCalculee[i].Key;
                if (socle != null && DansSocle(socle, q, 3)) continue;
                if (Chantier.Occupe(f, q, 2f, false) != null) continue;
                Chantier.Ajouter(f, p, c, q, Maths.SphericalRotation(q, laveAngles[i]), null, 0);
                n++; float s = laveCalculee[i].Value; force += s; mini = Mathf.Min(mini, s); maxi = Mathf.Max(maxi, s);
            }
            bl.Centrales += n;
            float mw = force * c.prefabDesc.genEnergyPerTick * 60f / 1e6f;
            int dansMecha = GameMain.mainPlayer.package.GetItemCount(CentraleGeothermique);
            b.Append("- Lave : ").Append(n).Append(" centrales géothermiques prévues (force ").Append(N(mini * 100)).Append(" à ").Append(N(maxi * 100))
             .Append(" %, moyenne ").Append(N(n > 0 ? force / n * 100 : 0)).Append(" %, ").Append(N(EcartLave)).Append(" m entre deux) : ≈ ").Append(N(mw)).Append(" MW jour et nuit")
             .Append(n > dansMecha ? " ; MANQUE " + (n - dansMecha) + " dans le mécha (" + dansMecha + ") : restent en fantômes" : "").Append('\n');
            laveCalculee = null; lavePour = null;
            return n;
        }

        // /geothermie (Cortex, lecture seule) : les centrales de la planète où l'on est, et la carte de la lave.
        internal static string Geothermie(Dictionary<string, string> a)
        {
            if (!JarvisDSP.JarvisApi.EnPartie()) return "Aucune partie en cours.";
            PlanetData p = GameMain.localPlanet;
            if (p == null || p.factory == null) return "Pas sur une planète.";
            PlanetFactory f = p.factory;
            PowerSystem ps = f.powerSystem;
            StringBuilder b = new StringBuilder("GÉOTHERMIE " + p.displayName + (PlaneteDeLave(p) ? " (planète de lave)" : " (pas de lave : seulement les trous de la Nuée)") + "\n");
            ItemProto c = LDB.items.Select(CentraleGeothermique);
            float total = 0; int n = 0;
            Vector3 moi = GameMain.mainPlayer.position;
            List<string> lignes = new List<string>();
            for (int i = 1; ps != null && i < ps.genCursor; i++)
            {
                PowerGeneratorComponent g = ps.genPool[i];
                if (g.id != i || !g.geothermal) continue;
                EntityData e = f.entityPool[g.entityId];
                float recalc = ps.CalculateGeothermalStrength(e.pos, e.rot, g.baseRuinId);
                float mw = g.genEnergyPerTick * g.gthStrength * g.gthAffectStrength * 60f / 1e6f;
                total += mw; n++;
                float dist = (e.pos - moi).magnitude;
                lignes.Add((dist < 80 ? "* " : "- ") + Chantier.Position(e.pos) + " : force " + N(g.gthStrength * 100) + " % (recalculée " + N(recalc * 100) + " %), gêne " + N(g.gthAffectStrength * 100)
                    + " %, " + N(mw) + " MW, à " + N(dist) + " m de toi" + (g.baseRuinId > 0 ? ", trou de la Nuée" : ""));
            }
            b.Append(n).Append(" centrales, ").Append(N(total)).Append(" MW (* = à moins de 80 m de toi)\n");
            foreach (string s in lignes.OrderBy(x => x[0] == '*' ? 0 : 1).Take(60)) b.Append(s).Append('\n');
            if (PlaneteDeLave(p) && ArgB(a, "carte") == "1")
            {
                List<int> ang;
                List<KeyValuePair<Vector3, float>> l = PlacesLave(f, p, out ang);
                b.Append("CARTE : ").Append(l.Count).Append(" places libres (").Append(N(EcartLave)).Append(" m entre deux), ").Append(N(l.Sum(x => x.Value) * c.prefabDesc.genEnergyPerTick * 60f / 1e6f)).Append(" MW si tout est posé\n");
                foreach (float s in new[] { 1.2f, 1.0f, 0.8f, 0.6f, 0.4f, 0.2f })
                    b.Append("  force ≥ ").Append(N(s * 100)).Append(" % : ").Append(l.Count(x => x.Value >= s)).Append('\n');
                foreach (var x in l.Where(x => (x.Key - moi).magnitude < 80)) b.Append("  près de toi : ").Append(Chantier.Position(x.Key)).Append(" ").Append(N(x.Value * 100)).Append(" %\n");
            }
            return b.ToString();
        }
    }
}
