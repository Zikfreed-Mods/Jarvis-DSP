// Jarvis Launcher : petit programme à part, léger, qu'on peut s'envoyer (Discord...) sans connaître GitHub.
// Langue en haut (ses textes à lui seulement : « 06 Langues\<code>\Launcher.txt », glissés dans le .exe),
// puis Jouer, Configurer Jarvis (nom, micro), Configurer Cortex, Configurer les voix, Paramètres, Installer / Mettre à jour, Mode d'emploi (Jarvis / Cortex).
// Sans r2modman : il crée le profil (BepInEx depuis Thunderstore), pose les deux fichiers de BepInEx dans le dossier du jeu
// et lance le jeu par Steam avec ce profil, comme « 04 Lancer DSP avec Jarvis.cmd ».
// Internet seulement sur clic : Installer, Mettre à jour, Vérifier (ou case cochée). Compatible C# 5.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Reflection;
using System.Speech.Recognition;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using Microsoft.Win32;

// ---------- Langues du launcher (dans le .exe) ----------
static class Textes
{
    public class Langue { public string Code, Culture, Nom, Aide = "", AideCortex = ""; public readonly Dictionary<string, string> T = new Dictionary<string, string>(); }

#if THUNDERSTORE
    const string SectionAide = "mode_emploi_r2modman"; // installé par r2modman : pas d'installation ni de mise à jour ici
#else
    const string SectionAide = "mode_emploi";
#endif
    public static readonly List<Langue> Toutes = Charger("Launcher");
    // Modes d'emploi : les langues du launcher, plus celles qui n'ont que le mode d'emploi (ko, ru : « Aide.<code>.txt »,
    // Zikfreed 11/12 : qu'ils comprennent ce qu'ils lisent, en attendant leur voix).
    public static readonly List<Langue> Guides = Toutes.Concat(Charger("Aide")).ToList();
    public static Langue Choisie;
    public static string GuideDemande = ""; // --image f.png aide ko : photo du mode d'emploi coréen

    static List<Langue> Charger(string prefixe)
    {
        List<Langue> l = new List<Langue>();
        Assembly a = Assembly.GetExecutingAssembly();
        foreach (string r in a.GetManifestResourceNames().OrderBy(x => x))
        {
            Match m = Regex.Match(r, "^" + prefixe + @"\.([a-z-]+)\.txt$");
            if (!m.Success) continue;
            Langue g = new Langue { Code = m.Groups[1].Value };
            string section = "";
            StringBuilder aide = new StringBuilder();
            StringBuilder aideCortex = new StringBuilder();
            using (StreamReader s = new StreamReader(a.GetManifestResourceStream(r), Encoding.UTF8))
                for (string brut = s.ReadLine(); brut != null; brut = s.ReadLine())
                {
                    string ligne = brut.TrimEnd();
                    if (ligne.StartsWith("[") && ligne.EndsWith("]")) { section = ligne.Trim('[', ']'); continue; }
                    if (section == SectionAide) { aide.AppendLine(ligne); continue; }
                    if (section == "mode_emploi_cortex") { aideCortex.AppendLine(ligne); continue; }
                    if (section.StartsWith("mode_emploi")) continue;
                    if (ligne == "" || ligne[0] == '#') continue;
                    int i = ligne.IndexOf('=');
                    if (i < 1) continue;
                    string k = ligne.Substring(0, i).Trim(), v = ligne.Substring(i + 1).Trim();
                    if (section == "reglages" && k == "langue") g.Culture = v;
                    else if (section == "textes") g.T[k] = v;
                }
            g.Aide = aide.ToString().Trim();
            g.AideCortex = aideCortex.ToString().Trim();
            System.Globalization.CultureInfo c = new System.Globalization.CultureInfo(g.Culture ?? g.Code);
            while (!c.Parent.Equals(System.Globalization.CultureInfo.InvariantCulture)) c = c.Parent;
            g.Nom = char.ToUpper(c.NativeName[0], c) + c.NativeName.Substring(1);
            l.Add(g);
        }
        return l;
    }

    public static void Choisir(string code)
    {
        Choisie = Toutes.FirstOrDefault(x => x.Code == code) ?? Toutes.FirstOrDefault(x => x.Code == "fr") ?? Toutes.First();
    }

    // Texte dans la langue choisie, sinon en français, sinon la clé ; {nom} = nom de l'assistant.
    public static string E(string k)
    {
        string v;
        if (!Choisie.T.TryGetValue(k, out v))
        {
            Langue fr = Toutes.FirstOrDefault(x => x.Code == "fr");
            if (fr == null || !fr.T.TryGetValue(k, out v)) v = k;
        }
        return v.Replace("{nom}", Reglages.Get("nom", "Jarvis"));
    }
}

// ---------- Réglages partagés avec la voix : « 08 Réglages.txt » (on ne réécrit que les clés touchées) ----------
static class Reglages
{
    static string Fichier { get { return Path.Combine(Lanceur.Donnees, "08 Réglages.txt"); } }
    static List<string> lignes;

    static void Lire() { if (lignes == null) lignes = File.Exists(Fichier) ? File.ReadAllLines(Fichier, Encoding.UTF8).ToList() : new List<string>(); }

    public static string Get(string k, string defaut)
    {
        Lire();
        foreach (string l in lignes)
        {
            int i = l.IndexOf('=');
            if (i > 0 && l[0] != '#' && l.Substring(0, i).Trim() == k) { string v = l.Substring(i + 1).Trim(); return v != "" ? v : defaut; }
        }
        return defaut;
    }

    public static bool Oui(string k, bool defaut) { return Get(k, defaut ? "oui" : "non") == "oui"; }

    public static void Set(string k, string v)
    {
        Lire();
        for (int n = 0; n < lignes.Count; n++)
        {
            int i = lignes[n].IndexOf('=');
            if (i > 0 && lignes[n][0] != '#' && lignes[n].Substring(0, i).Trim() == k) { lignes[n] = k + " = " + v; return; }
        }
        lignes.Add(k + " = " + v);
    }

    public static void Set(string k, bool v) { Set(k, v ? "oui" : "non"); }

    public static void Sauver()
    {
        Directory.CreateDirectory(Lanceur.Donnees);
        File.WriteAllLines(Fichier, lignes, Encoding.UTF8);
        lignes = null;
        Lanceur.DireALaVoix("relire"); // la voix, si elle tourne, reprend les cases tout de suite
    }
}

static class Style
{
    public static readonly Color Fond = Color.FromArgb(18, 28, 38), Bleu = Color.FromArgb(40, 120, 200), Gris = Color.FromArgb(60, 72, 84),
        Vert = Color.FromArgb(44, 138, 99), Pale = Color.FromArgb(170, 185, 200),
        Violet = Color.FromArgb(112, 84, 170),
        Orange = Color.FromArgb(217, 119, 87); // Cortex : l'orange d'Anthropic (idée de Zikfreed, 11/12)

    public static string E(string k) { return Textes.E(k); }

    public static void Fenetre(Form f, string titre, int largeur, int hauteur)
    {
        f.Text = titre;
        f.Font = new Font("Segoe UI", 13);
        f.ClientSize = new Size(largeur, hauteur);
        f.StartPosition = FormStartPosition.CenterScreen;
        f.FormBorderStyle = FormBorderStyle.FixedDialog;
        f.MaximizeBox = false;
        f.MinimizeBox = false;
        f.BackColor = Fond;
        f.ForeColor = Color.White;
        try { f.Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }
    }

    public static Button Bouton(Control dans, string t, int x, int y, int l, int h, Color c)
    {
        Button b = new Button();
        b.SetBounds(x, y, l, h);
        b.Text = t;
        b.BackColor = c;
        b.FlatStyle = FlatStyle.Flat;
        b.Font = new Font("Segoe UI", h > 50 ? 16 : 12, FontStyle.Bold);
        dans.Controls.Add(b);
        return b;
    }

    public static Label Texte(Control dans, string t, int x, int y, int l, int h, float taille, FontStyle s, ContentAlignment a)
    {
        Label e = new Label();
        e.SetBounds(x, y, l, h);
        e.Text = t;
        e.Font = new Font("Segoe UI", taille, s);
        e.TextAlign = a;
        dans.Controls.Add(e);
        return e;
    }

    public static CheckBox Case(Control dans, string t, int x, int y, int l, bool coche)
    {
        CheckBox c = new CheckBox();
        c.SetBounds(x, y, l, 34);
        c.Text = t;
        c.Checked = coche;
        dans.Controls.Add(c);
        return c;
    }

    public static LinkLabel Lien(Control dans, string t, int x, int y, int l, string url)
    {
        LinkLabel e = new LinkLabel();
        e.SetBounds(x, y, l, 30);
        e.Text = t;
        e.LinkColor = Color.LightSkyBlue;
        e.Font = new Font("Segoe UI", 11);
        e.LinkClicked += delegate { Process.Start(url); };
        dans.Controls.Add(e);
        return e;
    }

    // Image d'une fenêtre, pour vérifier la mise en page sans l'ouvrir à l'écran de quelqu'un.
    public static void Photo(Form f, string fichier)
    {
        f.Show();
        Application.DoEvents();
        using (Bitmap b = new Bitmap(f.Width, f.Height))
        {
            f.DrawToBitmap(b, new Rectangle(0, 0, f.Width, f.Height));
            b.Save(fichier);
        }
    }
}

// ---------- Fenêtre principale ----------
class FenetreLauncher : Form
{
    readonly Button installer;
    readonly Label etat, nouvelle;

