// Commande vocale de Jarvis : 100 % locale (reconnaissance et voix de Windows), aucun token, rien d'envoyé sur Internet.
// Écoute « Jarvis, ... », interroge le mod sur 127.0.0.1 et lit la réponse à voix haute.
// Phrases et règles de lecture : « Langues/<langue>/Phrases.txt » (traduisible). Choix personnels : « 08 Réglages.txt ».
// Compatible C# 5 (csc.exe de Windows).
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Media;
using System.Net;
using System.Net.Sockets;
using System.Speech.Recognition;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;
using Windows.Foundation;
using Windows.Media.SpeechSynthesis;
using Windows.Storage.Streams;

class Commande
{
    public string Cle, Chemin;
    public int Lignes;
    public string[] Phrases;
}

// ---------- Fichier de langue « Langues/<langue>/Phrases.txt » ----------
class Phrases
{
    public string Langue = "fr-FR";
    public readonly Dictionary<string, string> Textes = new Dictionary<string, string>();
    public readonly Dictionary<string, Commande> Commandes = new Dictionary<string, Commande>();
    public readonly List<KeyValuePair<Regex, string>> Lecture = new List<KeyValuePair<Regex, string>>();
    public readonly List<KeyValuePair<string, string>> Manuel = new List<KeyValuePair<string, string>>();

    public readonly string Code, Nom; // « fr », « Français »
    public override string ToString() { return Nom; } // dans la liste de la fenêtre de réglage

    // Toutes les langues présentes ; un fichier abîmé est ignoré.
    public static List<Phrases> Toutes()
    {
        List<Phrases> l = new List<Phrases>();
        string racine = Path.Combine(JarvisVoix.Dossier, "Langues");
        if (!Directory.Exists(racine)) return l;
        foreach (string d in Directory.GetDirectories(racine).OrderBy(x => x))
        {
            string f = Path.Combine(d, "Phrases.txt");
            if (!File.Exists(f)) continue;
            try { l.Add(new Phrases(f)); }
            catch (Exception e) { JarvisVoix.Journal(Path.GetFileName(d) + "\\Phrases.txt : " + e.Message); }
        }
        return l;
    }

    // « Langues\<code>\Phrases.txt » à côté du programme : un dossier par langue.
    public static string Fichier(string code) { return Path.Combine(Path.Combine(Path.Combine(JarvisVoix.Dossier, "Langues"), code), "Phrases.txt"); }

    public Phrases(string fichier)
    {
        Code = Path.GetFileName(Path.GetDirectoryName(fichier));
        string section = "";
        foreach (string brut in File.ReadAllLines(fichier, Encoding.UTF8))
        {
            string l = brut.Trim();
            if (l == "" || l[0] == '#') continue;
            if (l[0] == '[' && l[l.Length - 1] == ']' && !l.Contains("=>")) { section = l.Trim('[', ']'); continue; }
            if (section == "lecture")
            {
                int f = l.IndexOf("=>");
                Lecture.Add(new KeyValuePair<Regex, string>(new Regex(l.Substring(0, f).Trim()), l.Substring(f + 2).Trim().Replace("_", " ")));
                continue;
            }
            int i = l.IndexOf('=');
            string k = l.Substring(0, i).Trim(), v = l.Substring(i + 1).Trim();
            if (section == "reglages") { if (k == "langue") Langue = v; }
            else if (section == "textes") Textes[k] = v;
            else if (section == "manuel") Manuel.Add(new KeyValuePair<string, string>(k, v));
            else if (section == "commandes")
            {
                string[] p = v.Split('|');
                Commande c = new Commande();
                c.Cle = k;
                c.Chemin = p[0].Trim();
                c.Lignes = int.Parse(p[1]);
                c.Phrases = p[2].Split(';').Select(x => x.Trim()).Where(x => x != "").ToArray();
                Commandes[k] = c;
            }
        }
        CultureInfo langue = new CultureInfo(Langue);
        while (!langue.Parent.Equals(CultureInfo.InvariantCulture)) langue = langue.Parent; // « Français » plutôt que « Français (France) »
        Nom = char.ToUpper(langue.NativeName[0], langue) + langue.NativeName.Substring(1);
    }
}

// ---------- Choix personnels ----------
static class Reglages
{
    public static string Nom = "Jarvis", Prononce = "Jarvissse", Voix = "Julie", Langue = "fr", VoixCortex = "", NomCortex = "Cortex";
    public static bool Radio = true, Annonces = true, Reponses = true, Manuel = true, Accueil = true, Combat = true, Reprendre = false, Casque = false, ArretMuet = false, ParlerArret = true, MajLancement = false, LancerDirect = false;
    public static float Seuil = 0.6f;
    static string Fichier { get { return Path.Combine(JarvisVoix.Donnees, "08 Réglages.txt"); } }

    public static void Charger()
    {
        if (!File.Exists(Fichier)) return;
        foreach (string l in File.ReadAllLines(Fichier, Encoding.UTF8))
        {
            int i = l.IndexOf('=');
            if (i < 1 || l[0] == '#') continue;
            string k = l.Substring(0, i).Trim(), v = l.Substring(i + 1).Trim();
            float f;
            if (k == "nom" && v != "") Nom = v;
            else if (k == "prononce" && v != "") Prononce = v;
            else if (k == "langue" && v != "") Langue = v;
            else if (k == "voix") Voix = v;
            else if (k == "voix_cortex") VoixCortex = v;
            else if (k == "nom_cortex") NomCortex = v != "" ? v : "Cortex";
            else if (k == "effet") Radio = v == "radio";
            else if (k == "annonces") Annonces = v == "oui";
            else if (k == "noter_reponses") Reponses = v == "oui";
            else if (k == "manuel") Manuel = v == "oui";
            else if (k == "fenetre_demarrage") Accueil = v == "oui";
            else if (k == "ordres_combat") Combat = v == "oui";
            else if (k == "reprendre_partie") Reprendre = v == "oui";
            else if (k == "casque") Casque = v == "oui";
            else if (k == "arret_muet") ArretMuet = v == "oui";
            else if (k == "parler_arret") ParlerArret = v == "oui";
            else if (k == "maj_lancement") MajLancement = v == "oui";
            else if (k == "launcher_direct") LancerDirect = v == "oui";
            else if (k == "seuil" && float.TryParse(v, NumberStyles.Float, CultureInfo.InvariantCulture, out f)) Seuil = f;
        }
    }

    // Les clés que la voix ne connaît pas (celles de Cortex écrites par le launcher : ia_cortex, nom_cortex, voix_cortex...) sont gardées.
    public static void Sauver()
    {
        List<string> l = new List<string> {
            "# Réglages personnels (modifiables dans la fenêtre « Jarvis — Réglages »)",
            "# Langue utilisée : dossier « Langues/<langue> »",
            "langue = " + Langue,
            "nom = " + Nom,
            "# Comment la voix dit le nom : rajouter des S allonge le S",
            "prononce = " + Prononce,
            "voix = " + Voix,
            "# radio ou normal",
            "effet = " + (Radio ? "radio" : "normal"),
            "# Lire à voix haute les annonces du jeu (filon épuisé, relais, attaque...) : oui ou non",
            "annonces = " + (Annonces ? "oui" : "non"),
            "# Noter aussi les réponses de l'assistant dans JarvisVoix.log (sur ce PC uniquement) : oui ou non",
            "noter_reponses = " + (Reponses ? "oui" : "non"),
            "# Ouvrir le manuel des commandes dans le navigateur à chaque lancement : oui ou non",
            "manuel = " + (Manuel ? "oui" : "non"),
            "# Ouvrir la fenêtre de réglage à chaque lancement : oui ou non",
            "fenetre_demarrage = " + (Accueil ? "oui" : "non"),
            "# Ordres de combat à la voix (mode combat, flotte) : oui ou non",
            "ordres_combat = " + (Combat ? "oui" : "non"),
            "# Au menu du jeu, reprendre la dernière partie après un compte à rebours de 10 s : oui ou non",
            "reprendre_partie = " + (Reprendre ? "oui" : "non"),
            "# Avec un casque, Jarvis entend ta réponse (oui ou non) pendant qu'il pose sa question, sans attendre le bip : oui ou non",
            "casque = " + (Casque ? "oui" : "non"),
            "# À l'arrêt (touche ou « mets-toi en pause »), Jarvis se tait aussi : plus aucune annonce ni bip (la touche « parler » marche toujours) : oui ou non",
            "arret_muet = " + (ArretMuet ? "oui" : "non"),
            "# À l'arrêt, la touche « parler » (maintenir) le fait quand même écouter, sans dire son nom : oui ou non",
            "parler_arret = " + (ParlerArret ? "oui" : "non"),
            "# Launcher : demander à GitHub s'il y a une nouvelle version à son ouverture : oui ou non",
            "maj_lancement = " + (MajLancement ? "oui" : "non"),
            "# Launcher : le raccourci du bureau lance directement le jeu (touche Maj : ouvre le launcher) : oui ou non",
            "launcher_direct = " + (LancerDirect ? "oui" : "non"),
            "# Plus haut = moins de faux déclenchements",
            "seuil = " + Seuil.ToString("0.00", CultureInfo.InvariantCulture),
            "voix_cortex = " + VoixCortex,
            "nom_cortex = " + NomCortex };
        HashSet<string> connues = new HashSet<string>(l.Where(x => !x.StartsWith("#") && x.Contains("=")).Select(x => x.Substring(0, x.IndexOf('=')).Trim()));
        if (File.Exists(Fichier))
            foreach (string x in File.ReadAllLines(Fichier, Encoding.UTF8))
            {
                int i = x.IndexOf('=');
                if (i > 0 && !x.StartsWith("#") && !connues.Contains(x.Substring(0, i).Trim())) l.Add(x);
            }
        File.WriteAllLines(Fichier, l, Encoding.UTF8);
    }
}

