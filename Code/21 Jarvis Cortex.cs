// Jarvis Cortex : la passerelle de l'IA (Claude) branchée sur la partie. Ne marche pas sans Jarvis Voice Command (il passe par son serveur).
// Règle du joueur (Zikfreed) : ce qui marche sans Internet et sans IA va dans Jarvis Voice Command (voix, commandes,
// « exploite la planète », « bétonne la planète », les deux journaux) ; ce qui sert une IA branchée sur la partie va ici.
// Cortex a le droit d'agir sur Jarvis quand il est installé (InternalsVisibleTo dans le 01) ; sans IA, il ne sert à rien.
// Commandes ajoutées au serveur de Jarvis (http://127.0.0.1:8770/) :
//   /plans, /planete, /recherches, /foreuse, /fantome, /fantomes, /beton, /peindre, /fiche (aussi au menu), /ui
using System.Collections.Generic;
using BepInEx;
using JarvisDSP;

namespace JarvisCortex
{
    [BepInPlugin("zikfreed.dsp.jarvis.cortex", "Jarvis Cortex - Dyson Sphere Program", "0.2.0")]
    [BepInDependency("zikfreed.dsp.jarvis", BepInDependency.DependencyFlags.HardDependency)]
    public class JarvisCortex : BaseUnityPlugin
    {
        static string Arg(Dictionary<string, string> a, string k) { string v; return a.TryGetValue(k, out v) ? v.Trim() : ""; }

        void Awake()
        {
            JarvisApi.AjouterRoute("plans", delegate (Dictionary<string, string> a) { return Plans.Faire(Arg(a, "quoi")); },
                "/plans?quoi=planete|spheres|fiches|relief : (Cortex) écrit dans Blueprint\\99 Claude\\<partie> le plan de la planète où l'on est, son relief, les sphères, les fiches d'implantation");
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
            JarvisApi.AjouterRoute("peindre", Exploiter.Peindre,
                "/peindre?lat=&lon=&rayon=&couleur= : (Cortex) repeint gratuitement les fondations déjà posées dans un cercle (rayon en m). ÉCRIT dans la partie : seulement sur ordre du joueur");
            JarvisApi.AjouterRoute("fiche", delegate (Dictionary<string, string> a) { return Rapport.Fiche(Arg(a, "quoi"), Arg(a, "nom")); },
                "/fiche?quoi=recettes|batiments|objets&nom= : (Cortex, aussi au menu) chiffres de la version installée (long : à enregistrer dans un fichier, pas à lire en entier)");
            JarvisApi.AjouterRoute("ui", delegate (Dictionary<string, string> a)
            {
                int p;
                return Rapport.ArbreUI(Arg(a, "chemin"), int.TryParse(Arg(a, "profondeur"), out p) ? p : 3);
            }, "/ui?chemin=&profondeur= : (Cortex) arbre de la fenêtre des options du jeu");
            Logger.LogInfo("Jarvis Cortex prêt : /plans /planete /recherches /foreuse /fantome /fantomes /beton /peindre /fiche /ui");
        }
    }
}