    public FenetreLauncher()
    {
        Style.Fenetre(this, Style.E("titre"), 900, 850);
        // Les langues d'abord, chacune écrite dans sa langue : on sait sur quoi on clique avant de lire le reste.
        int n = Math.Max(1, Textes.Toutes.Count), ecart = n > 4 ? 10 : 15, l = Math.Min(260, (850 - (n - 1) * ecart) / n), x = (900 - (n * l + (n - 1) * ecart)) / 2;
        // Le plus long nom de langue doit tenir dans son bouton : la police rétrécit quand il y a beaucoup de langues.
        float taille = 22;
        while (taille > 11 && Textes.Toutes.Any(z => TextRenderer.MeasureText(z.Nom, new Font("Segoe UI", taille, FontStyle.Bold)).Width > l - 14)) taille -= 1;
        foreach (Textes.Langue g in Textes.Toutes)
        {
            Textes.Langue ici = g;
            Button b = Style.Bouton(this, g.Nom, x, 25, l, 80, g == Textes.Choisie ? Style.Bleu : Style.Gris);
            b.Font = new Font("Segoe UI", taille, FontStyle.Bold);
            b.Click += delegate { Langue(ici); };
            x += l + ecart;
        }
        Button jouer = Style.Bouton(this, Style.E("jouer"), 150, 135, 600, 90, Style.Vert);
        jouer.Font = new Font("Segoe UI", 24, FontStyle.Bold);
        jouer.Click += delegate { if (Lanceur.Jouer(this)) Close(); };
        Button configurer = Style.Bouton(this, Style.E("configurer"), 150, 245, 600, 64, Style.Bleu);
        configurer.Click += delegate { Lanceur.Configurer(this); };
        // « Configurer Cortex », en orange, juste sous « Configurer Jarvis » (Zikfreed, 11/12) ; grisé sans Cortex.
        Installation.Profil pc = Installation.Courant();
        bool avecCortex = pc != null && pc.Cortex != null;
        Button cortex = Style.Bouton(this, Style.E("cortex"), 150, 325, 600, 64, avecCortex ? Style.Orange : Style.Gris);
        cortex.Click += delegate
        {
            Installation.Profil p = Installation.Courant();
            if (p == null || p.Cortex == null) { MessageBox.Show(this, Style.E(Lanceur.CortexAbsent), Style.E("titre")); return; }
            using (FenetreCortex f = new FenetreCortex()) f.ShowDialog(this);
        };
        // « Configurer les voix » : Jarvis et Cortex au même endroit (Zikfreed, 11/12).
        Button voix = Style.Bouton(this, Style.E("voix_bouton"), 150, 405, 600, 64, Style.Violet);
        voix.Click += delegate { using (FenetreVoix f = new FenetreVoix()) f.ShowDialog(this); };
        Button parametres = Style.Bouton(this, Style.E("parametres"), 150, 485, 600, 64, Style.Gris);
        parametres.Click += delegate { using (FenetreParametres f = new FenetreParametres()) f.ShowDialog(this); };
        int y = 565;
#if !THUNDERSTORE
        installer = Style.Bouton(this, "", 150, y, 600, 64, Style.Gris);
        installer.Click += delegate { using (FenetreInstallation f = new FenetreInstallation()) f.ShowDialog(this); Etat(); };
        y += 80;
#else
        Height -= 80; // pas de bouton « Installer / Mettre à jour » : r2modman s'en charge
#endif
        Button aide = Style.Bouton(this, Style.E("mode_emploi"), 150, y, 600, 64, Style.Gris);
        aide.Click += delegate { using (FenetreAide f = new FenetreAide()) f.ShowDialog(this); };
        etat = Style.Texte(this, "", 25, y + 80, 850, 60, 12, FontStyle.Regular, ContentAlignment.MiddleCenter);
        etat.ForeColor = Style.Pale;
        nouvelle = Style.Texte(this, "", 25, y + 140, 850, 40, 12, FontStyle.Bold, ContentAlignment.MiddleCenter);
        nouvelle.ForeColor = Color.LightGreen;
        Etat();
        ActiveControl = jouer;
#if !THUNDERSTORE
        // « Vérifier à l'ouverture » coché : une seule question à GitHub.
        if (Reglages.Oui("maj_lancement", false))
        {
            Thread t = new Thread(delegate()
            {
                string erreur;
                Installation.Version v = Installation.Derniere(out erreur);
                Installation.Profil p = Installation.Courant();
                if (v != null && (p == null || p.Jarvis == null || Installation.PlusRecente(v.Jarvis, p.Jarvis)))
                    try { BeginInvoke((Action)delegate { nouvelle.Text = Style.E("maj_dispo").Replace("{version}", v.Jarvis); installer.BackColor = Style.Vert; }); }
                    catch (InvalidOperationException) { }
            });
            t.IsBackground = true;
            t.Start();
        }
#endif
    }

    // « Installer » tant que Jarvis n'est dans aucun profil, « Mettre à jour » ensuite.
    void Etat()
    {
        Installation.Profil p = Installation.Courant();
        bool installe = p != null && p.Jarvis != null;
        if (installer != null)
        {
            installer.Text = Style.E(installe ? "mettre_a_jour" : "installer");
            installer.BackColor = installe ? Style.Gris : Style.Vert;
        }
        string v = Style.E("version").Replace("{version}", VersionJarvis.Voix) + "\n";
        v += installe ? Style.E("installe").Replace("{profil}", p.Nom).Replace("{version}", p.Jarvis + (p.Cortex != null ? " + Cortex " + p.Cortex : ""))
                      : Style.E("pas_installe");
        etat.Text = v;
    }

    // La langue de la fenêtre est aussi celle de la voix. Sans reconnaissance vocale dans Windows, on prévient (mais on change quand même :
    // il faut pouvoir lire la fenêtre).
    void Langue(Textes.Langue g)
    {
        if (g == Textes.Choisie) return;
        string culture = g.Culture ?? g.Code;
        if (!SpeechRecognitionEngine.InstalledRecognizers().Any(r => r.Culture.Name.Equals(culture, StringComparison.OrdinalIgnoreCase)))
        {
            Textes.Langue avant = Textes.Choisie;
            Textes.Choisie = g;
            MessageBox.Show(this, Style.E("langue_absente").Replace("{langue}", g.Nom + " (" + culture + ")"), Style.E("titre"));
            Textes.Choisie = avant;
        }
        Reglages.Set("langue", g.Code);
        Reglages.Sauver();
        Lanceur.DireALaVoix("langue " + g.Code);
        Lanceur.Rouvrir(this);
    }
}

class FenetreParametres : Form
{
    readonly CheckBox combat, accueil, reprendre, manuel, casque, direct, majLancement;

    readonly Label raccourciEtat;

    public FenetreParametres()
    {
        Style.Fenetre(this, Style.E("parametres"), 860, 500);
        combat = Style.Case(this, Style.E("par_combat"), 40, 20, 780, Reglages.Oui("ordres_combat", true));
        accueil = Style.Case(this, Style.E("par_accueil"), 40, 58, 780, Reglages.Oui("fenetre_demarrage", true));
        reprendre = Style.Case(this, Style.E("par_reprendre"), 40, 96, 780, Reglages.Oui("reprendre_partie", false));
        manuel = Style.Case(this, Style.E("par_manuel"), 40, 134, 780, Reglages.Oui("manuel", true));
        casque = Style.Case(this, Style.E("par_casque"), 40, 172, 780, Reglages.Oui("casque", false));
        ToolTip bulle = new ToolTip { AutoPopDelay = 20000, InitialDelay = 300 };
        bulle.SetToolTip(casque, Style.E("par_casque_aide"));
        direct = Style.Case(this, Style.E("par_direct"), 40, 222, 780, Reglages.Oui("launcher_direct", false));
        Button raccourci = Style.Bouton(this, Style.E("par_raccourci"), 40, 262, 420, 44, Style.Bleu);
        raccourciEtat = Style.Texte(this, "", 475, 262, 345, 44, 10.5f, FontStyle.Regular, ContentAlignment.MiddleLeft);
        raccourciEtat.ForeColor = Color.LightGreen;
        raccourci.Click += delegate
        {
            string erreur = Lanceur.Raccourci();
            raccourciEtat.ForeColor = erreur == null ? Color.LightGreen : Color.Orange;
            raccourciEtat.Text = erreur ?? Style.E("par_raccourci_fait");
        };

#if !THUNDERSTORE
        Style.Texte(this, Style.E("par_maj"), 40, 330, 780, 34, 14, FontStyle.Bold, ContentAlignment.MiddleLeft);
        majLancement = Style.Case(this, Style.E("par_maj_lancement"), 40, 368, 780, Reglages.Oui("maj_lancement", false));
        int y = 430;
#else
        int y = 330; // les mises à jour passent par r2modman
        Height -= 100;
#endif
        Button ok = Style.Bouton(this, Style.E("ok"), 660, y, 160, 44, Style.Bleu);
        ok.Click += delegate { Close(); };
        FormClosing += delegate { Appliquer(); };
    }

    void Appliquer()
    {
        Reglages.Set("ordres_combat", combat.Checked);
        Reglages.Set("fenetre_demarrage", accueil.Checked);
        Reglages.Set("reprendre_partie", reprendre.Checked);
        Reglages.Set("manuel", manuel.Checked);
        Reglages.Set("casque", casque.Checked);
        Reglages.Set("launcher_direct", direct.Checked);
        if (majLancement != null) Reglages.Set("maj_lancement", majLancement.Checked);
        Reglages.Sauver();
    }
}