// ---------- La voix ----------
static class Parleur
{
    static int numero;
    static SoundPlayer lecteur;
    public static volatile bool Parle;

    public static List<string> Voix(string langue)
    {
        return SpeechSynthesizer.AllVoices.Where(v => v.Language.StartsWith(langue.Substring(0, 2), StringComparison.OrdinalIgnoreCase))
            .Select(v => v.DisplayName.Replace("Microsoft ", "")).ToList();
    }

    public static byte[] Synthese(string texte, string voix, bool radio)
    {
        byte[] b;
        using (SpeechSynthesizer s = new SpeechSynthesizer())
        {
            VoiceInformation v = SpeechSynthesizer.AllVoices.FirstOrDefault(x => voix != "" && x.DisplayName.EndsWith(voix))
                ?? SpeechSynthesizer.AllVoices.FirstOrDefault(x => x.Language == JarvisVoix.Langue);
            if (v != null) s.Voice = v;
            using (SpeechSynthesisStream flux = Attendre(texte.Contains("{pause}") ? s.SynthesizeSsmlToStreamAsync(Ssml(texte, s.Voice.Language)) : s.SynthesizeTextToStreamAsync(texte)))
            using (DataReader lecture = new DataReader(flux.GetInputStreamAt(0)))
            {
                Attendre(lecture.LoadAsync((uint)flux.Size));
                b = new byte[flux.Size];
                lecture.ReadBytes(b);
            }
        }
        return radio ? Radio(b) : b;
    }

    // « {pause} » dans une phrase du 06 = une demi-seconde de silence.
    static string Ssml(string texte, string langue)
    {
        return "<speak version='1.0' xmlns='http://www.w3.org/2001/10/synthesis' xml:lang='" + langue + "'>" + System.Security.SecurityElement.Escape(texte).Replace("{pause}", "<break time='500ms'/>") + "</speak>";
    }

    // Sans les extensions « await », absentes du compilateur fourni avec Windows.
    static T Attendre<T>(IAsyncOperation<T> o)
    {
        while (o.Status == AsyncStatus.Started) Thread.Sleep(5);
        return o.GetResults(); // relance l'erreur éventuelle
    }

    static int Donnees(byte[] b)
    {
        for (int i = 12; i + 8 < b.Length; i += 8 + BitConverter.ToInt32(b, i + 4))
            if (b[i] == 'd' && b[i + 1] == 'a' && b[i + 2] == 't' && b[i + 3] == 'a') return i + 8;
        return 44;
    }

    // Effet radio de vaisseau : bande étroite, légère saturation, petit écho.
    static byte[] Radio(byte[] b)
    {
        int d = Donnees(b), n = (b.Length - d) / 2, hz = BitConverter.ToInt32(b, 24), retard = (int)(0.045 * hz);
        double[] x = new double[n];
        for (int i = 0; i < n; i++) x[i] = BitConverter.ToInt16(b, d + 2 * i) / 32768.0;
        Filtrer(x, 350.0 / hz, true);
        Filtrer(x, 3800.0 / hz, false);
        for (int i = 0; i < n; i++) x[i] = Math.Tanh(2.2 * x[i]);
        for (int i = 0; i < n; i++)
        {
            double y = 0.8 * (x[i] + (i >= retard ? 0.22 * x[i - retard] : 0));
            short v = (short)(Math.Max(-1, Math.Min(1, y)) * 32767);
            b[d + 2 * i] = (byte)v;
            b[d + 2 * i + 1] = (byte)(v >> 8);
        }
        return b;
    }

    static void Filtrer(double[] x, double f, bool haut)
    {
        double w = 2 * Math.PI * f, c = Math.Cos(w), a = Math.Sin(w) / 1.4142, a0 = 1 + a;
        double b0 = (haut ? 1 + c : 1 - c) / 2 / a0, b1 = (haut ? -(1 + c) : 1 - c) / a0, a1 = -2 * c / a0, a2 = (1 - a) / a0;
        double x1 = 0, x2 = 0, y1 = 0, y2 = 0;
        for (int i = 0; i < x.Length; i++)
        {
            double y = b0 * x[i] + b1 * x1 + b0 * x2 - a1 * y1 - a2 * y2;
            x2 = x1;
            x1 = x[i];
            y2 = y1;
            y1 = y;
            x[i] = y;
        }
    }

    public static void Dire(string texte) { ThreadPool.QueueUserWorkItem(delegate { DireEtAttendre(texte); }); }

    // Vrai si la phrase est allée au bout, sans être coupée.
    public static bool DireEtAttendre(string texte) { return DireEtAttendre(texte, false); }

    // Voix de Cortex (Zikfreed, 11/12) : une AUTRE voix que celle de Jarvis, parmi celles de la langue (« voix_cortex » du 08 si
    // elle est choisie ; Hortense jamais, jugée horrible le 2/12), sans l'effet radio pour bien les distinguer.
    public static string VoixCortex()
    {
        // Jamais la voix de Jarvis s'il y en a une autre : si Jarvis prend celle de Cortex, Cortex en prend une autre tout seul.
        // Une seule voix dans la langue : la même, mais sans la radio de Jarvis (Zikfreed, 11/12 : Jarvis robotique, Cortex naturel).
        List<string> l = Voix(JarvisVoix.Langue);
        if (Reglages.VoixCortex != "" && Reglages.VoixCortex != Reglages.Voix && l.Contains(Reglages.VoixCortex)) return Reglages.VoixCortex;
        return l.FirstOrDefault(v => v != Reglages.Voix && !v.StartsWith("Hortense")) ?? l.FirstOrDefault(v => v != Reglages.Voix) ?? Reglages.Voix;
    }

    public static bool DireEtAttendre(string texte, bool cortex)
    {
        int n = Interlocked.Increment(ref numero);
        try
        {
            byte[] b = cortex ? Synthese(texte, VoixCortex(), false) : Synthese(texte, Reglages.Voix, Reglages.Radio);
            if (n != numero) return false;
            if (Volume < 100) Baisser(b, Volume / 100.0);
            string f = Path.Combine(Path.GetTempPath(), "jarvis-voix" + n % 4 + ".wav");
            File.WriteAllBytes(f, b);
            Parle = true;
            lecteur = new SoundPlayer(f);
            lecteur.Play();
            int ms = (int)((b.Length - Donnees(b)) * 1000L / BitConverter.ToInt32(b, 28)) + 100;
            for (int t = 0; t < ms && n == numero; t += 50) Thread.Sleep(50);
        }
        catch (Exception e) { JarvisVoix.Journal("Voix : " + e.Message); }
        finally { if (n == numero) Parle = false; }
        return n == numero;
    }

    // Volume choisi dans le jeu (Options > Jarvis), de 0 à 100 : appliqué au son lui-même (SoundPlayer n'a pas de volume).
    public static volatile int Volume = 100;

    static void Baisser(byte[] b, double g)
    {
        for (int i = Donnees(b); i + 1 < b.Length; i += 2)
        {
            short v = (short)(BitConverter.ToInt16(b, i) * g);
            b[i] = (byte)v;
            b[i + 1] = (byte)(v >> 8);
        }
    }

    public static void Taire()
    {
        Interlocked.Increment(ref numero);
        Parle = false;
        if (lecteur != null) lecteur.Stop();
    }
}

static class JarvisVoix
{
    const string Adresse = "http://127.0.0.1:8770";
    public static readonly string Dossier = AppDomain.CurrentDomain.BaseDirectory;      // le programme et ses phrases (06)
    public static readonly string Donnees = DossierDonnees();                            // ce qui est à chacun : réglages, journal, enregistrements
    static readonly Phrases Choisies = LireLangue();
    static readonly Dictionary<string, Commande> Commandes = Choisies.Commandes;
    static readonly List<KeyValuePair<Regex, string>> Lecture = Choisies.Lecture;
    static readonly Dictionary<string, string> Textes = Choisies.Textes;
    public static readonly string Langue = Choisies.Langue;
    static SpeechRecognitionEngine oreille;
    static NotifyIcon icone;
    static bool objetsCharges, fermeture;
    static volatile string partie = ""; // partie ouverte dans le jeu
    static string lieuxDe = "";         // partie dont les planètes sont dans l'oreille
    static readonly List<Grammar> lieux = new List<Grammar>();
    static string balisesDe = "";       // réponse du jeu dont les noms de balises sont dans l'oreille
    static DateTime prochainesBalises;
    static readonly List<Grammar> balises = new List<Grammar>();

