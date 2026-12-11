# Jarvis — Démarrer (Français)

> **Info · Prochaine mise à jour (roadmap)**
> - Un bouton « Wiki » dans le launcher, pour ouvrir ce wiki dans ta langue.
> - Des voix plus naturelles pour Jarvis et Cortex, hors ligne, et le choix de l'effet de la voix de Jarvis (aucun, radio, robot).

Jarvis est un assistant vocal pour Dyson Sphere Program. Tu lui parles pendant la partie, il répond à voix haute :
l'énergie, ce qui bloque l'usine, un filon qui s'épuise, la Nuée des ombres, le cap vers une planète, la flotte…

- **Tout reste sur ton PC** : la reconnaissance vocale est celle de Windows, hors ligne. Aucun compte, rien à payer, rien d'envoyé.
- **Il ne pilote pas le mécha** : il met le cap et gère les itinéraires (il pose le repère du jeu) ; c'est toi qui voles.
- **Il n'agit que sur ton ordre**, et pour tout ce qui change ta partie il demande d'abord (« Je bétonne ? »).
- **Pas de triche** : il ne dit que ce que tes recherches te montrent. Quand une info est cachée, il te dit quelle recherche il manque.

Pages de ce wiki : **1 Démarrer** · **2 Commandes** · **3 Grands ordres** · **4 Versions**.

## Ce qu'il te faut

