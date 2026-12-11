// Jarvis : « ferme à éoliennes » (/exploiter?eolien=1). Demande de Zikfreed (9/12, Resource 1 IV, vent 150 %).
// Comme « exploite la planète » (mines, base sur l'équateur avec la tour d'énergie et les stations des minerais), mais :
//   - les échangeurs CHARGENT les accumulateurs (la tour demande les vides, renvoie les pleins) ;
//   - le courant vient d'éoliennes posées partout ailleurs, au plus serré : 10,5 m entre deux éoliennes (le jeu,
//     BuildTool_Click.CheckBuildConditions : 110,25 = 10,5²). Par anneaux, du pôle nord au pôle sud ; une place prise
//     (bâtiment, fantôme, filon libre, base) est sautée, et l'anneau continue comme si l'éolienne y était ;
//   - pas de stations satellites : une éolienne distribue le courant (7,2 m) ; tours de Tesla seulement là où il en manque.
// Tout en fantômes, drones retenus jusqu'au « oui ». Fil principal seulement.
using System;
using System.Collections.Generic;
using UnityEngine;
using System.Text;

namespace JarvisDSP
{
    static partial class Exploiter
    {
        const int Eolienne = 2203;
        const float EcartEoliennes = 10.55f; // le jeu refuse sous 10,5 m ; 5 cm de marge
        static bool modeEolien;
        static readonly int[] DejaEoliennes = { Eolienne };

        // Pose les éoliennes ; renvoie celles qui servent de points du réseau près des bâtiments à alimenter.
        static int PoserEoliennes(PlanetFactory f, PlanetData p, Socle socle, StringBuilder b, Bilan bl, List<Cible> aRelier, List<Noeud> noeuds)
        {
            ItemProto eol = LDB.items.Select(Eolienne);
            float rayon = Chantier.Rayon(eol.prefabDesc);
            float couvre = eol.prefabDesc.powerCoverRadius, relie = eol.prefabDesc.powerConnectDistance;
            float R = p.realRadius;
            List<Vector3> posees = new List<Vector3>();
            int sautees = 0, base_ = 0;
            foreach (Vector3 v in PlacesEoliennes(R))
            {
                Vector3 q = p.data == null ? v : v.normalized * Mathf.Max(p.data.QueryModifiedHeight(v), Niveau(p));
                if (socle != null && DansSocle(socle, q, 3)) { base_++; continue; }
                if (DansLEau(p, q) || Chantier.Occupe(f, q, rayon, false) != null) { sautees++; continue; }
                if (TropPresEolienne(posees, q)) { sautees++; continue; }
                // Éoliennes déjà là (bâties ou en fantôme) : le même écart (planète déjà en partie équipée, essai du 9/12).
                if (Chantier.TourProche(f, q, EcartEoliennes, DejaEoliennes)) { sautees++; continue; }
                Chantier.Ajouter(f, p, eol, q, Maths.SphericalRotation(q, 0), null, 0);
                posees.Add(q);
            }
            bl.Eoliennes = posees.Count;
            // Les éoliennes près d'un bâtiment à alimenter servent de points du réseau à la toile (tours de Tesla dans les trous).
            foreach (Vector3 q in posees)
                foreach (Cible c in aRelier)
                    if ((c.Pos - q).sqrMagnitude < 40f * 40f) { noeuds.Add(new Noeud { Pos = q, Couvre = couvre, Relie = relie }); break; }
            float kw = eol.prefabDesc.genEnergyPerTick * 60f / 1000f * p.windStrength;
            float mw = posees.Count * kw / 1000f;
            int dansMecha = GameMain.mainPlayer.package.GetItemCount(Eolienne);
            b.Append("- Éoliennes : ").Append(posees.Count).Append(" (").Append(N(kw)).Append(" kW chacune, vent ").Append(N(p.windStrength * 100)).Append(" % : ").Append(N(mw)).Append(" MW), ")
             .Append(N(EcartEoliennes)).Append(" m entre deux au moins, anneaux resserrés en quinconce quand c'est possible, du pôle nord au pôle sud ; ").Append(sautees).Append(" places prises sautées, ").Append(base_).Append(" dans la base")
             .Append(posees.Count > dansMecha ? " ; MANQUE " + (posees.Count - dansMecha) + " dans le mécha (" + dansMecha + ") : restent en fantômes" : "").Append('\n');
            if (bl.Echangeurs > 0)
                b.Append("  Échangeurs en charge : ").Append(bl.Echangeurs).Append(" × 54 MW = ").Append(N(bl.Echangeurs * 54)).Append(" MW ; les éoliennes en donnent ").Append(N(mw)).Append(" MW (avant les mines)\n");
            return posees.Count;
        }