    // « donnees.txt » à côté du programme peut indiquer un autre dossier. Sinon : %APPDATA%\Jarvis DSP, que les mises à jour ne touchent pas.
    static string DossierDonnees()
    {
        string d = "";
        try { string f = Path.Combine(Dossier, "donnees.txt"); if (File.Exists(f)) d = File.ReadAllText(f, Encoding.UTF8).Trim(); }
        catch (IOException) { }
        if (d == "") d = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Jarvis DSP");
        Directory.CreateDirectory(d);
        return d;
    }

    static Phrases LireLangue()
    {
        Reglages.Charger();
        if (!File.Exists(Phrases.Fichier(Reglages.Langue))) Reglages.Langue = "fr";
        return new Phrases(Phrases.Fichier(Reglages.Langue));
    }

    // La langue touche tout (écoute, voix, textes) : on repart de zéro, fenêtre de réglage ouverte.
    public static void ChangerLangue(Phrases p)
    {
        Reglages.Langue = p.Code;
        string prononce;
        if (Reglages.Nom == "Jarvis" && p.Textes.TryGetValue("prononce", out prononce)) Reglages.Prononce = prononce;
        Reglages.Voix = Parleur.Voix(p.Langue).FirstOrDefault() ?? "";
        Reglages.Sauver();
        if (icone != null) icone.Visible = false;
        Process.Start(Application.ExecutablePath, "--relance");
        Environment.Exit(0);
    }

    // Le launcher (« Jarvis Launcher.exe ») : à côté de la voix (paquet, dossier de développement), sinon rien.
    static string Launcher()
    {
        string f = Path.Combine(Dossier, "Jarvis Launcher.exe");
        return File.Exists(f) ? f : null;
    }

    [STAThread]
    static int Main(string[] args)
    {
        Application.EnableVisualStyles();
        string mode = args.Length > 0 ? args[0] : "";
        if (mode == "--test") return Test();
        if (mode == "--manuel") { Manuel.Ecrire(); return 0; }
        if (mode == "--rejouer") return Rejouer();
        // --ecouter <voix> <texte> [radio] : le bouton « Écouter » du launcher (voix de Cortex), puis on quitte.
        if (mode == "--ecouter" && args.Length >= 3)
        {
            try
            {
                byte[] b = Parleur.Synthese(args[2], args[1], args.Length > 3 && args[3] == "radio");
                string f = Path.Combine(Path.GetTempPath(), "jarvis-ecouter.wav");
                File.WriteAllBytes(f, b);
                using (SoundPlayer s = new SoundPlayer(f)) s.PlaySync();
            }
            catch (Exception) { }
            return 0;
        }
        if (mode == "--image") // --image fichier.png : la fenêtre « Configurer » (essai du micro). Les autres sont dans le launcher.
        {
            using (FenetreReglage f = new FenetreReglage()) f.Photo(args[1]);
            return 0;
        }
        bool premier;
        bool relancee = args.Contains("--relance");
        using (Mutex m = new Mutex(true, "JarvisVoixDSP", out premier))
        {
            if (!premier && relancee)
                try { premier = m.WaitOne(8000); }
                catch (AbandonedMutexException) { premier = true; }
            if (!premier)
            {
                if (mode == "--reglage" || mode == "--configurer") MessageBox.Show(Ecrit("deja"), Reglages.Nom);
                return 0;
            }
            // « Configurer » du launcher, voix pas lancée : seulement la fenêtre de l'essai du micro.
            if (mode == "--reglage" || mode == "--configurer")
            {
                Application.Run(new FenetreReglage());
                return 0;
            }
            // Langue changée par le launcher en pleine partie : on reprend l'écoute, sans rouvrir de fenêtre.
            if (relancee) return Process.GetProcessesByName("DSPGAME").Length > 0 ? Veiller(false) : 0;
            // Lancée par le mod : le launcher s'ouvre par-dessus, sauf si sa case « Ouvrir cette fenêtre quand le jeu démarre » est décochée.
            // Jarvis écoute tout de suite (voir Veiller).
            Reglages.Charger(); // sinon la case n'est pas encore lue et vaut toujours « oui »
            // Jeu lancé par le bouton « Jouer » du launcher il y a moins de 3 minutes : on ne le rouvre pas.
            string par = Path.Combine(Donnees, "Lancé par le launcher.txt");
            bool parLauncher = File.Exists(par) && DateTime.Now - File.GetLastWriteTime(par) < TimeSpan.FromMinutes(3);
            return Veiller(Reglages.Accueil && !parLauncher);
        }
    }

    static int Veiller(bool fenetreAuDebut)
    {
        // Crée le contexte WinForms avant l'oreille : ses événements arrivent ainsi sur ce fil.
        WindowsFormsSynchronizationContext.SetSynchronizationContext(new WindowsFormsSynchronizationContext());
        if (!DemarrerOreille()) return 1;
        icone = new NotifyIcon();
        icone.Icon = SystemIcons.Information;
        icone.Text = Reglages.Nom;
        ContextMenuStrip menu = new ContextMenuStrip();
        ToolStripMenuItem mPause = new ToolStripMenuItem(Ecrit("menu_pause"));
        mPause.CheckOnClick = true;
        mPause.CheckedChanged += delegate
        {
            // En pause, le micro est réellement libéré.
            if (mPause.Checked) { ArreterOreille(); Annoncer("micro_coupe"); }
            else if (!essaiMicro && DemarrerOreille()) Annoncer("micro_ouvert");
        };
        menu.Items.Add(mPause);
        ToolStripMenuItem mReglage = new ToolStripMenuItem(Ecrit("menu_reglage"));
        // Fenêtre ouverte : Jarvis continue d'écouter. Seul l'essai du micro le coupe, le temps de l'essai.
        FenetreReglage.EssaiCommence = delegate { essaiMicro = true; ArreterOreille(); };
        FenetreReglage.EssaiFini = delegate
        {
            principal.Post(delegate
            {
                essaiMicro = false;
                if (!mPause.Checked && !fermeture && oreille == null) DemarrerOreille();
            }, null);
        };
        // « Configurer » : nom, voix, essai du micro (ici, pour couper l'écoute pendant l'essai).
        ouvrirConfigurer = delegate
        {
            if (!mReglage.Enabled) return;
            mReglage.Enabled = false;
            using (FenetreReglage f = new FenetreReglage()) { f.TopMost = true; f.ShowDialog(); }
            icone.Text = Reglages.Nom;
            mReglage.Enabled = true;
        };
        // « Réglages » (menu, voix, bouton de l'onglet Jarvis du jeu) : le launcher ; sans lui, la fenêtre « Configurer ».
        ouvrirReglages = delegate
        {
            LireReglageDuJeu(); // les cases ont pu changer dans Options > Jarvis : le launcher les lit dans 08
            Reglages.Sauver();
            string l = Launcher();
            if (l != null) Process.Start(l, "--fenetre");
            else ouvrirConfigurer();
        };
        mReglage.Click += delegate { ouvrirReglages(); };
        menu.Items.Add(mReglage);
        ToolStripMenuItem mAnnonces = new ToolStripMenuItem(Ecrit("menu_annonces"));
        mAnnonces.CheckOnClick = true;
        mAnnonces.Checked = Reglages.Annonces;
        mAnnonces.CheckedChanged += delegate { Reglages.Annonces = mAnnonces.Checked; Reglages.Sauver(); };
        menu.Items.Add(mAnnonces);
        ToolStripMenuItem mManuel = new ToolStripMenuItem(Ecrit("menu_manuel_auto"));
        mManuel.CheckOnClick = true;
        mManuel.Checked = Reglages.Manuel;
        mManuel.CheckedChanged += delegate { Reglages.Manuel = mManuel.Checked; Reglages.Sauver(); };
        menu.Items.Add(Ecrit("menu_manuel"), null, delegate { Manuel.Ouvrir(); });
        menu.Items.Add(mManuel);
        menu.Items.Add(Ecrit("menu_quitter"), null, delegate { Fermer(); });
        icone.ContextMenuStrip = menu;
        icone.Visible = true;

        DateTime debut = DateTime.Now;
        bool jeuVu = false;
        System.Windows.Forms.Timer t = new System.Windows.Forms.Timer();
        t.Interval = 3000;
        t.Tick += delegate
        {
            bool jeu = Process.GetProcessesByName("DSPGAME").Length > 0;
            if (jeu) jeuVu = true;
            // Se ferme avec le jeu : le micro n'est jamais écouté hors partie.
            if (!jeu && (jeuVu || DateTime.Now - debut > TimeSpan.FromMinutes(5)))
            {
                t.Stop();
                Fermer();
            }
            else if (jeu && oreille != null)
            {
                // Au branchement : la langue seulement, et le jeu dit où en sont les cases. Après la fenêtre : tout.
                if (!combatEnvoye)
                {
                    string r = Demander("/reglage?langue=" + Reglages.Langue + (reglageChange ? "&combat=" + (Reglages.Combat ? "1" : "0") + "&reprendre=" + (Reglages.Reprendre ? "1" : "0") + "&casque=" + (Reglages.Casque ? "1" : "0") + "&muet=" + (Reglages.ArretMuet ? "1" : "0") + "&parlerarret=" + (Reglages.ParlerArret ? "1" : "0") : ""), 1500);
                    if (r != null) { combatEnvoye = true; reglageChange = false; GarderReglage(r); }
                }
                if (!objetsCharges) ChargerObjets();
                if (partie != "" && partie != lieuxDe) ChargerLieux();
                if (partie != "" && DateTime.Now > prochainesBalises) ChargerBalises();
            }
        };
        t.Start();
        principal = SynchronizationContext.Current;
        Thread touches = new Thread(LireTouches);
        touches.IsBackground = true;
        touches.Start(mPause);
        if (Reglages.Manuel) Manuel.Ouvrir();
        Journal("Démarré, seuil " + Reglages.Seuil.ToString("0.00", CultureInfo.InvariantCulture) + ", langue " + Langue);
        Annoncer("en_ligne");
        Thread a = new Thread(LireAnnonces);
        a.IsBackground = true;
        a.Start();
        // Fenêtre d'accueil : ouverte une fois la boucle lancée, pour que le minuteur (fermeture avec le jeu) tourne aussi.
        if (fenetreAuDebut) principal.Post(delegate { ouvrirReglages(); }, null);
        Application.Run();
        return 0;
    }