// « Configurer Cortex » (Zikfreed, 11/12) : choisir son IA, voir ce qui manque, puis copier la phrase de branchement (ou, sans IA, « Installer et connecter » ouvre l'IA dans le dossier
// « Jarvis IA » avec « Bonjour » déjà envoyé). Aucun token au lancement du jeu : l'IA ne tourne que si le joueur l'ouvre.
class FenetreCortex : Form
{
    class IA { public string Code, Nom, Commande, Page, Lancer; }
    static readonly IA[] Toutes =
    {
        new IA { Code = "claude", Nom = "Claude (Anthropic) — Claude Code", Commande = "claude", Page = "https://claude.com/claude-code", Lancer = "claude \"{p}\"" },
        new IA { Code = "codex", Nom = "ChatGPT (OpenAI) — Codex", Commande = "codex", Page = "https://github.com/openai/codex", Lancer = "codex \"{p}\"" },
        new IA { Code = "qwen", Nom = "Qwen (Alibaba) — Qwen Code", Commande = "qwen", Page = "https://github.com/QwenLM/qwen-code", Lancer = "qwen -i \"{p}\"" },
    };

    readonly ComboBox choix;
    readonly Label mod, ia, jeu, suite;
    readonly System.Windows.Forms.Timer minuterie = new System.Windows.Forms.Timer { Interval = 2000 };
    bool attend, remplit;

    public static string DossierIA() { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), @"Dyson Sphere Program\Jarvis IA"); }

    public FenetreCortex()
    {
        Style.Fenetre(this, Style.E("cortex_titre"), 900, 760);
        Label t = Style.Texte(this, Style.E("cortex_titre"), 25, 15, 850, 44, 18, FontStyle.Bold, ContentAlignment.MiddleCenter);
        t.ForeColor = Style.Orange;
        // Son nom (Zikfreed, 11/12 : on renomme Jarvis, on doit pouvoir renommer Cortex). La voix le dit à la place de « Cortex ».
        Style.Texte(this, Style.E("cortex_nom"), 40, 72, 160, 36, 13, FontStyle.Bold, ContentAlignment.MiddleLeft);
        TextBox nom = new TextBox { Text = Reglages.Get("nom_cortex", "Cortex"), Font = new Font("Segoe UI", 13) };
        nom.SetBounds(200, 72, 300, 36);
        nom.Leave += delegate { string n = nom.Text.Trim(); Reglages.Set("nom_cortex", n != "" ? n : "Cortex"); Reglages.Sauver(); };
        Controls.Add(nom);
        FormClosing += delegate { string n = nom.Text.Trim(); if (n != Reglages.Get("nom_cortex", "Cortex")) { Reglages.Set("nom_cortex", n != "" ? n : "Cortex"); Reglages.Sauver(); } };
        mod = Ligne(118); jeu = Ligne(152);
        // Chemin principal (Zikfreed, 11/12 : la fenêtre noire ne plaît pas) : copier une phrase et la coller dans l'IA qu'on utilise déjà.
        Style.Texte(this, Style.E("cortex_coller"), 40, 196, 820, 56, 12.5f, FontStyle.Regular, ContentAlignment.MiddleLeft);
        TextBox phrase = new TextBox { ReadOnly = true, Multiline = true, Text = Style.E("cortex_phrase"), Font = new Font("Segoe UI", 12), BackColor = Color.FromArgb(28, 40, 52), ForeColor = Color.White };
        phrase.SetBounds(40, 256, 820, 56);
        Controls.Add(phrase);
        Button copier = Style.Bouton(this, Style.E("cortex_copier_phrase"), 150, 324, 600, 72, Style.Orange);
        copier.Font = new Font("Segoe UI", 18, FontStyle.Bold);
        copier.Click += delegate
        {
            try { Clipboard.SetText(phrase.Text); } catch (Exception) { }
            copier.Text = Style.E("cortex_copie");
            attend = true;
            suite.ForeColor = Style.Pale;
            suite.Font = new Font("Segoe UI", 12);
            suite.Text = Style.E("cortex_attente_coller");
        };
        suite = Style.Texte(this, "", 40, 402, 820, 50, 12, FontStyle.Regular, ContentAlignment.MiddleCenter);
        suite.ForeColor = Style.Pale;
        Label note = Style.Texte(this, Style.E("cortex_permission") + "\n" + Style.E("cortex_web"), 40, 456, 820, 64, 10.5f, FontStyle.Regular, ContentAlignment.MiddleLeft);
        note.ForeColor = Style.Pale;
        // Chemin des débutants : installer et connecter Claude Code (ou une autre IA) dans une fenêtre de commande.
        Label d = Style.Texte(this, Style.E("cortex_debutant"), 40, 538, 820, 34, 13, FontStyle.Bold, ContentAlignment.MiddleLeft);
        d.ForeColor = Style.Orange;
        choix = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 12) };
        choix.SetBounds(40, 578, 440, 34);
        Controls.Add(choix);
        RemplirIA();
        choix.SelectedIndexChanged += delegate
        {
            if (remplit) return;
            if (choix.SelectedIndex == choix.Items.Count - 1) // « Autre IA… » (toujours la dernière)
            {
                if (!DemanderAutre()) { RemplirIA(); return; }
            }
            else { Reglages.Set("ia_cortex", Choisie.Code); Reglages.Sauver(); }
            RemplirIA(); Etat();
        };
        Button initier = Style.Bouton(this, Style.E("cortex_debutant_bouton"), 495, 575, 365, 40, Style.Gris);
        initier.Click += delegate { Initier(); };
        ia = Style.Texte(this, "", 40, 618, 820, 30, 11, FontStyle.Regular, ContentAlignment.MiddleLeft);
        Button ok = Style.Bouton(this, Style.E("ok"), 700, 695, 160, 44, Style.Bleu);
        ok.Click += delegate { Close(); };
        minuterie.Tick += delegate { Etat(); };
        minuterie.Start();
        Shown += delegate { ActiveControl = copier; };
        FormClosed += delegate { minuterie.Stop(); };
        Etat();
    }

    // L'IA « Autre… » retenue dans les réglages (nom et commande).
    static IA Autre()
    {
        string c = Reglages.Get("ia_cortex_commande", "");
        return c == "" ? null : new IA { Code = "autre", Nom = Reglages.Get("ia_cortex_nom", c), Commande = c.Split(' ')[0], Page = "https://github.com/Zikfreed-Mods/Jarvis-DSP", Lancer = c + " \"{p}\"" };
    }

    void RemplirIA()
    {
        remplit = true;
        choix.Items.Clear();
        foreach (IA x in Toutes) choix.Items.Add(x.Nom);
        IA a = Autre();
        if (a != null) choix.Items.Add(a.Nom); // l'IA ajoutée par le joueur, s'il y en a une
        choix.Items.Add(Style.E("cortex_ia_autre"));
        string garde = Reglages.Get("ia_cortex", "claude");
        choix.SelectedIndex = garde == "autre" && a != null ? Toutes.Length : Math.Max(0, Array.FindIndex(Toutes, x => x.Code == garde));
        remplit = false;
    }

    // Petite fenêtre : le nom de l'IA et la commande qui la lance (par exemple « gemini »).
    bool DemanderAutre()
    {
        using (Form f = new Form())
        {
            Style.Fenetre(f, Style.E("cortex_ia_autre"), 700, 320);
            Style.Texte(f, Style.E("cortex_autre_nom"), 25, 25, 200, 34, 12, FontStyle.Regular, ContentAlignment.MiddleLeft);
            TextBox nom = new TextBox { Font = new Font("Segoe UI", 12) };
            nom.SetBounds(230, 25, 440, 34);
            f.Controls.Add(nom);
            Style.Texte(f, Style.E("cortex_autre_commande"), 25, 75, 200, 34, 12, FontStyle.Regular, ContentAlignment.MiddleLeft);
            TextBox commande = new TextBox { Font = new Font("Segoe UI", 12) };
            commande.SetBounds(230, 75, 440, 34);
            f.Controls.Add(commande);
            Label aide = Style.Texte(f, Style.E("cortex_autre_aide"), 25, 118, 650, 120, 10.5f, FontStyle.Regular, ContentAlignment.MiddleLeft);
            aide.ForeColor = Style.Pale;
            Button ok = Style.Bouton(f, Style.E("ok"), 510, 255, 160, 44, Style.Bleu);
            ok.DialogResult = DialogResult.OK;
            f.AcceptButton = ok;
            if (f.ShowDialog(this) != DialogResult.OK || commande.Text.Trim() == "") return false;
            Reglages.Set("ia_cortex_commande", commande.Text.Trim());
            Reglages.Set("ia_cortex_nom", nom.Text.Trim() != "" ? nom.Text.Trim() : commande.Text.Trim());
            Reglages.Set("ia_cortex", "autre");
            Reglages.Sauver();
            return true;
        }
    }

    // Voix installées dans Windows pour cette langue (les mêmes que celles de la voix de Jarvis : Speech_OneCore).
    public static List<string> VoixInstallees(string langue)
    {
        List<string> l = new List<string>();
        try
        {
            using (RegistryKey k = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Speech_OneCore\Voices\Tokens"))
                if (k != null)
                    foreach (string n in k.GetSubKeyNames())
                        using (RegistryKey a = k.OpenSubKey(n + @"\Attributes"))
                        {
                            if (a == null) continue;
                            string nom = a.GetValue("Name") as string, lcid = a.GetValue("Language") as string;
                            if (nom == null || lcid == null) continue;
                            int code;
                            if (!int.TryParse(lcid.Split(';')[0], System.Globalization.NumberStyles.HexNumber, null, out code)) continue;
                            try { if (!new System.Globalization.CultureInfo(code).TwoLetterISOLanguageName.Equals(langue.Substring(0, 2), StringComparison.OrdinalIgnoreCase)) continue; }
                            catch (ArgumentException) { continue; }
                            l.Add(nom.Replace("Microsoft ", ""));
                        }
        }
        catch (Exception) { }
        return l.Distinct().OrderBy(x => x).ToList();
    }

    IA Choisie { get { return choix.SelectedIndex >= 0 && choix.SelectedIndex < Toutes.Length ? Toutes[choix.SelectedIndex] : (Autre() ?? Toutes[0]); } }

    Label Ligne(int y) { return Style.Texte(this, "", 40, y, 820, 34, 12.5f, FontStyle.Regular, ContentAlignment.MiddleLeft); }

    static void Montrer(Label l, bool bon, string oui, string non)
    {
        l.Text = (bon ? "✓  " : "✗  ") + (bon ? oui : non);
        l.ForeColor = bon ? Color.LightGreen : Color.Orange;
    }

    // L'IA installée : dans le PATH, ou là où ses installateurs la posent.
    static string Trouver(string commande)
    {
        List<string> dossiers = (Environment.GetEnvironmentVariable("PATH") ?? "").Split(';').Where(x => x.Trim() != "").ToList();
        dossiers.Add(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), @".local\bin"));
        dossiers.Add(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "npm"));
        foreach (string d in dossiers)
            foreach (string ext in new[] { ".exe", ".cmd", ".bat" })
                try { string f = Path.Combine(d.Trim(), commande + ext); if (File.Exists(f)) return f; } catch (ArgumentException) { }
        return null;
    }

    // Le mod répond « BRANCHE|oui » quand une IA a lu /guide (alors le jeu a dit « Cortex en ligne »).
    static string Demander(string chemin)
    {
        try
        {
            HttpWebRequest r = (HttpWebRequest)WebRequest.Create("http://127.0.0.1:8770/" + chemin);
            r.Timeout = 800; r.Proxy = null;
            using (WebResponse w = r.GetResponse())
            using (StreamReader s = new StreamReader(w.GetResponseStream(), Encoding.UTF8)) return s.ReadToEnd();
        }
        catch (Exception) { return null; }
    }

    void Etat()
    {
        Installation.Profil p = Installation.Courant();
        Montrer(mod, p != null && p.Cortex != null, Style.E("cortex_etat_mod").Replace("{version}", p != null ? p.Cortex ?? "" : ""), Style.E(Lanceur.CortexAbsent));
        Montrer(ia, Trouver(Choisie.Commande) != null, Style.E("cortex_etat_ia").Replace("{ia}", Choisie.Nom), Style.E("cortex_etat_ia_non").Replace("{ia}", Choisie.Nom));
        bool lance = Process.GetProcessesByName("DSPGAME").Length > 0;
        Montrer(jeu, lance, Style.E("cortex_etat_jeu"), Style.E("cortex_etat_jeu_non"));
        // Branché depuis le lancement du jeu (une IA a lu /guide) : on le montre, qu'on vienne de copier la phrase ou non.
        if (lance)
        {
            string r = Demander("branche");
            if (r != null && r.StartsWith("BRANCHE|oui")) { attend = false; suite.Text = Style.E("cortex_branche"); suite.ForeColor = Color.LightGreen; suite.Font = new Font("Segoe UI", 16, FontStyle.Bold); }
        }
    }

    void Initier()
    {
        IA x = Choisie;
        if (Trouver(x.Commande) == null) { Process.Start(x.Page); return; }
        string d = DossierIA();
        if (!File.Exists(Path.Combine(d, "CLAUDE.md"))) { MessageBox.Show(this, Style.E("cortex_etat_dossier_non"), Style.E("cortex_titre")); return; }
        ProcessStartInfo i = new ProcessStartInfo("cmd.exe", "/k " + x.Lancer.Replace("{p}", Style.E("cortex_bonjour")));
        i.WorkingDirectory = d;
        i.UseShellExecute = false; // nouvelle console quand même (le launcher n'en a pas)
        // Rien hérité d'une session Claude Code qui aurait ouvert le launcher (ligne « Transcript saving is off », connexion).
        foreach (string k in i.EnvironmentVariables.Keys.Cast<string>().ToList())
            if (k.StartsWith("CLAUDE_CODE", StringComparison.OrdinalIgnoreCase) || k.Equals("CLAUDECODE", StringComparison.OrdinalIgnoreCase)) i.EnvironmentVariables.Remove(k);
        Process.Start(i);
        attend = true;
        suite.ForeColor = Style.Pale;
        suite.Text = Style.E("cortex_attente");
    }
}

