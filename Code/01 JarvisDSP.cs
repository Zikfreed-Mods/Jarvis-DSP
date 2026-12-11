// Jarvis DSP : petit serveur local qui résume la partie en cours.
// EN LECTURE SEULE, sauf sur demande : le repère de navigation (01c Vol.cs) et les ordres de combat (01d Ordres.cs).
// Écoute uniquement sur 127.0.0.1. Rien n'est calculé tant qu'on ne demande rien.
// Compatible C# 5 (compilateur csc.exe fourni avec Windows).
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading;
using BepInEx;
using BepInEx.Configuration;

// Jarvis Cortex a le droit d'agir sur Jarvis quand il est installé (décision de Zikfreed, 8/12).
[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("JarvisCortex")]

namespace JarvisDSP
{
    [BepInPlugin("zikfreed.dsp.jarvis", "Jarvis Voice Command - Dyson Sphere Program", "1.3.1")]
    [BepInProcess("DSPGAME.exe")]
    public class JarvisPlugin : BaseUnityPlugin
    {
        class Requete
        {
            public string Chemin;
            public Dictionary<string, string> Args;
            public string Reponse;
            public bool Abandonnee;
            public readonly ManualResetEvent Fini = new ManualResetEvent(false);
        }

        readonly Queue<Requete> file = new Queue<Requete>();
        HttpListener serveur;
        volatile bool actif;
        bool touchesActives;

        void Awake()
        {
            ConfigEntry<int> port = Config.Bind("Serveur", "Port", 8770, "Port local (127.0.0.1 uniquement)");
            minutes = Config.Bind("Journal", "Minutes", 5, "Un relevé toutes les N minutes (0 = pas de journal)");
            Rapport.RepereAutorise = Config.Bind("Navigation", "Repere", true, "Autoriser Jarvis à poser le repère de destination (jamais de pilotage)").Value;
            combat = Config.Bind("Combat", "Ordres", true, "Autoriser les ordres vocaux de combat (mode combat, flotte). Réglé aussi dans la fenêtre de la voix.");
            Rapport.CombatAutorise = combat.Value;
            string dossier = Config.Bind("Journal", "Dossier", "", "Dossier du journal (vide = %APPDATA%/Jarvis DSP/Historique, à côté des réglages de la voix)").Value;
            Historique.Dossier = dossier != "" ? dossier : System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Jarvis DSP", "Historique");
            if (Config.Bind("Voix", "Lancer", true, "Lancer JarvisVoix.exe (posé à côté du mod) au démarrage du jeu").Value) LancerVoix();
            reprendre = Config.Bind("Partie", "Reprendre", false, "Au menu principal : compte à rebours de 10 s sur « Continuer », puis la dernière partie se lance. Une touche ou un clic l'annule. Réglé aussi dans la fenêtre de la voix.");
            chargerAuDemarrage = reprendre.Value;
            casque = Config.Bind("Voix", "Casque", false, "Avec un casque, la voix écoute « oui » / « non » pendant qu'elle pose sa question (sans casque, elle pourrait se répondre à elle-même). Réglé aussi dans Options > Jarvis et la fenêtre de la voix.");
            muet = Config.Bind("Voix", "ArretMuet", false, "À l'arrêt, la voix se tait aussi : plus aucune annonce ni bip (la touche « parler » marche toujours). Réglé dans Options > Jarvis.");
            try { DernierePartie.Installer(); } catch (Exception e) { Logger.LogWarning("Reprendre : " + e.Message); } // 01zg
            try { AlertesMasquees.Installer(); } // clic droit dans la liste des alertes : cacher les icônes d'un objet (01zd)
            catch (Exception e) { Logger.LogError("Alertes : " + e); }
            parlerArret = Config.Bind("Voix", "ParlerArret", true, "À l'arrêt, la touche « parler » (maintenir) fait quand même écouter la voix, sans dire son nom. Réglé dans Options > Jarvis.");
            try { OptionsJarvis.Installer(Config, combat, reprendre, casque, muet, parlerArret); }
            catch (Exception e) { Logger.LogError("Options : " + e); }
            try { TouchesJarvis.Installer(); touchesActives = true; }
            catch (Exception e) { Logger.LogError("Touches : " + e); }
            RoutesDuChantier();
            try
            {
                serveur = new HttpListener();
                serveur.Prefixes.Add("http://127.0.0.1:" + port.Value + "/");
                serveur.Start();
                actif = true;
                Thread t = new Thread(Ecouter);
                t.IsBackground = true;
                t.Name = "JarvisDSP";
                t.Start();
                Logger.LogInfo("Jarvis écoute sur http://127.0.0.1:" + port.Value + "/");
            }
            catch (Exception e)
            {
                Logger.LogError("Jarvis n'a pas pu démarrer le serveur : " + e.Message);
            }
        }

        ConfigEntry<bool> combat;

        // La voix est un programme à part (micro, synthèse) : le mod la démarre s'il la trouve à côté de lui.
        // Sur un fil à part : un antivirus qui examine le programme peut bloquer le démarrage plusieurs secondes,
        // et le jeu ne doit jamais l'attendre (sinon Windows le dit « ne répond pas »).
        void LancerVoix()
        {
            string exe = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(Info.Location), "JarvisVoix.exe");
            if (!System.IO.File.Exists(exe)) return;
            BepInEx.Logging.ManualLogSource log = Logger;
            Thread t = new Thread(delegate()
            {
                try
                {
                    if (Process.GetProcessesByName("JarvisVoix").Length > 0) return;
                    ProcessStartInfo p = new ProcessStartInfo(exe);
                    p.WorkingDirectory = System.IO.Path.GetDirectoryName(exe);
                    p.UseShellExecute = true; // la voix n'hérite de rien du jeu (fichiers, port 8770)
                    DateTime debut = DateTime.Now;
                    Process.Start(p);
                    log.LogInfo("Voix lancée en " + (int)(DateTime.Now - debut).TotalMilliseconds + " ms : " + exe);
                }
                catch (Exception e) { log.LogWarning("La voix n'a pas pu démarrer (antivirus ?) : " + e.Message); }
            });
            t.IsBackground = true;
            t.Name = "JarvisVoix";
            t.Start();
        }

        // Réglage envoyé par la fenêtre de la voix : un simple interrupteur, sans objet du jeu.
        string Reglage(Dictionary<string, string> a)
        {
            string v;
            if (a.TryGetValue("combat", out v))
            {
                Rapport.CombatAutorise = v == "1" || v == "oui";
                if (combat.Value != Rapport.CombatAutorise) { combat.Value = Rapport.CombatAutorise; Config.Save(); }
            }
            if (a.TryGetValue("reprendre", out v))
            {
                bool r = v == "1" || v == "oui";
                if (reprendre.Value != r) { reprendre.Value = r; Config.Save(); }
            }
            if (a.TryGetValue("casque", out v))
            {
                bool r = v == "1" || v == "oui";
                if (casque.Value != r) { casque.Value = r; Config.Save(); }
            }
            if (a.TryGetValue("muet", out v))
            {
                bool r = v == "1" || v == "oui";
                if (muet.Value != r) { muet.Value = r; Config.Save(); }
            }
            if (a.TryGetValue("parlerarret", out v))
            {
                bool r = v == "1" || v == "oui";
                if (parlerArret.Value != r) { parlerArret.Value = r; Config.Save(); }
            }
            if (a.TryGetValue("langue", out v)) Rapport.ChoisirLangue(v);
            // Première ligne lue par la voix (la fenêtre de la voix et Options > Jarvis règlent les mêmes cases).
            return "REGLAGE|combat=" + (Rapport.CombatAutorise ? "1" : "0") + "|reprendre=" + (reprendre.Value ? "1" : "0") + "|casque=" + (casque.Value ? "1" : "0") + "|muet=" + (muet.Value ? "1" : "0") + "|parlerarret=" + (parlerArret.Value ? "1" : "0") + "|langue=" + Rapport.Langue + "\n"
                + "Ordres de combat : " + (Rapport.CombatAutorise ? "oui" : "non") + ", reprendre la partie : " + (reprendre.Value ? "oui" : "non") + ", casque : " + (casque.Value ? "oui" : "non") + ", muet à l'arrêt : " + (muet.Value ? "oui" : "non") + ", langue : " + Rapport.Langue;
        }

        ConfigEntry<bool> reprendre, casque, muet, parlerArret;

        void OnDestroy()
        {
            actif = false;
            try { if (serveur != null) serveur.Close(); } catch { }
        }

        // Fil secondaire : ne touche jamais aux objets du jeu.
        void Ecouter()
        {
            while (actif)
            {
                HttpListenerContext c;
                try { c = serveur.GetContext(); }
                catch { if (!actif) return; Thread.Sleep(200); continue; }
                try { Servir(c); }
                catch (Exception e) { Logger.LogWarning("Requête échouée : " + e.Message); }
            }
        }