    // ---------- Touches du jeu (01l Touches.cs) : petits messages locaux ----------
    static SynchronizationContext principal;
    static Action ouvrirReglages, ouvrirConfigurer;
    static bool combatEnvoye, essaiMicro, reglageChange;

    // « REGLAGE|combat=1|reprendre=0|langue=fr » : les cases réglées dans le jeu (Options > Jarvis) reviennent dans 08.
    static void GarderReglage(string r)
    {
        if (!r.StartsWith("REGLAGE|")) return;
        bool change = false;
        foreach (string x in r.Split('\n')[0].Split('|'))
        {
            if (x == "combat=1" || x == "combat=0") { bool v = x.EndsWith("1"); change |= v != Reglages.Combat; Reglages.Combat = v; }
            if (x == "reprendre=1" || x == "reprendre=0") { bool v = x.EndsWith("1"); change |= v != Reglages.Reprendre; Reglages.Reprendre = v; }
            if (x == "casque=1" || x == "casque=0") { bool v = x.EndsWith("1"); change |= v != Reglages.Casque; Reglages.Casque = v; }
            if (x == "muet=1" || x == "muet=0") { bool v = x.EndsWith("1"); change |= v != Reglages.ArretMuet; Reglages.ArretMuet = v; }
            if (x == "parlerarret=1" || x == "parlerarret=0") { bool v = x.EndsWith("1"); change |= v != Reglages.ParlerArret; Reglages.ParlerArret = v; }
        }
        if (change) Reglages.Sauver();
    }

    static void LireReglageDuJeu()
    {
        string r = Demander("/reglage", 1500);
        if (r != null) GarderReglage(r);
    }
    static volatile bool tenu;   // touche « parler » enfoncée
    static bool parTouche;       // l'écoute en cours vient de la touche : c'est sûrement un ordre
    static DateTime appui;

    static void LireTouches(object menuPause)
    {
        try
        {
            using (UdpClient u = new UdpClient(new IPEndPoint(IPAddress.Loopback, 8771)))
                while (!fermeture)
                {
                    IPEndPoint de = null;
                    string ordre;
                    try { ordre = Encoding.ASCII.GetString(u.Receive(ref de)); }
                    catch (SocketException) { continue; }
                    // Compte à rebours du copilote : tout de suite, sans passer par la fenêtre.
                    if ((ordre == "bip" || ordre == "coupe") && enVeille && Reglages.ArretMuet) continue; // à l'arrêt et muet : pas de bip non plus
                    if (ordre == "bip") { Bip(900, 80, 1); continue; }
                    if (ordre == "coupe") { Journal("Bip long : couper"); Bip(1500, 400, 1); continue; }
                    if (ordre.StartsWith("volume ")) { EssaiVolume(ordre.Substring(7)); continue; }
                    // Case « casque » de Options > Jarvis : prise tout de suite, gardée dans 08.
                    if (ordre == "casque 1" || ordre == "casque 0") { Reglages.Casque = ordre.EndsWith("1"); Reglages.Sauver(); continue; }
                    if (ordre == "muet 1" || ordre == "muet 0") { Reglages.ArretMuet = ordre.EndsWith("1"); Reglages.Sauver(); continue; }
                    if (ordre == "parlerarret 1" || ordre == "parlerarret 0") { Reglages.ParlerArret = ordre.EndsWith("1"); Reglages.Sauver(); continue; }
                    principal.Post(delegate { Touche(ordre, (ToolStripMenuItem)menuPause); }, null);
                }
        }
        catch (Exception e) { Journal("Touches : " + e.Message); }
    }

    // Curseur « Volume de Jarvis » (Options > Jarvis) : volume pris tout de suite, et une phrase pour l'entendre
    // une fois le curseur arrêté (un message par cran pendant qu'on le tire).
    static int essaiVolume;

    static void EssaiVolume(string valeur)
    {
        int v;
        if (!int.TryParse(valeur, out v)) return;
        Parleur.Volume = Math.Max(0, Math.Min(100, v));
        int n = Interlocked.Increment(ref essaiVolume);
        Parleur.Taire();
        ThreadPool.QueueUserWorkItem(delegate
        {
            Thread.Sleep(400);
            if (n == essaiVolume && !fermeture && v > 0) Parleur.Dire(Oral("dit_volume").Replace("{n}", v.ToString()));
        });
    }

    static void Touche(string ordre, ToolStripMenuItem mPause)
    {
        if (ordre == "reglages") { if (!fermeture) ouvrirReglages(); return; } // bouton de l'onglet Jarvis des options du jeu
        // Messages du launcher : « Configurer », cases changées dans ses Paramètres, autre langue.
        if (ordre == "configurer") { if (!fermeture) ouvrirConfigurer(); return; }
        if (ordre == "relire")
        {
            Reglages.Charger();
            reglageChange = true; // combat, reprise, casque : renvoyés au mod
            combatEnvoye = false;
            if (icone != null) icone.Text = Reglages.Nom;
            return;
        }
        if (ordre.StartsWith("langue "))
        {
            string code = ordre.Substring(7).Trim();
            if (code != Reglages.Langue && File.Exists(Phrases.Fichier(code)) && !fermeture) ChangerLangue(new Phrases(Phrases.Fichier(code)));
            return;
        }
        if (fermeture || essaiMicro) return; // essai du micro en cours dans la fenêtre de réglage
        if (ordre == "fini")
        {
            // Appui bref : le temps de parler ensuite. Appui tenu : juste de quoi finir la phrase.
            tenu = false;
            if (DateTime.Now < attentif) attentif = DateTime.Now.AddSeconds(DateTime.Now - appui < TimeSpan.FromSeconds(0.5) ? 8 : 3);
            return;
        }
        if (oreille == null)
        {
            // Micro coupé dans le menu de l'icône : on le rouvre.
            if (ordre != "arret") mPause.Checked = false;
            return;
        }
        if (ordre != "parle")
        {
            Journal("Touche : " + ordre);
            Veille(ordre == "arret" || ordre == "bascule" && !enVeille);
            Journal(enVeille ? "À l'arrêt" : "En marche");
            return;
        }
        // « Parler » marche aussi à l'arrêt (sauf case « parler à l'arrêt » décochée), et le laisse à l'arrêt ensuite.
        if (enVeille && !Reglages.ParlerArret) { Journal("Touche : parler (ignorée à l'arrêt)"); return; }
        Journal("Touche : parler");
        question = false; // le bouton « parler » rouvre toutes les commandes
        tenu = true;
        appui = DateTime.Now;
        SpeechRecognitionEngine o = oreille;
        // On ne jette le son que s'il y avait déjà une voix : sinon on perdrait le début de l'ordre.
        bool bruit = Parleur.Parle || o.AudioState == AudioState.Speech;
        Parleur.Taire();
        if (bruit) ThreadPool.QueueUserWorkItem(delegate { Ecouter(o, 8, true); });
        else Attendre(8, true);
    }

    static void Attendre(int secondes, bool touche)
    {
        parTouche = touche;
        attentif = DateTime.Now.AddSeconds(touche && tenu ? 30 : secondes);
        Suites(true);
        Bip(1200, 80, 1);
    }

    static DateTime sourd; // sans casque, le micro entend « Jarvis on » : ce n'est pas le joueur qui appelle

    static string FichierArret() { return Path.Combine(Donnees, "Jarvis a l'arret.txt"); }

    static void Veille(bool oui)
    {
        Parleur.Taire();
        enVeille = oui;
        // Gardé d'un lancement à l'autre (Zikfreed, 10/12 : à chaque relance du jeu, Jarvis repartait en marche et écoutait nos conversations).
        try { if (oui) File.WriteAllText(FichierArret(), DateTime.Now.ToString("s")); else if (File.Exists(FichierArret())) File.Delete(FichierArret()); } catch (Exception) { }
        attentif = DateTime.MinValue;
        Suites(false);
        sourd = DateTime.Now.AddSeconds(2.5);
        Parleur.Dire(Oral(oui ? "dit_arret" : "dit_marche"));
    }