// « Configurer les voix » (Zikfreed, 11/12) : la voix de Jarvis (et son effet radio) et celle de Cortex au même endroit,
// chacune avec « Écouter ». Jamais la même voix pour les deux : si Jarvis prend celle de Cortex, Cortex repasse en automatique.
// Appelée à grandir (voix à télécharger, autres langues).
class FenetreVoix : Form
{
    readonly ComboBox jarvis, cortex;
    readonly CheckBox radio;
    readonly List<string> toutes = FenetreCortex.VoixInstallees(Reglages.Get("langue", "fr"));

    public FenetreVoix()
    {
        Style.Fenetre(this, Style.E("voix_titre"), 900, 470);
        Style.Texte(this, Style.E("voix_titre"), 25, 15, 850, 44, 18, FontStyle.Bold, ContentAlignment.MiddleCenter);
        // Jarvis
        Label lj = Style.Texte(this, Reglages.Get("nom", "Jarvis"), 40, 80, 160, 36, 14, FontStyle.Bold, ContentAlignment.MiddleLeft);
        lj.ForeColor = Color.LightSkyBlue;
        jarvis = Liste(200, 80, 300);
        foreach (string v in toutes) jarvis.Items.Add(v);
        jarvis.SelectedItem = Reglages.Get("voix", toutes.FirstOrDefault() ?? "");
        if (jarvis.SelectedIndex < 0 && jarvis.Items.Count > 0) jarvis.SelectedIndex = 0;
        radio = Style.Case(this, Style.E("voix_radio"), 515, 81, 200, Reglages.Get("effet", "radio") == "radio");
        Button ej = Style.Bouton(this, Style.E("cortex_ecouter"), 730, 78, 130, 40, Style.Gris);
        ej.Click += delegate { Lanceur.Ecouter(Jarvis, Style.E("voix_exemple_jarvis").Replace("{nom}", Reglages.Get("nom", "Jarvis")), radio.Checked); };
        // Cortex
        Label lc = Style.Texte(this, Reglages.Get("nom_cortex", "Cortex"), 40, 140, 160, 36, 14, FontStyle.Bold, ContentAlignment.MiddleLeft);
        lc.ForeColor = Style.Orange;
        cortex = Liste(200, 140, 500);
        RemplirCortex();
        Button ec = Style.Bouton(this, Style.E("cortex_ecouter"), 730, 138, 130, 40, Style.Gris);
        ec.Click += delegate { Lanceur.Ecouter(Cortex, Style.E("cortex_exemple").Replace("Cortex", Reglages.Get("nom_cortex", "Cortex")), false); };
        Installation.Profil p = Installation.Courant();
        if (p == null || p.Cortex == null) { cortex.Enabled = false; ec.Enabled = false; }
        Label regle = Style.Texte(this, Style.E("voix_regle"), 40, 192, 820, 50, 11, FontStyle.Regular, ContentAlignment.MiddleLeft);
        regle.ForeColor = Style.Pale;
        jarvis.SelectedIndexChanged += delegate
        {
            Reglages.Set("voix", Jarvis);
            if (Reglages.Get("voix_cortex", "") == Jarvis) Reglages.Set("voix_cortex", ""); // Cortex repasse en automatique
            Reglages.Sauver();
            RemplirCortex();
        };
        radio.CheckedChanged += delegate { Reglages.Set("effet", radio.Checked ? "radio" : "normal"); Reglages.Sauver(); };
        cortex.SelectedIndexChanged += delegate { Reglages.Set("voix_cortex", cortex.SelectedIndex <= 0 ? "" : (string)cortex.SelectedItem); Reglages.Sauver(); };
        // Plus de voix
        Style.Texte(this, Style.E("voix_plus_titre"), 40, 260, 820, 34, 14, FontStyle.Bold, ContentAlignment.MiddleLeft);
        Label plusAide = Style.Texte(this, Style.E("voix_plus_aide"), 40, 296, 600, 70, 11, FontStyle.Regular, ContentAlignment.MiddleLeft);
        plusAide.ForeColor = Style.Pale;
        Button plus = Style.Bouton(this, Style.E("cortex_plus_voix"), 660, 306, 200, 50, Style.Gris);
        plus.Click += delegate { try { Process.Start("ms-settings:speech"); } catch (Exception) { } };
        Button ok = Style.Bouton(this, Style.E("ok"), 700, 405, 160, 44, Style.Bleu);
        ok.Click += delegate { Close(); };
    }

    string Jarvis { get { return jarvis.SelectedItem as string ?? ""; } }

