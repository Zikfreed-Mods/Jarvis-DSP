# Suivi des versions

Pour chaque version : ce qui a été ajouté, ce qui a été essayé en jeu, ce qui reste à essayer et les bugs connus.
Un joueur qui signale un bug joint son journal `Commandes <jour>.txt` (voir README) : la 1re ligne du chargement donne les versions.

## Jarvis Voice Command 1.2.0 : le launcher (publiée le 8/12)

Point de départ du dépôt : historique et anciennes versions effacés (c'étaient des essais). Première release normale.
Dépôt rangé (`Code`, `Scripts`, `Images`), README en anglais avec README.fr.md et README.zh.md.

### Ajouté
- **Jarvis Launcher** (`04a Jarvis Launcher.cs` -> `Jarvis Launcher.exe`, 60 Ko, publié seul sous `Jarvis.Launcher.exe`) :
  on se l'envoie, il va chercher le reste. Ses textes seulement (`06 Langues\<code>\Launcher.txt`, glissés dans le .exe),
  dont un mode d'emploi par langue. Langues en grand en haut, puis :
  - **Jouer** : lance le jeu par Steam avec le profil de Jarvis, sans r2modman ; pose `winhttp.dll` et `doorstop_config.ini`
    dans le dossier du jeu s'ils manquent (avec accord, jamais écrasés) ;
  - **Configurer** : nom, voix, essai du micro (dans la voix) ;
  - **Paramètres** : cases de démarrage, combat, casque, raccourci « Jarvis DSP » sur le bureau, option « le raccourci lance
    directement le jeu » (Maj enfoncée : ouvre le launcher), mises à jour ;
  - **Installer / Mettre à jour** : un clic ; crée le profil « Jarvis » si besoin (BepInExPack depuis Thunderstore), prend la
    dernière version sur GitHub (ou le paquet décompressé à côté, s'il est plus récent), Jarvis seul ou + Cortex, installe
    quand le jeu et la voix sont fermés, puis revient dire si tout s'est bien passé (`%APPDATA%\Jarvis DSP\Mise à jour.log`) ;
  - **Mode d'emploi** : prérequis, lien vers r2modman, que faire si l'installation automatique échoue.
- La voix : « Jarvis, réglages », son menu et le bouton de l'onglet Jarvis du jeu ouvrent le launcher. Elle ne contacte plus
  Internet. Messages du launcher (UDP local) : `configurer`, `relire`, `langue <code>`.
- Dépôt public : ni compte ni jeton. Le launcher lit la version « Latest » de GitHub (`releases/latest`), jamais une préversion.

### Essayé
- Fenêtres en image (`--image fichier.png launcher|parametres|installation|aide`), launcher seul hors du projet, versions lues dans les DLL.
- GitHub sans compte : 60 questions par heure et par adresse Internet ; au-delà, message « réessaie dans une heure ».

### À essayer
- Jouer depuis le launcher (Zikfreed) ; installation complète chez le Cobaye A avec le launcher seul (profil créé, BepInEx,
  fichiers du jeu, voix) ; mise à jour depuis GitHub ; Cortex retiré ; raccourci et lancement direct.

## Jarvis Voice Command 1.1.0 + Jarvis Cortex 0.2.0 (publiée le 8/12)

### Ajouté
- **Partage A / B** : tout ce qui marche sans IA passe dans Jarvis ; la passerelle pour une IA (plans, fiches, `/planete`,
  chantier, béton complet, peinture, `/ui`) dans Cortex. `/planete`, `/foreuse`, `/fantome`, `/fantomes` deviennent des
  commandes de Cortex ; leur code reste dans A (`01q`, `01r`), Cortex les appelle.
- **« Exploite la planète »** (`01s`, `01u`) : grandes foreuses sur chaque gisement, stations en rangée, courant en dernier ;
  fondations mauves au 1er « oui », mise en production au 2e, « non » retire tout. Planète liquide : énergie, liquides, distorteurs.
- **Bases rasées** : une géothermique bâtie par le chantier sur un trou le retire de la liste, comme le fait le jeu.
- **Bétonner la planète** (`01v`, voix « Jarvis, bétonne la planète ») : couleur et motif de l'outil de fondations du mécha,
  lus au « oui ». Les fondations d'une autre couleur sont repeintes sans rien coûter ; les cases nues sont payées avec les
  fondations du mécha. Deux passes (du sud au nord, puis du nord au sud sur les cases oubliées). S'arrête seul s'il manque
  des fondations ou si on quitte la planète ; la relance reprend la suite. Annonces 182 (commencé) et 183 (arrêté).
  Avancement sans rien lancer : `/betonner?etat=1`. Arrêt : « Jarvis, arrête le bétonnage » (`?fin=1`).
- **Cortex `/beton`** : couleur au choix (`couleur=`), `zone=1` (production en jaune, reste de la couleur choisie),
  `repeindre=0`, fondations prises dans les stations et les coffres de la planète puis dans le mécha. **`/peindre`** : repeint gratuitement.
- **Cortex `/recherches`** : stade de la partie, matrices, améliorations.
- **Journaux** (dans A, automatiques, anonymes) : le dossier de la partie suit la graine de la galaxie (une sauvegarde renommée
  garde son historique) ; nouveau `Commandes <jour>.txt` : chaque commande (voix ou outil), chaque annonce, versions au chargement.
- **Outils de développement** dans `Outils\` : traductions, lecture du code du jeu (15, 16), essais hors jeu. `CLAUDE.md` pour contribuer.

### Essayé en jeu
- Exploite la planète : Sargas III et Sargas II (fondations, mise en production, « non »).
- Bases rasées : celles de Sargas II quittent la liste une fois la géothermique bâtie.
- Béton (1re version) sur Craft : marche, mais laissait des anneaux près des pôles et ne prenait pas les coffres.
- Journaux (8/12) : dossier suivi par la graine, `Commandes <jour>.txt` avec les versions au chargement, voix et Cortex démarrés
  sans erreur. Avant le chargement d'une partie, les commandes vont dans `Historique\Commandes <jour>.txt`.
- Béton 2e version (8/12, Craft, couleur de l'outil différente du vert déjà posé) : 310,4k cases repeintes sans rien coûter,
  13,9k fondations posées (exactement les cases nues), fini en 20 s en deux passes, 3 cases restées nues, aucune erreur.
  Le bilan ne comptait pas les cases repeintes : corrigé.
- Jarvis seul, sans Cortex (8/12) : partie chargée, voix démarrée, aucune erreur ; `/planete`, `/beton`, `/fiche`, `/recherches`
  répondent « Commande inconnue » ; la ligne des versions ne cite que Jarvis. Les noms relus par la voix ne sont plus notés au journal.

### À essayer après la sortie
- Béton : arrêt en quittant la planète puis reprise ; bilan avec les cases repeintes.

### Bugs connus
- L'estimation du sable avant le béton est souvent fausse (0) : le coût réel se voit pendant le travail.
- Sous 5 millions de sable, le bétonnage avance doucement (le jeu fait pareil à la main).

## Jarvis Cortex 0.1.0
- `/plans` (plan et relief de la planète, sphères, fiches d'implantation), `/planete`, chantier de Claude (`/fantome`, `/foreuse`).

## Jarvis Voice Command 1.0.0
- Deux mods (Voice Command et Cortex), langues anglaise et chinoise, onglet Jarvis dans les options du jeu, plus de triche
  (Jarvis nomme la recherche qui manque).

## 0.7.0 et avant
- Voir les versions (*Releases*) du dépôt.