    static void Annoncer(string cle)
    {
        icone.ShowBalloonTip(8000, Reglages.Nom, Ecrit(cle + "_aide"), ToolTipIcon.Info);
        Parleur.Dire(Oral(cle));
    }

    // Annonces du jeu : une phrase « annonce_<code> » par type dans le fichier de langue ; supprimer la ligne = ne pas la lire.
    class AnnonceDite { public string Texte; public int Code; public DateTime Quand; }
    // Annonces qui suivent une demande du joueur : dites même en muet (190 voix de Cortex, 182 et 183 bétonnage fini ou arrêté).
    static readonly HashSet<string> Declenchees = new HashSet<string> { "190", "182", "183" };
    static volatile bool annonceParle, annonceUrgente; // une annonce est en train d'être dite ; elle est urgente

    static void LireAnnonces()
    {
        int dernier = -1;
        HashSet<string> urgentes = new HashSet<string>(Liste("annonces_urgentes"));
        List<AnnonceDite> aDire = new List<AnnonceDite>();
        List<string> attente = new List<string>(); // annonces secondaires reçues en plein combat
        DateTime debutAttente = DateTime.MinValue;
        HashSet<string> secondaires = new HashSet<string>(Liste("annonces_secondaires"));
        Dictionary<string, DateTime> dites = new Dictionary<string, DateTime>();
        while (!fermeture)
        {
            Thread.Sleep(250); // une annonce de vol perd vite son sens
            string r = Demander("/annonces" + (dernier >= 0 ? "?depuis=" + dernier : ""), 3000);
            if (r == null || !r.StartsWith("ANNONCES|")) continue;
            string[] l = r.Split('\n');
            // ANNONCES|dernier|combat|volume|partie
            string[] entete = l[0].Split(new char[] { '|' }, 5);
            dernier = int.Parse(entete[1]);
            if (entete.Length > 4)
            {
                int v;
                if (int.TryParse(entete[3], out v)) Parleur.Volume = Math.Max(0, Math.Min(100, v));
                if (partie != entete[4]) attente.Clear(); // autre partie : ces annonces ne la concernent pas
                partie = entete[4];
                if (entete[2] == "1") FinCombat = DateTime.Now.AddSeconds(15);
            }
            bool combat = DateTime.Now < FinCombat;
            // « À l'arrêt : muet » (Options > Jarvis, Zikfreed 9/12). Règle du 11/12 : ce que le joueur a déclenché lui répond
            // toujours (voix de Cortex, fin ou arrêt du bétonnage) ; ce que le jeu dit de lui-même suit le muet.
            bool muet = !Reglages.Annonces || enVeille && Reglages.ArretMuet;
            int vol = 0;
            foreach (string x in l.Skip(1).Where(x => x != ""))
            {
                if (muet && !Declenchees.Contains(x.Split('|')[1])) continue;
                string p = PhraseAnnonce(x);
                DateTime quand;
                // La même annonce n'est pas répétée avant deux minutes (bâtiments détruits en série...).
                if (p == null) continue;
                // Codes 100 et plus : copilote. Toujours dits, et avant le reste.
                bool copilote = int.Parse(x.Split('|')[1]) >= 100;
                if (!copilote && dites.TryGetValue(p, out quand) && DateTime.Now - quand < TimeSpan.FromMinutes(2)) continue;
                dites[p] = DateTime.Now;
                Journal("Annonce : " + p);
                if (combat && secondaires.Contains(x.Split('|')[1]))
                {
                    if (attente.Count == 0) debutAttente = DateTime.Now;
                    if (!attente.Contains(p)) attente.Add(p);
                    continue;
                }
                AnnonceDite n = new AnnonceDite();
                n.Texte = p;
                n.Code = int.Parse(x.Split('|')[1]);
                n.Quand = DateTime.Now;
                if (copilote) aDire.Insert(Math.Min(vol++, aDire.Count), n); else aDire.Add(n);
            }
            // Combat fini (ou qui dure depuis 10 minutes) : on dit ce qui a été gardé.
            if (attente.Count > 0 && aDire.Count == 0 && !annonceParle && !Parleur.Parle && DateTime.Now >= attentif && (!combat || DateTime.Now - debutAttente > TimeSpan.FromMinutes(10)))
            {
                DireAnnonce(T("annonces_gardees") + " " + EnTexte(attente, 6), false);
                attente.Clear();
                continue;
            }
            // Vol : trop vieille, elle serait fausse ; et une nouvelle remplace la précédente.
            aDire.RemoveAll(x => DeVol(x) && (DateTime.Now - x.Quand > TimeSpan.FromSeconds(3) || aDire.Any(y => DeVol(y) && y.Quand > x.Quand)));
            if (aDire.Count == 0) continue;
            // Voix de Cortex : dite seule, avec sa propre voix, quand personne ne parle.
            AnnonceDite cx = aDire.FirstOrDefault(x => x.Code == 190);
            if (cx != null)
            {
                if (Parleur.Parle || annonceParle || DateTime.Now < attentif) continue;
                aDire.Remove(cx);
                DireAnnonce(cx.Texte, false, true);
                continue;
            }
            AnnonceDite u = aDire.FirstOrDefault(x => urgentes.Contains(x.Code.ToString()));
            if (u != null && (!annonceParle || !annonceUrgente))
            {
                // Coupe une annonce ordinaire, jamais une réponse au joueur (sauf danger droit devant).
                if (Parleur.Parle && !annonceParle && u.Code != 123) continue;
                if (Parleur.Parle || annonceParle) Parleur.Taire();
                aDire.Remove(u);
                DireAnnonce(u.Texte, true);
                continue;
            }
            if (Parleur.Parle || annonceParle || DateTime.Now < attentif) continue; // ne coupe la parole à personne
            DireAnnonce(EnTexte(aDire.Select(x => x.Texte).ToList(), 3), false);
            aDire.Clear();
        }
    }

    static bool DeVol(AnnonceDite a) { return a.Code == 110 || (a.Code >= 112 && a.Code <= 115) || (a.Code >= 119 && a.Code <= 121) || a.Code == 124 || a.Code == 125 || a.Code == 173 || a.Code == 174; }

    static string EnTexte(List<string> l, int maximum)
    {
        return string.Join(" ", l.Take(maximum).ToArray()) + (l.Count > maximum ? " " + T("annonces_autres").Replace("{n}", (l.Count - maximum).ToString()) : "");
    }

    static int numeroAnnonce;

    static void DireAnnonce(string texte, bool urgente) { DireAnnonce(texte, urgente, false); }

    static void DireAnnonce(string texte, bool urgente, bool cortex)
    {
        int n = ++numeroAnnonce; // toujours appelé par le fil des annonces
        annonceParle = true;
        annonceUrgente = urgente;
        ThreadPool.QueueUserWorkItem(delegate
        {
            OuvrirQuestion(texte);
            bool finie = Parleur.DireEtAttendre(texte, cortex);
            if (n == numeroAnnonce) annonceParle = false;
            if (finie && !enVeille) Question(texte);
        });
    }

    // Jarvis vient de poser une question : on peut répondre sans redire son nom pendant quelques secondes.
    static void Question(string texte)
    {
        SpeechRecognitionEngine o = oreille;
        if (EstQuestion(texte)) { question = true; Ecouter(o, 10, false); }
    }

    // Après une question, seulement « oui » et « non » (sinon « oui » était pris pour « où en est la flotte », essais du 6/12).
    static volatile bool question;
    static bool EstQuestion(string t) { t = t.TrimEnd(); return t.EndsWith("?") || t.EndsWith("？"); }

    // Avec un casque, le micro n'entend pas Jarvis : « oui » / « non » sont écoutés dès qu'il commence sa question
    // et lui coupent la parole (plus besoin d'attendre le bip). Sans casque, il pourrait se répondre à lui-même : rien ne change.
    static void OuvrirQuestion(string texte)
    {
        if (!Reglages.Casque || !EstQuestion(texte)) return;
        question = true;
        parTouche = false;
        attentif = DateTime.Now.AddSeconds(60); // ramené à 10 s par le bip, à la fin de la phrase
        Suites(true);
    }

    // Pas sur le fil principal : c'est lui qui relance l'écoute.
    static void Ecouter(SpeechRecognitionEngine o, int secondes, bool touche)
    {
        if (o == null || fermeture || relance) return;
        // Sans casque, le micro a entendu sa voix : on jette ce son, sinon la réponse se mélange avec.
        relance = true;
        try { o.RecognizeAsyncCancel(); }
        catch (Exception) { relance = false; return; } // oreille fermée entre-temps
        for (int i = 0; i < 25 && relance; i++) Thread.Sleep(20);
        Attendre(secondes, touche);
    }