    // « Automatique » = Cortex choisit lui-même une autre voix que Jarvis.
    string Cortex
    {
        get
        {
            if (cortex.SelectedIndex > 0) return (string)cortex.SelectedItem;
            return toutes.FirstOrDefault(x => x != Jarvis && !x.StartsWith("Hortense")) ?? toutes.FirstOrDefault(x => x != Jarvis) ?? Jarvis;
        }
    }

    ComboBox Liste(int x, int y, int l)
    {
        ComboBox c = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 13) };
        c.SetBounds(x, y, l, 36);
        Controls.Add(c);
        return c;
    }

    void RemplirCortex()
    {
        string garde = Reglages.Get("voix_cortex", "");
        cortex.Items.Clear();
        cortex.Items.Add(Style.E("cortex_voix_auto"));
        foreach (string v in toutes) if (v != Jarvis) cortex.Items.Add(v);
        cortex.SelectedIndex = Math.Max(0, cortex.Items.IndexOf(garde));
    }
}

class FenetreAide : Form
{
    public FenetreAide()
    {
        Style.Fenetre(this, Style.E("mode_emploi"), 900, 720);
        TextBox t = new TextBox();
        t.Multiline = true;
        t.ReadOnly = true;
        t.ScrollBars = ScrollBars.Vertical;
        t.SetBounds(25, 80, 850, 540);
        t.BackColor = Color.FromArgb(28, 40, 52);
        t.ForeColor = Color.White;
        t.Font = new Font("Segoe UI", 12);
        Controls.Add(t);
        // Deux modes d'emploi (Zikfreed, 11/12) : Jarvis (installer, utiliser) et Cortex (installer, brancher son IA).
        Button bj = Style.Bouton(this, "Jarvis", 25, 15, 200, 50, Style.Bleu), bc = Style.Bouton(this, "Cortex", 240, 15, 200, 50, Style.Gris);
        // La langue du mode d'emploi seulement (8 langues ; celle du launcher et de la voix ne change pas).
        ComboBox langue = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 13) };
        langue.SetBounds(625, 22, 250, 36);
        foreach (Textes.Langue g in Textes.Guides) langue.Items.Add(g.Nom);
        // Celle du launcher ; mais un Windows en coréen ou en russe ouvre directement le mode d'emploi dans sa langue.
        string windows = System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
        Textes.Langue propre = Textes.Guides.FirstOrDefault(x => x.Code == Textes.GuideDemande) ?? Textes.Guides.FirstOrDefault(x => x.Code == windows && !Textes.Toutes.Contains(x));
        langue.SelectedIndex = Math.Max(0, Textes.Guides.IndexOf(propre ?? Textes.Choisie));
        Controls.Add(langue);
        bool surCortex = false;
        Action<bool> montrer = delegate (bool cortex)
        {
            surCortex = cortex;
            Textes.Langue g = Textes.Guides[Math.Max(0, langue.SelectedIndex)];
            t.Text = (cortex ? g.AideCortex : g.Aide).Replace("\r\n", "\n").Replace("\n", "\r\n");
            bj.BackColor = cortex ? Style.Gris : Style.Bleu;
            bc.BackColor = cortex ? Style.Orange : Style.Gris;
            t.SelectionStart = 0; t.SelectionLength = 0;
        };
        bj.Click += delegate { montrer(false); };
        bc.Click += delegate { montrer(true); };
        langue.SelectedIndexChanged += delegate { montrer(surCortex); };
        montrer(false);
        Button r2 = Style.Bouton(this, Style.E("aide_r2modman"), 25, 640, 300, 50, Style.Gris);
        r2.Click += delegate { Process.Start("https://thunderstore.io/c/dyson-sphere-program/p/ebkr/r2modman/"); };
        Button versions = Style.Bouton(this, Style.E("aide_versions"), 340, 640, 300, 50, Style.Gris);
        versions.Click += delegate { Process.Start(Installation.PageVersions); };
        Button ok = Style.Bouton(this, Style.E("ok"), 715, 640, 160, 50, Style.Bleu);
        ok.Click += delegate { Close(); };
        Shown += delegate { t.SelectionStart = 0; t.SelectionLength = 0; ok.Focus(); };
    }
}

#if !THUNDERSTORE
class FenetreInstallation : Form
{
    readonly ComboBox profils = new ComboBox();
    readonly RadioButton seul = new RadioButton(), avecCortex = new RadioButton();
    readonly Label etat, retour;
    readonly Button verifier, installer;
    Installation.Version derniere;
    volatile bool ferme;

    public FenetreInstallation()
    {
        Style.Fenetre(this, Style.E("installer"), 820, 620);
        Style.Texte(this, Style.E("ins_profil"), 40, 25, 200, 34, 13, FontStyle.Regular, ContentAlignment.MiddleLeft);
        profils.SetBounds(240, 25, 540, 34);
        profils.DropDownStyle = ComboBoxStyle.DropDownList;
        Controls.Add(profils);
        seul.SetBounds(40, 75, 740, 34);
        seul.Text = Style.E("ins_jarvis");
        avecCortex.SetBounds(40, 112, 740, 34);
        avecCortex.Text = Style.E("ins_cortex");
        Controls.Add(seul);
        Controls.Add(avecCortex);
        etat = Style.Texte(this, "", 40, 160, 740, 60, 12, FontStyle.Regular, ContentAlignment.MiddleLeft);
        verifier = Style.Bouton(this, Style.E("ins_verifier"), 40, 230, 740, 70, Style.Bleu);
        verifier.Click += delegate { Verifier(); };
        retour = Style.Texte(this, "", 40, 310, 740, 60, 12, FontStyle.Bold, ContentAlignment.MiddleLeft);
        Style.Lien(this, Style.E("ins_page"), 40, 370, 740, Installation.PageVersions);
        installer = Style.Bouton(this, "", 40, 410, 740, 70, Style.Vert);
        installer.Click += delegate { Installer(); };
        Label antivirus = Style.Texte(this, Style.E("ins_antivirus"), 40, 495, 740, 100, 10.5f, FontStyle.Regular, ContentAlignment.TopLeft);
        antivirus.ForeColor = Style.Pale;

        // Les profils qui ont BepInEx ; sans aucun, le profil « Jarvis » sera créé à l'installation.
        List<Installation.Profil> liste = Installation.Profils();
        if (!liste.Any(p => p.Nom == "Jarvis")) liste.Add(Installation.ProfilJarvis());
        foreach (Installation.Profil p in liste) profils.Items.Add(p);
        Installation.Profil courant = Installation.Courant();
        profils.SelectedItem = courant != null ? liste.FirstOrDefault(p => p.Dossier == courant.Dossier) : liste.FirstOrDefault(p => p.Nom == "Jarvis");
        if (profils.SelectedIndex < 0) profils.SelectedIndex = 0;
        profils.SelectedIndexChanged += delegate { Choix(); };
        FormClosing += delegate { ferme = true; };
        Choix();
    }

    Installation.Profil Choisi { get { return profils.SelectedItem as Installation.Profil; } }

    void Choix()
    {
        Installation.Profil p = Choisi;
        if (p == null) return;
        avecCortex.Checked = p.Cortex != null;
        seul.Checked = p.Cortex == null;
        etat.Text = p.Jarvis == null ? Style.E("pas_installe")
            : Style.E("installe").Replace("{profil}", p.Nom).Replace("{version}", p.Jarvis + (p.Cortex != null ? " + Cortex " + p.Cortex : ""));
        installer.Text = Style.E(p.Jarvis == null ? "ins_installer" : "ins_mettre_a_jour");
        installer.BackColor = Style.Vert;
    }

    void Ecran(Action a) { try { if (!ferme) BeginInvoke(a); } catch (InvalidOperationException) { } }

    void Montrer(Installation.Version v, string erreur)
    {
        if (v == null) { retour.ForeColor = Color.Orange; retour.Text = erreur; return; }
        Installation.Profil p = Choisi;
        bool neuve = p == null || p.Jarvis == null || Installation.PlusRecente(v.Jarvis, p.Jarvis)
            || (v.Cortex != null && p.Cortex != null && Installation.PlusRecente(v.Cortex, p.Cortex));
        string nom = v.Jarvis + (v.Cortex != null ? " + Cortex " + v.Cortex : "");
        retour.ForeColor = neuve ? Color.LightGreen : Color.White;
        retour.Text = Style.E(neuve ? "ins_nouvelle" : "ins_a_jour").Replace("{version}", nom);
        // Déjà à jour : le bouton reste là (réinstaller répare un fichier abîmé), mais en gris.
        if (p != null && p.Jarvis != null)
        {
            installer.Text = Style.E(neuve ? "ins_mettre_a_jour" : "ins_reinstaller");
            installer.BackColor = neuve ? Style.Vert : Style.Gris;
        }
    }

    void Verifier()
    {
        verifier.Enabled = false;
        retour.ForeColor = Color.White;
        retour.Text = Style.E("ins_verif_en_cours");
        Thread t = new Thread(delegate()
        {
            string erreur;
            Installation.Version v = Installation.Derniere(out erreur);
            Ecran(delegate { verifier.Enabled = true; derniere = v; Montrer(v, erreur); });
        });
        t.IsBackground = true;
        t.Start();
    }

