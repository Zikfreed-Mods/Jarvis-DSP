// Fenêtre « Réglage de la voix » : nom, voix, effet, et essai des phrases au rythme de chacun.
// Aucun son n'est enregistré : on ne garde que les pourcentages de reconnaissance.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Speech.Recognition;
using System.Threading;
using System.Windows.Forms;

class FenetreReglage : Form
{
    class Essai { public string Cle, Phrase; public float Note; public bool Compris; }

    readonly TextBox nom = new TextBox();
    readonly ComboBox voix = new ComboBox();
    readonly CheckBox radio = new CheckBox(), auto = new CheckBox();
    readonly Label etat = new Label(), phrase = new Label(), resultat = new Label(), legende = new Label();
    readonly ProgressBar niveau = new ProgressBar();
    readonly Button ecouter = new Button(), demarrer = new Button(), suivant = new Button(), pause = new Button();
    readonly AutoResetEvent clicSuivant = new AutoResetEvent(false);
    volatile bool ferme, enPause, automatique = true, enCours, fini;
    List<Essai> essais = new List<Essai>();

    static readonly Color Bleu = Color.FromArgb(40, 120, 200), Gris = Color.FromArgb(60, 72, 84), Vert = Color.FromArgb(44, 138, 99);

    static string E(string k) { return JarvisVoix.Ecrit(k); }

    // Jarvis écoute pendant que la fenêtre est ouverte, sauf pendant l'essai du micro (les phrases d'essai lanceraient des commandes).
    public static Action EssaiCommence = delegate { }, EssaiFini = delegate { };

    public FenetreReglage()
    {
        // La langue se choisit dans l'accueil ; les cases (combat, démarrage...) dans les Paramètres.
        Text = E("acc_configurer");
        Font = new Font("Segoe UI", 13);
        ClientSize = new Size(900, 620);
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        BackColor = Color.FromArgb(18, 28, 38);
        ForeColor = Color.White;

        Etiquette(E("reg_nom"), 25, 24, 58);
        nom.SetBounds(85, 20, 120, 34);
        nom.Text = Reglages.Nom;
        Etiquette(E("reg_voix"), 222, 24, 55);
        voix.SetBounds(278, 20, 135, 34);
        voix.DropDownStyle = ComboBoxStyle.DropDownList;
        foreach (string v in Parleur.Voix(JarvisVoix.Langue)) voix.Items.Add(v);
        voix.SelectedItem = Reglages.Voix;
        if (voix.SelectedIndex < 0 && voix.Items.Count > 0) voix.SelectedIndex = 0;
        radio.SetBounds(430, 20, 140, 34);
        radio.Text = E("reg_radio");
        radio.Checked = Reglages.Radio;
        Bouton(ecouter, E("reg_ecouter"), 580, 14, 130, 44, Gris);
        ecouter.Click += delegate { Appliquer(); Parleur.Dire(JarvisVoix.Oral("en_ligne")); };

        Zone(etat, 75, 55, 17, FontStyle.Regular);
        Zone(phrase, 135, 170, 17, FontStyle.Regular);
        Zone(resultat, 310, 50, 18, FontStyle.Bold);
        niveau.SetBounds(200, 372, 500, 22);
        niveau.Style = ProgressBarStyle.Continuous;
        Zone(legende, 396, 30, 11, FontStyle.Regular);
        legende.Text = E("reg_niveau");
        etat.Text = E("reg_intro");
        phrase.Text = E("reg_explique");

        Bouton(demarrer, E("reg_demarrer"), 140, 440, 300, 70, Bleu);
        Bouton(suivant, E("reg_suivant"), 460, 440, 300, 70, Bleu);
        Bouton(pause, E("reg_pause"), 460, 525, 300, 70, Gris);
        auto.Appearance = Appearance.Button;
        auto.FlatStyle = FlatStyle.Flat;
        auto.TextAlign = ContentAlignment.MiddleCenter;
        auto.SetBounds(140, 525, 300, 70);
        auto.Font = new Font("Segoe UI", 15, FontStyle.Bold);
        auto.FlatAppearance.CheckedBackColor = Vert;
        auto.CheckedChanged += delegate
        {
            automatique = auto.Checked;
            auto.Text = E(auto.Checked ? "reg_auto_oui" : "reg_auto_non");
            auto.BackColor = auto.Checked ? Vert : Gris;
            Boutons();
        };
        auto.Checked = true;

        // Après l'essai, le même bouton ferme la fenêtre : on sait qu'on peut aller jouer.
        suivant.Click += delegate { if (enCours) clicSuivant.Set(); else if (fini) Close(); };
        pause.Click += delegate
        {
            enPause = !enPause;
            Boutons();
        };
        demarrer.Click += delegate { Lancer(); };

        Controls.AddRange(new Control[] { nom, voix, radio, niveau, auto });
        FormClosing += delegate { ferme = true; Appliquer(); };
        Boutons();
        ActiveControl = demarrer;
    }