    static string PhraseAnnonce(string ligne)
    {
        string[] c = ligne.Split('|');
        string p;
        if (c.Length >= 4 && c[1] == "190") return c[3] == "" ? null : Regex.Replace(c[3], @"\bCortex\b", Reglages.NomCortex); // voix de Cortex : texte déjà traduit par le mod
        if (c.Length < 4 || !Textes.TryGetValue("annonce_" + c[1], out p)) return null;
        // « variante ;; variante », tirée au hasard, puis « phrase avec lieu | phrase sans lieu »
        string[] variantes = p.Split(new string[] { ";;" }, StringSplitOptions.RemoveEmptyEntries);
        string[] choix = variantes[hasard.Next(variantes.Length)].Split('|');
        p = (c[2] == "" && choix.Length > 1 ? choix[1] : choix[0]).Trim().Replace("{lieu}", Dit(c[2]));
        if (int.Parse(c[1]) < 100 || c[1] == "150" || c[1] == "155" || c[1] == "156" || c[1] == "169" || c[1] == "172" || c[1] == "170" || c[1] == "180" || c[1] == "181") return p.Replace("{nom}", c[3] == "" ? T("annonce_minerai") : c[3]);
        foreach (string d in c[3].Split(','))
        {
            int i = d.IndexOf('=');
            if (i > 0) p = p.Replace("{" + d.Substring(0, i) + "}", d.StartsWith("arrets") || d.StartsWith("distance") || d.StartsWith("vaisseaux") || d.StartsWith("nombre") || d.StartsWith("objet") ? d.Substring(i + 1) : DureeDite(double.Parse(d.Substring(i + 1), CultureInfo.InvariantCulture)));
        }
        return p;
    }
    static readonly Random hasard = new Random();

    static string DureeDite(double s)
    {
        if (s < 90) return Math.Round(s) + " " + T("duree_s");
        return s < 5400 ? Math.Round(s / 60) + " " + T("duree_min") : Math.Round(s / 3600, 1) + " " + T("duree_h");
    }

    // Nom du jeu -> nom prononçable (chiffres romains...).
    static string Dit(string nom)
    {
        foreach (KeyValuePair<Regex, string> x in Lecture) nom = x.Key.Replace(nom, x.Value);
        return nom.Trim();
    }

    // Coupe d'abord le micro, l'annonce ensuite : l'annonce est donc toujours vraie.
    static void Fermer()
    {
        if (fermeture) return;
        fermeture = true;
        ArreterOreille();
        Journal("Micro coupé, fermeture");
        icone.ShowBalloonTip(8000, Reglages.Nom, Ecrit("hors_ligne_aide"), ToolTipIcon.Info);
        Parleur.DireEtAttendre(Oral("hors_ligne"));
        icone.Visible = false;
        Environment.Exit(0); // même si la fenêtre de réglage est encore ouverte
    }

    static bool DemarrerOreille()
    {
        try
        {
            objetsCharges = false;
            lieuxDe = "";
            lieux.Clear();
            balisesDe = "";
            balises.Clear();
            oreille = NouvelleOreille();
            // En jeu, Windows apprendrait de toutes les conversations et confondrait les mots : il n'apprend que dans la fenêtre de réglage.
            oreille.UpdateRecognizerSetting("AdaptationOn", 0);
            oreille.SetInputToDefaultAudioDevice();
            oreille.SpeechRecognized += Entendu;
            // Bouton « parler » : rien de compris = bip grave, pour ne pas attendre une réponse qui ne viendra pas.
            oreille.SpeechRecognitionRejected += delegate { if (parTouche && DateTime.Now <= attentif && !Parleur.Parle) Bip(330, 110, 2); };
            relance = false;
            enVeille = File.Exists(FichierArret()); // à l'arrêt la dernière fois : reste à l'arrêt
            if (enVeille) Journal("À l'arrêt (comme au dernier lancement)");
            oreille.RecognizeCompleted += delegate(object s, RecognizeCompletedEventArgs a)
            {
                if (!relance || fermeture || s != (object)oreille) return;
                oreille.RecognizeAsync(RecognizeMode.Multiple);
                relance = false;
            };
            oreille.RecognizeAsync(RecognizeMode.Multiple);
            return true;
        }
        catch (Exception e)
        {
            oreille = null;
            Journal("ERREUR " + e.Message);
            MessageBox.Show(Ecrit("sans_micro") + "\n\n" + e.Message, Reglages.Nom);
            return false;
        }
    }

    static void ArreterOreille()
    {
        if (oreille == null) return;
        SpeechRecognitionEngine e = oreille;
        oreille = null;
        e.RecognizeAsyncCancel();
        e.Dispose();
    }

    // ---------- Fichier de langue ----------
    public static string T(string k) { string v; return Textes.TryGetValue(k, out v) ? v : k; }
    public static string Ecrit(string k) { return T(k).Replace("{nom}", Reglages.Nom); }
    public static string Oral(string k) { return T(k).Replace("{nom}", Reglages.Prononce); }
    public static string[] Liste(string k) { return T(k).Split(';').Select(x => x.Trim()).Where(x => x != "").ToArray(); }

    // ---------- Reconnaissance ----------
    static readonly HashSet<Grammar> suites = new HashSet<Grammar>(); // commandes sans le nom, actives juste après « Jarvis »
    static volatile bool relance;      // l'écoute doit repartir dès qu'elle est arrêtée
    static volatile bool enVeille;              // « mets-toi en pause » : n'attend plus que « réveille-toi »
    static bool derniereInfo;          // la dernière commande ne faisait que lire
    static DateTime attentif = DateTime.MinValue; // lu aussi par le fil des annonces, sans conséquence en cas de course

    static string[] Reveils() { return Reglages.Nom == "Jarvis" ? Liste("reveil") : new string[] { Reglages.Nom }; }
    static bool Interpelle(string texte) { return Reveils().Any(x => texte.StartsWith(x, StringComparison.OrdinalIgnoreCase)); }

    public static SpeechRecognitionEngine NouvelleOreille()
    {
        suites.Clear();
        SpeechRecognitionEngine e = new SpeechRecognitionEngine(new CultureInfo(Langue));
        e.EndSilenceTimeout = TimeSpan.FromMilliseconds(600);
        e.EndSilenceTimeoutAmbiguous = TimeSpan.FromMilliseconds(1200);
        e.LoadGrammar(Grammaire("appel", null, true));
        foreach (Commande c in Commandes.Values.Where(x => !ACompleter(x)))
        {
            e.LoadGrammar(Grammaire(c.Cle, new GrammarBuilder(new Choices(c.Phrases)), true));
            e.LoadGrammar(Grammaire(c.Cle, new GrammarBuilder(new Choices(c.Phrases)), false));
        }
        // Commandes suivies d'un nom connu d'avance : liste « noms_<commande> » du fichier de langue.
        foreach (Commande c in Commandes.Values.Where(x => ACompleter(x) && Textes.ContainsKey("noms_" + x.Cle)))
        {
            e.LoadGrammar(GrammaireNoms(c.Cle, NomsFixes(c.Cle), true));
            e.LoadGrammar(GrammaireNoms(c.Cle, NomsFixes(c.Cle), false));
        }
        return e;
    }

    // Commande suivie d'un nom (objet, planète) : son chemin finit par « = ».
    static bool ACompleter(Commande c) { return c.Chemin.EndsWith("="); }

    // « 1-60 » = tous les nombres de 1 à 60.
    static string[] NomsFixes(string cle)
    {
        List<string> l = new List<string>();
        foreach (string x in Liste("noms_" + cle))
        {
            Match m = Regex.Match(x, @"^(\d+)-(\d+)$");
            if (!m.Success) { l.Add(x); continue; }
            for (int i = int.Parse(m.Groups[1].Value); i <= int.Parse(m.Groups[2].Value); i++) l.Add(i.ToString());
        }
        return l.ToArray();
    }

    static Grammar Grammaire(string cle, GrammarBuilder suite, bool reveil)
    {
        GrammarBuilder b = new GrammarBuilder();
        b.Culture = new CultureInfo(Langue);
        if (suite != null) suite.Culture = b.Culture;
        if (reveil) b.Append(new Choices(Reveils()));
        if (suite != null) b.Append(suite);
        Grammar g = new Grammar(b);
        g.Name = cle;
        g.Enabled = reveil;
        if (!reveil) suites.Add(g);
        return g;
    }

    public static Grammar GrammaireNoms(string cle, IEnumerable<string> noms, bool reveil)
    {
        // « combien de X » : X -> nom exact côté jeu (les doublons brut/transformé prennent le premier). « dit|valeur » possible.
        Choices objets = new Choices();
        HashSet<string> vus = new HashSet<string>();
        foreach (string n in noms)
        {
            int barre = n.IndexOf('|');
            string dit = Dit(Regex.Replace(barre < 0 ? n : n.Substring(0, barre), @"\s*\(.*?\)", ""));
            if (dit != "" && vus.Add(dit)) objets.Add(new SemanticResultValue(dit, barre < 0 ? n : n.Substring(barre + 1)));
        }
        GrammarBuilder b = new GrammarBuilder();
        b.Append(new Choices(Commandes[cle].Phrases));
        b.Append(new SemanticResultKey("nom", objets));
        return Grammaire(cle, b, reveil);
    }

