// Jarvis Cortex : la passerelle de l'IA (Claude) branchée sur la partie. Ne marche pas sans Jarvis Voice Command (il passe par son serveur).
// Règle du joueur (Zikfreed) : ce qui marche sans Internet et sans IA va dans Jarvis Voice Command (voix, commandes,
// « exploite la planète », « bétonne la planète », les deux journaux) ; ce qui sert une IA branchée sur la partie va ici.
// Cortex a le droit d'agir sur Jarvis quand il est installé (InternalsVisibleTo dans le 01) ; sans IA, il ne sert à rien.
// Commandes ajoutées au serveur de Jarvis (http://127.0.0.1:8770/) :
//   /guide (à lire en premier), /erreurs, /voix, /planete, /recherches, /foreuse, /fantome, /fantomes, /beton, /peindre, /blocs, /lignes, /surveiller, /mecha, /geothermie, /fiche (aussi au menu), /ui
using System;
using System.Collections.Generic;
using BepInEx;
using JarvisDSP;

namespace JarvisCortex
{
    [BepInPlugin("zikfreed.dsp.jarvis.cortex", "Jarvis Cortex - Dyson Sphere Program", "0.3.0")]
    [BepInDependency("zikfreed.dsp.jarvis", BepInDependency.DependencyFlags.HardDependency)]
    public class JarvisCortex : BaseUnityPlugin
    {
        static string Arg(Dictionary<string, string> a, string k) { string v; return a.TryGetValue(k, out v) ? v.Trim() : ""; }
        static DateTime enLigne = DateTime.MinValue;

