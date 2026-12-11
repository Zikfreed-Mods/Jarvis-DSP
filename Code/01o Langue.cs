// Langue des réponses du mod. Le code est écrit en français ; T(« phrase française ») donne la traduction
// lue dans « Langues\<langue>\Réponses.txt » à côté du mod, ou le français si elle manque.
// La langue est celle choisie dans la voix (/reglage?langue=), sinon celle du jeu.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace JarvisDSP
{
    static partial class Rapport
    {
        static string langue = "";                 // vide = langue du jeu
        static Dictionary<string, string> traductions = new Dictionary<string, string>();
        static string traductionsDe = "fr";
        static CultureInfo affichage = CultureInfo.GetCultureInfo("fr-FR");

        // Code court de la langue : « fr », « en », « zh »...
        internal static string Langue
        {
            get
            {
                if (langue != "") return langue;
                try
                {
                    if (Localization.isZHCN) return "zh";
                    if (Localization.isFRFR) return "fr";
                    if (Localization.isDEDE) return "de";
                    if (Localization.isESES) return "es";
                    if (Localization.isJAJA) return "ja";
                    return Localization.Loaded ? "en" : "fr";
                }
                catch { return "fr"; }
            }
        }

        internal static string ChoisirLangue(string code)
        {
            code = (code ?? "").Trim().ToLowerInvariant();
            if (code != "" && code.IndexOfAny(Path.GetInvalidFileNameChars()) < 0) langue = code;
            return Langue;
        }

        internal static string DossierLangues()
        {
            return Path.Combine(Path.GetDirectoryName(typeof(Rapport).Assembly.Location), "Langues");
        }

        static void ChargerTraductions()
        {
            string l = Langue;
            if (l == traductionsDe) return;
            traductionsDe = l;
            traductions = new Dictionary<string, string>();
            try { affichage = CultureInfo.GetCultureInfo(l == "fr" ? "fr-FR" : l == "zh" ? "zh-CN" : l == "de" ? "de-DE" : l == "es" ? "es-ES" : l == "ja" ? "ja-JP" : "en-US"); }
            catch { affichage = CultureInfo.InvariantCulture; }
            string f = Path.Combine(Path.Combine(DossierLangues(), l), "Réponses.txt");
            if (l == "fr" || !File.Exists(f)) return;
            // Une entrée : « fr: phrase du code », puis « xx: traduction ». \n = retour à la ligne.
            string source = null;
            foreach (string brut in File.ReadAllLines(f, Encoding.UTF8))
            {
                string ligne = brut.TrimEnd('\r', '\n');
                if (ligne == "" || ligne[0] == '#' || ligne.Length < 3 || ligne[2] != ':') continue;
                string texte = ligne.Substring(3).Trim(' ').Replace("\\n", "\n");
                if (ligne.StartsWith("fr:")) source = texte;
                else if (source != null) { if (texte != "") traductions[source] = texte; source = null; }
            }
        }

        // Culture des nombres : « 1,5 » en français, allemand et espagnol, « 1.5 » en anglais, chinois et japonais.
        static CultureInfo Affichage { get { ChargerTraductions(); return affichage; } }

        // Les espaces au début et à la fin (« , à {0} ») restent ceux du code : le fichier ne garde que le milieu.
        internal static string T(string fr)
        {
            ChargerTraductions();
            if (traductions.Count == 0) return fr;
            string milieu = fr.Trim(' '), t;
            if (!traductions.TryGetValue(milieu, out t)) return fr;
            int debut = fr.Length - fr.TrimStart(' ').Length, fin = fr.Length - fr.TrimEnd(' ').Length;
            return fr.Substring(0, debut) + t + fr.Substring(fr.Length - fin);
        }

        internal static string T(string fr, params object[] valeurs)
        {
            string modele = T(fr);
            try { return string.Format(modele, valeurs); }
            catch (FormatException) { return string.Format(fr, valeurs); } // traduction abîmée : le français
        }
    }
}