    static void ChargerObjets()
    {
        string r = Demander("/noms", 1500);
        if (r == null || !r.StartsWith("NOMS")) return;
        objetsCharges = true;
        try
        {
            List<string> noms = r.Split('\n').Skip(1).Select(x => x.Trim()).Where(x => x != "").ToList();
            // Surnoms du joueur, seulement si l'objet existe dans le jeu.
            foreach (string x in Liste("surnoms_objets").Reverse())
            {
                string vrai = noms.FirstOrDefault(y => string.Equals(y, x.Substring(x.IndexOf('|') + 1).Trim(), StringComparison.OrdinalIgnoreCase));
                if (vrai != null) noms.Insert(0, x.Substring(0, x.IndexOf('|') + 1) + vrai);
            }
            foreach (string cle in Liste("commandes_objets"))
            {
                oreille.LoadGrammarAsync(GrammaireNoms(cle, noms, true));
                oreille.LoadGrammarAsync(GrammaireNoms(cle, noms, false));
            }
            Journal(noms.Count + " objets chargés");
        }
        catch (Exception e) { Journal("Objets : " + e.Message); }
    }

    static void ChargerLieux(string cle, List<string> noms, float poids, List<Grammar> dans = null)
    {
        if (noms.Count == 0) return;
        foreach (bool reveil in new bool[] { true, false })
        {
            Grammar g = GrammaireNoms(cle, noms, reveil);
            g.Weight = poids;
            oreille.LoadGrammar(g);
            (dans ?? lieux).Add(g);
        }
    }

    // « NTR J2159-14 II » peut aussi se dire « NTR deux », en un mot ou lettre par lettre, si aucun autre nom ne donne la même chose.
    static List<string> AvecCourts(List<string> noms, List<string> tous)
    {
        Func<string, string> court = n =>
        {
            string[] m = n.TrimStart('*').Split(' ');
            if (m.Length < 2 || !Regex.IsMatch(m[0], @"^\p{L}{2,}$") || !Regex.IsMatch(m[1], @"\d.*-|\p{L}\d{2}")) return "";
            return m[0] + (m.Length > 2 && Regex.IsMatch(m[m.Length - 1], "^[IVX]+$") ? " " + m[m.Length - 1] : "");
        };
        List<string> l = new List<string>(noms);
        foreach (string n in noms)
        {
            string c = court(n);
            if (c == "" || tous.Count(x => court(x) == c || x.TrimStart('*') == c) > 1) continue;
            l.Add(c + "|" + n);
            string mot = c.Split(' ')[0];
            if (mot.Length <= 4 && mot == mot.ToUpperInvariant()) 
            {
                l.Add(string.Join(" ", mot.Select(x => x.ToString()).ToArray()) + c.Substring(mot.Length) + "|" + n);
                // Les lettres écrites comme on les dit (« enne té erre »).
                string[] dites = Liste("lettres_dites");
                if (dites.Length == 26 && mot.All(x => x >= 'A' && x <= 'Z')) l.Add(string.Join(" ", mot.Select(x => dites[x - 'A']).ToArray()) + c.Substring(mot.Length) + "|" + n);
            }
        }
        return l;
    }

    // Balises du joueur : relues toutes les 30 secondes, car il en pose et en renomme en jouant.
    static void ChargerBalises()
    {
        prochainesBalises = DateTime.Now.AddSeconds(30);
        string r = Demander("/balises?noms=1", 1500);
        if (r == null || !r.StartsWith("BALISES") || r == balisesDe) return;
        balisesDe = r;
        try
        {
            foreach (Grammar g in balises) { suites.Remove(g); oreille.UnloadGrammar(g); }
            balises.Clear();
            List<string> noms = r.Split('\n').Skip(1).Select(x => x.Trim()).Where(x => x != "").ToList();
            foreach (string cle in Liste("commandes_balises")) ChargerLieux(cle, noms, 1f, balises);
            Journal(noms.Count + " noms de balises chargés");
        }
        catch (Exception e) { Journal("Balises : " + e.Message); }
    }

    // Planètes et étoiles de la partie ouverte ; refait si une autre partie est chargée.
    static void ChargerLieux()
    {
        string p = partie, r = Demander("/lieux", 1500);
        if (r == null || !r.StartsWith("LIEUX")) return;
        lieuxDe = p;
        try
        {
            foreach (Grammar g in lieux) { suites.Remove(g); oreille.UnloadGrammar(g); }
            lieux.Clear();
            List<string> noms = r.Split('\n').Skip(1).Select(x => x.Trim()).Where(x => x != "").ToList();
            // « ** » = planète où le joueur a construit, « * » = système connu : préférés aux centaines d'autres noms.
            List<string> miennes = AvecCourts(noms.Where(x => x.StartsWith("**")).Select(x => x.Substring(2)).ToList(), noms);
            List<string> connus = AvecCourts(noms.Where(x => x[0] == '*' && !x.StartsWith("**")).Select(x => x.Substring(1)).ToList(), noms);
            List<string> autres = AvecCourts(noms.Where(x => x[0] != '*').ToList(), noms);
            ChargerLieux("itineraire", miennes, 1f);
            ChargerLieux("itineraire", connus, 0.7f);
            ChargerLieux("itineraire", autres, 0.3f);
            Journal(noms.Count + " planètes et étoiles chargées, dont " + noms.Count(x => x[0] == '*') + " connues");
            string t = Demander("/touches", 1500);
            if (t == null || !t.StartsWith("TOUCHES")) return;
            List<string> touches = t.Split('\n').Skip(1).Select(x => x.Trim().Split('|')).Where(x => x.Length > 2 && x[1] != "").Select(x => x[1] + "|" + x[0]).ToList();
            ChargerLieux("touche", touches, 1f);
            Journal(touches.Count + " touches chargées");
        }
        catch (Exception e) { Journal("Lieux : " + e.Message); }
    }

    // « Attaque » tout court, sans son nom : seulement par le bouton. Sinon « oui » peut être pris pour « attaque ».
    static void Suites(bool actives) { foreach (Grammar g in suites) g.Enabled = actives && (parTouche || g.Name != "flotte_proche") && (!question || g.Name == "oui" || g.Name == "non" || g.Name == "stop"); }

    static void Bip(int hz, int ms, int fois)
    {
        ThreadPool.QueueUserWorkItem(delegate { for (int i = 0; i < fois; i++) Console.Beep(hz, ms); });
    }

    // Exigence selon le risque : « Jarvis » seul ne fait qu'un bip, « stop » ne fait que le taire.
    // En plein combat, un ordre à la flotte passe un peu plus facilement.
    public static float SeuilPour(string cle) { return Reglages.Seuil - (cle == "flotte_proche" ? -0.05f : cle == "stop" ? 0.13f : cle == "appel" ? 0.1f : DateTime.Now >= FinCombat ? 0f : cle.StartsWith("flotte") ? 0.07f : Array.IndexOf(floues, cle) >= 0 ? -0.2f : 0f); }
    // En plein combat, ces ordres courts sont surtout des ordres de flotte mal entendus (« scanne la ruche » pris pour « la menace »).
    static readonly string[] floues = { "menace", "sphere", "filon", "minerais", "energie", "recherche", "goulots" };
    static DateTime FinCombat = DateTime.MinValue; // renouvelée tant que le mod signale un combat

