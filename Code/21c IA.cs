// Jarvis Cortex : ce qui aide une IA branchée sur la partie à travailler seule (demandes de Zikfreed, 10/12).
// - Dossier de l'IA : « Documents\Dyson Sphere Program\Jarvis IA » avec CLAUDE.md et AGENTS.md, refaits à chaque lancement.
//   Le joueur ouvre son IA dans ce dossier : elle sait quoi faire, sans rien lui expliquer.
// - /erreurs : les erreurs du journal de BepInEx (LogOutput.log), les plus récentes d'abord.
// - /voix : ce que la voix a compris jour par jour (Historique\Voix, écrit par JarvisVoix.exe) : scores, phrases ratées.
// Lecture de fichiers seulement : rien dans la partie n'est touché.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using BepInEx;
using JarvisDSP;

namespace JarvisCortex
{
    static class IA
    {
        // ---------- Dossier de l'IA ----------
        const string Instructions =
"# Jarvis Cortex: instructions for the AI\n" +
"\n" +
"This file is rewritten by Jarvis Cortex each time the game starts. Keep your own notes in NOTES.md and your files in the\n" +
"Perso folder: Cortex never touches them, even when it is updated. Same for .claude/settings.local.json (the player's own\n" +
"settings); .claude/settings.json is Cortex's and lets you read the game without asking each time.\n" +
"\n" +
"When the player says hello (or anything to start), read /guide first: the game then says \"Cortex online\" with Cortex's voice,\n" +
"which proves to the player that you are connected. Then answer them.\n" +
"\n" +
"You are connected to the player's Dyson Sphere Program game through Jarvis (a voice assistant mod) and Jarvis Cortex.\n" +
"While the game runs, Jarvis answers in plain text on http://127.0.0.1:8770/ (this PC only).\n" +
"\n" +
"## First thing to do\n" +
"\n" +
"1. Read http://127.0.0.1:8770/guide : who does what, how to query the game, the rules, the tools by need.\n" +
"   Example: `curl -s --max-time 12 http://127.0.0.1:8770/guide`\n" +
"   Always use exactly these two forms (they are allowed without asking the player):\n" +
"   `curl -s --max-time 12 http://127.0.0.1:8770/<command>` and, for arguments,\n" +
"   `curl -sG --max-time 12 http://127.0.0.1:8770/<command> --data-urlencode \"name=value\"` (no accents in values).\n" +
"2. Then `/resume` (overview) and `/recherches` (where the player is in the game).\n" +
"3. \"Connection refused\" = the game is closed or was started without Jarvis.\n" +
"\n" +
"## Rules (always)\n" +
"\n" +
"- Answer in the player's language. Short answers: the problem, the cause, the action; three priorities at most.\n" +
"- Read only by default. Anything that changes the game asks the player a question first; the PLAYER answers yes or no.\n" +
"  Never call /oui, /combat, /graines?cap=1 or /fantomes?valider=1 on your own.\n" +
"- Never fly the mecha. Never apply a mecha design for the player (the \"Apply\" click is theirs).\n" +
"- Never the starting pod. No cheating: only say what the player's research shows.\n" +
"- To follow a job in progress, use the reading command (for example /betonner?etat=1), never the one that starts it.\n" +
"\n" +
"## Every now and then\n" +
"\n" +
"- `/erreurs`: errors of the mod. Explain them to the player. If you propose a fix to the mod's code, warn that a local fix\n" +
"  makes a version different from the official one (the next update overwrites it), and invite the player to send it back\n" +
"  on GitHub: https://github.com/Zikfreed-Mods/Jarvis-DSP/issues\n" +
"- `/voix`: what the voice understood, day by day. If scores drop or the same command keeps failing, offer to redo the\n" +
"  microphone test (\"Jarvis, settings\", then \"Set up Jarvis\") or to add the player's own way of saying the command.\n" +
"\n" +
"## Spoilers: the player decides\n" +
"\n" +
"- Cortex reads the whole game, a bit like an admin: used the wrong way, it can ruin the player's discoveries.\n" +
"  Reveal hidden things or act only when the player asks. Examples: `/espace?spoil=1` shows every cosmic message and space\n" +
"  object, even those not found yet; `/espace?recolter=1&spoil=1` collects every space decoration from afar.\n";

        internal static string Dossier()
        {
            return Path.Combine(GameConfig.gameDocumentFolder ?? Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "Jarvis IA");
        }