        void Servir(HttpListenerContext c)
        {
            int code = 200;
            string texte;
            // Une page web ouverte dans le navigateur envoie Origin ou Sec-Fetch-Site : on refuse (« none » = adresse tapée à la main).
            string site = c.Request.Headers["Sec-Fetch-Site"];
            if (c.Request.HttpMethod != "GET" || c.Request.Headers["Origin"] != null || (site != null && site != "none"))
            {
                code = 403;
                texte = "Refusé.";
            }
            else
            {
                Requete r = new Requete();
                r.Chemin = c.Request.Url.AbsolutePath.Trim('/').ToLowerInvariant();
                r.Args = LireArgs(c.Request.Url.Query);
                if (r.Chemin == "evolution") { r.Reponse = Historique.Evolution(r.Args); r.Fini.Set(); }
                else if (r.Chemin == "annonces") { r.Reponse = Annonces.Depuis(r.Args); r.Fini.Set(); }
                else if (r.Chemin == "reglage") { r.Reponse = Reglage(r.Args); r.Fini.Set(); }
                else lock (file) file.Enqueue(r);
                if (r.Fini.WaitOne(10000)) texte = r.Reponse;
                else
                {
                    r.Abandonnee = true;
                    code = 503;
                    texte = Rapport.T("Le jeu ne répond pas (chargement en cours, ou fenêtre en arrière-plan figée).");
                }
                // Journal de Jarvis : toutes les commandes, sauf les questions que la voix pose sans arrêt
                // (annonces, réglage, noms des planètes et des balises relus toutes les 30 s).
                if (r.Chemin != "annonces" && r.Chemin != "reglage" && r.Chemin != "noms"
                    && !(r.Chemin == "balises" && c.Request.QueryString["noms"] == "1"))
                {
                    string ua = c.Request.UserAgent ?? "";
                    Historique.Commande(ua.IndexOf("curl", StringComparison.OrdinalIgnoreCase) >= 0 ? "outil" : "voix",
                        "/" + r.Chemin + c.Request.Url.Query, (code != 200 ? "CODE " + code + " " : "") + texte);
                }
            }
            byte[] o = new UTF8Encoding(false).GetBytes(texte);
            c.Response.StatusCode = code;
            c.Response.ContentType = "text/plain; charset=utf-8";
            c.Response.ContentLength64 = o.Length;
            c.Response.OutputStream.Write(o, 0, o.Length);
            c.Response.Close();
        }

        static Dictionary<string, string> LireArgs(string q)
        {
            Dictionary<string, string> d = new Dictionary<string, string>();
            foreach (string p in q.TrimStart('?').Split('&'))
            {
                int i = p.IndexOf('=');
                if (i > 0) d[p.Substring(0, i).ToLowerInvariant()] = Uri.UnescapeDataString(p.Substring(i + 1).Replace('+', ' '));
            }
            return d;
        }

        ConfigEntry<int> minutes;
        DateTime prochainControle, dernierCreneau;
        bool enPartie;
        long dernierTick;

        bool annoncesActives = true;
        DateTime prochaineLecture;
        readonly Dictionary<BroadcastData, int> vues = new Dictionary<BroadcastData, int>();

        void LireAnnonces()
        {
            if (DateTime.Now < prochaineLecture) return;
            prochaineLecture = DateTime.Now.AddSeconds(0.5);
            if (!Rapport.EnPartie() || GameMain.data.warningSystem == null || GameMain.data.warningSystem.broadcasts == null) { vues.Clear(); return; }
            List<BroadcastData> l;
            lock (GameMain.data.warningSystem.broadcasts) l = new List<BroadcastData>(GameMain.data.warningSystem.broadcasts);
            foreach (BroadcastData x in l)
            {
                int n;
                if (x == null || x.isNull || (vues.TryGetValue(x, out n) && n == x.count)) continue;
                vues[x] = x.count;
                string lieu = Rapport.NomAstre(x.astroId), nom = "";
                if (x.vocal == EBroadcastVocal.MineralDepleted || x.vocal == EBroadcastVocal.OilSeepDepleted)
                {
                    VeinProto v = LDB.veins.Select(x.context);
                    if (v != null) nom = v.name;
                    if (OptionsJarvis.TaireFilon(x.astroId, x.context, x.vocal == EBroadcastVocal.OilSeepDepleted)) continue;
                }
                Annonces.Ajouter((int)x.vocal, lieu, nom);
            }
            OptionsJarvis.Suivre(); // après les annonces : une foreuse qui vient de se vider a déjà été comparée
            foreach (BroadcastData x in vues.Keys.Where(k => !l.Contains(k)).ToList()) vues.Remove(x);
        }

        bool assautsActifs = true;
        DateTime prochainAssaut;

        void SuivreAssauts()
        {
            if (DateTime.Now < prochainAssaut) return;
            prochainAssaut = DateTime.Now.AddSeconds(1);
            Annonces.Combat = false;
            if (!Rapport.EnPartie()) return;
            Rapport.SuivreAssauts(Annonces.Ajouter);
            Rapport.ContinuerAttaque(Annonces.Ajouter);
            Rapport.SuivreRetour(Annonces.Ajouter);
            Rapport.SuivreGraines(Annonces.Ajouter);
            Rapport.SuivreNettoyage(Annonces.Ajouter);
            Rapport.SuivreBalise(Annonces.Ajouter);
            Rapport.SuivreEspace(Annonces.Ajouter); // messages cosmiques détectés et trouvés (01zf) : annonces 187 et 188
            Annonces.Combat = Rapport.EnCombat();
            Rapport.SuivreCombat(Annonces.Combat, Annonces.Ajouter);
        }

        bool copiloteActif = true;
        DateTime prochainVol;

        void SuivreVol()
        {
            if (DateTime.Now < prochainVol) return;
            prochainVol = DateTime.Now.AddSeconds(0.25);
            EtatVol e = Rapport.EnPartie() ? Rapport.LireVol() : null;
            if (e == null) return;
            Copilote.Suivre(e, Annonces.Ajouter);
            NoterChasse(e);
            Rapport.SuivreInterception(e, Annonces.Ajouter);
            Copilote.Carburant(e, Annonces.Ajouter);
        }

        // En distorsion : quelques mesures dans le journal de BepInEx, pour régler les annonces sur de vrais vols.
        bool chasse;
        double chasseTemps;
        DateTime chasseHeure;

        void NoterChasse(EtatVol e)
        {
            bool oui = e.Distorsion && e.Cible != "";
            if (oui == chasse && (!oui || e.Temps - chasseTemps < 3 && (e.CibleGenre != 3 || Copilote.AvantBip(e.Temps) > 2))) return;
            double reel = (DateTime.Now - chasseHeure).TotalSeconds, d = Math.Max(1, e.Distance);
            Logger.LogInfo("Vol vers " + e.Cible + " " + (oui ? chasse ? "" : "DÉBUT " : "FIN ") + "reste " + (e.Distance / Copilote.UA).ToString("0.00") + " UA, approche " + (e.Approche / Copilote.UA).ToString("0.00")
                + " UA/s, régime " + e.EtatDistorsion.ToString("0.00") + ", réglage " + e.Reglage.ToString("0.00") + ", nez " + ((e.CX * e.FX + e.CY * e.FY + e.CZ * e.FZ) / d).ToString("0.000")
                + ", vol " + ((e.CX * e.VX + e.CY * e.VY + e.CZ * e.VZ) / d).ToString("0.000") + ", bip dans " + Copilote.AvantBip(e.Temps).ToString("0.0") + " s, images/s " + (chasse ? ((e.Temps - chasseTemps) * 60 / Math.Max(0.01, reel)).ToString("0") : "?"));
            chasse = oui;
            chasseTemps = e.Temps;
            chasseHeure = DateTime.Now;
        }

        void Journaliser()
        {
            DateTime d = DateTime.Now;
            if (d < prochainControle) return;
            prochainControle = d.AddSeconds(1);
            if (!Rapport.EnPartie()) { enPartie = false; Historique.Partie = ""; return; }
            string partie = GameMain.gameName;
            long tick = GameMain.gameTick;
            Historique.TickActuel = tick;
            if (!enPartie && GameMain.data != null && GameMain.data.gameDesc != null)
                Historique.Cle = GameMain.data.gameDesc.galaxySeed + "-" + GameMain.data.gameDesc.starCount;
            Historique.Partie = partie;
            if (minutes.Value <= 0) return;
            string lignes = null;
            if (!enPartie)
            {
                enPartie = true;
                Historique.Commande("chargement", "versions", Versions());
                dernierTick = tick;
                StringBuilder b = new StringBuilder();
                Historique.Ajouter(b, "reprise", "", "");
                lignes = b.ToString();
            }
            else
            {
                // Minutes 00, 05, 10... ; rien si la partie est en pause depuis le dernier relevé.
                DateTime creneau = d.Date.AddMinutes((int)(d.TimeOfDay.TotalMinutes / minutes.Value) * minutes.Value);
                if ((d - creneau).TotalSeconds > 59 || creneau == dernierCreneau || tick == dernierTick) return;
                dernierCreneau = creneau;
                dernierTick = tick;
                lignes = Rapport.Instantane();
            }
            ThreadPool.QueueUserWorkItem(delegate
            {
                try { Historique.Ecrire(partie, d, tick, lignes); }
                catch (Exception e) { Logger.LogWarning("Journal : " + e.Message); }
            });
        }

        // « Jarvis 1.1.0, Jarvis Cortex 0.2.0, jeu 0.10.35.29659 » : pour qu'une IA sache quels outils existaient à ce moment.
        static string Versions()
        {
            List<string> l = new List<string>();
            foreach (KeyValuePair<string, BepInEx.PluginInfo> p in BepInEx.Bootstrap.Chainloader.PluginInfos)
                if (p.Key.StartsWith("zikfreed.dsp.jarvis")) l.Add(p.Value.Metadata.Name + " " + p.Value.Metadata.Version);
            l.Sort();
            l.Add("jeu " + GameConfig.gameVersion.ToFullString());
            return string.Join(", ", l.ToArray());
        }

        bool chargerAuDemarrage;
        float menuVuDepuis = -1f;

        UnityEngine.UI.Text texteContinuer;
        string texteOrigine;
        const float Rebours = 10f;