    static void Entendu(object s, SpeechRecognizedEventArgs e)
    {
        if (oreille == null) return;
        string cle = e.Result.Grammar.Name;
        if (!Interpelle(e.Result.Text) && DateTime.Now > attentif) { Suites(false); return; }
        // On ne note que les phrases adressées à Jarvis, jamais le reste de la conversation.
        // « 0.45 [cle] texte (durée) » : la clé de la commande comprise, pour que Cortex voie quelles commandes se confondent.
        Journal(e.Result.Confidence.ToString("0.00", CultureInfo.InvariantCulture) + " [" + cle + "] " + e.Result.Text + Duree(e.Result));
        // À l'arrêt : seulement « réveille-toi », la touche « parler », ou la réponse à une question qu'elle a provoquée.
        if (enVeille && cle != "fin_veille" && DateTime.Now > attentif) return;
        bool ordreTouche = parTouche && DateTime.Now <= attentif;
        if (!ordreTouche && DateTime.Now < sourd && (cle == "appel" || e.Result.Confidence < Reglages.Seuil)) return;
        // La tolérance du combat ne vaut que si l'ordre commence par son nom.
        // Avec la touche, on est plus tolérant, SAUF pour les ordres à la flotte (11/12 : « cap vers la dernière planète »,
        // phrase inconnue, pris pour « lance la flotte » à 0,56 et la flotte est sortie).
        if (e.Result.Confidence < (ordreTouche ? (cle.StartsWith("flotte") ? SeuilPour(cle) : Reglages.Seuil - 0.2f) : cle.StartsWith("flotte") && !Interpelle(e.Result.Text) ? Reglages.Seuil : SeuilPour(cle)))
        {
            // Presque compris : double bip grave. Plus bas, c'est sans doute une conversation : silence.
            if ((ordreTouche || e.Result.Confidence >= Reglages.Seuil - 0.2f) && !Parleur.Parle) Bip(330, 110, 2);
            return;
        }
        if (cle == "stop") { Parleur.Taire(); return; }
        if (cle == "veille" || cle == "fin_veille")
        {
            Veille(cle == "veille");
            return;
        }
        // « Annule » pendant qu'il lit une information : c'est pour le faire taire, pas pour défaire l'ordre d'avant.
        if (cle == "annuler" && Parleur.Parle && derniereInfo && Interpelle(e.Result.Text)) { Parleur.Taire(); return; }
        // Avec un casque, la réponse à sa question lui coupe la parole (pas besoin d'attendre le bip).
        bool reponse = question && Reglages.Casque && (cle == "oui" || cle == "non");
        if (Parleur.Parle)
        {
            // Un nouvel ordre qui commence par son nom lui coupe la parole. Le reste est ignoré : il pourrait s'entendre lui-même.
            if (!reponse && (!ordreTouche && !Interpelle(e.Result.Text) || (cle == "appel" && e.Result.Confidence < Reglages.Seuil + 0.1f))) return;
            Parleur.Taire();
        }
        question = false; // la question est réglée (réponse, ou nouvel ordre avec son nom)
        if (cle == "manuel") { attentif = DateTime.MinValue; Suites(false); Manuel.Ouvrir(); return; }
        if (cle == "reglages")
        {
            // Après l'événement : on ne coupe pas l'écoute depuis l'intérieur de sa propre reconnaissance.
            attentif = DateTime.MinValue;
            Suites(false);
            if (ouvrirReglages != null) principal.Post(delegate { ouvrirReglages(); }, null);
            return;
        }
        if (cle == "appel")
        {
            // Un bip plutôt qu'un mot : on peut enchaîner sans lui couper la parole.
            Attendre(8, ordreTouche);
            return;
        }
        attentif = DateTime.MinValue;
        Suites(false);
        Commande c = Commandes[cle];
        string chemin = c.Chemin;
        derniereInfo = !Regex.IsMatch(chemin, @"^/(itineraire\?|graines\?cap|oui|annuler|combat\?ordre=(mode|quitter|lancer|attaquer|rappeler|rentrer|evasion))");
        if (ACompleter(c)) chemin += Uri.EscapeDataString((string)e.Result.Semantics["nom"].Value);
        ThreadPool.QueueUserWorkItem(delegate
        {
            string r = Demander(chemin, 12000);
            string dit = r == null ? Oral("pas_de_reponse") : PourLecture(r, c.Lignes);
            if (Reglages.Reponses) Journal("Réponse : " + dit);
            OuvrirQuestion(dit);
            if (Parleur.DireEtAttendre(dit)) Question(dit);
        });
    }

    class Client : WebClient
    {
        public int Delai;
        protected override WebRequest GetWebRequest(Uri a)
        {
            WebRequest r = base.GetWebRequest(a);
            r.Timeout = Delai;
            return r;
        }
    }

    static string Demander(string chemin, int delai)
    {
        try
        {
            using (Client w = new Client())
            {
                w.Delai = delai;
                w.Proxy = null;
                w.Encoding = Encoding.UTF8;
                return w.DownloadString(Adresse + chemin);
            }
        }
        catch (WebException) { return null; }
    }

    // Transforme un résumé texte en phrase agréable à écouter.
    static string PourLecture(string r, int lignes)
    {
        List<string> l = r.Split('\n').Select(x => x.TrimEnd()).Where(x => x != "" && !x.StartsWith("    ") && !x.StartsWith("(+")).ToList();
        if (l.Count > 1) l.RemoveAt(0); // titre
        string t = string.Join(". ", l.Take(lignes).Select(x => x.TrimStart('-', ' ')).ToArray());
        foreach (KeyValuePair<Regex, string> x in Lecture) t = x.Key.Replace(t, x.Value);
        // Les mots en capitales seraient épelés.
        return Regex.Replace(t, @"\b\p{Lu}{3,}\b", m => !Regex.IsMatch(m.Value, "[AEIOUYÀÂÉÈÊÎÔÙÛ]") ? m.Value : m.Value.Substring(0, 1) + m.Value.Substring(1).ToLowerInvariant());
    }

    public static void Journal(string s)
    {
        try
        {
            string f = Path.Combine(Donnees, "JarvisVoix.log");
            if (File.Exists(f) && new FileInfo(f).Length > 200000) File.Delete(f);
            File.AppendAllText(f, DateTime.Now.ToString("HH:mm:ss ") + s + "\r\n", Encoding.UTF8);
            // Historique jour par jour (Zikfreed, 10/12) : gardé, pour suivre la reconnaissance dans le temps (/voix de Cortex).
            string h = Path.Combine(Path.Combine(Donnees, "Historique"), "Voix");
            Directory.CreateDirectory(h);
            File.AppendAllText(Path.Combine(h, DateTime.Now.ToString("yyyy-MM-dd") + ".txt"), DateTime.Now.ToString("HH:mm:ss ") + s + "\r\n", Encoding.UTF8);
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }

    // ---------- Tests sans micro ----------
    static SpeechRecognitionEngine OreilleDeTest()
    {
        SpeechRecognitionEngine e = NouvelleOreille();
        e.UpdateRecognizerSetting("AdaptationOn", 0); // les voix de synthèse ne doivent pas dérégler le profil de l'utilisateur
        foreach (string cle in Liste("commandes_objets")) e.LoadGrammar(GrammaireNoms(cle, Liste("test_objets"), true));
        e.LoadGrammar(GrammaireNoms("itineraire", AvecCourts(Liste("test_lieux").ToList(), Liste("test_lieux").ToList()), true));
        return e;
    }

    static StreamWriter Sortie()
    {
        StreamWriter w = new StreamWriter(Path.Combine(Donnees, "JarvisVoix-test.txt"), false, new UTF8Encoding(true));
        w.AutoFlush = true;
        return w;
    }

    static int Test()
    {
        using (StreamWriter w = Sortie())
        using (SpeechRecognitionEngine e = OreilleDeTest())
            foreach (string v in Parleur.Voix(Langue))
            {
                int ok = 0, total = 0, faux = 0;
                foreach (Commande c in Commandes.Values)
                    foreach (string p in c.Phrases.Concat(c.Cle == "itineraire" ? Liste("test_lieux").Select(x => "> " + x) : new string[0]))
                    {
                        // « > nom » : essai de chaque lieu avec la première formule.
                        string lieu = p.StartsWith("> ") ? p.Substring(2) : T("test_lieu");
                        string phrase = Reglages.Nom + ", " + (p.StartsWith("> ") ? c.Phrases[0] : p) + (Liste("commandes_objets").Contains(c.Cle) ? " " + T("test_objet") : c.Cle == "itineraire" ? " " + Dit(lieu) : ACompleter(c) ? " " + NomsFixes(c.Cle)[Math.Min(7, NomsFixes(c.Cle).Length - 1)].Split('|')[0] : "");
                        RecognitionResult r = Reconnaitre(e, phrase, v);
                        total++;
                        if (r != null && r.Grammar.Name == c.Cle && r.Confidence >= SeuilPour(c.Cle) && (c.Cle != "itineraire" || (string)r.Semantics["nom"].Value == lieu)) ok++;
                        else w.WriteLine("RATÉ  " + phrase + " -> " + Decrire(r));
                    }
                foreach (string p in Liste("test_leurres"))
                {
                    RecognitionResult r = Reconnaitre(e, p, v);
                    if (r != null && r.Confidence >= SeuilPour(r.Grammar.Name)) { faux++; w.WriteLine("FAUX  " + p + " -> " + Decrire(r)); }
                }
                w.WriteLine(v + " : " + ok + "/" + total + " phrases reconnues, " + faux + " faux déclenchement(s)");
            }
        return 0;
    }

    // Rejoue hors ligne les enregistrements du dossier « voix-test ».
    static int Rejouer()
    {
        using (StreamWriter w = Sortie())
        using (SpeechRecognitionEngine e = OreilleDeTest())
            foreach (string f in Directory.GetFiles(Path.Combine(Donnees, "voix-test"), "*.wav").OrderBy(x => x))
            {
                e.SetInputToWaveFile(f);
                w.WriteLine(Path.GetFileNameWithoutExtension(f) + " -> " + Decrire(e.Recognize()));
                e.SetInputToNull();
            }
        return 0;
    }

    static string Duree(RecognitionResult r) { return r.Audio == null ? "" : " (" + r.Audio.Duration.TotalSeconds.ToString("0.0", CultureInfo.InvariantCulture) + " s)"; }
    static string Decrire(RecognitionResult r) { return r == null ? "rien" : r.Grammar.Name + " « " + r.Text + " » " + r.Confidence.ToString("0.00") + Duree(r); }

    static RecognitionResult Reconnaitre(SpeechRecognitionEngine e, string phrase, string voix)
    {
        using (MemoryStream m = new MemoryStream(Parleur.Synthese(phrase, voix, false)))
        {
            e.SetInputToWaveStream(m);
            RecognitionResult r = e.Recognize();
            e.SetInputToNull();
            return r;
        }
    }
}