        // Autorisations de Claude Code (Zikfreed, 11/12 : plus de fenêtre « Autoriser ? » pour lire le jeu). Fichier de Cortex,
        // refait à chaque lancement ; les réglages du joueur vont dans .claude\settings.local.json, jamais touché.
        // Lire le jeu : permis. /oui, /combat, /graines?cap=1, /fantomes?valider=1 : jamais d'elle-même (le joueur répond).
        static string Autorisations()
        {
            string[] formes = { "curl -s --max-time 12 http://127.0.0.1:8770/", "curl -sG --max-time 12 http://127.0.0.1:8770/" };
            string[] interdits = { "oui", "combat", "graines?cap", "fantomes?valider", "sable" };
            List<string> permis = new List<string>(), refus = new List<string>();
            foreach (string f in formes)
            {
                permis.Add("    \"Bash(" + f + ":*)\"");
                foreach (string i in interdits) refus.Add("    \"Bash(" + f + i + ":*)\"");
            }
            return "{\n  \"permissions\": {\n    \"allow\": [\n  " + string.Join(",\n  ", permis.ToArray()) + "\n    ],\n    \"deny\": [\n  "
                 + string.Join(",\n  ", refus.ToArray()) + "\n    ]\n  }\n}\n";
        }

        // Au lancement : refait CLAUDE.md, AGENTS.md (même texte : Claude Code lit le premier, les autres IA le second) et les
        // autorisations ; ne touche JAMAIS à NOTES.md, au dossier Perso ni à .claude\settings.local.json (mises à jour comprises).
        internal static string PreparerDossier()
        {
            string d = Dossier();
            Directory.CreateDirectory(d);
            // CLAUDE.md (Claude Code), AGENTS.md (Codex et la plupart des autres), QWEN.md (Qwen Code) : même texte.
            foreach (string nom in new[] { "CLAUDE.md", "AGENTS.md", "QWEN.md" }) Ecrire(Path.Combine(d, nom), Instructions);
            Directory.CreateDirectory(Path.Combine(d, ".claude"));
            Ecrire(Path.Combine(Path.Combine(d, ".claude"), "settings.json"), Autorisations());
            string notes = Path.Combine(d, "NOTES.md");
            if (!File.Exists(notes)) File.WriteAllText(notes, "# Notes\n\nThe AI and the player can write here; Jarvis Cortex never rewrites this file.\n", new UTF8Encoding(false));
            Directory.CreateDirectory(Path.Combine(d, "Perso"));
            return d;
        }

        static void Ecrire(string f, string texte)
        {
            if (!File.Exists(f) || File.ReadAllText(f, Encoding.UTF8) != texte) File.WriteAllText(f, texte, new UTF8Encoding(false));
        }