    void Etiquette(string t, int x, int y, int l)
    {
        Label e = new Label();
        e.Text = t;
        e.SetBounds(x, y, l, 30);
        Controls.Add(e);
    }

    void Zone(Label l, int y, int h, float taille, FontStyle s)
    {
        l.SetBounds(25, y, 850, h);
        l.Font = new Font("Segoe UI", taille, s);
        l.TextAlign = ContentAlignment.MiddleCenter;
        Controls.Add(l);
    }

    void Bouton(Button b, string t, int x, int y, int l, int h, Color c)
    {
        b.SetBounds(x, y, l, h);
        b.Text = t;
        b.BackColor = c;
        b.FlatStyle = FlatStyle.Flat;
        b.Font = new Font("Segoe UI", h > 50 ? 15 : 12, FontStyle.Bold);
        Controls.Add(b);
    }

    void Boutons()
    {
        demarrer.Enabled = nom.Enabled = voix.Enabled = radio.Enabled = ecouter.Enabled = !enCours;
        demarrer.BackColor = enCours ? Gris : Bleu;
        suivant.Enabled = enCours ? !automatique && !enPause : fini;
        suivant.BackColor = !suivant.Enabled ? Gris : enCours ? Bleu : Vert;
        pause.Enabled = enCours;
        pause.Text = E(enPause ? "reg_reprendre" : "reg_pause");
        pause.BackColor = enPause ? Color.FromArgb(190, 110, 30) : Gris;
    }

    void Appliquer()
    {
        string n = nom.Text.Trim();
        if (n != "" && n != Reglages.Nom) { Reglages.Nom = n; Reglages.Prononce = n == "Jarvis" ? JarvisVoix.T("prononce") : n; }
        if (voix.SelectedItem != null) Reglages.Voix = (string)voix.SelectedItem;
        Reglages.Radio = radio.Checked;
        Reglages.Sauver();
    }

    // Image de la fenêtre, pour vérifier la mise en page sans l'ouvrir à l'écran de quelqu'un.
    public void Photo(string fichier)
    {
        Show();
        Application.DoEvents();
        using (Bitmap b = new Bitmap(Width, Height))
        {
            DrawToBitmap(b, new Rectangle(0, 0, Width, Height));
            b.Save(fichier);
        }
    }

    void Ecran(Action a) { try { if (!ferme) Invoke(a); } catch (InvalidOperationException) { } }
    void Etat(string t, Color c) { Ecran(delegate { etat.ForeColor = c; etat.Text = t; }); }

    void Lancer()
    {
        Parleur.Taire();
        Appliquer();
        List<Essai> liste = essais.Where(x => !x.Compris).ToList(); // « Recommencer » ne refait que les ratées
        if (liste.Count == 0)
        {
            // Chaque phrase deux fois, comme pour une empreinte digitale.
            essais = new List<Essai>();
            for (int tour = 0; tour < 2; tour++)
                foreach (string l in JarvisVoix.Liste("reg_phrases"))
                {
                    Essai x = new Essai();
                    x.Cle = l.Substring(0, l.IndexOf(':')).Trim();
                    x.Phrase = l.Substring(l.IndexOf(':') + 1).Trim();
                    essais.Add(x);
                }
            liste = essais.ToList();
        }
        SpeechRecognitionEngine e;
        EssaiCommence();
        try
        {
            e = JarvisVoix.NouvelleOreille();
            e.LoadGrammar(JarvisVoix.GrammaireNoms("objet", JarvisVoix.Liste("test_objets"), true));
            e.InitialSilenceTimeout = TimeSpan.FromSeconds(8);
            e.SetInputToDefaultAudioDevice();
        }
        catch (Exception x) { EssaiFini(); MessageBox.Show(E("sans_micro") + "\n\n" + x.Message, Reglages.Nom); return; }
        e.AudioLevelUpdated += delegate(object s, AudioLevelUpdatedEventArgs a) { if (!ferme) niveau.Value = Math.Min(100, a.AudioLevel); };
        enCours = true;
        enPause = false;
        suivant.Text = E("reg_suivant");
        resultat.Text = "";
        phrase.Font = new Font("Segoe UI", 30, FontStyle.Bold);
        Boutons();
        Thread t = new Thread(delegate()
        {
            try { Derouler(e, liste); }
            catch (Exception x) { JarvisVoix.Journal("Réglage : " + x.Message); }
            e.RecognizeAsyncCancel();
            e.Dispose();
            Ecran(Bilan);
            EssaiFini();
        });
        t.IsBackground = true;
        t.Start();
    }