    // Un seul clic : profil créé si besoin, dernière version cherchée si besoin, téléchargée, puis installée.
    void Installer()
    {
        Installation.Profil p = Choisi;
        if (p == null) return;
        bool cortex = avecCortex.Checked;
        installer.Enabled = verifier.Enabled = profils.Enabled = false;
        retour.ForeColor = Color.White;
        retour.Text = Style.E("ins_verif_en_cours");
        Thread t = new Thread(delegate()
        {
            string erreur = null;
            Installation.Version v = derniere;
            if (v == null) v = Installation.Derniere(out erreur);
            // Sans Internet, le paquet décompressé à côté du launcher suffit pour Jarvis (pas pour Cortex).
            if (v == null && !Installation.PaquetLocal()) { Ecran(delegate { Fin(erreur); }); return; }
            if (cortex && p.Cortex == null && (v == null || v.ZipCortex == null)) { Ecran(delegate { Fin(Style.E("ins_cortex_absent")); }); return; }
            if (!File.Exists(Path.Combine(p.Dossier, @"BepInEx\core\BepInEx.dll")))
            {
                Ecran(delegate { retour.Text = Style.E("ins_bepinex"); });
                if (!Installation.CreerProfil(p.Dossier, out erreur)) { Ecran(delegate { Fin(erreur); }); return; }
            }
            Ecran(delegate { retour.Text = Style.E("ins_telecharge"); });
            // Le paquet décompressé à côté du launcher est pris s'il n'est pas plus vieux que la version en ligne.
            bool local = Installation.PaquetLocal() && (v == null || !Installation.PlusRecente(v.Jarvis, VersionJarvis.Voix));
            bool ok = Installation.Preparer(p, v, cortex, local, out erreur);
            Ecran(delegate
            {
                if (!ok) { Fin(erreur); return; }
                bool jeu = Process.GetProcessesByName("DSPGAME").Length > 0;
                MessageBox.Show(this, Style.E(jeu ? "ins_jeu_ouvert" : "ins_ferme"), Style.E("titre"));
                if (!jeu) Environment.Exit(0); // libère le launcher : le script d'installation le remplace puis le rouvre
                Close();
            });
        });
        t.IsBackground = true;
        t.Start();
    }

    void Fin(string erreur)
    {
        installer.Enabled = verifier.Enabled = profils.Enabled = true;
        retour.ForeColor = Color.Orange;
        retour.Text = erreur;
    }
}
#endif

// ---------- Le launcher : où sont les choses, lancer le jeu, la voix, le raccourci ----------
static class Lanceur
{
    public static readonly string Ici = AppDomain.CurrentDomain.BaseDirectory.TrimEnd('\\');
    public static string Donnees = TrouverDonnees();
    public const int AppSteam = 1366540;
#if THUNDERSTORE
    public const string CortexAbsent = "cortex_absent_r2modman"; // pas de bouton « Installer » ici : Cortex s'installe avec le launcher de GitHub
#else
    public const string CortexAbsent = "cortex_absent";
#endif

    // Comme la voix : « donnees.txt » à côté d'elle (ou du launcher) peut indiquer un autre dossier. Sinon %APPDATA%\Jarvis DSP.
    static string TrouverDonnees()
    {
        foreach (string d in new string[] { Ici, DossierVoix() })
        {
            if (d == null) continue;
            string f = Path.Combine(d, "donnees.txt");
            try { if (File.Exists(f)) { string v = File.ReadAllText(f, Encoding.UTF8).Trim(); if (v != "") return v; } }
            catch (IOException) { }
        }
        return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Jarvis DSP");
    }

    // La voix : à côté du launcher (paquet, ou dossier de développement), sinon dans le profil.
    public static string DossierVoix()
    {
        if (File.Exists(Path.Combine(Ici, "JarvisVoix.exe"))) return Ici;
        Installation.Profil p = Installation.Courant();
        if (p == null) return null;
        string plugins = Path.Combine(p.Dossier, @"BepInEx\plugins");
        if (!Directory.Exists(plugins)) return null;
        string f = Directory.GetFiles(plugins, "JarvisVoix.exe", SearchOption.AllDirectories).FirstOrDefault();
        return f != null ? Path.GetDirectoryName(f) : null;
    }

    public static void DireALaVoix(string message)
    {
        try { using (UdpClient u = new UdpClient()) { byte[] b = Encoding.ASCII.GetBytes(message); u.Send(b, b.Length, new IPEndPoint(IPAddress.Loopback, 8771)); } }
        catch (Exception) { }
    }

    public static void Rouvrir(Form f)
    {
        Process.Start(Application.ExecutablePath, "--fenetre");
        Environment.Exit(0);
    }

    // « Écouter » : la voix (JarvisVoix.exe) dit la phrase avec cette voix, puis se ferme.
    public static void Ecouter(string voix, string texte, bool radio)
    {
        string d = DossierVoix();
        if (d == null) { MessageBox.Show(Style.E("voix_absente"), Style.E("titre")); return; }
        Process.Start(Path.Combine(d, "JarvisVoix.exe"), "--ecouter \"" + voix + "\" \"" + texte.Replace("\"", "") + "\"" + (radio ? " radio" : ""));
    }

    // Essai du micro : dans la voix elle-même (reconnaissance de Windows).
    public static void Configurer(Form f)
    {
        if (Process.GetProcessesByName("JarvisVoix").Length > 0) { DireALaVoix("configurer"); return; }
        string d = DossierVoix();
        if (d == null) { MessageBox.Show(f, Style.E("voix_absente"), Style.E("titre")); return; }
        Process.Start(Path.Combine(d, "JarvisVoix.exe"), "--configurer");
    }

    static string Steam()
    {
        string s = Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam", "SteamPath", null) as string;
        if (s == null) return null;
        s = s.Replace('/', '\\');
        return File.Exists(Path.Combine(s, "steam.exe")) ? s : null;
    }

    // Dossier du jeu : la bibliothèque Steam qui a son « appmanifest ».
    public static string DossierJeu()
    {
        string steam = Steam();
        if (steam == null) return null;
        List<string> bibliotheques = new List<string> { steam };
        string vdf = Path.Combine(steam, @"steamapps\libraryfolders.vdf");
        if (File.Exists(vdf))
            foreach (Match m in Regex.Matches(File.ReadAllText(vdf), "\"path\"\\s+\"([^\"]+)\""))
                bibliotheques.Add(m.Groups[1].Value.Replace(@"\\", @"\"));
        foreach (string b in bibliotheques.Distinct(StringComparer.OrdinalIgnoreCase))
        {
            string acf = Path.Combine(b, @"steamapps\appmanifest_" + AppSteam + ".acf");
            if (!File.Exists(acf)) continue;
            Match m = Regex.Match(File.ReadAllText(acf), "\"installdir\"\\s+\"([^\"]+)\"");
            string d = Path.Combine(b, @"steamapps\common\" + (m.Success ? m.Groups[1].Value : "Dyson Sphere Program"));
            if (File.Exists(Path.Combine(d, "DSPGAME.exe"))) return d;
        }
        return null;
    }

    // Lance le jeu avec le profil où est Jarvis, comme « 04 Lancer DSP avec Jarvis.cmd ». Vrai si le jeu démarre.
    public static bool Jouer(IWin32Window f)
    {
        string titre = Style.E("titre");
        if (Process.GetProcessesByName("DSPGAME").Length > 0) { MessageBox.Show(f, Style.E("jeu_deja"), titre); return false; }
        Installation.Profil p = Installation.Courant();
        if (p == null || p.Jarvis == null) { MessageBox.Show(f, Style.E("jouer_pas_installe"), titre); return false; }
        string steam = Steam();
        if (steam == null) { MessageBox.Show(f, Style.E("steam_introuvable"), titre); return false; }
        string jeu = DossierJeu();
        if (jeu == null) { MessageBox.Show(f, Style.E("jeu_introuvable"), titre); return false; }
        // Les deux fichiers de BepInEx (« doorstop ») dans le dossier du jeu, comme r2modman. Jamais écrasés s'ils y sont déjà.
        if (!File.Exists(Path.Combine(jeu, "winhttp.dll")))
        {
            if (f != null && MessageBox.Show(f, Style.E("fichiers_jeu"), titre, MessageBoxButtons.YesNo) != DialogResult.Yes) return false;
            try
            {
                foreach (string n in new string[] { "winhttp.dll", "doorstop_config.ini" })
                    if (File.Exists(Path.Combine(p.Dossier, n)) && !File.Exists(Path.Combine(jeu, n))) File.Copy(Path.Combine(p.Dossier, n), Path.Combine(jeu, n));
            }
            catch (Exception e) { MessageBox.Show(f, Style.E("ins_erreur").Replace("{erreur}", e.Message), titre); return false; }
        }
        Process.Start(Path.Combine(steam, "steam.exe"), "-applaunch " + AppSteam + " --doorstop-enable true --doorstop-target \""
            + Path.Combine(p.Dossier, @"BepInEx\core\BepInEx.Preloader.dll") + "\"");
        // Le mod lance la voix posée à côté de lui. Sans voix dans le profil (installation de développement par 03), celle d'ici, comme le 04.
        string plugins = Path.Combine(p.Dossier, @"BepInEx\plugins");
        if (File.Exists(Path.Combine(Ici, "JarvisVoix.exe")) && Directory.Exists(plugins) && Directory.GetFiles(plugins, "JarvisVoix.exe", SearchOption.AllDirectories).Length == 0)
            Process.Start(Path.Combine(Ici, "JarvisVoix.exe"));
        // Pour la voix : jeu lancé d'ici, inutile de rouvrir le launcher quand elle démarre.
        try { Directory.CreateDirectory(Donnees); File.WriteAllText(Path.Combine(Donnees, "Lancé par le launcher.txt"), DateTime.Now.ToString("s")); }
        catch (IOException) { }
        return true;
    }

    // Raccourci « Jarvis DSP » sur le bureau, vers ce launcher (celui du profil s'il y est), avec l'icône du jeu.
    public static string Raccourci()
    {
        try
        {
            string cible = Application.ExecutablePath;
            Installation.Profil p = Installation.Courant();
            if (p != null && Directory.Exists(Path.Combine(p.Dossier, @"BepInEx\plugins")))
            {
                string l = Directory.GetFiles(Path.Combine(p.Dossier, @"BepInEx\plugins"), "Jarvis Launcher.exe", SearchOption.AllDirectories).FirstOrDefault();
                if (l != null) cible = l;
            }
            string lnk = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "Jarvis DSP.lnk");
            Type t = Type.GetTypeFromProgID("WScript.Shell");
            object shell = Activator.CreateInstance(t);
            object r = t.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, shell, new object[] { lnk });
            Type rt = r.GetType();
            rt.InvokeMember("TargetPath", BindingFlags.SetProperty, null, r, new object[] { cible });
            rt.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, r, new object[] { Path.GetDirectoryName(cible) });
            string jeu = DossierJeu();
            if (jeu != null) rt.InvokeMember("IconLocation", BindingFlags.SetProperty, null, r, new object[] { Path.Combine(jeu, "DSPGAME.exe") + ",0" });
            rt.InvokeMember("Description", BindingFlags.SetProperty, null, r, new object[] { "Dyson Sphere Program + Jarvis" });
            rt.InvokeMember("Save", BindingFlags.InvokeMethod, null, r, null);
            return null;
        }
        catch (Exception e) { return Style.E("ins_erreur").Replace("{erreur}", e.Message); }
    }