        // Reprendre la partie : au menu principal, « Continuer (10) », (9)… puis le même geste que le bouton du jeu.
        // Une touche ou un clic annule. Vrai quand c'est fini (lancé, annulé ou impossible).
        bool Continuer()
        {
            if (Rapport.EnPartie()) return true;
            UIMainMenu menu = UIRoot.instance == null ? null : UIRoot.instance.uiMainMenu;
            System.Reflection.BindingFlags bf = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public;
            System.Reflection.FieldInfo verrou = typeof(UIMainMenu).GetField("locked", bf);
            // Attendre que le décor animé du menu tourne vraiment : cliquer plus tôt fait planter le chargement (vu le 2026-12-05).
            bool decorPret = GameMain.instance != null && GameMain.instance.isMenuDemo && GameMain.isRunning;
            bool pret = menu != null && menu.active && decorPret && !(verrou != null && (bool)verrou.GetValue(menu))
                     && menu.continueButton != null && menu.continueButton.gameObject.activeInHierarchy;
            if (!pret) { RemettreTexte(); menuVuDepuis = -1f; return false; }
            if (menuVuDepuis < 0f)
            {
                menuVuDepuis = UnityEngine.Time.realtimeSinceStartup;
                texteContinuer = menu.continueButton.GetComponentInChildren<UnityEngine.UI.Text>(true);
                texteOrigine = texteContinuer == null ? null : texteContinuer.text;
                return false; // la touche qui a peut-être ouvert le menu ne compte pas
            }
            if (UnityEngine.Input.anyKeyDown)
            {
                RemettreTexte();
                Logger.LogInfo("Reprendre la partie : annulé par le joueur");
                return true;
            }
            float reste = Rebours - (UnityEngine.Time.realtimeSinceStartup - menuVuDepuis);
            if (reste > 0f)
            {
                if (texteContinuer != null && texteOrigine != null) texteContinuer.text = texteOrigine + " (" + UnityEngine.Mathf.CeilToInt(reste) + ")";
                return false;
            }
            RemettreTexte();
            // « Continuer » du jeu ne prend que _lastexit_, écrit seulement quand on QUITTE le jeu normalement : après une
            // sauvegarde manuelle puis une fermeture brutale, il reprend un vieil état (vu par Zikfreed, 10/12). On charge donc
            // la dernière partie chargée ou sauvegardée (01zg), sinon la plus récente, comme le bouton du jeu (UIMainMenu.OnContinueButtonClick) mais avec son nom.
            string recente = DernierePartie.Lire() ?? SauvegardeRecente();
            if (recente != null && recente != GameSave.LastExit)
            {
                GameDesc desc = GameSave.LoadGameDesc(recente);
                if (desc != null)
                {
                    Logger.LogInfo("Reprendre la partie : sauvegarde la plus récente « " + recente + " »");
                    DSPGame.StartGame(recente);
                    DSPGame.WillEnableSandboxTools = desc.isSandboxMode;
                    DSPGame.LoadWithGoalLevel = desc.goalLevel;
                    if (verrou != null) verrou.SetValue(menu, true);
                    DSPGame.RecordPlayVersion();
                    return true;
                }
            }
            System.Reflection.MethodInfo m = typeof(UIMainMenu).GetMethod("OnContinueButtonClick", bf);
            if (m == null) { Logger.LogWarning("Reprendre la partie : bouton introuvable dans cette version du jeu"); return true; }
            Logger.LogInfo("Reprendre la partie : « Continuer » au bout du compte à rebours");
            m.Invoke(menu, null);
            return true;
        }

        // Nom (sans .dsv) de la sauvegarde la plus récente du dossier du jeu, ou null.
        static string SauvegardeRecente()
        {
            try
            {
                string d = GameConfig.gameSaveFolder;
                if (string.IsNullOrEmpty(d) || !System.IO.Directory.Exists(d)) return null;
                System.IO.FileInfo f = new System.IO.DirectoryInfo(d).GetFiles("*.dsv")
                    .Where(x => !x.Name.StartsWith("_autosave_errored")).OrderByDescending(x => x.LastWriteTimeUtc).FirstOrDefault();
                return f == null ? null : System.IO.Path.GetFileNameWithoutExtension(f.Name);
            }
            catch (Exception) { return null; }
        }

        void RemettreTexte()
        {
            if (texteContinuer != null && texteOrigine != null) texteContinuer.text = texteOrigine;
        }

        bool chantierActif = true;

        // Chantier, « exploite la planète », planète, recherches (01q à 01t) : sans IA, donc dans Jarvis. Passent par JarvisApi comme une extension.
        // Commandes de la voix (sans IA) : « exploite la planète » et « bétonne la planète ».
        // Les outils de Claude (/planete, /recherches, /foreuse, /fantome, /fantomes, /beton, /peindre, /fiche, /ui, /plans)
        // sont donnés par Jarvis Cortex (21), qui a le droit d'agir sur Jarvis (InternalsVisibleTo plus haut). Décision de Zikfreed, 8/12.
        static void RoutesDuChantier()
        {
            JarvisApi.AjouterRoute("exploiter", Exploiter.Faire,
                "/exploiter : exploite la planète où est Icarus, en fantômes (géothermie, fondations=1 pour faire ressortir les filons, grandes foreuses, stations, courant). Seulement sur ordre du joueur ; voix=1 = version parlée avec ses « oui »");
            JarvisApi.AjouterRoute("betonner", delegate (Dictionary<string, string> a) { return Exploiter.Betonner(a, false); },
                "/betonner : bétonne toute la planète où l'on est, de la couleur choisie dans l'outil de fondations du mécha (une autre couleur repeint tout, sans coût), avec les fondations du mécha et du sable ; dit le coût puis attend le « oui » ; fin=1 arrête. ÉCRIT dans la partie : seulement sur ordre du joueur");
        }

        // Fil principal du jeu : seul endroit où l'on lit la partie.
        // Paramètres du jeu remis à zéro au lancement (Zikfreed, 10 et 11/12, 3 fois) alors que options.xml était intact.
        // Le jeu (GameOption.LoadGlobal) prend les valeurs par défaut si la lecture du fichier échoue. On note au lancement
        // ce qu'il a fait, et on garde une copie du dernier options.xml bien lu (%APPDATA%\Jarvis DSP\options.xml.bak).
        bool optionsVues;

        void SurveillerOptions()
        {
            string f = GameConfig.gameXMLOptionPath;
            System.Reflection.FieldInfo n = typeof(GameOption).GetField("newlyCreated",
                System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic);
            object v = n == null ? null : (n.IsStatic ? n.GetValue(null) : n.GetValue(DSPGame.globalOption));
            bool defaut = v is bool && (bool)v;
            bool existe = System.IO.File.Exists(f);
            string etat = "Options du jeu : " + (existe ? new System.IO.FileInfo(f).Length + " octets, écrit le " + System.IO.File.GetLastWriteTime(f).ToString("dd/MM HH:mm:ss") : "fichier absent")
                + (defaut ? ", VALEURS PAR DÉFAUT (lecture ratée ?)" : ", lues");
            Logger.LogInfo(etat);
            Historique.Commande("options", "", etat);
            string dossier = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Jarvis DSP");
            System.IO.Directory.CreateDirectory(dossier);
            string copie = System.IO.Path.Combine(dossier, "options.xml.bak");
            if (existe && !defaut) System.IO.File.Copy(f, copie, true);
        }