- Dyson Sphere Program 0.10.35, Windows 10 ou 11, un micro (un casque, c'est mieux).
- La **reconnaissance vocale de Windows dans ta langue** : Paramètres Windows > Heure et langue > Langue et région >
  ta langue > Options > Reconnaissance vocale. Un Windows en français l'a en général déjà.

## Installer

Deux façons, au choix. Le mod est le même ; c'est l'installation et le launcher qui changent.

| | Avec r2modman (Thunderstore) | Avec GitHub |
|---|---|---|
| Ce que tu télécharges | rien à la main : r2modman s'en charge | `Jarvis.Launcher.exe`, seul |
| Qui installe | r2modman | le launcher : il télécharge BepInEx et Jarvis, les décompresse et les installe dans un profil |
| Mises à jour | r2modman | le launcher : « Vérifier les mises à jour », puis « Mettre à jour » |
| Lancer le jeu | « Start modded » dans r2modman, ou « Jouer » dans le launcher | « Jouer » dans le launcher, sans r2modman |
| Internet | r2modman seulement ; son launcher n'y va jamais | le launcher, seulement quand tu cliques |
| Cortex (pour une IA) | cherche **Jarvis Cortex DSP** (Jarvis vient avec) | case « Jarvis + Cortex » à l'installation |

Dans les deux cas, au premier lancement, Windows peut afficher « Windows a protégé votre PC » : « Informations
complémentaires », puis « Exécuter quand même » (les programmes ne sont pas signés). La voix démarre et s'arrête avec le jeu.

### Avec r2modman

1. Dans r2modman (ou le Thunderstore Mod Manager), choisis Dyson Sphere Program et un profil.
2. Cherche **Jarvis Voice DSP** et installe-le (BepInEx vient avec).
3. **Start modded**. Les mises à jour arrivent par r2modman.

> **Jarvis Cortex** (le second mod, pour brancher une IA sur ta partie) est aussi sur Thunderstore :
> cherche **Jarvis Cortex DSP** et installe-le, r2modman ajoute Jarvis avec lui. Jarvis marche très bien sans lui.

### Avec GitHub

1. Télécharge **[Jarvis.Launcher.exe](https://github.com/Zikfreed-Mods/Jarvis-DSP/releases/latest/download/Jarvis.Launcher.exe)**
   (page des versions : [Releases](https://github.com/Zikfreed-Mods/Jarvis-DSP/releases)) et lance-le.
2. **Installer Jarvis** : choisis le profil de mods (un profil « Jarvis » est créé s'il n'y en a pas), puis « Jarvis seul »
   ou « Jarvis + Cortex », et **Installer**. Jeu fermé : le launcher se ferme quelques secondes pour installer, puis revient.
3. **Jouer**. Plus tard, le même bouton devient **Mettre à jour**.

![Le launcher de GitHub]({images}/launcher-github-{langue}.png)

![L'installation]({images}/installation-{langue}.png)

## Régler la voix

Le **Jarvis Launcher** (dans le dossier du mod, ou dis « Jarvis, réglages »). Voici celui de r2modman ; celui de GitHub
a en plus le bouton d'installation et de mise à jour.

![Le Jarvis Launcher]({images}/launcher-{langue}.png)

- **Langue** de Jarvis : en haut (reconnaissance et réponses).
- **Jouer** : lance le jeu avec ce profil sans ouvrir r2modman.
- **Configurer Jarvis (nom, micro)**, **Paramètres** et **Mode d'emploi** : voir ci-dessous.
- **Configurer Cortex (ton IA)**, en orange : brancher sur la partie l'IA que tu utilises déjà, en lui collant une phrase (facultatif, voir ci-dessous).
- **Configurer les voix**, en violet : la voix de Jarvis et celle de Cortex (voir ci-dessous).
- **Mode d'emploi** : en 8 langues (la langue se choisit en haut à droite), deux onglets, Jarvis et Cortex (installer, brancher ton IA, utiliser), avec les liens vers r2modman et la page des versions.

**Configurer Jarvis** : son nom et un essai du micro avec quelques phrases. À faire une fois :
la reconnaissance s'habitue à ta voix pendant cet essai. Rien n'est enregistré.

![Configurer Jarvis]({images}/configurer-{langue}.png)

**Configurer Cortex** (avec Jarvis Cortex, installé par le launcher de GitHub) : jeu lancé, clique sur **Copier la phrase de branchement**, colle-la dans l'IA que tu utilises déjà (l'application Claude, VS Code, ChatGPT Codex…) et envoie-la ; si elle demande la permission de lire le jeu (127.0.0.1:8770), réponds oui, sans redemander. Le jeu dit « Cortex en ligne » et la fenêtre affiche « Cortex branché ». Pas encore d'IA sur ce PC ? Choisis-en une en bas (Claude Code, ChatGPT Codex, Qwen Code ou « Autre IA… ») et clique sur **Installer et connecter** : elle s'ouvre dans le dossier `Documents\Dyson Sphere Program\Jarvis IA` avec « Bonjour » (sinon, sa page d'installation). Écrans de Claude Code, en anglais : « 1. Yes, I trust this folder », puis, pour te connecter, « 1. Claude account with subscription » (pas la Console, facturée à l'usage). Rien ne part vers l'IA au lancement du jeu : elle ne travaille que quand tu lui parles. Un chat dans le navigateur (claude.ai, chatgpt.com) ne peut pas joindre le jeu.

![Configurer Cortex]({images}/cortex-{langue}.png)

**Configurer les voix** : la voix de Jarvis (avec ou sans effet radio) et celle de Cortex, au même endroit, chacune avec « Écouter ». Jamais la même voix pour les deux : si Jarvis prend celle de Cortex, Cortex repasse en « Automatique ». « + Voix » ouvre la page de Windows pour en installer d'autres (Windows n'en a que 2 ou 3 par langue).

![Configurer les voix]({images}/voix-{langue}.png)

**Paramètres** :
- **Ordres de combat à la voix** : à décocher si tu ne veux pas qu'il touche à la flotte.
- **Ouvrir le launcher quand le jeu démarre** (sauf si tu l'as lancé avec « Jouer »).
- **Reprendre la dernière partie au lancement** : compte à rebours de 10 s sur « Continuer », annulé par une touche. Il charge la dernière partie que tu as chargée ou sauvegardée (le bouton « Continuer » du jeu aussi).
- **Ouvrir le manuel des commandes à chaque lancement.**
- **Je joue avec un casque** : tu peux répondre « oui » ou « non » sans attendre le bip.
- **Raccourci sur le bureau**, qui peut lancer directement le jeu (touche Maj enfoncée : il ouvre le launcher).
- **Vérifier les mises à jour à l'ouverture de cette fenêtre** : launcher de GitHub seulement (il demande à GitHub).

![Paramètres]({images}/parametres-{langue}.png)

## Parler à Jarvis

- Dis **« Jarvis »**, attends le petit bip, puis ta phrase : « Jarvis, l'énergie ». Parle normalement, sans crier.
  Tu peux aussi tout dire d'un coup : « Jarvis, l'énergie ».
- **Touches** (page des touches du jeu, tout en bas) : **parler** (maintenir pour parler sans dire « Jarvis »),
  **marche** et **arrêt**. Au départ : bouton « précédent » de la souris = parler, « suivant » = arrêt puis marche.
  À l'arrêt, « parler » marche quand même : il n'écoute alors que quand tu appuies.
- **Questions** : réponds **« oui »** ou **« non »**, sans redire son nom. Avec un casque, coche « Je joue avec un casque »
  dans les Paramètres : tu peux répondre pendant qu'il parle.
- **« Jarvis, stop »** le fait taire. **« Jarvis, pause »** : il n'écoute plus que « Jarvis, réveille-toi »
  (pratique pour parler à quelqu'un d'autre).
- **« Jarvis, ouvre le manuel »** : toutes les commandes dans ton navigateur, avec une recherche.

## Les annonces

Jarvis parle aussi sans qu'on lui demande. Tu choisis lesquelles dans les options du jeu, onglet **Jarvis**
(essentielles, importantes ou toutes).
- **Alertes du jeu** : attaque au sol ou dans l'espace, relais qui arrive, bouclier tombé, graine en approche,
  bâtiment détruit, filon ou puits de pétrole épuisé.
- **Vol** : distorsion engagée et temps de vol, arrêts pour recharger, arrivée, danger sur la route, combustible du mécha.
- **Combat** : flotte ennemie en route et temps avant contact, fin de l'attaque, rapport court, pertes, cibles terminées
  (« On attaque quoi ? »), flotte à bord.
- **Graines** : départ d'une graine, à portée, dépassée, détruite, et les bips de coupure de la distorsion.
- **Nettoyage** : planète nettoyée, système nettoyé, cible suivante de la purge.
- **Chantiers** : mise en production terminée, bétonnage fini ou arrêté.
- **Espace** : message cosmique détecté, puis trouvé.

## Réglages et fichiers

- **Options du jeu, onglet Jarvis** : volume, annonces, filons épuisés, ordres de combat, bouton vers la fenêtre de la voix.
- **Quand Jarvis est à l'arrêt** (options du jeu, onglet Jarvis) : se taire (plus aucune annonce) et/ou écouter quand même la touche « parler ». Il reste à l'arrêt d'un lancement à l'autre.
- **Roue des alertes** : clic droit sur un objet pour cacher ses icônes « objet manquant » et ses objets tombés au sol ; un second clic droit les remet.
- **Launcher** : nom et micro (Configurer Jarvis), voix (Configurer les voix), ton IA (Configurer Cortex), Paramètres (voir plus haut).
- Tes fichiers : `%APPDATA%\Jarvis DSP` (réglages, journaux, manuel). Rien n'est enregistré en son.
  `08 Réglages.txt` y contient tous les réglages, même ceux sans bouton (garder un journal, seuil de reconnaissance…).

## Un problème ?

- **Il ne comprend pas** : refais l'essai du micro (Configurer), parle plus près du micro, vérifie que la
  reconnaissance vocale de Windows est installée pour la langue choisie. Un casque évite qu'il s'entende lui-même.
- **Il ne répond rien du tout** : le jeu a-t-il été lancé avec le profil qui contient Jarvis ?
- **« Windows a protégé votre PC »** : voir Installer, plus haut.
- **Signaler un bug** : ouvre un ticket sur [GitHub](https://github.com/Zikfreed-Mods/Jarvis-DSP/issues) avec
  `JarvisVoix.log` et le journal du jour (`Historique\<partie>\Commandes <jour>.txt`), tous deux dans `%APPDATA%\Jarvis DSP`.
  Écris dans ta langue, ça ira.
