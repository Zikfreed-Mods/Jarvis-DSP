// Onglet « Jarvis » dans les options du jeu (après Divers) : volume, tri des annonces, combat, reprise, fenêtre de la voix.
// Les réglages s'appliquent tout de suite (pas besoin de « Appliquer »), et sont gardés dans le fichier de configuration du mod.
// Le mod trie les annonces ; la voix ne reçoit que le volume (en tête de /annonces).
// Fil principal seulement. Aussi : lecture de la fenêtre des options (diagnostic, /ui).
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace JarvisDSP
{
    static class OptionsJarvis
    {
        static readonly ManualLogSource log = BepInEx.Logging.Logger.CreateLogSource("Jarvis options");
        static ConfigEntry<int> volume, niveau;
        static ConfigEntry<string> coupees;
        static ConfigEntry<int> filon;
        static ConfigEntry<bool> combat, reprendre, casque, muet, parlerArret;

        // Types d'annonces que le joueur peut couper (un clic sur l'icône), et l'objet du jeu qui sert d'icône.
        static readonly string[] types = { "attaques", "nuee", "filons", "vol", "mecha", "rapports", "purge", "balises" };
        static readonly int[] icones = { 3005, 5201, 1001, 1406, 1128, 5111, 5103, 2401 };

        static string NomType(int i)
        {
            switch (i)
            {
                case 0: return Rapport.T("Attaques");
                case 1: return Rapport.T("Nuée des ombres");
                case 2: return Rapport.T("Filons épuisés");
                case 3: return Rapport.T("Vol");
                case 4: return Rapport.T("Mécha");
                case 5: return Rapport.T("Rapports de combat");
                case 6: return Rapport.T("Purge du système");
                default: return Rapport.T("Balises");
            }
        }

        public static void Installer(ConfigFile c, ConfigEntry<bool> ordresCombat, ConfigEntry<bool> reprendrePartie, ConfigEntry<bool> casqueVoix, ConfigEntry<bool> arretMuet, ConfigEntry<bool> parlerAArret)
        {
            volume = c.Bind("Annonces", "Volume", 100, "Volume de la voix de Jarvis, de 0 à 100. Réglé aussi dans Options > Jarvis.");
            niveau = c.Bind("Annonces", "Niveau", 2, "0 = essentielles, 1 = importantes, 2 = toutes. Les réponses à tes ordres sont toujours dites.");
            coupees = c.Bind("Annonces", "Coupees", "", "Types d'annonces coupés, séparés par des virgules : " + string.Join(", ", types));
            filon = c.Bind("Annonces", "Filon", 1, "Filon épuisé : 0 = chaque filon, 1 = quand une foreuse n'a plus rien à extraire, 2 = quand ce minerai n'est plus exploité sur la planète");
            combat = ordresCombat;
            reprendre = reprendrePartie;
            casque = casqueVoix;
            muet = arretMuet;
            parlerArret = parlerAArret;
            Annonces.Volume = volume.Value;
            Annonces.Filtre = Garder;
            Harmony.CreateAndPatchAll(typeof(OptionsJarvis), "zikfreed.dsp.jarvis.options");
        }

        // ---------- Tri des annonces ----------

        // -1 = toujours dite (réponse à un ordre du joueur), 0 = essentielle, 1 = importante, 2 = détail.
        static int NiveauDe(int code)
        {
            if ((code >= 151 && code <= 153) || (code >= 156 && code <= 159) || (code >= 161 && code <= 163) || (code >= 171 && code <= 174) || (code >= 178 && code <= 186)) return -1; // 178-179 : fin du chantier, 180-181 : guidage vers une station, 184-186 : tour surveillée, réponses à un ordre du joueur
            switch (code)
            {
                case 9: case 10: case 12: case 140: case 141: case 142: case 122: case 123: case 114: case 130: return 0;
                case 20: case 21: case 11: case 13: case 160: case 164: case 17: case 18: case 19: case 143: case 144:
                case 150: case 154: case 155: case 131: case 165: case 166: case 167: case 168: case 175: case 176: case 177: case 187: case 188: return 1;
                default: return 2;
            }
        }

        static string TypeDe(int code)
        {
            switch (code)
            {
                case 9: case 10: case 12: case 17: case 140: case 141: case 142: case 143: case 144: return "attaques";
                case 11: case 13: case 18: case 19: case 122: case 123: case 155: case 160: case 164: return "nuee";
                case 20: case 21: return "filons";
                case 114: case 130: case 131: return "mecha";
                case 150: case 154: return "rapports";
                case 165: case 166: case 167: case 168: case 175: case 176: case 177: return "purge";
                case 169: case 170: case 180: case 181: return "balises";
            }
            return code >= 110 && code <= 125 ? "vol" : null;
        }

        static bool Coupe(string type) { return coupees.Value.Split(',').Any(x => x.Trim() == type); }

        static bool Garder(int code)
        {
            int n = NiveauDe(code);
            if (n < 0) return true;
            if (n > niveau.Value) return false;
            string t = TypeDe(code);
            return t == null || !Coupe(t);
        }

        // Filon épuisé, faut-il se taire ?
        //   1 « foreuse » : seulement si une foreuse vient de se retrouver sans rien à extraire (tous ses filons vides) ;
        //   2 « planète » : seulement si ce minerai n'est plus exploité nulle part sur la planète.
        // Le pétrole ne s'épuise pas vraiment (le débit baisse) : en mode foreuse, son annonce reste.
        public static bool TaireFilon(int astroId, int typeFilon, bool petrole)
        {
            if (filon == null || filon.Value == 0 || GameMain.galaxy == null) return false;
            PlanetData p = GameMain.galaxy.PlanetById(astroId);
            if (p == null || p.factory == null) return false;
            PlanetFactory f = p.factory;
            if (filon.Value >= 2)
            {
                for (int i = 1; i < f.veinCursor; i++)
                {
                    VeinData v = f.veinPool[i];
                    if (v.id == i && (int)v.type == typeFilon && v.minerCount > 0 && v.amount > 0) return true;
                }
                return false;
            }
            if (petrole) return false;
            HashSet<int> vides = ForeusesVides(f), avant;
            bool nouvelle = !foreusesVides.TryGetValue(f.index, out avant) || vides.Any(x => !avant.Contains(x));
            foreusesVides[f.index] = vides;
            return !nouvelle;
        }

        // Foreuses déjà vides, par usine : relevé toutes les 2 minutes (après lecture des annonces), pour ne dire que les nouvelles.
        static readonly Dictionary<int, HashSet<int>> foreusesVides = new Dictionary<int, HashSet<int>>();
        static DateTime prochainReleve;
        static GameData partieRelevee;

        public static void Suivre()
        {
            if (filon == null || filon.Value != 1) return;
            if (GameMain.data != partieRelevee) { partieRelevee = GameMain.data; prochainReleve = DateTime.MinValue; }
            if (DateTime.Now < prochainReleve) return;
            NoterForeuses();
        }

        static void NoterForeuses()
        {
            prochainReleve = DateTime.Now.AddMinutes(2);
            foreusesVides.Clear();
            GameData d = GameMain.data;
            if (d == null || d.factories == null) return;
            for (int i = 0; i < d.factoryCount; i++)
                if (d.factories[i] != null) foreusesVides[d.factories[i].index] = ForeusesVides(d.factories[i]);
        }

        static HashSet<int> ForeusesVides(PlanetFactory f)
        {
            HashSet<int> r = new HashSet<int>();
            FactorySystem fs = f.factorySystem;
            if (fs == null) return r;
            for (int i = 1; i < fs.minerCursor; i++)
            {
                MinerComponent m = fs.minerPool[i];
                if (m.id != i || m.type != EMinerType.Vein) continue;
                bool vide = true;
                if (m.veins != null)
                    for (int j = 0; j < m.veinCount && j < m.veins.Length; j++)
                    {
                        int v = m.veins[j];
                        if (v > 0 && v < f.veinCursor && f.veinPool[v].id == v && f.veinPool[v].amount > 0) { vide = false; break; }
                    }
                if (vide) r.Add(i);
            }
            return r;
        }

        // ---------- L'onglet ----------

        static GameObject contenu;
        static UIOptionWindow fenetre;
        static bool chargement;
        static Slider glisseur;
        static Text texteVolume, avertissement;
        static UIComboBox choixNiveau, choixFilon;
        static UIToggle caseCombat, caseReprendre, caseCasque, caseMuet, caseParler;
        static UIButton bulleCasque, bulleMuet; // infobulle de la case « casque » (réglages de bulle copiés des icônes d'annonces)
        static readonly List<UIButton> boutonsTypes = new List<UIButton>();
        static readonly List<KeyValuePair<Text, Func<string>>> textes = new List<KeyValuePair<Text, Func<string>>>();
        static Action<UIComboBox> remplirNiveau, remplirFilon;
        static readonly List<Text> textesTouches = new List<Text>();
        static Text titreOnglet;
        static int indexOnglet = -1;

        // Le jeu recolore les titres d'onglets à chaque changement : on remet « Jarvis » en orange (vif s'il est ouvert).
        // Et en arrivant sur l'onglet, les touches ont pu changer dans Commandes clavier.
        [HarmonyPostfix, HarmonyPatch(typeof(UIOptionWindow), "SetTabIndex")]
        static void OngletChoisi(int index)
        {
            try
            {
                if (titreOnglet == null) return;
                Color o = TouchesJarvis.Orange;
                titreOnglet.color = index == indexOnglet ? o : new Color(o.r, o.g, o.b, 0.55f);
                if (index == indexOnglet) Rafraichir();
            }
            catch (Exception e) { log.LogError("Onglet Jarvis : " + e); }
        }

        [HarmonyPostfix, HarmonyPatch(typeof(UIOptionWindow), "_OnOpen")]
        static void Ouverte(UIOptionWindow __instance)
        {
            try
            {
                if (contenu == null) Construire(__instance);
                Rafraichir();
            }
            catch (Exception e) { log.LogError("Onglet Jarvis : " + e); }
        }

        static void Construire(UIOptionWindow w)
        {
            fenetre = w;
            Transform modeleBouton = w.transform.Find("tab-line/tab-button-5"), modeleContenu = w.transform.Find("details/content-3");
            if (modeleBouton == null || modeleContenu == null) { log.LogWarning("Onglet Jarvis : fenêtre des options inattendue"); return; }

            // Le bouton d'onglet, à droite de « Divers ».
            GameObject b = UnityEngine.Object.Instantiate(modeleBouton.gameObject, modeleBouton.parent);
            b.name = "tab-button-jarvis";
            RectTransform rb = (RectTransform)b.transform, rm = (RectTransform)modeleBouton;
            rb.anchoredPosition = rm.anchoredPosition + new Vector2(160, 0);
            Nettoyer(b);
            Text titre = b.GetComponentInChildren<Text>(true);
            titre.text = "Jarvis";
            UIButton ub = b.GetComponent<UIButton>();

            // Le contenu : une copie de l'onglet « Jeu », vidée, puis remplie de nos lignes.
            contenu = UnityEngine.Object.Instantiate(modeleContenu.gameObject, modeleContenu.parent);
            contenu.name = "content-jarvis";
            contenu.SetActive(false);
            Nettoyer(contenu);
            Transform revenir = contenu.transform.Find("revert-button");
            if (revenir != null) revenir.gameObject.SetActive(false);

            // Le jeu gère les onglets avec trois tableaux : on y ajoute le nôtre, il fait le reste (couleurs, barre, animation).
            Traverse t = Traverse.Create(w);
            int index = ((Array)t.Field("tabButtons").GetValue()).Length;
            Allonger(t.Field("tabButtons"), ub);
            Allonger(t.Field("tabTexts"), titre);
            Array tw = (Array)t.Field("tabTweeners").GetValue();
            Allonger(t.Field("tabTweeners"), contenu.GetComponent(tw.GetType().GetElementType()));
            ub.data = index;
            ub.onClick += Onglet;
            titreOnglet = titre;
            indexOnglet = index;

            Transform liste = contenu.transform.Find("list/scroll-view/viewport/content");
            Dictionary<string, GameObject> modeles = new Dictionary<string, GameObject>();
            foreach (string n in new[] { "autosave", "tech-queue", "intelligent-move", "building-view", "building-warn", "new-multi-thread" })
            {
                Transform x = liste.Find(n);
                if (x == null) { log.LogWarning("Onglet Jarvis : ligne modèle absente : " + n); return; }
                modeles[n] = x.gameObject;
            }
            foreach (Transform x in liste.Cast<Transform>().ToList()) x.gameObject.SetActive(false);

            float y = -20;
            Func<string, Func<string>, float, GameObject> ligne = delegate(string modele, Func<string> texte, float hauteur)
            {
                GameObject g = UnityEngine.Object.Instantiate(modeles[modele], liste);
                g.name = "jarvis-" + modele;
                g.SetActive(true);
                ((RectTransform)g.transform).anchoredPosition = new Vector2(30, y);
                y -= hauteur;
                Text l = g.GetComponent<Text>();
                textes.Add(new KeyValuePair<Text, Func<string>>(l, texte));
                return g;
            };

            // 1. Volume.
            GameObject gv = ligne("autosave", () => Rapport.T("Volume de Jarvis"), 40);
            glisseur = gv.GetComponentInChildren<Slider>(true);
            glisseur.minValue = 0;
            glisseur.maxValue = 100;
            glisseur.wholeNumbers = true;
            texteVolume = glisseur.GetComponentsInChildren<Text>(true).FirstOrDefault();
            glisseur.onValueChanged.AddListener(delegate(float v)
            {
                if (texteVolume != null) texteVolume.text = (int)v + " %";
                if (chargement) return;
                volume.Value = (int)v;
                Annonces.Volume = (int)v;
                TouchesJarvis.Dire("volume " + (int)v); // la voix le prend tout de suite et le dit quand le curseur s'arrête
            });

            // 2. Niveau des annonces.
            GameObject gn = ligne("building-view", () => Rapport.T("Annonces"), 40);
            choixNiveau = gn.GetComponentInChildren<UIComboBox>(true);
            remplirNiveau = c => Remplir(c, Rapport.T("Essentielles"), Rapport.T("Importantes"), Rapport.T("Toutes"));
            choixNiveau.onItemIndexChange.AddListener(delegate { if (!chargement) niveau.Value = choixNiveau.itemIndex; });

            // 3. Types d'annonces : une icône par type, grisée = coupé.
            y -= 15;
            GameObject gt = ligne("building-warn", () => Rapport.T("Types d'annonces"), 60);
            List<Transform> signes = gt.transform.Cast<Transform>().Where(x => x.GetComponent<UIButton>() != null).ToList();
            GameObject modeleSigne = signes[0].gameObject;
            foreach (Transform s in signes.Skip(1)) UnityEngine.Object.Destroy(s.gameObject);
            // Le premier panneau du jeu porte un « Button » coupé, qui fait ignorer les clics : les autres n'en ont pas.
            Button inutile = modeleSigne.GetComponent<Button>();
            if (inutile != null) UnityEngine.Object.DestroyImmediate(inutile);
            boutonsTypes.Clear();
            for (int i = 0; i < types.Length; i++)
            {
                GameObject s = i == 0 ? modeleSigne : UnityEngine.Object.Instantiate(modeleSigne, gt.transform);
                s.name = "jarvis-" + types[i];
                RectTransform rs = (RectTransform)s.transform;
                rs.anchoredPosition = new Vector2(310 + 48 * i, rs.anchoredPosition.y);
                // Dans le modèle : « floor » = fond jaune du panneau, « image » = le dessin. On garde le cadre, on met l'objet du jeu.
                Transform fond = s.transform.Find("floor"), dessin = s.transform.Find("image");
                // Le fond reçoit le clic : on le garde, mais invisible (caché, plus rien ne se clique).
                Image imFond = fond == null ? null : fond.GetComponent<Image>();
                if (imFond != null) { imFond.color = new Color(1, 1, 1, 0); imFond.raycastTarget = true; }
                ItemProto it = LDB.items.Select(icones[i]);
                Image im = dessin == null ? null : dessin.GetComponent<Image>();
                if (it != null && im != null) im.sprite = it.iconSprite;
                UIButton bt = s.GetComponent<UIButton>();
                bt.data = i;
                bt.onClick += BasculerType;
                boutonsTypes.Add(bt);
            }

            // 4. Filons épuisés.
            GameObject gf = ligne("building-view", () => Rapport.T("Filon épuisé"), 40);
            choixFilon = gf.GetComponentInChildren<UIComboBox>(true);
            Elargir(choixFilon, 420);
            remplirFilon = c => Remplir(c, Rapport.T("Chaque filon"), Rapport.T("Quand une foreuse n'a plus rien à extraire"),
                Rapport.T("Quand ce minerai n'est plus exploité sur la planète"));
            choixFilon.onItemIndexChange.AddListener(delegate
            {
                if (chargement) return;
                filon.Value = choixFilon.itemIndex;
                NoterForeuses();
            });

            // 5 et 6. Ordres de combat, reprise de la partie (aussi dans la fenêtre de la voix).
            caseCombat = ligne("tech-queue", () => Rapport.T("Ordres de combat à la voix"), 40).GetComponentInChildren<UIToggle>(true);
            caseCombat.toggle.onValueChanged.AddListener(delegate(bool v)
            {
                if (chargement) return;
                combat.Value = v;
                Rapport.CombatAutorise = v;
            });
            caseReprendre = ligne("tech-queue", () => Rapport.T("Reprendre la dernière partie au lancement"), 40).GetComponentInChildren<UIToggle>(true);
            caseReprendre.toggle.onValueChanged.AddListener(delegate(bool v) { if (!chargement) reprendre.Value = v; });
            // Casque (aussi dans la fenêtre de la voix), avec une infobulle : sans casque, Jarvis pourrait se répondre à lui-même.
            caseCasque = ligne("tech-queue", () => Rapport.T("Je joue avec un casque"), 40).GetComponentInChildren<UIToggle>(true);
            caseCasque.toggle.onValueChanged.AddListener(delegate(bool v) { if (!chargement) { casque.Value = v; TouchesJarvis.Dire(v ? "casque 1" : "casque 0"); } });
            bulleCasque = caseCasque.gameObject.GetComponent<UIButton>() ?? caseCasque.gameObject.AddComponent<UIButton>();
            if (boutonsTypes.Count > 0) bulleCasque.tips = boutonsTypes[0].tips; // même bulle que les icônes (modèle, délai, coin)
            // Un UIButton ajouté à la main n'a pas de « transitions » : UIButton.LateUpdate plantait à chaque image au survol
            // (erreur rouge NullReferenceException, 9/12).
            if (bulleCasque.transitions == null) bulleCasque.transitions = new UIButton.Transition[0];
            // À l'arrêt : muet (Zikfreed, 9/12 : pour qui le trouve trop bavard). La touche « parler » marche toujours.
            // Petit titre « Quand Jarvis est à l'arrêt : » (Zikfreed, 9/12 : les deux cases ne se comprenaient pas seules), sans case.
            GameObject titreArret = ligne("tech-queue", () => Rapport.T("Quand Jarvis est à l'arrêt :"), 40);
            foreach (UIToggle ct in titreArret.GetComponentsInChildren<UIToggle>(true)) ct.gameObject.SetActive(false);
            caseMuet = ligne("tech-queue", () => Rapport.T("– se taire (plus aucune annonce)"), 40).GetComponentInChildren<UIToggle>(true);
            caseMuet.toggle.onValueChanged.AddListener(delegate(bool v) { if (!chargement) { muet.Value = v; TouchesJarvis.Dire(v ? "muet 1" : "muet 0"); } });
            bulleMuet = caseMuet.gameObject.GetComponent<UIButton>() ?? caseMuet.gameObject.AddComponent<UIButton>();
            if (boutonsTypes.Count > 0) bulleMuet.tips = boutonsTypes[0].tips;
            if (bulleMuet.transitions == null) bulleMuet.transitions = new UIButton.Transition[0];
            // La touche « parler » à l'arrêt (Zikfreed, 9/12 : au choix du joueur ; cochée par défaut).
            caseParler = ligne("tech-queue", () => Rapport.T("– écouter la touche « parler »"), 40).GetComponentInChildren<UIToggle>(true);
            caseParler.toggle.onValueChanged.AddListener(delegate(bool v) { if (!chargement) { parlerArret.Value = v; TouchesJarvis.Dire(v ? "parlerarret 1" : "parlerarret 0"); } });

            // 7 et 8. Fenêtre de la voix, touches de Jarvis.
            Bouton(ligne("new-multi-thread", () => Rapport.T("Réglages de la voix (nom, voix, langue, micro)"), 40), () => Rapport.T("Ouvrir"),
                delegate { TouchesJarvis.Dire("reglages"); });
            // Les trois touches, en lecture : on les change dans Commandes clavier (elles y sont en orange, tout en bas).
            textesTouches.Clear();
            for (int i = 0; i < 3; i++)
            {
                int n = i;
                GameObject gk = ligne("intelligent-move", () => TouchesJarvis.NomTouche(n), 40);
                Transform cb = gk.transform.Find("CheckBox");
                if (cb != null) UnityEngine.Object.Destroy(cb.gameObject);
                Transform tx = gk.transform.Find("Text");
                if (tx == null) continue;
                tx.gameObject.SetActive(true); // dans le modèle, ce texte n'apparaît que si l'option est coupée
                Text tt = tx.GetComponent<Text>();
                ((RectTransform)tx).sizeDelta = new Vector2(300, ((RectTransform)tx).sizeDelta.y);
                tt.horizontalOverflow = HorizontalWrapMode.Overflow;
                textesTouches.Add(tt);
            }
            Bouton(ligne("new-multi-thread", () => Rapport.T("Changer ces touches"), 40), () => Rapport.T("Changer"),
                delegate { VoirTouches(); });

            // 9. Le jeu dit aussi ses propres annonces : prévenir, sinon on les entend deux fois.
            GameObject ga = ligne("tech-queue", () => Rapport.T("Le jeu lit aussi ses annonces (Son > Volume de diffusion système) : mets-le à 0 pour ne pas les entendre deux fois."), 40);
            foreach (Transform x in ga.transform.Cast<Transform>().ToList()) UnityEngine.Object.Destroy(x.gameObject);
            avertissement = ga.GetComponent<Text>();
            avertissement.color = new Color(1f, 0.6f, 0.2f);
            avertissement.horizontalOverflow = HorizontalWrapMode.Overflow;

            foreach (GameObject m in modeles.Values) UnityEngine.Object.Destroy(m);
            foreach (Transform x in liste.Cast<Transform>().Where(x => !x.name.StartsWith("jarvis-"))) UnityEngine.Object.Destroy(x.gameObject);
            RectTransform rl = (RectTransform)liste;
            rl.sizeDelta = new Vector2(rl.sizeDelta.x, -y + 20);
            log.LogInfo("Onglet Jarvis ajouté aux options");
        }

        // Élargir la liste : le bouton cliquable et la liste dépliée ont leur propre largeur, pas seulement le cadre.
        static void Elargir(UIComboBox c, float largeur)
        {
            RectTransform r = (RectTransform)c.transform;
            float avant = r.sizeDelta.x;
            foreach (RectTransform x in c.GetComponentsInChildren<RectTransform>(true))
                if (Mathf.Abs(x.sizeDelta.x - avant) < 1) x.sizeDelta = new Vector2(largeur, x.sizeDelta.y);
        }

        static void Bouton(GameObject ligneBouton, Func<string> texte, Action quoi)
        {
            Transform cb = ligneBouton.transform.Find("CheckBox");
            if (cb != null) UnityEngine.Object.Destroy(cb.gameObject);
            UIButton b = ligneBouton.GetComponentInChildren<UIButton>(true);
            RectTransform r = (RectTransform)b.transform;
            r.sizeDelta = new Vector2(140, r.sizeDelta.y);
            Text t = b.GetComponentInChildren<Text>(true);
            if (t != null) textes.Add(new KeyValuePair<Text, Func<string>>(t, texte));
            b.onClick += delegate { quoi(); };
        }

        // Une copie garde les liens posés dans l'éditeur du jeu (curseurs, cases, listes) : on les coupe, sinon nos réglages changeraient les siens.
        static void Nettoyer(GameObject g)
        {
            foreach (Localizer l in g.GetComponentsInChildren<Localizer>(true)) UnityEngine.Object.DestroyImmediate(l);
            foreach (Slider s in g.GetComponentsInChildren<Slider>(true)) Couper(s.onValueChanged, g);
            foreach (Toggle s in g.GetComponentsInChildren<Toggle>(true)) Couper(s.onValueChanged, g);
            foreach (Button s in g.GetComponentsInChildren<Button>(true)) Couper(s.onClick, g);
            foreach (UIComboBox s in g.GetComponentsInChildren<UIComboBox>(true)) Couper(s.onItemIndexChange, g);
        }

        // Seulement les liens qui sortent de la copie (vers la fenêtre des options) : ceux du dedans font marcher
        // les commandes elles-mêmes (déplier une liste, cocher une case).
        static void Couper(UnityEventBase e, GameObject copie)
        {
            for (int i = 0; i < e.GetPersistentEventCount(); i++)
            {
                UnityEngine.Object cible = e.GetPersistentTarget(i);
                Component c = cible as Component;
                GameObject o = c != null ? c.gameObject : cible as GameObject;
                if (o == null || !o.transform.IsChildOf(copie.transform)) e.SetPersistentListenerState(i, UnityEventCallState.Off);
            }
        }

        static void Allonger(Traverse champ, object element)
        {
            Array a = (Array)champ.GetValue();
            Array n = Array.CreateInstance(a.GetType().GetElementType(), a.Length + 1);
            Array.Copy(a, n, a.Length);
            n.SetValue(element, a.Length);
            champ.SetValue(n);
        }

        static void Remplir(UIComboBox c, params string[] choix)
        {
            Traverse t = Traverse.Create(c);
            if (t.Field("translated").FieldExists()) t.Field("translated").SetValue(false);
            c.Items = choix.ToList();
            c.ItemsData = Enumerable.Range(0, choix.Length).ToList();
            c.UpdateItems();
        }

        static void Onglet(int i)
        {
            AccessTools.Method(typeof(UIOptionWindow), "OnTabButtonClick").Invoke(fenetre, new object[] { i });
        }

        // Onglet des touches du jeu, tout en bas : nos trois touches y sont.
        static void VoirTouches()
        {
            Onglet(3);
            Transform c = fenetre.transform.Find("details/content-4");
            ScrollRect s = c == null ? null : c.GetComponentsInChildren<ScrollRect>(true).LastOrDefault();
            if (s != null) s.verticalNormalizedPosition = 0;
        }

        static void BasculerType(int i)
        {
            List<string> l = coupees.Value.Split(',').Select(x => x.Trim()).Where(x => x != "").ToList();
            if (l.Contains(types[i])) l.Remove(types[i]); else l.Add(types[i]);
            coupees.Value = string.Join(",", l.ToArray());
            Rafraichir();
        }

        // Valeurs du moment (la fenêtre de la voix a pu changer le combat), textes dans la langue de Jarvis.
        static void Rafraichir()
        {
            if (contenu == null) return;
            chargement = true;
            try
            {
                foreach (KeyValuePair<Text, Func<string>> x in textes) if (x.Key != null) x.Key.text = x.Value();
                for (int i = 0; i < textesTouches.Count; i++) textesTouches[i].text = TouchesJarvis.TexteTouche(i);
                if (titreOnglet != null && indexOnglet >= 0)
                {
                    Color o = TouchesJarvis.Orange;
                    titreOnglet.color = Traverse.Create(fenetre).Field("tabIndex").GetValue<int>() == indexOnglet ? o : new Color(o.r, o.g, o.b, 0.55f);
                }
                glisseur.value = volume.Value;
                if (texteVolume != null) texteVolume.text = volume.Value + " %";
                remplirNiveau(choixNiveau);
                choixNiveau.itemIndex = Math.Max(0, Math.Min(2, niveau.Value));
                remplirFilon(choixFilon);
                choixFilon.itemIndex = Math.Max(0, Math.Min(2, filon.Value));
                caseCombat.isOn = combat.Value;
                caseReprendre.isOn = reprendre.Value;
                caseCasque.isOn = casque.Value;
                caseMuet.isOn = muet.Value;
                caseParler.isOn = parlerArret.Value;
                if (bulleMuet != null)
                {
                    bulleMuet.tips.tipTitle = Rapport.T("Jarvis à l'arrêt");
                    bulleMuet.tips.tipText = Rapport.T("Jarvis a deux états : en marche, il écoute quand tu dis son nom ; à l'arrêt (touche « arrêt » ou « mets-toi en pause »), il n'écoute plus. Coché : à l'arrêt, il se tait aussi (plus aucune annonce ni bip). La case suivante : à l'arrêt, maintenir la touche « parler » le fait quand même écouter, sans dire son nom.");
                }
                if (bulleCasque != null)
                {
                    bulleCasque.tips.tipTitle = Rapport.T("Casque");
                    bulleCasque.tips.tipText = Rapport.T("Avec un casque, Jarvis entend ton « oui » ou ton « non » pendant qu'il pose sa question : plus besoin d'attendre le bip. Sans casque, ne coche pas : le micro l'entendrait parler, il pourrait se répondre à lui-même et tourner en boucle.");
                }
                for (int i = 0; i < boutonsTypes.Count; i++)
                {
                    bool actif = !Coupe(types[i]);
                    UIButton b = boutonsTypes[i];
                    b.highlighted = actif;
                    Transform dessin = b.transform.Find("image");
                    Image im = dessin == null ? null : dessin.GetComponent<Image>();
                    if (im != null) im.color = new Color(1, 1, 1, actif ? 1f : 0.25f);
                    b.tips.tipTitle = NomType(i);
                    b.tips.tipText = actif ? Rapport.T("Annonces dites. Clic : les couper.") : Rapport.T("Annonces coupées. Clic : les remettre.");
                }
                avertissement.gameObject.SetActive(DSPGame.globalOption.broadcastWarningVolume > 0);
            }
            finally { chargement = false; }
        }
    }

    static partial class Rapport
    {
        // Arbre des objets d'une fenêtre du jeu : nom, actif, composants, place, texte. Lecture seule.
        // Sans rien : la fenêtre des options. fenetres=1 : les fenêtres ouvertes (type UI…). type=UIMechaEditor : cette fenêtre.
        // chemin= : sous la fenêtre choisie, ou depuis « UI Root ». actifs=1 : sans ce qui est caché. textes=1 : seulement les
        // textes visibles, en entier (pour lire une fenêtre comme le joueur : éditeur du mécha, statistiques… ; Zikfreed, 9/12).
        internal static string ArbreUI(string chemin, int profondeur) { return ArbreUI(chemin, profondeur, "", false, false, false); }

        internal static string ArbreUI(string chemin, int profondeur, string type, bool fenetres, bool actifs, bool textes)
        {
            if (UIRoot.instance == null) return "Pas d'interface";
            if (fenetres) return FenetresOuvertes();
            Transform depart;
            if (type != "")
            {
                ManualBehaviour m = UnityEngine.Object.FindObjectsOfType<ManualBehaviour>()
                    .Where(x => x != null && x.GetType().Name.Equals(type, StringComparison.OrdinalIgnoreCase))
                    .OrderByDescending(x => x.gameObject.activeInHierarchy).FirstOrDefault();
                if (m == null) return "Introuvable : type " + type + " (voir /ui?fenetres=1)";
                depart = m.transform;
            }
            else
            {
                UIOptionWindow w = UIRoot.instance.optionWindow;
                depart = w != null ? w.transform : UIRoot.instance.transform;
            }
            Transform t = chemin == "" ? depart : depart.Find(chemin);
            if (t == null && chemin != "") t = UIRoot.instance.transform.Find(chemin.StartsWith("UI Root/") ? chemin.Substring(8) : chemin);
            if (t == null) return "Introuvable : " + chemin;
            StringBuilder b = new StringBuilder("UI " + Chemin(t) + (t.gameObject.activeInHierarchy ? "" : " [fermée ou cachée]") + "\n");
            if (textes) EcrireTextes(b, t);
            else Ecrire(b, t, 0, profondeur, actifs);
            return b.ToString();
        }

        // Fenêtres ouvertes : objets actifs dont le composant s'appelle UI…Window, …Panel, …Editor, …Dialog.
        static string FenetresOuvertes()
        {
            StringBuilder b = new StringBuilder("FENÊTRES OUVERTES (pour lire : /ui?type=<type>&textes=1)\n");
            foreach (ManualBehaviour m in UnityEngine.Object.FindObjectsOfType<ManualBehaviour>())
            {
                if (m == null || !m.gameObject.activeInHierarchy) continue;
                string n = m.GetType().Name;
                if (!n.StartsWith("UI") || !(n.EndsWith("Window") || n.EndsWith("Panel") || n.EndsWith("Editor") || n.EndsWith("Dialog") || n.Contains("Editor"))) continue;
                b.Append("- ").Append(n).Append(" : ").Append(Chemin(m.transform)).Append('\n');
            }
            return b.ToString();
        }

        // Les textes visibles, dans l'ordre, en entier.
        static void EcrireTextes(StringBuilder b, Transform t)
        {
            if (!t.gameObject.activeInHierarchy) return;
            Text x = t.GetComponent<Text>();
            if (x != null && x.enabled && x.text.Trim() != "") b.Append(t.name).Append(" : ").Append(x.text.Replace('\n', ' ')).Append('\n');
            for (int i = 0; i < t.childCount; i++) EcrireTextes(b, t.GetChild(i));
        }

        static string Chemin(Transform t) { return t.parent == null ? t.name : Chemin(t.parent) + "/" + t.name; }

        static void Ecrire(StringBuilder b, Transform t, int niveau, int max, bool actifs)
        {
            b.Append(new string(' ', niveau * 2)).Append(t.name);
            if (!t.gameObject.activeSelf) b.Append(" [inactif]");
            RectTransform r = t as RectTransform;
            if (r != null) b.Append(" pos=").Append(r.anchoredPosition.x.ToString("0")).Append(',').Append(r.anchoredPosition.y.ToString("0"))
                            .Append(" taille=").Append(r.sizeDelta.x.ToString("0")).Append('x').Append(r.sizeDelta.y.ToString("0"));
            string[] comp = t.GetComponents<Component>().Where(c => c != null && !(c is Transform) && c.GetType().Name != "CanvasRenderer").Select(c => c.GetType().Name).ToArray();
            if (comp.Length > 0) b.Append(" {").Append(string.Join(",", comp)).Append('}');
            Text x = t.GetComponent<Text>();
            if (x != null) b.Append(" « ").Append(x.text.Length > 40 ? x.text.Substring(0, 40) + "…" : x.text).Append(" »");
            b.Append(" (").Append(t.childCount).Append(")\n");
            if (niveau < max) for (int i = 0; i < t.childCount; i++) if (!actifs || t.GetChild(i).gameObject.activeSelf) Ecrire(b, t.GetChild(i), niveau + 1, max, actifs);
        }
    }
}