        // ---------- /erreurs ----------
        static List<string> LireLignes(string f)
        {
            List<string> l = new List<string>();
            using (FileStream s = new FileStream(f, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
            using (StreamReader r = new StreamReader(s, Encoding.UTF8))
            {
                string x;
                while ((x = r.ReadLine()) != null) l.Add(x.TrimStart('﻿')); // marque UTF-8 en tête de fichier
            }
            return l;
        }

        internal static string Erreurs(string n)
        {
            string f = Path.Combine(Paths.BepInExRootPath, "LogOutput.log");
            if (!File.Exists(f)) return "ERREURS\n" + JarvisApi.T("Journal de BepInEx introuvable : {0}", f);
            int max;
            if (!int.TryParse(n, out max) || max <= 0) max = 10;
            List<string> lignes = LireLignes(f);
            // Un bloc = une ligne « [Error ... » ou « [Fatal ... », puis sa suite (la pile d'appels) jusqu'à la ligne « [ » suivante.
            List<string> blocs = new List<string>();
            for (int i = 0; i < lignes.Count; i++)
            {
                if (!(lignes[i].StartsWith("[Error") || lignes[i].StartsWith("[Fatal"))) continue;
                StringBuilder b = new StringBuilder(lignes[i]);
                int k = 0;
                for (int j = i + 1; j < lignes.Count && !lignes[j].StartsWith("[") && k < 8; j++, k++) b.Append('\n').Append("    ").Append(lignes[j].Trim());
                blocs.Add(b.ToString());
            }
            int jarvis = blocs.Count(x => x.IndexOf("Jarvis", StringComparison.OrdinalIgnoreCase) >= 0);
            StringBuilder r2 = new StringBuilder("ERREURS\n");
            r2.Append(JarvisApi.T("{0} erreurs depuis le lancement du jeu, dont {1} qui citent Jarvis.", blocs.Count, jarvis)).Append('\n');
            if (blocs.Count == 0) return r2.ToString();
            r2.Append(JarvisApi.T("Les {0} plus récentes (la dernière en haut) :", Math.Min(max, blocs.Count))).Append('\n');
            for (int i = blocs.Count - 1; i >= Math.Max(0, blocs.Count - max); i--)
                r2.Append(blocs[i].IndexOf("Jarvis", StringComparison.OrdinalIgnoreCase) >= 0 ? "[Jarvis] " : "").Append(blocs[i]).Append('\n');
            return r2.ToString();
        }

        // ---------- /voix ----------
        // Lignes de la voix : « HH:mm:ss 0.45 [cle] texte (2.6 s) » ; « HH:mm:ss Démarré, seuil 0.70, langue fr-FR ».
        internal static string Voix(string jours, string detail)
        {
            string d = Path.Combine(JarvisApi.DossierHistorique(), "Voix");
            if (!Directory.Exists(d)) return "VOIX\n" + JarvisApi.T("Pas encore d'historique de la voix ({0}).", d);
            int n;
            if (!int.TryParse(jours, out n) || n <= 0) n = 7;
            CultureInfo inv = CultureInfo.InvariantCulture;
            string[] fichiers = Directory.GetFiles(d, "????-??-??.txt").OrderBy(x => x).ToArray();
            fichiers = fichiers.Skip(Math.Max(0, fichiers.Length - n)).ToArray();
            StringBuilder b = new StringBuilder("VOIX\n");
            b.Append(JarvisApi.T("Par jour : phrases comprises, score moyen, sous le seuil.")).Append('\n');
            Dictionary<string, List<double>> parCle = new Dictionary<string, List<double>>();
            List<string> basses = new List<string>();
            foreach (string f in fichiers)
            {
                double seuil = 0.7, somme = 0; int total = 0, sous = 0;
                foreach (string l in LireLignes(f))
                {
                    if (l.Length < 10) continue;
                    string t = l.Substring(9);
                    if (t.StartsWith("Démarré, seuil "))
                    {
                        string s = t.Substring(15).Split(',')[0];
                        double v;
                        if (double.TryParse(s.Replace(',', '.'), NumberStyles.Float, inv, out v)) seuil = v;
                        continue;
                    }
                    int esp = t.IndexOf(' ');
                    double score;
                    // Un score s'écrit toujours « 0.45 » (ni « 112 touches chargées », ni « 1 noms de balises »).
                    if (esp != 4 || t[1] != '.' || !double.TryParse(t.Substring(0, esp), NumberStyles.Float, inv, out score) || score > 1) continue;
                    string reste = t.Substring(esp + 1), cle = "?";
                    if (reste.StartsWith("[") && reste.IndexOf(']') > 0) { cle = reste.Substring(1, reste.IndexOf(']') - 1); reste = reste.Substring(reste.IndexOf(']') + 1).Trim(); }
                    total++; somme += score;
                    if (score < seuil) { sous++; basses.Add(Path.GetFileNameWithoutExtension(f) + " " + l.Substring(0, 8) + " " + score.ToString("0.00", inv) + " [" + cle + "] " + reste); }
                    List<double> lc;
                    if (!parCle.TryGetValue(cle, out lc)) parCle[cle] = lc = new List<double>();
                    lc.Add(score);
                }
                b.Append("  ").Append(Path.GetFileNameWithoutExtension(f)).Append(" : ").Append(total).Append(", ")
                 .Append(total == 0 ? "-" : (somme / total).ToString("0.00", inv)).Append(", ").Append(sous)
                 .Append(" (").Append(JarvisApi.T("seuil {0}", seuil.ToString("0.00", inv))).Append(")\n");
            }
            List<KeyValuePair<string, List<double>>> faibles = parCle.Where(x => x.Key != "?" && x.Value.Count >= 3)
                .OrderBy(x => x.Value.Average()).Take(8).ToList();
            if (faibles.Count > 0)
            {
                b.Append(JarvisApi.T("Commandes les moins bien comprises (score moyen, nombre) :")).Append('\n');
                foreach (KeyValuePair<string, List<double>> x in faibles)
                    b.Append("  ").Append(x.Key).Append(" : ").Append(x.Value.Average().ToString("0.00", inv)).Append(", ").Append(x.Value.Count).Append('\n');
            }
            if (detail == "1" && basses.Count > 0)
            {
                b.Append(JarvisApi.T("Phrases sous le seuil (les 30 dernières) :")).Append('\n');
                foreach (string x in basses.Skip(Math.Max(0, basses.Count - 30))) b.Append("  ").Append(x).Append('\n');
            }
            return b.ToString();
        }
    }
}
