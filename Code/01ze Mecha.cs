// Jarvis Cortex : /mecha — l'outil de l'IA pour concevoir un mécha (Zikfreed, 9/12 : « c'est tes outils pour le travailler »).
// Lecture seule. Résistance : le jeu compte ×100 (affiché ÷ 100 comme dans l'éditeur). Les chiffres viennent de la fonction du jeu (MechaAppearance.CalculateProperty), donc exacts :
// Résistance = points de vie max du mécha (Mecha.hpMax), Consommation = Mecha.energyConsumptionCoef ; le poids ne sert
// qu'à calculer la consommation (UIMechaEditor.CalcMechaProperty, vérifié dans le code du jeu).
// Donne : le design appliqué et celui de l'éditeur, l'armure os par os, les matériaux du jeu, et pour chaque matériau
// « tout ce design dans ce matériau » (calculé sur une COPIE, rien n'est changé).
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace JarvisDSP
{
    static class MechaCortex
    {
        static string N(double v) { return JarvisDSP.JarvisApi.Nombre(v); }

        internal static string Lire(Dictionary<string, string> a)
        {
            if (!JarvisDSP.JarvisApi.EnPartie()) return "Aucune partie en cours.";
            Player moi = GameMain.mainPlayer;
            if (moi == null || moi.mecha == null || moi.mechaArmorModel == null) return "Pas de mécha.";
            BoneArmorModel[] os = moi.mechaArmorModel.boneModels;
            MechaMaterialSetting[] mats = Configs.builtin.mechaArmorMaterials;
            UIMechaEditor ouvert = UnityEngine.Object.FindObjectsOfType<UIMechaEditor>().FirstOrDefault(x => x != null && x.gameObject.activeInHierarchy && x.active);
            // ouvrir=1 : l'éditeur du mécha, comme le bouton du jeu (le jeu se met en pause). charger=<nom> : un plan dans l'éditeur,
            // SANS l'appliquer (Appliquer reste le clic du joueur ; Zikfreed, 9/12 : « Cortex doit savoir ouvrir la page »).
            // creer=<n° de matériau>&nom=<nom> : une COPIE du plan de l'éditeur, toute son armure dans ce matériau, enregistrée comme
            // plan du joueur (Customize\Mecha) ; le joueur la charge et l'applique lui-même. Ne remplace pas un plan existant.
            if (a.ContainsKey("creer"))
            {
                int m;
                if (!int.TryParse(a["creer"], out m) || m < 0 || m >= mats.Length || mats[m] == null) return "REFUS : creer=<numéro de matériau> (voir la liste de /mecha).";
                if (ouvert == null || ouvert.mechaAppearance == null) return "REFUS : ouvre l'éditeur et charge le plan de départ (/mecha?ouvrir=1 puis charger=).";
                string nom = a.ContainsKey("nom") && a["nom"].Trim() != "" ? a["nom"].Trim() : ouvert.mechaAppearance.displayName + " " + NomObjet(mats[m]);
                foreach (char c in Path.GetInvalidFileNameChars()) nom = nom.Replace(c, ' ');
                string fichier = Path.Combine(GameConfig.mechaFolder, nom + ".mecha");
                if (File.Exists(fichier)) return "REFUS : le plan « " + nom + " » existe déjà (autre nom=).";
                MechaAppearance copie;
                int k;
                if (a.ContainsKey("etapes") && int.TryParse(a["etapes"], out k))
                {
                    string raison;
                    copie = CopieEtapes(ouvert.mechaAppearance, os, mats, m, k, out raison);
                    if (copie == null) return "ÉCHEC : " + raison + ".";
                }
                else
                {
                    copie = Copier(ouvert.mechaAppearance);
                    if (copie == null || copie.customArmor == null || copie.customArmor.materials == null) return "ÉCHEC : copie impossible.";
                    foreach (MechaMaterial mm in copie.customArmor.materials) if (mm != null) { mm.protoId = m; mm.itemId = mats[m].itemId; }
                }
                copie.overrideName = nom;
                MechaArmorPropertyDesc d = new MechaArmorPropertyDesc();
                copie.CalculateProperty(os, d);
                Directory.CreateDirectory(GameConfig.mechaFolder);
                if (!copie.SaveToFile(fichier)) return "ÉCHEC de l'enregistrement : " + fichier;
                return "CRÉÉ : plan « " + nom + " » (" + N(d.weight) + " kg, " + N(d.consumption * 100) + " % d'énergie, " + N(d.durability / 100) + " hp, coût : " + Cout(d)
                    + "). À charger dans l'éditeur (/mecha?charger=" + nom + "), puis le joueur l'applique.";
            }
            if (a.ContainsKey("guide")) return Guide;
            // peindre=<emplacement>:#RRGGBB[/#RRGGBB],...&nom= : copie du plan de l'éditeur, couleurs des emplacements changées
            // (1re couleur = la teinte, 2e = la seconde couleur du matériau) ; le dessin et les matériaux ne bougent pas.
            if (a.ContainsKey("peindre"))
            {
                if (ouvert == null || ouvert.mechaAppearance == null) return "REFUS : ouvre l'éditeur et charge le plan à peindre.";
                MechaAppearance copie = Copier(ouvert.mechaAppearance);
                if (copie == null || copie.customArmor == null) return "ÉCHEC : copie impossible.";
                foreach (string part in a["peindre"].Split(','))
                {
                    string[] kv = part.Split(':');
                    int s;
                    if (kv.Length != 2 || !int.TryParse(kv[0].Trim(), out s) || s < 0 || s >= copie.customArmor.materials.Length || copie.customArmor.materials[s] == null) return "REFUS : peindre=<emplacement>:#RRGGBB[/#RRGGBB],...";
                    string[] cs = kv[1].Split('/');
                    MechaMaterial em = copie.customArmor.materials[s];
                    for (int i = 0; i < cs.Length; i++)
                    {
                        UnityEngine.Color32 c;
                        if (!Couleur(cs[i].Trim(), out c)) return "REFUS : couleur « " + cs[i] + " » (#RRGGBB).";
                        if (em.colors == null || i >= em.colors.Length) break;
                        em.colors[i] = new UnityEngine.Color32(c.r, c.g, c.b, em.colors[i].a); // alpha du jeu gardé
                    }
                }
                // zone=<parties>&de=<emplacement>&vers=<emplacement> : dans ces parties du corps (noms de /mecha : épaule, avant-bras,
                // jambe…), les cubes de l'emplacement « de » passent dans « vers » (deux tons sur un même plan).
                if (a.ContainsKey("zone"))
                {
                    int de, vers;
                    if (!a.ContainsKey("de") || !a.ContainsKey("vers") || !int.TryParse(a["de"], out de) || !int.TryParse(a["vers"], out vers)) return "REFUS : zone=<parties>&de=<emplacement>&vers=<emplacement>.";
                    string[] parties = SansAccent(a["zone"].ToLowerInvariant()).Split(',').Select(z => z.Trim()).Where(z => z != "").ToArray();
                    int touches = 0;
                    BoneArmor[] ba = copie.customArmor.boneArmors;
                    for (int j = 0; j < ba.Length; j++)
                    {
                        if (!Compte(ba[j], os)) continue;
                        string n = SansAccent(NomOs(os[ba[j].boneId], j).ToLowerInvariant());
                        string sans = n.Substring(0, n.IndexOf(" #") > 0 ? n.IndexOf(" #") : n.Length).Replace(" (g)", "").Replace(" (d)", "");
                        if (!parties.Contains(sans)) continue;
                        for (int p = 0; p < ba[j].matIds.Length; p++) if (ba[j].matIds[p] == de) { ba[j].matIds[p] = vers; touches++; }
                    }
                    if (touches == 0) return "REFUS : aucune partie « " + a["zone"] + " » (noms de la liste de /mecha, sans (G)/(D)).";
                }
                string nom = a.ContainsKey("nom") && a["nom"].Trim() != "" ? a["nom"].Trim() : ouvert.mechaAppearance.displayName + " peint";
                foreach (char ch in Path.GetInvalidFileNameChars()) nom = nom.Replace(ch, ' ');
                string fichier = Path.Combine(GameConfig.mechaFolder, nom + ".mecha");
                if (File.Exists(fichier)) return "REFUS : le plan « " + nom + " » existe déjà (autre nom=).";
                copie.overrideName = nom;
                Directory.CreateDirectory(GameConfig.mechaFolder);
                if (!copie.SaveToFile(fichier)) return "ÉCHEC de l'enregistrement : " + fichier;
                return "CRÉÉ : plan peint « " + nom + " ». À charger dans l'éditeur (/mecha?charger=" + nom + ").";
            }
            if (a.ContainsKey("etapes"))
            {
                int m;
                if (!int.TryParse(a["etapes"], out m) || m < 0 || m >= mats.Length || mats[m] == null) return "REFUS : etapes=<numéro de matériau> (voir la liste de /mecha).";
                MechaAppearance ap = ouvert != null && ouvert.mechaAppearance != null ? ouvert.mechaAppearance : moi.mecha.appearance;
                if (ap.customArmor == null || ap.customArmor.boneArmors == null) return "Aucune armure dans ce plan : en charger un (/mecha?ouvrir=1 puis charger=).";
                long budget;
                if (!a.ContainsKey("budget") || !long.TryParse(a["budget"], out budget)) budget = Stock(mats[m].itemId);
                return Etapes(ap, os, mats, m, budget);
            }
            string charger = a.ContainsKey("charger") ? a["charger"].Trim() : "";
            if (a.ContainsKey("ouvrir") || charger != "")
            {
                if (ouvert == null) { DSPGame.PauseGameToMechaEditor(); return "ÉDITEUR DU MÉCHA : ouverture (le jeu est en pause)." + (charger != "" ? " Redemande /mecha?charger=" + charger + " dans 2 s." : ""); }
                if (charger == "") return "ÉDITEUR DU MÉCHA : déjà ouvert.";
                string f = Plans().FirstOrDefault(p => Path.GetFileNameWithoutExtension(p).Equals(charger, StringComparison.OrdinalIgnoreCase))
                    ?? Plans().FirstOrDefault(p => Path.GetFileNameWithoutExtension(p).ToLowerInvariant().Contains(charger.ToLowerInvariant()));
                if (f == null) return "REFUS : plan « " + charger + " » introuvable. Plans : " + string.Join(", ", Plans().Select(p => Path.GetFileNameWithoutExtension(p)).ToArray());
                bool ok = ouvert.LoadMechaAppearance(f);
                return (ok ? "CHARGÉ dans l'éditeur (pas appliqué) : " : "ÉCHEC du chargement : ") + Path.GetFileName(f);
            }
            StringBuilder b = new StringBuilder("MÉCHA (lecture seule ; chiffres calculés par le jeu)\n");
            b.Append("Plans : ").Append(string.Join(", ", Plans().Select(p => Path.GetFileNameWithoutExtension(p)).ToArray())).Append(" (/mecha?charger=<nom>, ouvrir=1)\n");
            b.Append("Éditeur : ").Append(ouvert != null ? "ouvert" : "fermé").Append('\n');
            b.Append("Effets réels : Résistance = points de vie max ; Consommation = toute l'énergie du mécha × ce % ; le poids ne sert qu'à la consommation.\n");
            Proprietes(b, "Appliqué", moi.mecha.appearance, os);
            if (moi.mecha.diyItems != null && moi.mecha.diyItems.items != null)
            {
                var res = moi.mecha.diyItems.items.Where(k => k.Value != 0).ToList();
                b.Append("Réserve du design (pour un prochain design, ne revient pas au sac) : ")
                    .Append(res.Count == 0 ? "vide" : string.Join(", ", res.Select(k => N(k.Value) + " " + (LDB.items.Select(k.Key) != null ? LDB.items.Select(k.Key).name.Translate() : k.Key.ToString())).ToArray())).Append('\n');
            }
            MechaAppearance edite = ouvert != null ? ouvert.mechaAppearance : null;
            if (edite != null && !ReferenceEquals(edite, moi.mecha.appearance)) Proprietes(b, "Dans l'éditeur", edite, os);
            MechaAppearance cible = edite ?? moi.mecha.appearance;

            // Armure os par os (design de l'éditeur, sinon l'appliqué).
            b.Append("\nARMURE de « ").Append(cible.displayName).Append(" » (savoir et formules : /mecha?guide=1)\n");
            MechaArmor ar = cible.customArmor;
            if (ar == null || ar.boneArmors == null) b.Append("- aucune armure personnalisée\n");
            else
            {
                b.Append("os | cubes | remplissage (au-delà de 100 % les cubes rapportent peu) | multiplicateur de l'os | apport | emplacements\n");
                int[] de = MatDe(cible);
                double somme = 0;
                double[] parEmpl = new double[8];
                for (int i = 0; i < ar.boneArmors.Length; i++)
                {
                    BoneArmor x = ar.boneArmors[i];
                    if (!Compte(x, os)) continue;
                    double n, ap, p, c;
                    Os(x, os[x.boneId], mats, de, -1, out n, out ap, out p, out c);
                    somme += ap;
                    HashSet<int> sl = new HashSet<int>();
                    for (int v = 0; v + 1 < x.voxels.Length; v += 2) if (x.voxels[v] != 0) { int e0 = x.matIds[x.voxels[v + 1]]; sl.Add(e0); if (e0 >= 0 && e0 < 8) parEmpl[e0] += 1; }
                    b.Append("- ").Append(NomOs(os[x.boneId], i)).Append(" | ").Append(N(n)).Append(" | ").Append(N(Remplissage(x, os[x.boneId]) * 100)).Append(" %")
                        .Append(" | ×").Append(N(os[x.boneId].durability)).Append(" | ").Append(N(ap)).Append(" | ").Append(string.Join(",", sl.OrderBy(s => s).Select(s => s.ToString()).ToArray())).Append('\n');
                }
                if (ar.materials != null)
                    for (int i = 0; i < ar.materials.Length; i++)
                        if (ar.materials[i] != null) b.Append("  emplacement ").Append(i).Append(" = ").Append(NomMat(mats, ar.materials[i].protoId)).Append(", couleurs ").Append(Couleurs(ar.materials[i])).Append(", ").Append(i < 8 ? N(parEmpl[i]) : "?").Append(" cubes\n");
                MechaArmorPropertyDesc dv = new MechaArmorPropertyDesc();
                cible.CalculateProperty(os, dv);
                b.Append("Vérification : formule de /mecha ").Append(N(Hp(cible, somme))).Append(" hp, jeu ").Append(N(dv.durability / 100)).Append(" hp\n");
            }
            b.Append("Pièces par défaut cachées (masque) : ").Append(Convert.ToString((long)cible.partHideMask, 2)).Append('\n');

            // Matériaux du jeu et « tout en ce matériau ».
            b.Append("\nMATÉRIAUX (numéro : nom, objet, coût, solidité, densité, solidité/densité) ; puis « ").Append(cible.displayName).Append(" » tout dans ce matériau : poids, énergie, résistance\n");
            for (int m = 0; m < mats.Length; m++)
            {
                MechaMaterialSetting s = mats[m];
                if (s == null) continue;
                ItemProto it = s.itemId > 0 ? LDB.items.Select(s.itemId) : null;
                b.Append("- ").Append(m).Append(" : ").Append(it != null ? it.name.Translate() : s.name)
                    .Append(", coût ").Append(N(s.cost)).Append(", solidité ").Append(N(s.durability)).Append(", densité ").Append(N(s.density))
                    .Append(", rapport ").Append(s.density > 0 ? N(s.durability / s.density) : "-");
                MechaAppearance copie = Copier(cible);
                if (copie != null && copie.customArmor != null && copie.customArmor.materials != null)
                {
                    foreach (MechaMaterial mm in copie.customArmor.materials) if (mm != null) mm.protoId = m;
                    MechaArmorPropertyDesc d = new MechaArmorPropertyDesc();
                    copie.CalculateProperty(os, d);
                    b.Append(" -> ").Append(N(d.weight)).Append(" kg, ").Append(N(d.consumption * 100)).Append(" % d'énergie, ").Append(N(d.durability / 100)).Append(" hp, coût : ").Append(Cout(d));
                }
                b.Append('\n');
            }
            return b.ToString();
        }

        static void Proprietes(StringBuilder b, string quoi, MechaAppearance ap, BoneArmorModel[] os)
        {
            if (ap == null) return;
            MechaArmorPropertyDesc d = new MechaArmorPropertyDesc();
            ap.CalculateProperty(os, d);
            b.Append("- ").Append(quoi).Append(" : « ").Append(ap.displayName).Append(" » : ").Append(N(d.weight)).Append(" kg, ")
                .Append(N(d.consumption * 100)).Append(" % d'énergie, ").Append(N(d.durability / 100)).Append(" hp\n");
        }

        // Plans de mécha : ceux du jeu (Icarus\Mecha à côté du jeu) puis ceux du joueur (Documents\...\Customize\Mecha).
        static List<string> Plans()
        {
            List<string> l = new List<string>();
            try
            {
                string jeu = Path.Combine(Path.GetDirectoryName(UnityEngine.Application.dataPath), Path.Combine("Icarus", "Mecha"));
                if (Directory.Exists(jeu)) l.AddRange(Directory.GetFiles(jeu, "*.mecha"));
                if (Directory.Exists(GameConfig.mechaFolder)) l.AddRange(Directory.GetFiles(GameConfig.mechaFolder, "*.mecha"));
            }
            catch { }
            return l;
        }

        static string NomObjet(MechaMaterialSetting s) { ItemProto it = LDB.items.Select(s.itemId); return it != null ? it.name.Translate() : s.name; }

        static string Cout(MechaArmorPropertyDesc d)
        {
            if (d.costItems == null || d.costItems.items == null || d.costItems.items.Count == 0) return "rien";
            return string.Join(", ", d.costItems.items.Where(k => k.Value > 0).Select(k => N(k.Value) + " " + (LDB.items.Select(k.Key) != null ? LDB.items.Select(k.Key).name.Translate() : k.Key.ToString())).ToArray());
        }

        static string NomMat(MechaMaterialSetting[] mats, int i) { return i >= 0 && i < mats.Length && mats[i] != null ? i + " (" + (LDB.items.Select(mats[i].itemId) != null ? LDB.items.Select(mats[i].itemId).name.Translate() : mats[i].name) + ")" : i.ToString(); }


        // ===== Savoir (Zikfreed, 9/12 : « une nouvelle IA ne doit pas tout refaire en rétro-ingénierie ») =====
        // Le calcul du jeu (MechaAppearance.CalculateProperty, lu dans le code 0.10.35), refait ici pour raisonner os par os.
        // Il est vérifié contre le jeu à chaque /mecha (ligne « Vérification »).
        internal const string Guide =
"MÉCHA : CE QU'IL FAUT SAVOIR (calcul du jeu 0.10.35, MechaAppearance.CalculateProperty)\n" +
"EFFETS : résistance = points de vie max du mécha ; consommation = coefficient sur TOUTE son énergie. Le poids ne sert qu'à la consommation. Rien d'autre (vitesse, armes) ne dépend du design.\n" +
"STRUCTURE d'un design (MechaAppearance) :\n" +
"- customArmor.materials[8] = 8 EMPLACEMENTS ; chacun = un matériau (protoId = n° de la liste des matériaux) + ses couleurs (colors). Couleur et matériau vont ensemble : 8 combinaisons au plus.\n" +
"- customArmor.boneArmors[] = l'armure de chaque os : voxels = paires d'octets [forme, palette] ; forme 0 = vide, 1 = cube plein, autre = demi-cube (compte 0,5) ; matIds[palette] = emplacement.\n" +
"- partHideMask = pièces d'origine cachées : chacune retire sa part des 1500 hp et 2000 kg de base (Configs.builtin.mechaArmorProperties x = hp, y = kg).\n" +
"CALCUL, os par os (os caché = ignoré) :\n" +
"- n = cubes (demi = 0,5) ; D = somme des solidités ; W = somme des densités (demi = 0,5) ; V = volume de la boîte par défaut de l'os (defBox).\n" +
"- remplissage r = n / V / 1,5. Jusqu'à r = 1 (100 %), chaque cube compte en entier ; au-delà, l'os rapporte D × (ln(ln r + 1) + 1) / r : les cubes en trop ne servent presque à rien.\n" +
"- apport de l'os = D × ce facteur × multiplicateur de l'os (BoneArmorModel.durability : certains os valent plus) ; poids += W × taille de cube³ / 1 000 000.\n" +
"TOTAL : x = (somme des apports / 22 + hp de base) / 2500 ; si x > 1 : x = ln x + 1 ; résistance = 2500 × x (en hp de l'éditeur).\n" +
"  => doubler toute la solidité ne donne qu'environ +1733 hp : c'est pourquoi les matrices, 6 fois plus chères, battent à peine les lentilles.\n" +
"Consommation : c = poids / 2000 × 0,5 + 0,5 ; si c > 1 : c = ln(ln c + 1) + 1.\n" +
"COÛT : chaque cube (même un demi) coûte « coût » objets de son matériau ; total arrondi par emplacement. Le joueur paie en appliquant (« Tout transférer depuis Sac » puis « Appliquer le design au mécha »).\n" +
"RÉSERVE (Mecha.diyItems, lu dans UIMechaEditor.ApplyMechaAppearance) : le transfert va du sac vers la réserve, SANS retour vers le sac.\n" +
"  Appliquer un design : réserve += coût de l'ancien - coût du nouveau (refusé si un objet passe sous 0). L'ancienne armure est donc RENDUE à la réserve,\n" +
"  pour un prochain design, jamais à l'inventaire. Ce qu'on paie, c'est la différence. La réserve est affichée par /mecha.\n" +
"CHOISIR UN MATÉRIAU : le bon critère est la solidité gagnée par objet dépensé (solidité / coût), pas par kilo, sauf si l'énergie manque.\n" +
"  Remplir chaque os jusqu'à 100 % de remplissage, pas plus. Un os à fort multiplicateur passe en premier.\n" +
"FICHIERS : plans du jeu dans <dossier du jeu>\\Icarus\\Mecha ; plans du joueur dans Documents\\Dyson Sphere Program\\Customize\\Mecha (GameConfig.mechaFolder), fichiers .mecha (en-tête « DSPMechaAppearance »).\n" +
"RÈGLES : l'IA n'applique JAMAIS un design (c'est le clic du joueur) ; elle ne remplace ni n'efface aucun plan ; elle travaille sur des copies.\n" +
"COMMANDES : /mecha (état, os, emplacements, matériaux) ; ouvrir=1 (éditeur, jeu en pause) ; charger=<plan> (dans l'éditeur, sans appliquer) ;\n" +
"  etapes=<n° de matériau>[&budget=] : ordre d'amélioration os par os, le plus rentable d'abord, avec le stock du joueur (inventaire + usines) ;\n" +
"  creer=<n° de matériau>&nom=<nom>[&etapes=k] : copie du plan de l'éditeur, toute l'armure (ou les k premières étapes) dans ce matériau, couleurs gardées ; guide=1 : ce texte.\n" +
"  peindre=<emplacement>:#RRGGBB[/#RRGGBB],...&nom=[&zone=<parties>&de=<empl.>&vers=<empl.>] : copie repeinte ; zone = deux tons (sur ces parties, les cubes de « de » passent dans « vers » ; « vers » doit avoir le MÊME matériau, sinon la résistance change).\n" +
"BEAU (pour un humain) : 2 ou 3 couleurs ; une dominante (~60 %), une seconde (~30 %) sur des parties entières (épaules, avant-bras, jambes), une sombre pour le contraste (~10 %) ; gauche = droite ; garder le dessin du plan, ne changer que les couleurs.\n" +
"DÉBUT DE PARTIE : peu de stock -> etapes= puis creer=&etapes=k avec ce que le joueur peut payer ; recommencer quand le stock monte. Fin de partie : tout dans le meilleur matériau payable.\n";

        // Apport d'un os, matériau de chaque emplacement donné par matDe (null = celui du design).
        static void Os(BoneArmor x, BoneArmorModel m, MechaMaterialSetting[] mats, int[] matDe, int force, out double n, out double apport, out double poids, out double cout)
        {
            n = 0; apport = 0; poids = 0; cout = 0;
            double D = 0, W = 0;
            for (int i = 0; i + 1 < x.voxels.Length; i += 2)
            {
                if (x.voxels[i] == 0) continue;
                int slot = x.matIds[x.voxels[i + 1]];
                MechaMaterialSetting s = mats[force >= 0 ? force : matDe[slot]];
                double f = x.voxels[i] == 1 ? 1 : 0.5;
                n += f; D += s.durability * f; W += s.density * f; cout += s.cost;
            }
            double V = (double)m.defBox.x * m.defBox.y * m.defBox.z;
            double r = V > 0 ? n / V / 1.5 : 0;
            double g = r > 1 ? Math.Log(Math.Log(r) + 1) + 1 : r;
            apport = D * (r == 0 ? 1 : g / r) * m.durability;
            poids = W * m.voxelSize * m.voxelSize * m.voxelSize / 1000000.0;
        }

        static double Remplissage(BoneArmor x, BoneArmorModel m)
        {
            double n = 0;
            for (int i = 0; i + 1 < x.voxels.Length; i += 2) if (x.voxels[i] != 0) n += x.voxels[i] == 1 ? 1 : 0.5;
            double V = (double)m.defBox.x * m.defBox.y * m.defBox.z;
            return V > 0 ? n / V / 1.5 : 0;
        }

        static double Hp(MechaAppearance ap, double somme)
        {
            double hp = 1500;
            for (int k = 0; k < 63; k++)
                if ((ap.partHideMask & (1UL << k)) != 0 && k < Configs.builtin.mechaArmorProperties.Length) hp -= Configs.builtin.mechaArmorProperties[k].x;
            double x = (somme / 22 + hp) / 2500;
            if (x > 1) x = Math.Log(x) + 1;
            return Math.Max(0.01, 2500 * x);
        }

        static int[] MatDe(MechaAppearance ap)
        {
            int[] r = new int[8];
            for (int i = 0; i < 8 && i < ap.customArmor.materials.Length; i++) r[i] = ap.customArmor.materials[i] != null ? ap.customArmor.materials[i].protoId : 0;
            return r;
        }

        static bool Compte(BoneArmor x, BoneArmorModel[] os) { return x != null && !x.hide && x.voxels != null && x.matIds != null && x.boneId >= 0 && x.boneId < os.Length && os[x.boneId] != null; }

        // Nom lisible d'un os (le jeu les nomme en chinois : « P右大腿 » = cuisse droite).
        static readonly string[][] Parties = {
            new[] { "核心元件", "noyau" }, new[] { "胸甲", "torse" }, new[] { "腰甲", "taille" }, new[] { "头部", "tête" }, new[] { "胯部", "bassin" },
            new[] { "上臂", "bras" }, new[] { "前臂", "avant-bras" }, new[] { "肩", "épaule" }, new[] { "手", "main" }, new[] { "大腿", "cuisse" },
            new[] { "膝", "genou" }, new[] { "小腿", "jambe" }, new[] { "踝", "cheville" }, new[] { "机翼", "aile" }, new[] { "翼", "aile" }, new[] { "脚", "pied" }, new[] { "足", "pied" }, new[] { "背", "dos" }, new[] { "颈", "cou" } };
        static string NomOs(BoneArmorModel m, int rang)
        {
            string s = m.boneName ?? "";
            string nom = null;
            foreach (string[] p in Parties) if (s.Contains(p[0])) { nom = p[1]; break; }
            if (nom == null) nom = s;
            if (s.Contains("左")) nom += " (G)"; else if (s.Contains("右")) nom += " (D)";
            return nom + " #" + rang;
        }

        // Stock d'un objet : inventaire du mécha + stockages des usines (statistiques du jeu).
        static long Stock(int item)
        {
            long n = 0;
            try
            {
                Player moi = GameMain.mainPlayer;
                if (moi != null && moi.package != null) n += moi.package.GetItemCount(item);
                ProductionStatistics ps = GameMain.data.statistics.production;
                for (int f = 0; f < GameMain.data.factoryCount; f++)
                {
                    FactoryProductionStat s = ps.factoryStatPool[f];
                    if (s == null) continue;
                    for (int i = 1; i < s.productCursor; i++) if (s.productPool[i] != null && s.productPool[i].itemId == item) n += s.productPool[i].storageCount;
                }
            }
            catch { }
            return n;
        }

        // Ordre d'amélioration : chaque os passe dans le matériau m ; le plus de solidité par objet dépensé d'abord.
        internal class Etape { internal int Index; internal string Nom; internal double Gain, Cout; }
        static List<Etape> Ordre(MechaAppearance ap, BoneArmorModel[] os, MechaMaterialSetting[] mats, int m)
        {
            List<Etape> l = new List<Etape>();
            int[] de = MatDe(ap);
            BoneArmor[] ba = ap.customArmor.boneArmors;
            for (int j = 0; j < ba.Length; j++)
            {
                if (!Compte(ba[j], os)) continue;
                double n, a0, a1, p, c0, c1;
                Os(ba[j], os[ba[j].boneId], mats, de, -1, out n, out a0, out p, out c0);
                Os(ba[j], os[ba[j].boneId], mats, de, m, out n, out a1, out p, out c1);
                if (a1 - a0 <= 0.0001 || n == 0) continue;
                l.Add(new Etape { Index = j, Nom = NomOs(os[ba[j].boneId], j), Gain = a1 - a0, Cout = c1 });
            }
            return l.OrderByDescending(e => e.Gain / Math.Max(0.001, e.Cout)).ToList();
        }

        static string Etapes(MechaAppearance ap, BoneArmorModel[] os, MechaMaterialSetting[] mats, int m, long budget)
        {
            List<Etape> l = Ordre(ap, os, mats, m);
            int[] de = MatDe(ap);
            double somme = 0;
            foreach (BoneArmor x in ap.customArmor.boneArmors)
                if (Compte(x, os)) { double n, a, p, c; Os(x, os[x.boneId], mats, de, -1, out n, out a, out p, out c); somme += a; }
            StringBuilder b = new StringBuilder();
            b.Append("ÉTAPES : « ").Append(ap.displayName).Append(" » os par os en ").Append(NomObjet(mats[m])).Append(" (le plus rentable d'abord) ; budget ")
                .Append(N(budget)).Append(" ").Append(NomObjet(mats[m])).Append(" (inventaire + usines, ou budget=)\n");
            b.Append("Départ : ").Append(N(Hp(ap, somme))).Append(" hp\n");
            double cumul = 0; bool marque = false;
            for (int k = 0; k < l.Count; k++)
            {
                somme += l[k].Gain; cumul += l[k].Cout;
                if (!marque && cumul > budget) { b.Append("--- budget atteint : ").Append(k).Append(" étapes payables (creer=").Append(m).Append("&etapes=").Append(k).Append(") ---\n"); marque = true; }
                b.Append(k + 1).Append(". ").Append(l[k].Nom).Append(" : ").Append(N(Hp(ap, somme))).Append(" hp, coût ").Append(N(l[k].Cout)).Append(" (cumul ").Append(N(cumul)).Append(")\n");
            }
            if (!marque) b.Append("--- tout est payable (").Append(l.Count).Append(" étapes) ---\n");
            b.Append("Coût = objets de l'armure nouvelle ; le matériau des os remplacés n'est pas compté (le jeu peut le rendre : à vérifier en jeu).\n");
            return b.ToString();
        }

        // Copie où les k premières étapes passent dans le matériau m, couleurs gardées : chaque emplacement touché reçoit un
        // jumeau (mêmes couleurs, matériau m) dans un emplacement libre. Null + raison si les 8 emplacements ne suffisent pas.
        static MechaAppearance CopieEtapes(MechaAppearance ap, BoneArmorModel[] os, MechaMaterialSetting[] mats, int m, int k, out string raison)
        {
            raison = null;
            MechaAppearance c = Copier(ap);
            if (c == null || c.customArmor == null) { raison = "copie impossible"; return null; }
            List<Etape> l = Ordre(c, os, mats, m);
            HashSet<int> choisis = new HashSet<int>(l.Take(k).Select(e => e.Index));
            MechaMaterial[] em = c.customArmor.materials;
            // Emplacements utilisés par des os gardés tels quels.
            bool[] utilise = new bool[em.Length], garde = new bool[em.Length];
            for (int j = 0; j < c.customArmor.boneArmors.Length; j++)
            {
                BoneArmor x = c.customArmor.boneArmors[j];
                if (x == null || x.voxels == null || x.matIds == null) continue;
                for (int i = 0; i + 1 < x.voxels.Length; i += 2) if (x.voxels[i] != 0) { int s0 = x.matIds[x.voxels[i + 1]]; utilise[s0] = true; if (!choisis.Contains(j)) garde[s0] = true; }
            }
            Dictionary<int, int> jumeau = new Dictionary<int, int>();
            foreach (int j in choisis)
            {
                BoneArmor x = c.customArmor.boneArmors[j];
                for (int p = 0; p < x.matIds.Length; p++)
                {
                    int s = x.matIds[p];
                    if (s < 0 || s >= em.Length || em[s] == null || em[s].protoId == m) continue;
                    int t;
                    if (!garde[s]) { em[s].protoId = m; em[s].itemId = mats[m].itemId; continue; }
                    if (!jumeau.TryGetValue(s, out t))
                    {
                        t = -1;
                        for (int u = 0; u < em.Length && t < 0; u++)
                            if (em[u] != null && em[u].protoId == m && Couleurs(em[u]) == Couleurs(em[s])) t = u;
                        for (int u = 0; u < em.Length && t < 0; u++) if (!utilise[u] && em[u] != null) t = u;
                        if (t < 0) { raison = "les 8 emplacements (matériau + couleur) sont pris : réduire le nombre de couleurs du plan"; return null; }
                        utilise[t] = true;
                        em[t].protoId = m; em[t].itemId = mats[m].itemId;
                        if (em[s].colors != null) em[t].colors = (UnityEngine.Color32[])em[s].colors.Clone();
                        jumeau[s] = t;
                    }
                    x.matIds[p] = t;
                }
            }
            return c;
        }

        static string SansAccent(string s)
        {
            StringBuilder b = new StringBuilder();
            foreach (char ch in s.Normalize(NormalizationForm.FormD))
                if (System.Globalization.CharUnicodeInfo.GetUnicodeCategory(ch) != System.Globalization.UnicodeCategory.NonSpacingMark) b.Append(ch);
            return b.ToString();
        }

        static bool Couleur(string s, out UnityEngine.Color32 c)
        {
            c = new UnityEngine.Color32(0, 0, 0, 255);
            s = s.TrimStart('#');
            int v;
            if (s.Length != 6 || !int.TryParse(s, System.Globalization.NumberStyles.HexNumber, null, out v)) return false;
            c = new UnityEngine.Color32((byte)(v >> 16), (byte)(v >> 8), (byte)v, 255);
            return true;
        }

        static string Couleurs(MechaMaterial e)
        {
            if (e == null || e.colors == null) return "";
            return string.Join(" ", e.colors.Select(k => "#" + k.r.ToString("X2") + k.g.ToString("X2") + k.b.ToString("X2")).ToArray());
        }

        // Copie complète par l'export du jeu : on peut la modifier sans toucher au design.
        internal static MechaAppearance Copier(MechaAppearance ap)
        {
            try
            {
                MemoryStream ms = new MemoryStream();
                BinaryWriter w = new BinaryWriter(ms);
                ap.Export(w);
                w.Flush();
                ms.Position = 0;
                MechaAppearance c = new MechaAppearance();
                c.Init();
                c.Import(new BinaryReader(ms));
                return c;
            }
            catch { return null; }
        }
    }
}
