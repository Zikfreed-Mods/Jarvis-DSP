// Jarvis : « ferme solaire » (/exploiter?solaire=1). Demande de Zikfreed (9/12), pour les planètes très ensoleillées.
// Comme la ferme à éoliennes (01x : mines, base sur l'équateur, échangeurs en CHARGE, pas de station satellite), mais :
//   - des panneaux photovoltaïques partout ailleurs, sans écart imposé par le jeu : 3,55 m entre les centres (le panneau fait
//     3,5 × 3,5 m), par anneaux du pôle nord au pôle sud. Une place prise (bâtiment, fantôme, filon libre, base) est sautée ;
//   - un panneau ne distribue pas le courant (couverture 0 m) mais se relie aux panneaux voisins (6,75 m) : une tour de Tesla
//     par bâtiment à alimenter (foreuse, station), posée AVANT les panneaux pour garder sa place (Zikfreed, 9/12) ;
//   - les échangeurs se comptent sur la production MOYENNE d'une journée, pas sur le pic.
// PRÉ-CODÉ (9/12) : pas encore essayé en jeu. Tout en fantômes, drones retenus jusqu'au « oui ». Fil principal seulement.
using System;
using System.Collections.Generic;
using UnityEngine;
using System.Text;

namespace JarvisDSP
{
    static partial class Exploiter
    {
        const int Panneau = 2205;
        const float EcartPanneaux = 3.55f;
        // Part moyenne de la puissance de pointe sur une journée, panneaux répartis sur toute la planète. Le jeu
        // (PowerGeneratorComponent, photovoltaïque) : clamp01(2,5 × cos(soleil) + 0,857) ; en moyenne sur la sphère : 0,57.
        // 164 Piscium I (22 822 panneaux, lumière 160 %) a donné 0,41 le 9/12 : on prend 0,45 (à revoir après un essai).
        const float PartJournee = 0.41f; // mesuré sur 164 Piscium I (9/12)
        static bool modeSolaire;
        static List<string> filtreMinerais; // Cortex : /exploiter?minerais=fer,silice (null = tout)

        static List<Vector3> PlacesPanneaux(float R)
        {
            List<Vector3> l = new List<Vector3> { Maths.GetPosByLatitudeAndLongitude(90f, 0f, R) };
            int anneaux = Mathf.FloorToInt(Mathf.PI * R / EcartPanneaux);
            for (int k = 1; k <= anneaux; k++)
            {
                float t = k * EcartPanneaux / R;
                if (t > Mathf.PI) break;
                int n = Mathf.Max(1, Mathf.FloorToInt(2 * Mathf.PI * R * Mathf.Sin(t) / EcartPanneaux));
                float lat = 90f - t * Mathf.Rad2Deg;
                for (int j = 0; j < n; j++) l.Add(Maths.GetPosByLatitudeAndLongitude(lat, (j + 0.5f * (k % 2)) * 360f / n - 180f, R));
            }
            return l;
        }