    public static void Journal(string t)
    {
        try { Directory.CreateDirectory(Donnees); File.AppendAllText(Path.Combine(Donnees, "Mise à jour.log"), DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " " + t + "\r\n", Encoding.UTF8); }
        catch (IOException) { }
    }

    [STAThread]
    static int Main(string[] args)
    {
        Application.EnableVisualStyles();
        Textes.Choisir(Reglages.Get("langue", "fr"));
        if (args.Length >= 2 && args[0] == "--image") // --image fichier.png [launcher|parametres|installation|aide] [fr|en|zh|de|es|ja]
        {
            string page = args.Length > 2 ? args[2] : "launcher";
            if (args.Length > 3) Textes.Choisir(args[3]);
            if (args.Length > 3) Textes.GuideDemande = args[3];
            using (Form f = page == "parametres" ? new FenetreParametres() : page == "cortex" ? new FenetreCortex() : page == "voix" ? new FenetreVoix() :
#if !THUNDERSTORE
                page == "installation" ? new FenetreInstallation() :
#endif
                page == "aide" ? (Form)new FenetreAide() : new FenetreLauncher()) Style.Photo(f, args[1]);
            return 0;
        }
        bool premier;
        using (Mutex m = new Mutex(true, "JarvisLauncherDSP", out premier))
        {
            if (!premier && args.Contains("--fenetre")) try { premier = m.WaitOne(8000); } catch (AbandonedMutexException) { premier = true; }
            if (!premier) return 0; // déjà ouvert
#if !THUNDERSTORE
            if (args.Contains("--installe")) Installation.Bilan();
            else
#endif
            // Raccourci en « lancement direct » : le jeu démarre sans la fenêtre, sauf touche Maj enfoncée.
            if (!args.Contains("--fenetre") && Reglages.Oui("launcher_direct", false) && (Control.ModifierKeys & Keys.Shift) == 0)
            {
                Installation.Profil p = Installation.Courant();
                if (p != null && p.Jarvis != null && Process.GetProcessesByName("DSPGAME").Length == 0 && Jouer(null)) return 0;
            }
            Application.Run(new FenetreLauncher());
        }
        return 0;
    }
}

// ---------- Profils, versions, GitHub, BepInEx, installation ----------
static class Installation
{
    public const string Depot = "Zikfreed-Mods/Jarvis-DSP";
    public const string PageVersions = "https://github.com/" + Depot + "/releases";

    public class Profil
    {
        public string Nom, Dossier, Jarvis, Cortex; // versions installées, null si absent
        public override string ToString()
        {
            if (!File.Exists(Path.Combine(Dossier, @"BepInEx\core\BepInEx.dll"))) return Nom + "   " + Style.E("ins_nouveau");
            return Nom + (Jarvis != null ? "   (Jarvis " + Jarvis + (Cortex != null ? " + Cortex " + Cortex : "") + ")" : "");
        }
    }

    public class Version { public string Jarvis, Cortex, ZipJarvis, ZipCortex; }

    static string R2modman { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), @"r2modmanPlus-local\DysonSphereProgram\profiles"); } }

    // Profil « Jarvis » au format de r2modman : celui-ci le retrouvera si le joueur l'installe un jour.
    public static Profil ProfilJarvis() { return new Profil { Nom = "Jarvis", Dossier = Path.Combine(R2modman, "Jarvis") }; }

    // Profils qui ont BepInEx (r2modman et Thunderstore Mod Manager rangent leurs profils au même format).
    public static List<Profil> Profils()
    {
        string ad = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        List<Profil> l = new List<Profil>();
        foreach (string b in new string[] { R2modman, Path.Combine(ad, @"Thunderstore Mod Manager\DataFolder\DysonSphereProgram\profiles") })
        {
            if (!Directory.Exists(b)) continue;
            foreach (string d in Directory.GetDirectories(b).OrderBy(x => x))
            {
                if (!File.Exists(Path.Combine(d, @"BepInEx\core\BepInEx.dll"))) continue;
                Profil p = new Profil { Nom = Path.GetFileName(d), Dossier = d };
                p.Jarvis = VersionDe(d, "JarvisDSP.dll");
                p.Cortex = VersionDe(d, "JarvisCortex.dll");
                l.Add(p);
            }
        }
        return l;
    }

    // Version d'un mod installé : « manifest.json » à côté de sa DLL (posé par l'installation), sinon lue dans la DLL.
    static string VersionDe(string profil, string dll)
    {
        string plugins = Path.Combine(profil, @"BepInEx\plugins");
        if (!Directory.Exists(plugins)) return null;
        string f = Directory.GetFiles(plugins, dll, SearchOption.AllDirectories).FirstOrDefault();
        if (f == null) return null;
        string m = Path.Combine(Path.GetDirectoryName(f), "manifest.json");
        if (File.Exists(m))
        {
            Match x = Regex.Match(File.ReadAllText(m), "\"version_number\"\\s*:\\s*\"([0-9.]+)\"");
            if (x.Success) return x.Groups[1].Value;
        }
        return VersionDansDll(f, dll == "JarvisDSP.dll" ? "zikfreed.dsp.jarvis" : "zikfreed.dsp.jarvis.cortex") ?? "?";
    }

    // Sans manifeste (installation par 03 Installer.ps1) : la version du BepInPlugin, lue dans la DLL sans la charger.
    // L'attribut y est rangé en chaînes précédées de leur longueur : GUID, nom, version.
    static string VersionDansDll(string f, string guid)
    {
        try
        {
            byte[] b = File.ReadAllBytes(f), g = Encoding.UTF8.GetBytes(guid);
            for (int i = 0; i + g.Length + 2 < b.Length; i++)
            {
                if (b[i] != g.Length) continue;
                int k = 0;
                while (k < g.Length && b[i + 1 + k] == g[k]) k++;
                if (k < g.Length) continue;
                int j = i + 1 + g.Length;
                if (b[j] >= 128 || j + 1 + b[j] >= b.Length) continue;
                j += 1 + b[j];                       // le nom du mod
                if (b[j] >= 32 || j + 1 + b[j] > b.Length) continue;
                string v = Encoding.UTF8.GetString(b, j + 1, b[j]);
                if (Regex.IsMatch(v, @"^\d+\.\d+\.\d+$")) return v;
            }
        }
        catch (IOException) { }
        return null;
    }

    // Le profil d'où tourne le launcher, sinon le premier qui a Jarvis.
    public static Profil Courant()
    {
        List<Profil> l = Profils();
        Profil ici = l.FirstOrDefault(p => Lanceur.Ici.StartsWith(p.Dossier + "\\", StringComparison.OrdinalIgnoreCase));
        return ici ?? l.FirstOrDefault(p => p.Jarvis != null);
    }

    public static bool PlusRecente(string a, string b)
    {
        System.Version x, y;
        if (!System.Version.TryParse(a, out x)) return false;
        if (!System.Version.TryParse(b, out y)) return true; // « ? » : version inconnue
        return x > y;
    }

