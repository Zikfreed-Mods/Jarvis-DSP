// Fiche technique : recettes et bâtiments de la version installée, pour concevoir des plans sans dépendre d'un wiki.
// Lecture seule. Marche aussi au menu principal. Fil principal seulement.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using UnityEngine;

namespace JarvisDSP
{
    static partial class Rapport
    {
        static string V(float v) { return v.ToString("0.##", CultureInfo.InvariantCulture); }
        static string V(Vector3 v) { return V(v.x) + " " + V(v.y) + " " + V(v.z); }

        // quoi = recettes, batiments ou objets ; vide = tout. nom = seulement ce qui contient ce texte.
        internal static string Fiche(string quoi, string nom)
        {
            StringBuilder b = new StringBuilder("FICHE TECHNIQUE " + GameConfig.gameVersion.ToFullString() + "\n");
            bool partie = EnPartie();
            if (quoi == "" || quoi == "recettes")
            {
                b.Append("[recettes] numéro | nom | type de machine | entrées > sorties | secondes à vitesse 1 | options\n");
                foreach (RecipeProto r in LDB.recipes.dataArray.OrderBy(x => x.Type).ThenBy(x => x.GridIndex))
                {
                    if (r == null || !Contient(r.name, nom)) continue;
                    b.Append(r.ID).Append(" | ").Append(r.name).Append(" | ").Append(r.Type).Append(" | ").Append(Quantites(r.Items, r.ItemCounts)).Append(" > ").Append(Quantites(r.Results, r.ResultCounts))
                     .Append(" | ").Append(V(r.TimeSpend / 60f)).Append(r.productive ? " | bonus de produits" : " | vitesse seulement").Append(r.Handcraft ? ", à la main" : "");
                    if (partie && !GameMain.history.RecipeUnlocked(r.ID)) b.Append(", pas débloquée");
                    b.Append('\n');
                }
            }
            if (quoi != "recettes")
            {
                b.Append("[").Append(quoi == "" ? "objets et bâtiments" : quoi).Append("] numéro | nom | lignes de la fiche du jeu | mesures pour les plans\n");
                foreach (ItemProto p in LDB.items.dataArray.OrderBy(x => x.CanBuild ? 1 : 0).ThenBy(x => x.GridIndex))
                {
                    if (p == null || !Contient(p.name, nom) || quoi == "batiments" && !p.CanBuild || quoi == "objets" && p.CanBuild) continue;
                    b.Append(p.ID).Append(" | ").Append(p.name).Append(" | ").Append(LignesDuJeu(p)).Append(" | pile ").Append(p.StackSize);
                    if (p.CanBuild && p.prefabDesc != null) b.Append(Mesures(p));
                    b.Append('\n');
                }
            }
            if (quoi == "")
            {
                b.Append("[prolifération] niveau | produits en plus | vitesse en plus | courant\n");
                for (int i = 1; i < Cargo.incTableMilli.Length && i < Cargo.accTableMilli.Length && i < Cargo.powerTableRatio.Length; i++)
                    b.Append(i).Append(" | ").Append(Pct(Cargo.incTableMilli[i])).Append(" | ").Append(Pct(Cargo.accTableMilli[i])).Append(" | x").Append(V((float)Cargo.powerTableRatio[i])).Append('\n');
            }
            return b.ToString();
        }

        static string Quantites(int[] objets, int[] nombres)
        {
            return string.Join(" + ", objets.Select((id, i) => nombres[i] + " " + NomObjet(id)).ToArray());
        }

        // Les mêmes lignes que dans l'infobulle de l'objet, avec les mots du jeu.
        static string LignesDuJeu(ItemProto p)
        {
            List<string> l = new List<string>();
            StringBuilder tampon = new StringBuilder("         ", 12);
            for (int i = 0; p.DescFields != null && i < p.DescFields.Length; i++)
            {
                try
                {
                    string v = p.GetPropValue(i, tampon, 0);
                    if (!string.IsNullOrEmpty(v)) l.Add(p.GetPropName(i) + " " + v.Trim().Replace("\r", "").Replace("\n", " "));
                }
                catch (Exception) { } // certaines lignes demandent une partie ouverte
            }
            return string.Join("; ", l.ToArray());
        }

        // Ce que l'infobulle ne dit pas et qui compte pour poser des bâtiments côte à côte.
        static string Mesures(ItemProto p)
        {
            PrefabDesc d = p.prefabDesc;
            StringBuilder b = new StringBuilder();
            b.Append(", modèle ").Append(p.ModelIndex);
            if (d.blueprintBoxSize.sqrMagnitude > 0) b.Append(", case de plan ").Append(V(d.blueprintBoxSize.x)).Append(" x ").Append(V(d.blueprintBoxSize.y));
            if (d.buildColliders != null && d.buildColliders.Length > 0)
                b.Append(", collision (centre / demi-taille) ").Append(string.Join(" ; ", d.buildColliders.Take(4).Select(c => V(c.pos) + " / " + V(c.ext)).ToArray()));
            if (d.portPoses != null && d.portPoses.Length > 0) b.Append(", ports convoyeur ").Append(string.Join(" ; ", d.portPoses.Select(x => V(x.position)).ToArray()));
            if (d.slotPoses != null && d.slotPoses.Length > 0) b.Append(", places de trieuse ").Append(string.Join(" ; ", d.slotPoses.Select(x => V(x.position)).ToArray()));
            if (d.isBelt) b.Append(", convoyeur ").Append(d.beltSpeed * 6).Append(" objets par seconde");
            if (d.isInserter) b.Append(", trieuse stt ").Append(d.inserterSTT).Append(" délai ").Append(d.inserterDelay).Append(" pile ").Append(d.inserterStackSize);
            if (d.isAssembler) b.Append(", vitesse ").Append(V(d.assemblerSpeed / 10000f)).Append(" type ").Append(d.assemblerRecipeType);
            if (d.isLab) b.Append(", labo vitesse ").Append(V(d.labAssembleSpeed / 10000f));
            if (d.isPowerNode) b.Append(", liaison ").Append(V(d.powerConnectDistance)).Append(" m, couverture ").Append(V(d.powerCoverRadius)).Append(" m");
            if (d.isPowerConsumer) b.Append(", courant ").Append(V(d.workEnergyPerTick * 60 / 1000f)).Append(" kW, au repos ").Append(V(d.idleEnergyPerTick * 60 / 1000f)).Append(" kW");
            if (d.isPowerGen) b.Append(", produit ").Append(V(d.genEnergyPerTick * 60 / 1000f)).Append(" kW");
            if (d.isStation) b.Append(", station ").Append(d.stationMaxItemKinds).Append(" objets de ").Append(d.stationMaxItemCount);
            if (d.multiLevel) b.Append(", empilable, étage ").Append(V(d.lapJoint));
            // Pose au bord de l'eau (pompe à eau) : points qui doivent être sur le sol, points qui doivent être sur l'eau.
            if (d.landPoints != null && d.landPoints.Length > 0) b.Append(", points sur le sol ").Append(string.Join(" ; ", d.landPoints.Select(x => V(x)).ToArray()));
            if (d.waterPoints != null && d.waterPoints.Length > 0) b.Append(", points sur l'eau ").Append(string.Join(" ; ", d.waterPoints.Select(x => V(x)).ToArray()));
            if (d.allowBuildInWater) b.Append(", se pose dans l'eau");
            return b.ToString();
        }
    }
}