    // Faux si on a été mis en pause ou fermé entre-temps.
    bool Patienter(int ms)
    {
        for (int t = 0; t < ms && !enPause && !ferme; t += 50) Thread.Sleep(50);
        return !enPause && !ferme;
    }

    void Derouler(SpeechRecognitionEngine e, List<Essai> liste)
    {
        for (int i = 0; i < liste.Count && !ferme; )
        {
            Essai x = liste[i];
            string avance = (i + 1) + " / " + liste.Count + "   ";
            if (enPause)
            {
                Etat(avance + E("reg_en_pause"), Color.Orange);
                while (enPause && !ferme) Thread.Sleep(100);
                continue;
            }
            Ecran(delegate { resultat.Text = ""; niveau.Value = 0; phrase.Text = x.Cle == "appel" ? Reglages.Nom : Reglages.Nom + ", " + x.Phrase; });
            bool pret = true;
            if (automatique)
                for (int s = 3; s > 0 && pret; s--) { Etat(avance + E("reg_prepare") + " " + s, Color.White); pret = Patienter(900); }
            else
            {
                Etat(avance + E("reg_clique"), Color.White);
                clicSuivant.Reset();
                pret = false;
                while (!pret && !automatique && !enPause && !ferme) pret = clicSuivant.WaitOne(100);
            }
            if (!pret) continue;
            Console.Beep(880, 150);
            Etat(avance + E("reg_parle"), Color.LightGreen);
            RecognitionResult r;
            if (!Entendre(e, out r)) continue; // mis en pause : on refera cette phrase
            x.Note = r == null ? 0 : r.Confidence;
            x.Compris = r != null && r.Grammar.Name == x.Cle && r.Confidence >= JarvisVoix.SeuilPour(x.Cle);
            JarvisVoix.Journal("Réglage " + x.Cle + " " + x.Note.ToString("0.00", CultureInfo.InvariantCulture) + (x.Compris ? " compris" : " à refaire"));
            Ecran(delegate
            {
                resultat.ForeColor = x.Compris ? Color.LightGreen : Color.Orange;
                resultat.Text = x.Compris ? E("reg_compris") + " (" + (x.Note * 100).ToString("0") + " %)" : E("reg_refaire");
            });
            i++;
            Patienter(1400);
        }
    }

    bool Entendre(SpeechRecognitionEngine e, out RecognitionResult entendu)
    {
        RecognitionResult r = null;
        ManualResetEvent fini = new ManualResetEvent(false);
        EventHandler<RecognizeCompletedEventArgs> h = delegate(object s, RecognizeCompletedEventArgs a) { r = a.Result; fini.Set(); };
        e.RecognizeCompleted += h;
        e.RecognizeAsync(RecognizeMode.Single);
        bool interrompu = false;
        while (!fini.WaitOne(100) && !ferme)
            if (enPause && !interrompu) { interrompu = true; e.RecognizeAsyncCancel(); }
        e.RecognizeCompleted -= h;
        entendu = r;
        return !interrompu && !ferme;
    }

    void Bilan()
    {
        enCours = false;
        enPause = false;
        int bons = essais.Count(x => x.Compris);
        // Seuil juste sous la moins bonne phrase comprise. Sous 0.58, des phrases ordinaires déclenchent des commandes (mesuré).
        if (bons * 4 >= essais.Count * 3)
        {
            Reglages.Seuil = Math.Max(0.58f, Math.Min(0.65f, essais.Where(x => x.Compris).Min(x => x.Note) - 0.05f));
            Reglages.Sauver();
        }
        bool parfait = bons == essais.Count;
        fini = true;
        suivant.Text = E("reg_jouer");
        etat.ForeColor = Color.White;
        etat.Text = E("reg_termine") + " " + E("reg_fermer");
        phrase.Text = bons + " / " + essais.Count;
        resultat.ForeColor = parfait ? Color.LightGreen : Color.Orange;
        resultat.Text = E(parfait ? "reg_parfait" : "reg_rates");
        demarrer.Text = E("reg_recommencer");
        niveau.Value = 0;
        Boutons();
        Parleur.Dire(E("reg_termine") + " " + bons + " " + JarvisVoix.T("reg_sur") + " " + essais.Count + ". " + E("reg_fermer"));
    }
}