        void Awake()
        {
            // « Cortex en ligne » (Zikfreed, 11/12) : la 1re lecture du guide prouve au joueur, en jeu, que son IA est branchée.
            JarvisApi.AjouterRoute("guide", delegate (Dictionary<string, string> a)
                {
                    if (DateTime.Now - enLigne > TimeSpan.FromMinutes(10)) { enLigne = DateTime.Now; JarvisApi.Dire(JarvisApi.T("Cortex en ligne.")); }
                    return Guide.Texte;
                },
                "/guide : (Cortex) À LIRE EN PREMIER par une IA : qui fait quoi, comment interroger la partie, règles, outils par besoin");
            JarvisApi.AjouterRoute("planete", delegate (Dictionary<string, string> a)
            {
                int n;
                if (int.TryParse(Arg(a, "gisement"), out n)) return Planete.Gisement(n);
                return Planete.Decrire(Arg(a, "nom"));
            }, "/planete?nom= : (Cortex) la planète pour construire : gisements (où, exploités, courant), centrales, stations, foreuses vides, trous de bases rasées ; ?gisement=n : ses filons un par un");
            JarvisApi.AjouterRoute("recherches", delegate (Dictionary<string, string> a) { return Recherches.Decrire(); },
                "/recherches : (Cortex) où en est le joueur : stade (avant ou après les cubes blancs), matrices, recherches faites, améliorations, en cours, suivantes");
            JarvisApi.AjouterRoute("foreuse", Chantier.Foreuse,
                "/foreuse?gisement=n[&objet=] : (Cortex) meilleure place et angle d'une foreuse pour prendre le plus du gisement, puis la suite (la tourner ou la déplacer)");
            JarvisApi.AjouterRoute("fantome", Chantier.Poser,
                "/fantome?objet=&lat=&lon=&angle= : (Cortex) pose un fantôme de bâtiment (degrés, nord et est positifs) ; les drones attendent le « oui » du joueur");
            JarvisApi.AjouterRoute("fantomes", Chantier.Fantomes,
                "/fantomes : (Cortex) fantômes du chantier en attente ; valider=1 seulement sur le « oui » du joueur, annuler=1 les retire, tous=1 tout ce qui est autour");
            JarvisApi.AjouterRoute("beton", delegate (Dictionary<string, string> a) { return Exploiter.Betonner(a, true); },
                "/beton?couleur=&zone=1&repeindre=0 : (Cortex) bétonne toute la planète : couleur (nom ou numéro de palette, sinon celle de l'outil du mécha), zone=1 = production en jaune, fondations des stations et coffres de la planète puis du mécha ; dit le coût puis attend le « oui » ; fin=1 arrête ; etat=1 = où on en est (lecture seule). ÉCRIT dans la partie : seulement sur ordre du joueur");
            JarvisApi.AjouterRoute("dire", delegate (Dictionary<string, string> a)
                {
                    string t;
                    if (!a.TryGetValue("texte", out t) || t.Trim() == "") return "REFUS : texte= (la phrase à dire en jeu).";
                    if (t.Length > 400) t = t.Substring(0, 400);
                    JarvisApi.Dire(t);
                    return "DIT (voix de Cortex) : " + t;
                },
                "/dire?texte= : (Cortex) la voix de Cortex (une autre voix que Jarvis) dit cette phrase dans le jeu ; court, sans mise en forme ; seulement ce qui sert au joueur (pas la conversation)");
            // Pour le launcher (« Configurer Cortex ») : une IA a-t-elle lu /guide depuis le lancement du jeu ?
            JarvisApi.AjouterRoute("branche", delegate (Dictionary<string, string> a)
                {
                    return enLigne == DateTime.MinValue ? "BRANCHE|non" : "BRANCHE|oui|" + (int)(DateTime.Now - enLigne).TotalMinutes;
                }, "");
            // Outil de développement (Zikfreed, 11/12 : les essais du béton vident le sable) : jamais dans l'aide, le wiki ni les notes.
            JarvisApi.AjouterRoute("sable", delegate (Dictionary<string, string> a)
                {
                    if (!JarvisApi.EnPartie() || GameMain.mainPlayer == null) return "Aucune partie en cours.";
                    string t; long v;
                    if (!a.TryGetValue("valeur", out t) || !long.TryParse(t, out v) || v < 0) return "SABLE : " + GameMain.mainPlayer.sandCount + " (valeur= pour le changer)";
                    GameMain.mainPlayer.SetSandCount(v, ESandSource.Reform);
                    return "SABLE : " + GameMain.mainPlayer.sandCount;
                }, "");
            JarvisApi.AjouterRoute("peindre", Exploiter.Peindre,
                "/peindre?lat=&lon=&rayon=&couleur= : (Cortex) repeint gratuitement les fondations déjà posées dans un cercle (rayon en m). ÉCRIT dans la partie : seulement sur ordre du joueur");
            JarvisApi.AjouterRoute("blocs", Exploiter.Blocs,
                "/blocs : (Cortex) blocs de production de la planète (tout ce qui est relié par tapis et trieurs, bordé par les tours) : par défaut le bus des bâtiments (avec ses tours et ses distributeurs) en rouge et le bloc des fondations (avec ses coffres) en jaune ; voir=1 = la liste seulement (lecture seule), max= ; zone=latMin;latMax;lonMin;lonMax = les groupes reliés d'une zone (lecture seule) ; rouge=, jaune=, tous=1 (tous les blocs) ; sinon annonce puis « oui ». ÉCRIT dans la partie (couleur des fondations déjà posées, gratuit) : seulement sur ordre du joueur");
            JarvisApi.AjouterRoute("lignes", Exploiter.Lignes,
                "/lignes?objet= : (Cortex) qui livre qui entre planètes pour un objet (nom ou numéro, 2207 = accumulateur chargé) : offres et demandes à distance, stock, portée des vaisseaux, départ minimum, vaisseaux, distorsion ; pour chaque demande, les offres qui l'atteignent ou non (lecture seule)");
            JarvisApi.AjouterRoute("surveiller", Exploiter.Surveiller,
                "/surveiller?planete=&station=&objet= : (Cortex) Jarvis suit le stock de cet objet dans cette tour (station = numéro de /lignes ; planète : défaut où l'on est) et l'annonce tout seul à moitié (temps restant d'après ce qui arrive vraiment) puis « tour pleine » ; sans objet = la liste, avec débit et temps restant ; retirer=1. Lecture seule");
            JarvisApi.AjouterRoute("mecha", MechaCortex.Lire,
                "/mecha : (Cortex) design du mécha appliqué et dans l'éditeur (poids, consommation, résistance calculés par le jeu ; résistance = points de vie max, consommation = coefficient d'énergie), armure os par os, matériaux du jeu (coût, solidité, densité) et pour chacun « tout ce design dans ce matériau » (sur une copie), plans disponibles. guide=1 = tout le savoir (formules du jeu, structure, règles) À LIRE D'ABORD ; etapes=<n° de matériau>[&budget=] = ordre d'amélioration os par os selon le stock ; creer=<n°>&nom=[&etapes=k] ; peindre=<empl.>:#RRGGBB,...&nom=[&zone=&de=&vers=] ; ouvrir=1 = ouvre l'éditeur (jeu en pause) ; charger=<nom> = charge un plan dans l'éditeur SANS l'appliquer (appliquer = clic du joueur)");
            JarvisApi.AjouterRoute("geothermie", Exploiter.Geothermie,
                "/geothermie : (Cortex) centrales géothermiques de la planète où l'on est : force (le % affiché en posant), force recalculée, gêne, MW ; carte=1 = la lave : places libres et leur force (lecture seule)");
            JarvisApi.AjouterRoute("fiche", delegate (Dictionary<string, string> a) { return Rapport.Fiche(Arg(a, "quoi"), Arg(a, "nom")); },
                "/fiche?quoi=recettes|batiments|objets&nom= : (Cortex, aussi au menu) chiffres de la version installée (long : à enregistrer dans un fichier, pas à lire en entier)");
            JarvisApi.AjouterRoute("ui", delegate (Dictionary<string, string> a)
            {
                int p;
                return Rapport.ArbreUI(Arg(a, "chemin"), int.TryParse(Arg(a, "profondeur"), out p) ? p : 3, Arg(a, "type"), Arg(a, "fenetres") == "1", Arg(a, "actifs") == "1", Arg(a, "textes") == "1");
            }, "/ui?chemin=&profondeur= : (Cortex) arbre d'une fenêtre du jeu (défaut : les options). fenetres=1 = les fenêtres ouvertes ; type=UIxxx = cette fenêtre ; actifs=1 = sans ce qui est caché ; textes=1 = seulement les textes visibles, en entier (lire une fenêtre comme le joueur). Lecture seule");
            JarvisApi.AjouterRoute("erreurs", delegate (Dictionary<string, string> a) { return IA.Erreurs(Arg(a, "n")); },
                "/erreurs?n=10 : (Cortex) erreurs du journal de BepInEx depuis le lancement du jeu, la plus récente en haut ; [Jarvis] = elles citent Jarvis");
            // Raser (code dans A, 01w) : commande de Cortex seulement (Zikfreed, 10/12 : pas de vraie commande vocale pour l'instant).
            JarvisApi.AjouterRoute("raser", delegate (Dictionary<string, string> a) { return Arg(a, "etat") != "" ? Rapport.RaserBilan() : Rapport.Raser(Arg(a, "evacuer") == "1"); },
                "/raser : (Cortex) démonte tout sur la planète où l'on est, sauf les stations logistiques, le pod de départ et les entrepôts et réservoirs pleins ; DEUX « oui » du JOUEUR (ÉCRIT dans la partie) ; ce qui ne rentre pas dans l'inventaire va dans des entrepôts et des réservoirs posés à côté ; evacuer=1 = puis les ressources partent dans des stations interstellaires « Temporaire » (télépourvoyeur) ; etat=1 = dernier bilan");
            JarvisApi.AjouterRoute("espace", delegate (Dictionary<string, string> a) { return Arg(a, "recolter") == "1" ? Espace.Recolter(Arg(a, "spoil") == "1") : Arg(a, "cap") != "" ? Espace.Cap(Arg(a, "cap"), Arg(a, "spoil") == "1") : Espace.Lire(Arg(a, "spoil") == "1"); },
                "/espace : (Cortex) messages cosmiques de la galaxie : combien, lesquels tu as détectés ou trouvés, où, à quelle distance ; cap=n = repère sur le message n (détecté) ; spoil=1 = tout montrer, même ce qui n'est pas trouvé, et recolter=1&spoil=1 = récolter toutes les décorations de l'espace : seulement si le joueur le demande");
            JarvisApi.AjouterRoute("voix", delegate (Dictionary<string, string> a) { return IA.Voix(Arg(a, "jours"), Arg(a, "detail")); },
                "/voix?jours=7 : (Cortex) ce que la voix a compris jour par jour (phrases, score moyen, sous le seuil), commandes les moins bien comprises ; detail=1 = les phrases sous le seuil");
            try { Logger.LogInfo("Dossier de l'IA : " + IA.PreparerDossier()); }
            catch (Exception e) { Logger.LogWarning("Dossier de l'IA : " + e.Message); }
            Logger.LogInfo("Jarvis Cortex prêt : /guide /erreurs /voix /planete /recherches /foreuse /fantome /fantomes /beton /peindre /fiche /ui");
        }
    }
}