        // Les places des éoliennes sur une planète nue, du pôle nord au pôle sud, par anneaux (Zikfreed, 9/12 : « à certains
        // endroits, il y a moyen de les resserrer »). Deux façons de passer à l'anneau suivant :
        //   - en quinconce : même nombre d'éoliennes, décalé d'un demi-pas, à 0,87 × 10,55 m seulement (deux voisines restent
        //     à 10,55 m au moins tant que l'écart le long de chaque anneau dépasse 10,55 m) ;
        //   - plein : 10,55 m plus loin, autant d'éoliennes que l'anneau en tient.
        // On prend celle qui pose le plus d'éoliennes par mètre avancé. Simulé hors jeu : 4 698 places au lieu de 4 490 (rayon 200 m).
        static List<Vector3> PlacesEoliennes(float R)
        {
            List<Vector3> toutes = new List<Vector3> { Maths.GetPosByLatitudeAndLongitude(90f, 0f, R) }; // le pôle nord
            double d = EcartEoliennes, h = 0.87 * d, theta = 0, phase = 0;
            int n = 1;
            while (true)
            {
                double meilleur = -1, tChoisi = 0, phaseChoisie = 0;
                int nChoisi = 0;
                if (n > 1)
                {
                    double tA = theta + h / R;
                    if (tA <= Math.PI && 2 * Math.PI * R * Math.Sin(tA) / n >= d && 2 * Math.PI * R * Math.Sin(theta) / n >= d)
                    { meilleur = n / h; tChoisi = tA; nChoisi = n; phaseChoisie = phase + 0.5; }
                }
                double tB = theta + d / R;
                if (tB <= Math.PI)
                {
                    int nB = Math.Max(1, (int)Math.Floor(2 * Math.PI * R * Math.Sin(tB) / d));
                    if (meilleur < 0 || nB / d > meilleur) { meilleur = nB / d; tChoisi = tB; nChoisi = nB; phaseChoisie = 0; }
                }
                if (meilleur < 0) break;
                theta = tChoisi; n = nChoisi; phase = phaseChoisie;
                float lat = 90f - (float)(theta * 180 / Math.PI);
                for (int j = 0; j < n; j++)
                    toutes.Add(Maths.GetPosByLatitudeAndLongitude(lat, (float)((j + phase) * 360.0 / n - 180.0), R));
            }
            return toutes;
        }

        // Combien de paires d'échangeurs le vent nourrit, AVANT de poser (la longueur de la base en dépend) :
        // éoliennes possibles sur les anneaux, moins ~5 % (mines, base), fois la puissance d'une éolienne ;
        // moins les grandes foreuses (2,94 MW chacune, une par gisement) ; 54 MW par échangeur, arrondi en dessous.
        static int EstimerPaires(PlanetFactory f, PlanetData p)
        {
            ItemProto eol = LDB.items.Select(Eolienne), ech = LDB.items.Select(Echangeur), mine = LDB.items.Select(GrandeForeuse);
            float R = p.realRadius, pas = EcartEoliennes / R;
            int places = PlacesEoliennes(R).Count;
            double mwVent = places * 0.95 * eol.prefabDesc.genEnergyPerTick * 60.0 / 1e6 * p.windStrength;
            HashSet<int> gisements = new HashSet<int>();
            for (int i = 1; i < f.veinCursor; i++)
                if (f.veinPool[i].id == i && f.veinPool[i].amount > 0 && f.veinPool[i].type != EVeinType.Oil) gisements.Add(f.veinPool[i].groupIndex);
            double mwMines = gisements.Count * mine.prefabDesc.workEnergyPerTick * 60.0 / 1e6;
            double mwEch = ech.prefabDesc.exchangeEnergyPerTick * 60.0 / 1e6;
            if (mwEch <= 0) mwEch = 54;
            return Mathf.Max(1, (int)((mwVent - mwMines) / mwEch / 2));
        }

        // Écart entre deux éoliennes (le jeu compare aussi aux fantômes d'éolienne) : on le vérifie sur les dernières posées.
        static bool TropPresEolienne(List<Vector3> posees, Vector3 q)
        {
            float e2 = EcartEoliennes * EcartEoliennes;
            for (int i = posees.Count - 1, vus = 0; i >= 0 && vus < 400; i--, vus++)
                if ((posees[i] - q).sqrMagnitude < e2) return true;
            return false;
        }
    }
}