        // Une tour de Tesla contre chaque bâtiment à alimenter, puis les panneaux. Renvoie le nombre de fantômes posés.
        static int PoserSolaire(PlanetFactory f, PlanetData p, Socle socle, StringBuilder b, Bilan bl, List<Cible> aRelier, out int tours)
        {
            ItemProto tesla = LDB.items.Select(TourDeTesla), pan = LDB.items.Select(Panneau);
            float couvreT = tesla.prefabDesc.powerCoverRadius, rayonT = Mathf.Max(1f, Chantier.Rayon(tesla.prefabDesc));
            tours = 0;
            List<string> sans = new List<string>();
            foreach (Cible c in aRelier)
            {
                if (c.Tour) continue;
                Vector3? q = AutourDe(f, p, c.Pos, c.Pos, couvreT, rayonT, float.MaxValue, null);
                if (q.HasValue) { Chantier.Ajouter(f, p, tesla, q.Value, Maths.SphericalRotation(q.Value, 0), null, 0); tours++; }
                else sans.Add(c.Nom);
            }
            // Planète de lave : la géothermie sur la lave d'abord (Zikfreed, 9/12) ; les panneaux restent au sec (AuSec).
            int lave = PoserLave(f, p, socle, b, bl);
            float rayon = Chantier.Rayon(pan.prefabDesc);
            int posees = 0, sautees = 0, base_ = 0;
            foreach (Vector3 v in PlacesPanneaux(p.realRadius))
            {
                Vector3 q = p.data == null ? v : v.normalized * Mathf.Max(p.data.QueryModifiedHeight(v), Niveau(p));
                if (socle != null && DansSocle(socle, q, 3)) { base_++; continue; }
                if (DansLEau(p, q) || Chantier.Occupe(f, q, rayon, false) != null) { sautees++; continue; }
                Chantier.Ajouter(f, p, pan, q, Maths.SphericalRotation(q, 0), null, 0);
                posees++;
            }
            bl.Eoliennes = posees;
            float kwPic = pan.prefabDesc.genEnergyPerTick * 60f / 1000f * p.luminosity;
            float mwMoyen = posees * kwPic * PartJournee / 1000f;
            int dansMecha = GameMain.mainPlayer.package.GetItemCount(Panneau);
            b.Append("- Tours de Tesla (une par bâtiment à alimenter, posées avant les panneaux) : ").Append(tours)
             .Append(sans.Count > 0 ? " ; PAS DE PLACE pour : " + string.Join(", ", sans.ToArray()) : "").Append('\n');
            b.Append("- Panneaux photovoltaïques : ").Append(posees).Append(" (").Append(N(kwPic)).Append(" kW au pic, lumière ").Append(N(p.luminosity * 100))
             .Append(" % ; en moyenne sur la journée ≈ ").Append(N(mwMoyen)).Append(" MW), ").Append(N(EcartPanneaux)).Append(" m entre les centres ; ")
             .Append(sautees).Append(" places prises sautées, ").Append(base_).Append(" dans la base")
             .Append(posees > dansMecha ? " ; MANQUE " + (posees - dansMecha) + " dans le mécha (" + dansMecha + ") : restent en fantômes" : "").Append('\n');
            if (bl.Echangeurs > 0)
                b.Append("  Échangeurs en charge : ").Append(bl.Echangeurs).Append(" × 54 MW = ").Append(N(bl.Echangeurs * 54)).Append(" MW ; les panneaux en donnent ≈ ").Append(N(mwMoyen)).Append(" MW en moyenne (avant les mines)\n");
            return posees + tours + lave;
        }

        // Paires d'échangeurs pour une ferme solaire : production moyenne, moins les foreuses ; 40 paires au plus (la base fait déjà 500 m).
        static int EstimerPairesSolaire(PlanetFactory f, PlanetData p)
        {
            ItemProto pan = LDB.items.Select(Panneau), ech = LDB.items.Select(Echangeur), mine = LDB.items.Select(GrandeForeuse);
            double mw = PlacesPanneaux(p.realRadius).Count * 0.85 * pan.prefabDesc.genEnergyPerTick * 60.0 / 1e6 * p.luminosity * PartJournee;
            HashSet<int> gisements = new HashSet<int>();
            for (int i = 1; i < f.veinCursor; i++)
                if (f.veinPool[i].id == i && f.veinPool[i].amount > 0 && f.veinPool[i].type != EVeinType.Oil) gisements.Add(f.veinPool[i].groupIndex);
            mw -= gisements.Count * mine.prefabDesc.workEnergyPerTick * 60.0 / 1e6;
            if (PlaneteDeLave(p)) mw += MwLave(f, p); // la géothermie compte jour et nuit (et la lave ne prend pas de place aux panneaux : ils ne tiennent pas dessus)
            double mwEch = ech.prefabDesc.exchangeEnergyPerTick * 60.0 / 1e6;
            if (mwEch <= 0) mwEch = 54;
            return Mathf.Clamp((int)(mw / mwEch / 2), 1, 40);
        }
    }
}