        void Update()
        {
            if (chargerAuDemarrage)
            {
                try { if (Continuer()) chargerAuDemarrage = false; }
                catch (Exception e) { Logger.LogError("Continuer : " + e); chargerAuDemarrage = false; }
            }
            if (!optionsVues)
            {
                optionsVues = true;
                try { SurveillerOptions(); } catch (Exception e) { Logger.LogError("Options du jeu : " + e); }
            }
            try { Journaliser(); }
            catch (Exception e) { Logger.LogError("Journal : " + e); minutes.Value = 0; }
            try { if (touchesActives) TouchesJarvis.Suivre(); }
            catch (Exception e) { Logger.LogError("Touches : " + e); touchesActives = false; }
            try { if (annoncesActives) LireAnnonces(); }
            catch (Exception e) { Logger.LogError("Annonces : " + e); annoncesActives = false; }
            try
            {
                if (copiloteActif)
                {
                    SuivreVol();
                    int bip = Copilote.Bip(GameMain.gameTick / 60.0);
                    if (bip > 0) TouchesJarvis.Dire(bip == 1 ? "bip" : "coupe");
                }
            }
            catch (Exception e) { Logger.LogError("Copilote : " + e); copiloteActif = false; }
            try { if (assautsActifs) SuivreAssauts(); }
            catch (Exception e) { Logger.LogError("Assauts : " + e); assautsActifs = false; }
            // Chantier (01r) : une partie rechargée pendant une attente voit le chantier annulé (drones rendus) ; stations réglées une fois construites.
            try
            {
                if (chantierActif)
                {
                    string ch = Chantier.Suivre();
                    if (ch != null) Logger.LogInfo(ch);
                }
            }
            catch (Exception e) { Logger.LogError("Chantier : " + e); chantierActif = false; }
            // « Bétonne la planète » (01v) : quelques dalles par image, après le « oui » du joueur.
            try { Exploiter.SuivreSurveillances(); } // tours surveillées (01zc) : annonces 184 à 186
            catch (Exception e) { Logger.LogError("Surveillance : " + e); }
            try { Exploiter.SuivreBeton(); }
            catch (Exception e) { Logger.LogError("Béton : " + e); Exploiter.StopperBeton(); }
            Requete r = null;
            lock (file) if (file.Count > 0) r = file.Dequeue();
            if (r == null) return;
            if (!r.Abandonnee)
            {
                try
                {
                    Stopwatch sw = Stopwatch.StartNew();
                    r.Reponse = Rapport.Repondre(r.Chemin, r.Args);
                    Logger.LogDebug("/" + r.Chemin + " en " + sw.ElapsedMilliseconds + " ms");
                }
                catch (Exception e)
                {
                    r.Reponse = "ERREUR " + e;
                    Logger.LogError(e);
                }
            }
            r.Fini.Set();
        }
    }

    // Tout ce qu'on sait sur un objet (minerai, plaque, cube...)
    class Objet
    {
        public int Id;
        public string Nom;
        public double[] Prod = new double[3];   // par minute, sur 1 / 10 / 60 min
        public double[] Cons = new double[3];
        public double RefProd, RefCons;         // vitesses de référence (machines à 100 %)
        public long Stock, Import, Export;
        public int Total, Marche, Manque, Plein, SansCourant; // machines qui le fabriquent
        public int Attendu;                     // machines bloquées faute de cet objet
        public Dictionary<string, int> AttenduSur = new Dictionary<string, int>();
        public Dictionary<string, int> PleinSur = new Dictionary<string, int>();
        public Dictionary<int, int> ManqueDe = new Dictionary<int, int>();
    }

    static partial class Rapport
    {
        static readonly int[] Durees = { 1, 10, 60 };

        public static bool EnPartie()
        {
            return GameMain.instance != null && GameMain.data != null && GameMain.isRunning && !GameMain.instance.isMenuDemo;
        }

        public static string Repondre(string chemin, Dictionary<string, string> a)
        {
            if (chemin == "" || chemin == "aide") return Aide();
            Func<Dictionary<string, string>, string> auMenu;
            // Cortex : aussi au menu principal (fiche technique ; erreurs et voix ne lisent que des fichiers ; guide et branche : l'IA se branche dès le menu).
            if ((chemin == "fiche" || chemin == "erreurs" || chemin == "voix" || chemin == "guide" || chemin == "branche") && JarvisApi.routes.TryGetValue(chemin, out auMenu)) return auMenu(a);
            if (!EnPartie())
                return T("Aucune partie en cours (menu principal ou chargement).");
            string planete = Arg(a, "planete", "");
            switch (chemin)
            {
                case "resume": return Resume();
                case "production": return Production(Analyser(planete), Arg(a, "duree", "10"), Arg(a, "tri", "deficit"), Entier(a, "max", 25));
                case "goulots": return Goulots(Analyser(planete), Entier(a, "max", 20));
                case "objet": return DetailObjet(Arg(a, "nom", ""));
                case "energie": return Energie(planete, true);
                case "stations": return Stations(Arg(a, "objet", ""), planete, Entier(a, "max", 30));
                case "menace": return Menace(true);
                case "recherche": return Recherche();
                case "minerais": return Minerais(planete, Entier(a, "max", 25));
                case "filon": return Filon(Entier(a, "max", 2));
                case "noms": return "NOMS\n" + string.Join("\n", LDB.items.dataArray.Select(p => NomObjet(p.ID)).Distinct().ToArray());
                case "sphere": return Sphere();
                case "itineraire": return Itineraire(a);
                case "lieux": return ListeLieux();
                case "balises": return ListeBalises(a);
                case "combat": return Combat(a);
                case "annuler": return Annuler();
                case "ressource": return ChercherRessource(Arg(a, "nom", ""));
                case "prevu": return PrevuReel();
                case "ou": return Ou(a);
                case "oui": return Repondre(true);
                case "non": return Repondre(false);
                case "mesplanetes": return MesPlanetes(Arg(a, "base", "") != "");
                case "graines": return RapportGraines(Arg(a, "cap", "") != "");
                case "defense": return Defense();
                case "purge": return Purge(Arg(a, "depart", ""), Arg(a, "fin", "") != "");
                case "reboucher": return Reboucher();
                case "touches": return Touches();
                case "touche": return Touche(Entier(a, "id", 0));
                default:
                    Func<Dictionary<string, string>, string> extension;
                    if (JarvisApi.routes.TryGetValue(chemin, out extension)) return extension(a);
                    return "Commande inconnue.\n" + Aide();
            }
        }

        static string Aide()
        {
            BepInPlugin info = (BepInPlugin)Attribute.GetCustomAttribute(typeof(JarvisPlugin), typeof(BepInPlugin));
            return info.Name + " " + info.Version + " (lecture seule, sauf /itineraire, /combat, /annuler, et /reboucher, /exploiter, /betonner puis /oui)\n"
                 + "/resume : vue d'ensemble (commencer par là)\n"
                 + "/goulots?planete=&max= : ce qui bloque les machines, avec la cause\n"
                 + "/production?duree=1|10|60&tri=deficit|volume|nom&planete=&max=\n"
                 + "/objet?nom= : un objet, planète par planète\n"
                 + "/energie?planete=\n"
                 + "/stations?objet=&planete=&max=\n"
                 + "/minerais?planete=&max= : filons exploités et durée restante\n"
                 + "/filon?max= : les filons les plus proches d'Icarus, avec durée restante\n"
                 + "/evolution?heures=2&quoi=menace|energie|production|goulots|filons&objet=&max= : ce qui a changé (journal local)\n"
                 + "/annonces?depuis=N : annonces du jeu (pour la voix)\n"
                 + "/ressource?nom=OBJET : planète la plus proche qui en a   /prevu : prévu contre réel\n"
                 + "/ou?produit=OBJET ou ?trouve=OBJET   /mesplanetes (?base=1)   /graines (?cap=1 : pose le repère)   /oui et /non : réponse du joueur à la dernière question\n"
                 + "/itineraire?vers=NOM ou ?annule=1 : pose ou retire le repère ; sans argument : distance et temps restant\n"
                 + "    aussi ?menace=8 (base #8) ou ?menace=pire, ?ruche=proche|alpha..., ?devant=1, ?balise=NOM ou proche\n"
                 + "/balises : balises holographiques (?ou=NOM|proche|visee : distance et côté)\n"
                 + "/combat?ordre=mode|quitter|lancer (&unites=toutes|moitie|spatiale|deux|A)|rappeler|rentrer|evasion|attaquer (&cible=graine|relais|bases|noyau|usines|tourelles|recepteurs|boucliers|ponts|flotte, &ruche=alpha) ; lecture seule : etat|rapport|pertes|reserves|scan (&ruche=alpha ou &lieu=sol)   /annuler : défait le dernier ordre\n"
                 + "/defense : tourelles, bouclier et bases de la planète où l'on est\n"
                 + "/purge : nettoyer le système où l'on est (&depart=ruche|planetes, &fin=1). Propose la cible suivante quand une tombe\n"
                 + "/touches : toutes les touches du joueur   /touche?id=\n"
                 + "/reboucher : compte les trous des bases rasées de la planète où l'on est et demande ; /oui = les comble (ÉCRIT dans la partie, fondations et sable du joueur)\n"
                 + "/lieux : planètes et étoiles (* = connues)\n"
                 + "/recherche   /menace   /sphere\n"
                 + JarvisApi.AideExtensions();
        }

        // ---------- Outils ----------
        static string Arg(Dictionary<string, string> a, string k, string def) { string v; return a.TryGetValue(k, out v) ? v : def; }
        static int Entier(Dictionary<string, string> a, string k, int def) { int v; return int.TryParse(Arg(a, k, ""), out v) && v > 0 ? v : def; }

        static string NomObjet(int id)
        {
            ItemProto p = LDB.items.Select(id);
            if (p == null) return "#" + id;
            // Certaines traductions donnent le même nom à deux objets (« Pierre » en français).
            if (doublons == null)
                doublons = new HashSet<string>(LDB.items.dataArray.GroupBy(x => x.name).Where(g => g.Count() > 1).Select(g => g.Key));
            if (!doublons.Contains(p.name)) return p.name;
            return p.name + (p.recipes == null || p.recipes.Count == 0 ? " (brut)" : " (transformé)");
        }
        static HashSet<string> doublons;
        internal static string NomObjetPublic(int id) { return NomObjet(id); }
        internal static IEnumerable<PlanetFactory> UsinesPubliques() { return Usines(""); }
        static string NomPlanete(PlanetFactory f) { return f.planet.displayName; }

        static IEnumerable<PlanetFactory> Usines(string planete)
        {
            GameData d = GameMain.data;
            for (int i = 0; i < d.factoryCount; i++)
            {
                PlanetFactory f = d.factories[i];
                if (f != null && f.planet != null && Contient(NomPlanete(f), planete)) yield return f;
            }
        }

        // ---------- Analyse centrale ----------
        static Dictionary<int, Objet> Analyser(string planete)
        {
            return Analyser(Usines(planete).ToList(), true);
        }

        static Dictionary<int, Objet> Analyser(List<PlanetFactory> usines, bool recalculer)
        {
            Dictionary<int, Objet> o = new Dictionary<int, Objet>();
            ProductionStatistics ps = GameMain.statistics.production;
            if (recalculer)
            {
                // Même calcul que le bouton « vitesse de référence » du jeu.
                foreach (PlanetFactory f in usines) ps.extraInfoCalculator.AddFactory(f.index);
                ps.extraInfoCalculator.CalculateImmediately();
            }
            foreach (PlanetFactory f in usines)
            {
                FactoryProductionStat s = ps.factoryStatPool[f.index];
                if (s == null) continue;
                for (int i = 1; i < s.productCursor; i++)
                {
                    ProductStat p = s.productPool[i];
                    if (p == null || p.itemId <= 0) continue;
                    Objet x = Obtenir(o, p.itemId);
                    for (int k = 0; k < 3; k++)
                    {
                        x.Prod[k] += (double)p.total[k + 1] / Durees[k];
                        x.Cons[k] += (double)p.total[k + 8] / Durees[k];
                    }
                    x.RefProd += p.refProductSpeed;
                    x.RefCons += p.refConsumeSpeed;
                    x.Stock += p.storageCount;
                    x.Import += p.importStorageCount;
                    x.Export += p.exportStorageCount;
                }
                Machines(f, o);
            }
            return o;
        }

        static string planeteLue = "";
        static void Plus(Dictionary<string, int> d, string k) { int v; d.TryGetValue(k, out v); d[k] = v + 1; }
        static string Pire(Dictionary<string, int> d) { return d.Count == 0 ? "" : d.OrderByDescending(x => x.Value).First().Key; }
        static void Attendre(Objet x) { x.Attendu++; Plus(x.AttenduSur, planeteLue); }

        static Objet Obtenir(Dictionary<int, Objet> o, int id)
        {
            Objet x;
            if (!o.TryGetValue(id, out x))
            {
                x = new Objet();
                x.Id = id;
                x.Nom = NomObjet(id);
                o[id] = x;
            }
            return x;
        }

        static bool Alimente(PowerSystem p, int pcId)
        {
            if (pcId <= 0) return false;
            int n = p.consumerPool[pcId].networkId;
            return n > 0 && p.networkServes[n] >= 0.1f;
        }

        // État : 0 marche, 1 manque, 2 plein, 3 sans courant
        static void Compter(Dictionary<int, Objet> o, RecipeExecuteData r, int[] served, int etat)
        {
            if (etat == 1)
                for (int i = 0; i < r.requires.Length; i++)
                    if (served[i] < r.requireCounts[i])
                    {
                        Attendre(Obtenir(o, r.requires[i]));
                        for (int j = 0; j < r.products.Length; j++)
                        {
                            Dictionary<int, int> m = Obtenir(o, r.products[j]).ManqueDe;
                            int v;
                            m.TryGetValue(r.requires[i], out v);
                            m[r.requires[i]] = v + 1;
                        }
                    }
            for (int j = 0; j < r.products.Length; j++) Producteur(Obtenir(o, r.products[j]), etat);
        }

        static void Producteur(Objet x, int etat)
        {
            x.Total++;
            if (etat == 0) x.Marche++;
            else if (etat == 1) x.Manque++;
            else if (etat == 2) { x.Plein++; Plus(x.PleinSur, planeteLue); }
            else x.SansCourant++;
        }

        static void Machines(PlanetFactory f, Dictionary<int, Objet> o)
        {
            planeteLue = NomPlanete(f);
            FactorySystem fs = f.factorySystem;
            PowerSystem pw = f.powerSystem;
            for (int i = 1; i < fs.assemblerCursor; i++)
            {
                AssemblerComponent m = fs.assemblerPool[i];
                if (m.id != i || m.recipeId <= 0 || m.recipeExecuteData == null) continue;
                int e = !Alimente(pw, m.pcId) ? 3 : m.replicating ? 0 : m.time >= m.recipeExecuteData.timeSpend ? 2 : 1;
                Compter(o, m.recipeExecuteData, m.served, e);
            }
            for (int i = 1; i < fs.minerCursor; i++)
            {
                MinerComponent m = fs.minerPool[i];
                if (m.id != i || m.productId <= 0) continue;
                if (m.type == EMinerType.Vein && m.veinCount == 0) continue;
                int e = !Alimente(pw, m.pcId) ? 3 : m.productCount >= 50 || m.workstate == EWorkState.Full ? 2 : 0;
                Producteur(Obtenir(o, m.productId), e);
            }
            TechProto tech = GameMain.history.currentTech > 0 ? LDB.techs.Select(GameMain.history.currentTech) : null;
            for (int i = 1; i < fs.labCursor; i++)
            {
                LabComponent m = fs.labPool[i];
                if (m.id != i) continue;
                if (m.researchMode)
                {
                    if (tech == null || !tech.IsLabTech || m.matrixServed == null) continue;
                    for (int k = 0; k < tech.Items.Length; k++)
                    {
                        int n = tech.Items[k] - 6001;
                        if (n >= 0 && n < m.matrixServed.Length && m.matrixServed[n] < tech.ItemPoints[k]) Attendre(Obtenir(o, tech.Items[k]));
                    }
                }
                else if (m.recipeId > 0 && m.recipeExecuteData != null)
                {
                    int e = !Alimente(pw, m.pcId) ? 3 : m.replicating ? 0 : m.time >= m.recipeExecuteData.timeSpend ? 2 : 1;
                    Compter(o, m.recipeExecuteData, m.served, e);
                }
            }
        }

        // L'objet en amont responsable du manque, ou 0 si le problème est ici.
        static int Amont(Objet x)
        {
            if (x.Total == 0 || x.SansCourant * 2 >= x.Total || x.Manque * 10 < x.Total * 4 || x.ManqueDe.Count == 0) return 0;
            return x.ManqueDe.OrderByDescending(p => p.Value).First().Key;
        }
        static Objet Racine(Objet x, Dictionary<int, Objet> o)
        {
            HashSet<int> vus = new HashSet<int>();
            while (vus.Add(x.Id))
            {
                int a = Amont(x);
                if (a == 0 || !o.ContainsKey(a)) break;
                x = o[a];
            }
            return x;
        }
        static string Trajet(Objet x)
        {
            string de = Pire(x.PleinSur), vers = Pire(x.AttenduSur);
            if (de == "" || vers == "") return "";
            return de == vers ? T(" (sur {0})", de) : T(" (disponible sur {0}, attendu sur {1})", de, vers);
        }

        // Pourquoi cet objet manque-t-il ?
        static string Cause(Objet x, Dictionary<int, Objet> o)
        {
            if (x.Total == 0)
                return x.Prod[1] > 0 ? T("produit hors machines classiques (collecteur, fractionneur, récepteur...)")
                     : x.Stock > 0 ? T("aucun producteur ici, stock {0} : voir le transport", N(x.Stock)) : T("AUCUNE production");
            if (x.SansCourant * 2 >= x.Total) return T("producteurs SANS COURANT ({0}/{1})", x.SansCourant, x.Total);
            if (x.Manque * 10 >= x.Total * 4 && x.ManqueDe.Count > 0)
            {
                KeyValuePair<int, int> pire = x.ManqueDe.OrderByDescending(p => p.Value).First();
                return T("en amont, manque de {0} ({1}/{2} producteurs à l'arrêt)", NomObjet(pire.Key), pire.Value, x.Total);
            }
            if (x.Plein * 2 >= x.Total) return T("produit mais pas acheminé ({0}/{1} producteurs pleins) : transport", x.Plein, x.Total) + Trajet(x);
            if (x.RefCons > x.RefProd * 1.02) return T("capacité insuffisante : {0}/min possible pour {1}/min demandés", N(x.RefProd), N(x.RefCons));
            return T("capacité suffisante, répartition ou transport à vérifier ({0}/{1} en marche)", x.Marche, x.Total);
        }

        static string Goulots(Dictionary<int, Objet> o, int max)
        {
            StringBuilder b = new StringBuilder("GOULOTS (instantané ; nb = machines bloquées faute de l'objet)\n");
            // Regroupé par cause première : Prisme <- Verre <- Pierre ne fait qu'une ligne.
            List<IGrouping<Objet, Objet>> l = o.Values.Where(x => x.Attendu > 0).GroupBy(x => Racine(x, o)).OrderByDescending(g => g.Sum(x => x.Attendu)).ToList();
            if (l.Count == 0) b.Append(T("aucun")).Append('\n');
            foreach (IGrouping<Objet, Objet> g in l.Take(max))
            {
                Objet x = g.Key;
                b.Append("- ").Append(x.Nom).Append(" : ").Append(x.Attendu).Append(" -> ").Append(Cause(x, o));
                List<Objet> suite = g.Where(y => y != x).OrderByDescending(y => y.Attendu).ToList();
                if (suite.Count > 0) b.Append(T(". Bloque aussi : ")).Append(string.Join(", ", suite.Take(5).Select(y => y.Nom + " " + y.Attendu).ToArray()));
                b.Append('\n');
            }
            if (l.Count > max) b.Append(T("(+{0} autres)", l.Count - max)).Append('\n');
            return b.ToString();
        }

        static string Production(Dictionary<int, Objet> o, string duree, string tri, int max)
        {
            int k = duree == "1" ? 0 : duree == "60" ? 2 : 1;
            IEnumerable<Objet> l = o.Values.Where(x => x.Prod[k] > 0 || x.Cons[k] > 0 || x.RefProd > 0 || x.RefCons > 0);
            if (tri == "volume") l = l.OrderByDescending(x => x.Prod[k] + x.Cons[k]);
            else if (tri == "nom") l = l.OrderBy(x => x.Nom);
            else l = l.Where(x => x.Cons[k] > x.Prod[k] * 1.02).OrderBy(x => x.Stock / (x.Cons[k] - x.Prod[k])); // stock vide le plus tôt d'abord
            List<Objet> t = l.ToList();
            StringBuilder b = new StringBuilder("PRODUCTION /min sur " + Durees[k] + " min, tri " + tri + "\nobjet | prod | conso | réf prod | réf conso | stock | stock vide dans\n");
            foreach (Objet x in t.Take(max))
                b.Append(x.Nom).Append(" | ").Append(N(x.Prod[k])).Append(" | ").Append(N(x.Cons[k])).Append(" | ")
                 .Append(N(x.RefProd)).Append(" | ").Append(N(x.RefCons)).Append(" | ").Append(N(x.Stock)).Append(" | ")
                 .Append(x.Cons[k] > x.Prod[k] * 1.02 ? Duree(x.Stock / (x.Cons[k] - x.Prod[k])) : "-").Append('\n');
            if (t.Count > max) b.Append("(+").Append(t.Count - max).Append(" autres)\n");
            return b.ToString();
        }

        static string DetailObjet(string nom)
        {
            if (nom == "") return T("Préciser ?nom=");
            List<ItemProto> l = LDB.items.dataArray.Where(p => Contient(NomObjet(p.ID), nom)).ToList();
            List<ItemProto> exact = l.Where(p => Simple(NomObjet(p.ID)) == Simple(nom)).ToList();
            if (exact.Count == 0) exact = l.Where(p => Simple(p.name) == Simple(nom)).ToList();
            if (exact.Count > 0) l = exact;
            if (l.Count == 0) return T("Objet introuvable : {0}", nom);
            if (l.Count > 1) return T("Plusieurs objets : {0}", string.Join(", ", l.Take(30).Select(p => NomObjet(p.ID)).ToArray()));
            int id = l[0].ID;
            Dictionary<int, Objet> tout = Analyser("");
            if (!tout.ContainsKey(id)) return T("{0} : ni produit ni consommé pour l'instant.", l[0].name);
            Objet g = tout[id];
            StringBuilder b = new StringBuilder(g.Nom.ToUpper(Affichage) + "\n");
            b.Append(T("Total : {0}", Ligne(g))).Append('\n');
            b.Append(T("Attendu par {0} machines. Cause : {1}", g.Attendu, Cause(g, tout))).Append('\n');
            foreach (PlanetFactory f in Usines(""))
            {
                Dictionary<int, Objet> local = Analyser(new List<PlanetFactory> { f }, false);
                Objet x;
                if (local.TryGetValue(id, out x) && (x.Prod[1] > 0 || x.Cons[1] > 0 || x.Total > 0 || x.Stock > 0 || x.Attendu > 0))
                    b.Append("- ").Append(NomPlanete(f)).Append(" : ").Append(Ligne(x)).Append('\n');
            }
            return b.Append(Stations(g.Nom, "", 15)).ToString();
        }

        static string Ligne(Objet x)
        {
            return T("prod {0}/min (réf {1}), conso {2}/min (réf {3}), stock {4}", N(x.Prod[1]), N(x.RefProd), N(x.Cons[1]), N(x.RefCons), N(x.Stock))
                 + T(", producteurs {0}/{1} en marche", x.Marche, x.Total)
                 + (x.Manque > 0 ? T(", {0} en manque", x.Manque) : "") + (x.Plein > 0 ? T(", {0} pleins", x.Plein) : "")
                 + (x.SansCourant > 0 ? T(", {0} sans courant", x.SansCourant) : "");
        }

        // ---------- Énergie ----------
        static string Energie(string planete, bool detail)
        {
            StringBuilder b = new StringBuilder("ÉNERGIE (demande / capacité, satisfaction la plus basse)\n");
            int ok = 0;
            List<string> faibles = new List<string>(), vides = new List<string>();
            foreach (PlanetFactory f in Usines(planete))
            {
                PowerSystem p = f.powerSystem;
                double cap = 0, dem = 0, stock = 0;
                double pire = 1;
                int mauvais = 0, reseaux = 0;
                for (int i = 1; i < p.netCursor; i++)
                {
                    PowerNetwork n = p.netPool[i];
                    if (n == null || n.id != i) continue;
                    cap += (n.energyCapacity + n.energyExchangedOutputTotal) * 60.0; // les échangeurs d'énergie comptent aussi
                    dem += n.energyRequired * 60.0;
                    stock += n.energyStored;
                    if (n.energyRequired > 0)
                    {
                        pire = Math.Min(pire, p.networkServes[i]);
                        reseaux++;
                        if (p.networkServes[i] < 0.995f) mauvais++;
                    }
                }
                Dictionary<int, double[]> gens = new Dictionary<int, double[]>();
                int panne = 0;
                for (int i = 1; i < p.genCursor; i++)
                {
                    PowerGeneratorComponent g = p.genPool[i];
                    if (g.id != i) continue;
                    bool vide = g.fuelMask > 0 && g.fuelEnergy <= 0 && g.fuelCount <= 0;
                    if (vide) panne++;
                    int proto = f.entityPool[g.entityId].protoId;
                    double[] t;
                    if (!gens.TryGetValue(proto, out t)) gens[proto] = t = new double[3];
                    t[0]++;
                    t[1] += g.generateCurrentTick * 60.0;
                    if (vide) t[2]++;
                }
                if (mauvais > 0) faibles.Add(NomPlanete(f) + (reseaux > 1 ? (mauvais > 1 ? T(", {0} réseaux sur {1}", mauvais, reseaux) : T(", {0} réseau sur {1}", mauvais, reseaux)) : T(", à {0}", Pct(pire))));
                if (panne > 0) vides.Add(NomPlanete(f));
                bool souci = mauvais > 0 || panne > 0 || (cap > 0 && dem > cap * 0.9);
                if (!detail && !souci) { ok++; continue; }
                if (cap <= 0 && dem <= 0) continue;
                b.Append("- ").Append(NomPlanete(f)).Append(" : ").Append(W(dem)).Append(" / ").Append(W(cap)).Append(T(", satisfaction {0}", Pct(pire)));
                if (mauvais > 0) b.Append(T(", {0} réseau(x) en déficit", mauvais));
                if (panne > 0) b.Append(T(", {0} générateur(s) sans combustible", panne));
                if (detail && stock > 0) b.Append(T(", accumulé {0}J", N(stock)));
                b.Append('\n');
                if (detail)
                    foreach (KeyValuePair<int, double[]> g in gens.OrderByDescending(x => x.Value[1]))
                        b.Append("    ").Append(N(g.Value[0])).Append("x ").Append(NomObjet(g.Key)).Append(" : ").Append(W(g.Value[1]))
                         .Append(g.Value[2] > 0 ? T(" ({0} sans combustible)", g.Value[2]) : "").Append('\n');
            }
            if (!detail && ok > 0) b.Append(T("{0} planète(s) sans souci", ok)).Append('\n');
            if (!detail) return b.ToString();
            // Première ligne : celle que la voix lit.
            string s = faibles.Count == 0 ? T("Assez de courant partout") : T("Manque de courant : {0}", string.Join(". ", faibles.Take(3).ToArray())) + (faibles.Count > 3 ? T(". Et {0} autres planètes", faibles.Count - 3) : "");
            if (vides.Count > 0) s += T(". Générateurs sans combustible : {0}", string.Join(", ", vides.Take(3).ToArray())) + (vides.Count > 3 ? T(" et {0} autres", vides.Count - 3) : "");
            return b.ToString().Insert(b.ToString().IndexOf('\n') + 1, s + "\n");
        }

        // ---------- Stations ----------
        static string Stations(string objet, string planete, int max)
        {
            StringBuilder b = new StringBuilder();
            if (objet == "")
            {
                // Par objet : stock, emplacements en demande (dont presque vides), en offre (dont presque vides)
                Dictionary<int, long[]> d = new Dictionary<int, long[]>();
                foreach (PlanetFactory f in Usines(planete))
                    foreach (StationComponent s in StationsDe(f))
                        foreach (StationStore e in s.storage)
                        {
                            if (e.itemId <= 0) continue;
                            long[] t;
                            if (!d.TryGetValue(e.itemId, out t)) d[e.itemId] = t = new long[6];
                            bool vide = e.count < e.max * 0.1;
                            t[0] += e.count;
                            t[1] += e.max;
                            if (Veut(s, e, ELogisticStorage.Demand)) { t[2]++; if (vide) t[3]++; }
                            if (Veut(s, e, ELogisticStorage.Supply)) { t[4]++; if (vide) t[5]++; }
                        }
                b.Append("STATIONS par objet (les plus en manque d'abord)\nobjet | stock/max | demandes (dont <10%) | offres (dont <10%)\n");
                List<KeyValuePair<int, long[]>> l = d.OrderByDescending(x => x.Value[3]).ThenBy(x => (double)x.Value[0] / Math.Max(1, x.Value[1])).ToList();
                foreach (KeyValuePair<int, long[]> x in l.Take(max))
                    b.Append(NomObjet(x.Key)).Append(" | ").Append(N(x.Value[0])).Append('/').Append(N(x.Value[1])).Append(" | ")
                     .Append(x.Value[2]).Append(" (").Append(x.Value[3]).Append(") | ").Append(x.Value[4]).Append(" (").Append(x.Value[5]).Append(")\n");
                if (l.Count > max) b.Append("(+").Append(l.Count - max).Append(" autres)\n");
                return b.Append(AlertesStations(planete)).ToString();
            }
            b.Append("STATIONS contenant « ").Append(objet).Append(" »\n");
            List<KeyValuePair<double, string>> lignes = new List<KeyValuePair<double, string>>();
            bool exact = LDB.items.dataArray.Any(p => Simple(NomObjet(p.ID)) == Simple(objet));
            foreach (PlanetFactory f in Usines(planete))
                foreach (StationComponent s in StationsDe(f))
                    foreach (StationStore e in s.storage)
                    {
                        if (e.itemId <= 0) continue;
                        string n = NomObjet(e.itemId);
                        if (exact ? Simple(n) != Simple(objet) : !Contient(n, objet)) continue;
                        lignes.Add(new KeyValuePair<double, string>((double)e.count / Math.Max(1, e.max),
                            "- " + NomPlanete(f) + " station " + s.id + " : " + (exact ? "" : n + " ") + N(e.count) + "/" + N(e.max)
                            + ", local " + Role(e.localLogic) + (s.isStellar ? ", distant " + Role(e.remoteLogic) : "")));
                    }
            foreach (KeyValuePair<double, string> x in lignes.OrderBy(x => x.Key).Take(max)) b.Append(x.Value).Append('\n');
            if (lignes.Count > max) b.Append("(+").Append(lignes.Count - max).Append(" autres)\n");
            return b.ToString();
        }

        static IEnumerable<StationComponent> StationsDe(PlanetFactory f)
        {
            PlanetTransport t = f.transport;
            for (int i = 1; i < t.stationCursor; i++)
            {
                StationComponent s = t.stationPool[i];
                if (s != null && s.id == i && s.storage != null) yield return s;
            }
        }
        static bool Veut(StationComponent s, StationStore e, ELogisticStorage r) { return e.localLogic == r || (s.isStellar && e.remoteLogic == r); }
        static string Role(ELogisticStorage r) { return r == ELogisticStorage.Supply ? "offre" : r == ELogisticStorage.Demand ? "demande" : "stockage"; }

        static string AlertesStations(string planete)
        {
            int sansVaisseau = 0, sansDrone = 0, sansDistorsion = 0, faibles = 0, total = 0;
            foreach (PlanetFactory f in Usines(planete))
                foreach (StationComponent s in StationsDe(f))
                {
                    if (s.isCollector) continue;
                    total++;
                    if (s.energyMax > 0 && s.energy < s.energyMax * 0.1) faibles++;
                    if (s.isVeinCollector) continue;
                    if (s.idleDroneCount + s.workDroneCount == 0) sansDrone++;
                    if (!s.isStellar) continue;
                    if (s.idleShipCount + s.workShipCount == 0) sansVaisseau++;
                    else if (GameMain.history.logisticShipWarpDrive && s.warperCount == 0) sansDistorsion++;
                }
            return T("Stations : {0} ; batterie <10% : {1} ; interstellaires sans vaisseau : {2} ; avec vaisseaux mais sans propulseur de distorsion : {3} ; sans drone : {4}", total, faibles, sansVaisseau, sansDistorsion, sansDrone) + "\n";
        }

        // ---------- Nuée des ombres ----------
        static string Menace(bool detail)
        {
            SpaceSector sec = GameMain.data.spaceSector;
            StringBuilder b = new StringBuilder("NUÉE DES OMBRES\n");
            if (sec == null || !sec.isCombatMode) return b.Append(T("mode pacifique")).Append('\n').ToString();
            if (GameMain.history.combatSettings.isEnemyPassive) b.Append(T("ennemi passif")).Append('\n');
            if (GameMain.history.dfTruceTimer > 0) b.Append(T("trêve : encore {0}", Duree(GameMain.history.dfTruceTimer / 3600.0))).Append('\n');
            HashSet<int> mesEtoiles = new HashSet<int>(Usines("").Select(f => f.planet.star.index));
            int calmes = 0, ailleurs = 0;
            for (int i = 0; i < sec.dfHives.Length; i++)
                for (EnemyDFHiveSystem h = sec.dfHives[i]; h != null; h = h.nextSibling)
                {
                    if (!h.isAlive) continue;
                    double r = (double)h.evolve.threat / Math.Max(1, h.evolve.maxThreat);
                    bool attaque = h.hasAssaultingUnit || h.hasIncomingAssaultingUnit;
                    if (!mesEtoiles.Contains(i) && r < 0.01 && !attaque) { ailleurs++; continue; }
                    if (!detail && r < 0.5 && !attaque) { calmes++; continue; }
                    b.Append("- ").Append(T("Ruche {0} ({1}) : niveau {2}, menace {3}, vagues {4}, unités {5}", Lettres[h.hiveOrbitIndex % Lettres.Length], h.starData.displayName, h.evolve.level, Pct(r), h.evolve.waves, h.totalUnitCount))
                     .Append(attaque ? T(", ATTAQUE EN COURS") : "").Append('\n');
                }
            foreach (PlanetFactory f in Usines(""))
            {
                ObjectPool<DFGBaseComponent> bases = f.enemySystem.bases;
                for (int i = 1; i < bases.cursor; i++)
                {
                    DFGBaseComponent x = bases.buffer[i];
                    if (x == null || x.id != i) continue;
                    if (BaseRasee(f, x))
                    {
                        if (detail) b.Append("- ").Append(T("Base au sol numéro {0} sur {1} : rasée, trou ouvert", x.id, NomPlanete(f))).Append('\n');
                        continue;
                    }
                    double r = (double)x.evolve.threat / Math.Max(1, x.evolve.maxThreat);
                    bool attaque = x.hasAssaultingUnit || x.hasIncomingAssaultingUnit;
                    if (!detail && r < 0.5 && !attaque) { calmes++; continue; }
                    b.Append("- ").Append(T("Base au sol numéro {0} sur {1} : niveau {2}, menace {3}, vagues {4}, unités {5}", x.id, NomPlanete(f), x.evolve.level, Pct(r), x.evolve.waves, x.totalUnitCount))
                     .Append(attaque ? T(", ATTAQUE EN COURS") : "").Append('\n');
                }
                int tourelles = 0, vides = 0;
                DataPool<TurretComponent> tp = f.defenseSystem.turrets;
                for (int i = 1; i < tp.cursor; i++)
                {
                    if (tp.buffer[i].id != i) continue;
                    tourelles++;
                    if (tp.buffer[i].type != ETurretType.Laser && tp.buffer[i].itemCount <= 0 && tp.buffer[i].bulletCount <= 0) vides++;
                }
                if (vides > 0 || (detail && tourelles > 0))
                    b.Append("- ").Append(T("Défense {0} : {1} tourelles, {2} sans munitions", NomPlanete(f), tourelles, vides)).Append('\n');
            }
            if (calmes > 0) b.Append(T("{0} ruche(s)/base(s) proches sous 50% de menace", calmes)).Append('\n');
            if (ailleurs > 0) b.Append(T("{0} ruche(s) sans menace dans d'autres systèmes", ailleurs)).Append('\n');
            return b.ToString();
        }

        // ---------- Recherche ----------
        static string Recherche()
        {
            GameHistoryData h = GameMain.history;
            StringBuilder b = new StringBuilder("RECHERCHE\n");
            if (h.currentTech <= 0) return b.Append(T("AUCUNE recherche en cours")).Append('\n').ToString();
            GameStatData st = GameMain.statistics;
            int n = Math.Max(1, st.techHashedRecorded);
            double parMin = 0;
            for (int i = 0; i < n && i < st.techHashedHistory.Length; i++) parMin += st.techHashedHistory[i];
            parMin = parMin / n * 3600;
            TechState s = h.TechState(h.currentTech);
            TechProto t = LDB.techs.Select(h.currentTech);
            b.Append(t.name).Append(s.maxLevel > 1 ? T(" niv. {0}", s.curLevel) : "").Append(" : ").Append(Pct((double)s.hashUploaded / Math.Max(1, s.hashNeeded)))
             .Append(", ").Append(N(parMin)).Append(" hash/min");
            if (parMin > 0) b.Append(T(", reste {0}", Duree((s.hashNeeded - s.hashUploaded) / parMin)));
            else b.Append(T(", À L'ARRÊT"));
            b.Append('\n').Append(T("Cubes : {0}", string.Join(", ", t.Items.Select(i => NomObjet(i)).ToArray()))).Append('\n');
            List<string> suite = new List<string>();
            for (int i = 1; i < h.techQueue.Length && h.techQueue[i] > 0; i++) suite.Add(LDB.techs.Select(h.techQueue[i]).name);
            b.Append(T("File : {0}", suite.Count == 0 ? T("vide") : string.Join(", ", suite.ToArray()))).Append('\n');
            return b.ToString();
        }

        // ---------- Minerais ----------
        static string Minerais(string planete, int max)
        {
            List<KeyValuePair<double, string>> l = new List<KeyValuePair<double, string>>();
            foreach (PlanetFactory f in Usines(planete))
            {
                Dictionary<int, double> reste = new Dictionary<int, double>();
                for (int i = 1; i < f.veinCursor; i++)
                {
                    VeinData v = f.veinPool[i];
                    if (v.id != i || v.minerCount <= 0 || v.type == EVeinType.Oil) continue;
                    double q;
                    reste.TryGetValue(v.productId, out q);
                    reste[v.productId] = q + v.amount;
                }
                FactoryProductionStat s = GameMain.statistics.production.factoryStatPool[f.index];
                foreach (KeyValuePair<int, double> r in reste)
                {
                    int k = s.productIndices[r.Key];
                    double prod = k > 0 ? s.productPool[k].total[2] / 10.0 : 0;
                    double use = prod * GameMain.history.miningCostRate;
                    double min = use > 0 ? r.Value / use : double.MaxValue;
                    l.Add(new KeyValuePair<double, string>(min, "- " + T("{0} sur {1} : {2} restants, {3}/min", NomObjet(r.Key), NomPlanete(f), N(r.Value), N(prod))
                        + (use > 0 ? T(", épuisé dans {0}", Duree(min)) : T(", pas d'extraction"))));
                }
            }
            StringBuilder b = new StringBuilder("FILONS EXPLOITÉS (les plus proches de l'épuisement d'abord)\n");
            foreach (KeyValuePair<double, string> x in l.OrderBy(x => x.Key).Take(max)) b.Append(x.Value).Append('\n');
            if (l.Count > max) b.Append(T("(+{0} autres)", l.Count - max)).Append('\n');
            return b.ToString();
        }

        // ---------- Filon devant le joueur ----------
        class Gisement
        {
            public int Groupe, Produit, Filons, Exploites, Foreuses, Arretees;
            public EVeinType Type;
            public double Distance = double.MaxValue, Reste, ResteExploite, Debit, DebitMax;
        }

        static string Filon(int max)
        {
            PlanetData pl = GameMain.localPlanet;
            if (pl == null || pl.factory == null || GameMain.mainPlayer == null) return T("Icarus n'est pas sur une planète exploitée.");
            PlanetFactory f = pl.factory;
            UnityEngine.Vector3 moi = GameMain.mainPlayer.position;
            Dictionary<int, Gisement> d = new Dictionary<int, Gisement>();
            for (int i = 1; i < f.veinCursor; i++)
            {
                VeinData v = f.veinPool[i];
                if (v.id != i) continue;
                Gisement g;
                if (!d.TryGetValue(v.groupIndex, out g))
                {
                    g = new Gisement();
                    g.Groupe = v.groupIndex;
                    g.Produit = v.productId;
                    g.Type = v.type;
                    d[v.groupIndex] = g;
                }
                g.Distance = Math.Min(g.Distance, (v.pos - moi).magnitude);
                g.Filons++;
                g.Reste += v.amount;
                if (v.minerCount > 0) { g.Exploites++; g.ResteExploite += v.amount; }
            }
            FactorySystem fs = f.factorySystem;
            for (int i = 1; i < fs.minerCursor; i++)
            {
                MinerComponent m = fs.minerPool[i];
                if (m.id != i || m.type != EMinerType.Vein || m.veinCount <= 0 || m.veins == null || m.period <= 0) continue;
                Gisement g;
                if (!d.TryGetValue(f.veinPool[m.veins[0]].groupIndex, out g)) continue;
                // Même formule que MinerComponent.InternalUpdate, ramenée à la minute.
                double q = 3600.0 * m.speed * GameMain.history.miningSpeedScale * m.veinCount / m.period;
                g.Foreuses++;
                g.DebitMax += q;
                if (!Alimente(f.powerSystem, m.pcId) || m.productCount >= 50) g.Arretees++;
                else g.Debit += q * m.speedDamper * Math.Min(1f, f.powerSystem.networkServes[f.powerSystem.consumerPool[m.pcId].networkId]);
            }
            double usure = GameMain.history.miningCostRate;
            StringBuilder b = new StringBuilder("FILONS PROCHES sur " + NomPlanete(f) + "\n");
            foreach (Gisement g in d.Values.OrderBy(x => x.Distance).Take(max))
            {
                b.Append("- ").Append(T("{0} à {1} m : ", NomObjet(g.Produit), N(g.Distance)));
                if (g.Type == EVeinType.Oil) { b.Append(T("pétrole, ne s'épuise pas complètement (le débit baisse)")).Append('\n'); continue; }
                b.Append(T("{0} restants, {1}/{2} filons exploités, {3} foreuse(s)", N(g.Reste), g.Exploites, g.Filons, g.Foreuses));
                if (g.Arretees > 0) b.Append(T(" dont {0} à l'arrêt (pleine ou sans courant)", g.Arretees));
                if (g.Foreuses == 0) b.Append(T(", pas exploité"));
                else if (usure <= 0) b.Append(T(", inépuisable avec tes recherches"));
                else
                {
                    b.Append(", ").Append(N(g.Debit)).Append("/min");
                    if (g.Debit > 0) b.Append(T(" -> partie exploitée vidée dans {0}", Duree(g.ResteExploite / (g.Debit * usure))));
                    if (g.Arretees > 0) b.Append(T(" (à plein régime {0}/min : {1})", N(g.DebitMax), Duree(g.ResteExploite / (g.DebitMax * usure))));
                }
                b.Append('\n');
            }
            return b.ToString();
        }

        // ---------- Sphère ----------
        static string Sphere()
        {
            StringBuilder b = new StringBuilder("SPHÈRE DYSON\n");
            bool vide = true;
            foreach (DysonSphere s in GameMain.data.dysonSpheres)
            {
                if (s == null || (s.isEmpty && s.swarm.sailCount == 0)) continue;
                vide = false;
                b.Append("- ").Append(T("{0} : produit {1}, demandé {2}, voiles {3}, structure {4}/{5}, cellules {6}/{7}", s.starData.displayName, W(s.energyGenCurrentTick * 60.0),
                    W(s.energyReqCurrentTick * 60.0), N(s.swarm.sailCount), N(s.totalConstructedStructurePoint), N(s.totalStructurePoint), N(s.totalConstructedCellPoint), N(s.totalCellPoint))).Append('\n');
            }
            if (vide) b.Append(T("aucune")).Append('\n');
            return b.ToString();
        }

        // ---------- Relevé pour le journal (voir 01a) ----------
        public static string Instantane()
        {
            StringBuilder b = new StringBuilder();
            foreach (Objet x in Analyser("").Values.Where(x => x.Attendu > 0)) Historique.Ajouter(b, "goulot", "", x.Nom, x.Attendu);
            ProductionStatistics ps = GameMain.statistics.production;
            foreach (PlanetFactory f in Usines(""))
            {
                string lieu = NomPlanete(f);
                FactoryProductionStat s = ps.factoryStatPool[f.index];
                for (int i = 1; i < s.productCursor; i++)
                {
                    ProductStat p = s.productPool[i];
                    if (p == null || p.itemId <= 0 || (p.total[6] == 0 && p.total[13] == 0 && p.storageCount == 0)) continue;
                    Historique.Ajouter(b, "objet", lieu, NomObjet(p.itemId), p.total[6], p.total[13], p.refProductSpeed, p.refConsumeSpeed, p.storageCount);
                }
                double dem = 0, cap = 0, pire = 1;
                PowerSystem pw = f.powerSystem;
                for (int i = 1; i < pw.netCursor; i++)
                {
                    PowerNetwork n = pw.netPool[i];
                    if (n == null || n.id != i) continue;
                    dem += n.energyRequired * 60.0;
                    cap += (n.energyCapacity + n.energyExchangedOutputTotal) * 60.0;
                    if (n.energyRequired > 0) pire = Math.Min(pire, pw.networkServes[i]);
                }
                if (dem > 0 || cap > 0) Historique.Ajouter(b, "energie", lieu, "", dem, cap, pire);
                Dictionary<int, double> reste = new Dictionary<int, double>();
                for (int i = 1; i < f.veinCursor; i++)
                {
                    VeinData v = f.veinPool[i];
                    if (v.id != i || v.minerCount <= 0 || v.type == EVeinType.Oil) continue;
                    double q;
                    reste.TryGetValue(v.productId, out q);
                    reste[v.productId] = q + v.amount;
                }
                foreach (KeyValuePair<int, double> r in reste) Historique.Ajouter(b, "filon", lieu, NomObjet(r.Key), r.Value);
                ObjectPool<DFGBaseComponent> bases = f.enemySystem.bases;
                for (int i = 1; i < bases.cursor; i++)
                {
                    DFGBaseComponent x = bases.buffer[i];
                    if (x != null && x.id == i)
                        Historique.Ajouter(b, "base", lieu, "#" + i, x.evolve.level, (double)x.evolve.threat / Math.Max(1, x.evolve.maxThreat), x.evolve.waves, x.totalUnitCount);
                }
            }
            SpaceSector sec = GameMain.data.spaceSector;
            HashSet<int> mesEtoiles = new HashSet<int>(Usines("").Select(f => f.planet.star.index));
            if (sec != null && sec.isCombatMode)
                for (int i = 0; i < sec.dfHives.Length; i++)
                    for (EnemyDFHiveSystem h = sec.dfHives[i]; h != null; h = h.nextSibling)
                        if (h.isAlive && (mesEtoiles.Contains(i) || h.evolve.threat > 0))
                            Historique.Ajouter(b, "ruche", h.starData.displayName, h.displayName, h.evolve.level, (double)h.evolve.threat / Math.Max(1, h.evolve.maxThreat), h.evolve.waves, h.totalUnitCount);
            GameHistoryData hi = GameMain.history;
            if (hi.currentTech > 0)
            {
                TechState t = hi.TechState(hi.currentTech);
                Historique.Ajouter(b, "recherche", "", LDB.techs.Select(hi.currentTech).name, (double)t.hashUploaded / Math.Max(1, t.hashNeeded), GameMain.statistics.techHashedFor10Frames * 360.0);
            }
            foreach (DysonSphere s in GameMain.data.dysonSpheres)
                if (s != null && (!s.isEmpty || s.swarm.sailCount > 0))
                    Historique.Ajouter(b, "sphere", s.starData.displayName, "", s.energyGenCurrentTick * 60.0, s.swarm.sailCount, s.totalConstructedStructurePoint, s.totalConstructedCellPoint);
            return b.ToString();
        }

        // ---------- Résumé ----------
        static string Resume()
        {
            Dictionary<int, Objet> o = Analyser("");
            StringBuilder b = new StringBuilder();
            b.Append("PARTIE « ").Append(GameMain.gameName).Append(" », ").Append(N(Math.Floor(GameMain.gameTick / 216000.0))).Append(" h de jeu, ")
             .Append(GameMain.data.factoryCount).Append(" planète(s) : ").Append(string.Join(", ", Usines("").Select(f => NomPlanete(f)).Take(15).ToArray())).Append('\n');
            b.Append(Goulots(o, 10)).Append(Production(o, "10", "deficit", 10)).Append(Energie("", false)).Append(AlertesStations(""))
             .Append(Recherche()).Append(Minerais("", 4)).Append(Menace(false));
            return b.ToString();
        }
    }

    /// <summary>
    /// Porte pour les extensions (Jarvis Cortex) : elles ajoutent leurs commandes au serveur de Jarvis.
    /// Les commandes tournent sur le fil principal du jeu, comme celles de Jarvis, et seulement en partie.
    /// </summary>
    public static class JarvisApi
    {
        internal static readonly Dictionary<string, Func<Dictionary<string, string>, string>> routes = new Dictionary<string, Func<Dictionary<string, string>, string>>();
        static readonly List<string> aides = new List<string>();

        /// <summary>Ajoute la commande /chemin. aide = une ligne pour /aide.</summary>
        public static void AjouterRoute(string chemin, Func<Dictionary<string, string>, string> f, string aide)
        {
            routes[chemin.Trim('/').ToLowerInvariant()] = f;
            if (!string.IsNullOrEmpty(aide)) aides.Add(aide);
        }

        internal static string AideExtensions()
        {
            return aides.Count == 0 ? "" : string.Join("\n", aides.ToArray()) + "\n";
        }

        public static string Nombre(double v) { return Rapport.N(v); }
        public static string NomObjet(int id) { return Rapport.NomObjetPublic(id); }
        public static IEnumerable<PlanetFactory> Usines() { return Rapport.UsinesPubliques(); }
        public static bool EnPartie() { return Rapport.EnPartie(); }
        /// <summary>Dossier « Historique » des journaux (celui de la partie, et « Voix » : la reconnaissance jour par jour).</summary>
        public static string DossierHistorique() { return Historique.Dossier; }

        /// <summary>Pose une question au joueur : son « oui » (dans les 40 s, même partie) lance f, son « non » lance non (peut être null). Comme « Je rebouche ? ».</summary>
        public static void Proposer(Func<string> f, Func<string> non) { Rapport.ProposerPublic(f, non); }

        /// <summary>Traduit une phrase française dans la langue de la voix (06 Langues\&lt;l&gt;\Réponses.txt).</summary>
        public static string T(string fr, params object[] valeurs) { return valeurs == null || valeurs.Length == 0 ? Rapport.T(fr) : Rapport.T(fr, valeurs); }

        /// <summary>Fait dire ce texte dans le jeu par la voix de Cortex (une autre voix que celle de Jarvis ; annonce 190).</summary>
        public static void Dire(string texte) { Annonces.DireCortex(texte); }
    }
}