#if !THUNDERSTORE
    // ---- Installation et mises à jour : absentes de l'édition Thunderstore (r2modman les fait ; Thunderstore refuse un mod qui télécharge du code).
    // Le paquet décompressé (« Installer Jarvis.ps1 » à côté du launcher) suffit pour installer Jarvis sans Internet.
    public static bool PaquetLocal() { return File.Exists(Path.Combine(Lanceur.Ici, "Installer Jarvis.ps1")); }

    // Le dépôt est public : aucun compte ni jeton, rien d'autre ne part que la question à GitHub (ou Thunderstore).
    static HttpWebRequest Requete(string url, string accepte)
    {
        ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072; // TLS 1.2
        HttpWebRequest r = (HttpWebRequest)WebRequest.Create(url);
        r.UserAgent = "JarvisDSP";
        r.Accept = accepte;
        r.Timeout = 30000;
        return r;
    }

    static string Lire(string url, bool github)
    {
        using (WebResponse w = Requete(url, github ? "application/vnd.github+json" : "application/json").GetResponse())
        using (StreamReader s = new StreamReader(w.GetResponseStream(), Encoding.UTF8)) return s.ReadToEnd();
    }

    // Dernière version publiée (« Latest » : les préversions d'essai ne sont jamais proposées).
    public static Version Derniere(out string erreur)
    {
        erreur = null;
        try
        {
            Dictionary<string, object> r = new JavaScriptSerializer { MaxJsonLength = int.MaxValue }.Deserialize<Dictionary<string, object>>(Lire("https://api.github.com/repos/" + Depot + "/releases/latest", true));
            Version v = new Version();
            foreach (Dictionary<string, object> a in ((System.Collections.IEnumerable)r["assets"]).Cast<Dictionary<string, object>>())
            {
                string nom = (string)a["name"];
                string url = (string)a["browser_download_url"];
                Match m = Regex.Match(nom, @"^Jarvis_Voice_DSP-([0-9.]+)\.zip$");
                if (m.Success && v.Jarvis == null) { v.Jarvis = m.Groups[1].Value; v.ZipJarvis = url; }
                m = Regex.Match(nom, @"^Jarvis_Cortex_DSP-([0-9.]+)\.zip$");
                if (m.Success && v.Cortex == null) { v.Cortex = m.Groups[1].Value; v.ZipCortex = url; }
            }
            if (v.Jarvis == null) { erreur = Style.E("ins_erreur").Replace("{erreur}", "?"); return null; }
            return v;
        }
        catch (WebException e)
        {
            HttpWebResponse h = e.Response as HttpWebResponse;
            int code = h != null ? (int)h.StatusCode : 0;
            // Sans compte, GitHub limite à 60 questions par heure et par adresse Internet (partagée parfois avec d'autres).
            if (h != null && (code == 403 || code == 429) && h.Headers["X-RateLimit-Remaining"] == "0") erreur = Style.E("ins_limite");
            else erreur = Style.E("ins_erreur").Replace("{erreur}", e.Message);
            // Le code de GitHub aide à trouver la cause (404 = aucune version publiée).
            if (code != 0) erreur += " (GitHub " + code + ")";
            Lanceur.Journal("GitHub " + code + " " + e.Message);
            return null;
        }
        catch (Exception e) { erreur = Style.E("ins_erreur").Replace("{erreur}", e.Message); return null; }
    }

    static string Telecharger(string url, string dossier, string nom)
    {
        string zip = Path.Combine(dossier, nom + ".zip"), d = Path.Combine(dossier, nom);
        using (WebResponse w = Requete(url, "application/octet-stream").GetResponse())
        using (Stream s = w.GetResponseStream())
        using (FileStream f = File.Create(zip)) s.CopyTo(f);
        ZipFile.ExtractToDirectory(zip, d);
        return d;
    }

    static string Temporaire(string nom)
    {
        string d = Path.Combine(Path.GetTempPath(), nom);
        if (Directory.Exists(d)) Directory.Delete(d, true);
        Directory.CreateDirectory(d);
        return d;
    }

    static void Copier(string de, string vers)
    {
        Directory.CreateDirectory(vers);
        foreach (string f in Directory.GetFiles(de)) File.Copy(f, Path.Combine(vers, Path.GetFileName(f)), true);
        foreach (string d in Directory.GetDirectories(de)) Copier(d, Path.Combine(vers, Path.GetFileName(d)));
    }

    // Sans r2modman : BepInExPack de xiaoye97 (celui que r2modman installe pour ce jeu), pris sur Thunderstore, copié dans le profil.
    public static bool CreerProfil(string profil, out string erreur)
    {
        erreur = null;
        try
        {
            Dictionary<string, object> paquet = new JavaScriptSerializer().Deserialize<Dictionary<string, object>>(Lire("https://thunderstore.io/api/experimental/package/xiaoye97/BepInEx/", false));
            Dictionary<string, object> derniere = (Dictionary<string, object>)paquet["latest"];
            string d = Telecharger((string)derniere["download_url"], Temporaire("Jarvis DSP BepInEx"), "bepinex");
            string pack = Path.Combine(d, "BepInExPack");
            if (!Directory.Exists(pack)) pack = d;
            Copier(pack, profil);
            Lanceur.Journal("Profil créé avec BepInEx " + derniere["version_number"] + " : " + profil);
            return File.Exists(Path.Combine(profil, @"BepInEx\core\BepInEx.dll"));
        }
        catch (Exception e) { erreur = Style.E("ins_erreur").Replace("{erreur}", e.Message); return false; }
    }

    static string Q(string s) { return "'" + s.Replace("'", "''") + "'"; }

    // Télécharge et décompresse, puis confie l'installation à un petit script qui attend que le jeu, la voix et le launcher soient fermés
    // (leurs fichiers sont bloqués tant qu'ils tournent), lance les scripts d'installation du paquet, puis rouvre le launcher.
    public static bool Preparer(Profil p, Version v, bool cortex, bool local, out string erreur)
    {
        erreur = null;
        try
        {
            string dossier = Temporaire("Jarvis DSP mise a jour");
            string srcJarvis = local ? Lanceur.Ici : Telecharger(v.ZipJarvis, dossier, "jarvis");
            string srcCortex = cortex && v != null && v.ZipCortex != null ? Telecharger(v.ZipCortex, dossier, "cortex") : null;
            string journal = Path.Combine(Lanceur.Donnees, "Mise à jour.log");
            string plugins = Path.Combine(p.Dossier, @"BepInEx\plugins");
            StringBuilder s = new StringBuilder();
            s.AppendLine("$journal = " + Q(journal));
            s.AppendLine("\"$(Get-Date -Format 'yyyy-MM-dd HH:mm:ss') Installation dans \" + " + Q(p.Dossier) + " | Out-File $journal -Append -Encoding utf8");
            s.AppendLine("while (Get-Process DSPGAME -ErrorAction SilentlyContinue) { Start-Sleep 3 }");
            s.AppendLine("for ($i = 0; $i -lt 60 -and (Get-Process JarvisVoix, 'Jarvis Launcher', 'Jarvis.Launcher' -ErrorAction SilentlyContinue); $i++) { Start-Sleep 1 }");
            s.AppendLine("& " + Q(Path.Combine(srcJarvis, "Installer Jarvis.ps1")) + " -Profil " + Q(p.Dossier) + " -SansPause *>&1 | Out-File $journal -Append -Encoding utf8");
            if (srcCortex != null)
                s.AppendLine("& " + Q(Path.Combine(srcCortex, "Installer Jarvis Cortex.ps1")) + " -Profil " + Q(p.Dossier) + " -SansPause *>&1 | Out-File $journal -Append -Encoding utf8");
            else if (!cortex && p.Cortex != null)
            {
                // « Jarvis seul » choisi : Cortex est retiré de ce profil (son dossier seulement).
                s.AppendLine("$c = Get-ChildItem " + Q(plugins) + " -Recurse -Filter 'JarvisCortex.dll' | Select-Object -First 1");
                s.AppendLine("if ($c) { Remove-Item $c.DirectoryName -Recurse -Force; \"Cortex retiré : $($c.DirectoryName)\" | Out-File $journal -Append -Encoding utf8 }");
            }
            // Rouvre le launcher installé avec Jarvis (sinon celui-ci), pour dire si tout s'est bien passé.
            s.AppendLine("$l = Get-ChildItem " + Q(plugins) + " -Recurse -Filter 'Jarvis Launcher.exe' | Select-Object -First 1");
            s.AppendLine("$l = if ($l) { $l.FullName } else { " + Q(Application.ExecutablePath) + " }");
            s.AppendLine("if (-not (Get-Process DSPGAME -ErrorAction SilentlyContinue)) { Start-Process $l '--installe' }");
            string script = Path.Combine(dossier, "installer.ps1");
            File.WriteAllText(script, s.ToString(), new UTF8Encoding(true));
            ProcessStartInfo i = new ProcessStartInfo("powershell.exe", "-NoProfile -ExecutionPolicy Bypass -WindowStyle Hidden -File \"" + script + "\"");
            i.WindowStyle = ProcessWindowStyle.Hidden;
            i.CreateNoWindow = true;
            i.UseShellExecute = false;
            Process.Start(i);
            Lanceur.Journal("Installation préparée : " + (local ? "paquet local " + VersionJarvis.Voix : v.Jarvis) + (srcCortex != null ? " + Cortex " + v.Cortex : "") + " -> " + p.Nom);
            return true;
        }
        catch (Exception e) { erreur = Style.E("ins_erreur").Replace("{erreur}", e.Message); return false; }
    }

    // Après une installation (« --installe ») : dire si elle a abouti, d'après le journal.
    public static void Bilan()
    {
        string journal = Path.Combine(Lanceur.Donnees, "Mise à jour.log");
        string t = File.Exists(journal) ? File.ReadAllText(journal) : "";
        int debut = t.LastIndexOf(" Installation dans ");
        bool ok = debut >= 0 && t.IndexOf("Jarvis installé dans", debut) > 0;
        Profil p = Courant();
        MessageBox.Show(Style.E(ok ? "ins_fini" : "ins_rate").Replace("{version}", p != null && p.Jarvis != null ? p.Jarvis : "?"), Style.E("titre"));
        if (!ok && File.Exists(journal)) Process.Start(journal);
    }
#endif
}
