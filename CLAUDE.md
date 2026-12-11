# Jarvis DSP — notes pour contribuer (humain ou IA)

Deux mods BepInEx pour Dyson Sphere Program 0.10.35. Le jeu doit tourner avec le mod pour que les commandes répondent.

Dossiers : `Code` (sources .cs), `Scripts` (02, 03, 04, 12, 13, 22), `06 Langues`, `Outils`, `Images`. `Programme` et `Paquets` = refaits, ignorés par Git.
README : `README.md` (anglais, la page d'accueil), `README.fr.md`, `README.zh.md` : les trois à tenir à jour ensemble.

- **A = Jarvis Voice Command** (fichiers 01 à 13, `JarvisDSP.dll`, GUID `zikfreed.dsp.jarvis`) : tout ce qui marche sans Internet ni IA.
  Voix locale (`JarvisVoix.exe`, reconnaissance de Windows), lecture de la partie, annonces, ordres vocaux, les deux journaux.
- **B = Jarvis Cortex** (fichiers 2x, `JarvisCortex.dll`, GUID `zikfreed.dsp.jarvis.cortex`, a besoin de A) : la passerelle
  pour une IA branchée sur la partie (`/planete`, `/recherches`, chantier, béton complet, peinture, mécha, `/raser`, `/espace`). Sans IA, il ne sert à rien.
  B ajoute ses commandes au serveur de A par `JarvisApi.AjouterRoute` ; A lui ouvre ses internes (`InternalsVisibleTo`).

## Interroger la partie
- Serveur local `http://127.0.0.1:8770/` (texte). Commencer par `/resume`, liste complète : `/aide`.
  `curl -s --max-time 12 http://127.0.0.1:8770/resume` ; arguments : `curl -sG URL --data-urlencode "nom=plaque de fer"` (sans accents).
- Dans une partie inconnue, lire `/recherches` (Cortex) d'abord. Les données sont un instantané.
- Le jeu ne se lit que depuis `Update()` (fil principal), jamais depuis le fil HTTP.
- Rester en lecture seule. Ce qui agit sur la partie attend un ordre du joueur : `/itineraire`, `/combat`, `/annuler`,
  et les commandes qui posent une question (« Je bétonne ? », « Je mets le cap ? »…) puis attendent `/oui` ou `/non`.
  Une IA n'appelle jamais `/oui`, `/combat`, `/graines?cap=1` ni `/fantomes?valider=1` d'elle-même.
  Pour suivre un travail en cours, utiliser la lecture (`/betonner?etat=1`), pas la commande qui le lance.
- Jamais de pilotage automatique du mécha. Pas de triche : Jarvis ne dit que ce que les recherches du joueur montrent.

## Journaux (dans A, automatiques, anonymes)
Dans `%APPDATA%\Jarvis DSP\Historique\<partie>\` (le dossier suit la graine de la galaxie, `graine.txt`) :
- `<jour>.csv` : relevé de la partie toutes les 5 minutes (`01a Journal.cs`). Ne pas lire en entier :
  `/evolution?heures=2&quoi=menace` (ou energie, production, goulots, filons, ou `objet=`).
- `Commandes <jour>.txt` : chaque commande reçue (voix ou outil), chaque annonce, et les versions au chargement.
  C'est ce qu'un joueur envoie avec un rapport de bug.
- Journal de BepInEx : `BepInEx\LogOutput.log` du profil r2modman (effacé à chaque lancement) : erreurs du mod.
- `Voix\<aaaa-mm-jj>.txt` (dans `Historique`, écrit par la voix) : chaque phrase adressée à Jarvis, son score et la commande comprise
  (`0.45 [cle] texte`). Cortex le résume : `/voix?jours=7&detail=1`.
- Journal de BepInEx : Cortex en sort les erreurs, la plus récente en haut : `/erreurs?n=10`.
- Dossier de l'IA : Cortex refait à chaque lancement `Documents\Dyson Sphere Program\Jarvis IA` (`CLAUDE.md` = `AGENTS.md`, texte
  dans `21c IA.cs` ; `NOTES.md` jamais touché).

## Construire
- C# 5 seulement (le `csc.exe` de Windows) : pas de `$"..."`, pas de `?.`, pas de `nameof`.
- `Scripts\02 Compiler.ps1` (tout ; refuse une commande vocale absente du manuel), puis `Scripts\03 Installer.ps1` jeu fermé.
  `02` prend le jeu dans le dossier Steam par défaut et BepInEx dans un profil r2modman ; `03` installe dans le profil « Jarvis ».
  Adapter les chemins en tête des scripts si besoin.
- Nouveau fichier `.cs` : le mettre dans `Code` et l'ajouter à la liste du 02. Fichiers numérotés : 01x = A, 2x = B, 05x = voix.
- Paquets : `Scripts\13 Faire le paquet.ps1` -> `Paquets\Jarvis_Voice_DSP-<v>.zip` et `Jarvis_Cortex_DSP-<v>.zip`
  (refuse s'il manque une traduction). Versions : `BepInPlugin` du 01 (A) et du 21 (B). Noter chaque version dans `Suivi des versions.md`.
- Publier : une release GitHub normale (pas une préversion) par version, notes en anglais puis en français, avec `Jarvis.Launcher.exe`,
  les deux zips. Le lien du README `releases/latest/download/Jarvis.Launcher.exe` vise toujours la dernière.

## Langues
- Six langues : fr (modèle), en, zh, de, es, ja (celles du jeu que la reconnaissance de Windows connaît ; pas ko ni ru).
- `06 Langues\<code>\Phrases.txt` (voix : textes, commandes, manuel) et `Réponses.txt` (réponses du mod).
  de/es/ja : réponses remplies directement dans leur `Réponses.txt` (le 14 ne gère que en/zh).
- Le code écrit ses réponses en français dans `T("...")` (`01o Langue.cs`). Le 02 refait `fr\Réponses.txt` et range en/zh
  dans le même ordre (nouvelles phrases vides). Traduire dans `Outils\Traductions réponses.txt` (fr ||| en ||| zh),
  puis lancer `Outils\14 Remplir les traductions.ps1`.
- Annonces : phrases `annonce_<code>` des Phrases.txt, variantes séparées par `;;`. Toute nouvelle commande vocale
  reçoit sa ligne dans `[manuel]`. Modifier ces fichiers avec un éditeur qui garde l'UTF-8, jamais par `sed ... a\`.

## Lire le code du jeu
- `Outils\15 Qui utilise.ps1` : qui lit, écrit ou appelle un membre du jeu. `Outils\16 Lire une methode.ps1` : ce que fait une méthode.
  Chemin du jeu Steam par défaut, `-jeu` sinon.
- `/fiche?quoi=recettes|batiments|objets&nom=` (B) : fiche technique tirée du jeu (marche au menu). Réponse longue : `curl -o`.
- `/ui` (B) : `fenetres=1` (fenêtres ouvertes), `type=UIxxx&textes=1` (textes visibles d'une fenêtre), `chemin=&profondeur=&actifs=1` (arbre).
- `/mecha` (B) : concevoir le mécha. Lire `/mecha?guide=1` d'abord : calcul exact du jeu, structure d'un plan, règles (jamais appliquer à la place du joueur).
  `etapes=<matériau>` = amélioration os par os selon le stock ; `creer=` = copie dans un matériau ; `peindre=` = copie repeinte (`zone=` pour deux tons) ; `ouvrir=1`, `charger=`.

## Voix
- `05 JarvisVoix.cs`, `05a Réglage vocal.cs` (« Configurer Jarvis » : nom et essai du micro ; les voix sont dans le launcher), `05b Manuel.cs` -> `JarvisVoix.exe`. 100 % local.
- `--test` (voix de synthèse, couper `AdaptationOn`), `--rejouer` (enregistrements réels), `--manuel`, `--configurer`,
  `--image fichier.png` (photo de « Configurer » sans l'afficher). Messages UDP locaux (port 8771) du launcher : `configurer`, `relire`, `langue <code>`.

## Launcher
- `04a Jarvis Launcher.cs` -> `Jarvis Launcher.exe` (publié seul sous `Jarvis.Launcher.exe`). Léger : ses textes seulement,
  `06 Langues\<code>\Launcher.txt` glissés dans le .exe (le 02 vérifie que chaque langue a tous les textes et un mode d'emploi).
- Langues, Jouer (Steam + `--doorstop-target` du profil, comme le 04 ; pose `winhttp.dll` et `doorstop_config.ini` dans le
  dossier du jeu s'ils manquent, avec accord), Configurer Jarvis (nom, micro), Configurer Cortex, Configurer les voix (`FenetreVoix` : voix de Jarvis + effet radio, voix de Cortex, Écouter), Paramètres (08 Réglages, partagé avec la voix), Installer /
  Mettre à jour (BepInExPack depuis Thunderstore si aucun profil ; dernière release GitHub ; installation par les scripts 12 et 22
  du paquet, jeu fermé), Mode d'emploi, raccourci sur le bureau. Internet seulement sur clic (ou case cochée).
- **Configurer Cortex** (bouton orange, `FenetreCortex`) : chemin principal = « Copier la phrase de branchement » (`cortex_phrase` dans le presse-papiers ; le joueur la colle dans l'IA qu'il utilise déjà, qui lit `/guide`), « Cortex branché » quand `/branche` (route cachée de B) répond oui. Chemin secondaire, en bas (« Pas encore d'IA sur ce PC ? ») : IA choisie (`ia_cortex`, « Autre IA… » = `ia_cortex_commande`) puis « Installer et connecter » (`cmd /k <ia> "Bonjour"` dans `Jarvis IA` ; IA absente → sa page d'installation). Nom (`nom_cortex`, dit par la voix à la place de « Cortex »), état ; sa voix (`voix_cortex`) est dans « Configurer les voix ». `--image f.png cortex`.
- Mode d'emploi : onglets Jarvis / Cortex (`[mode_emploi_cortex]`) et liste de 8 langues en haut à droite ; ko et ru n'ont que `06 Langues\<code>\Mode d'emploi.txt` (glissé sous `Aide.<code>.txt`, sans Launcher.txt ni Phrases.txt : pas une langue du launcher ni de la voix).
- `--image fichier.png launcher|parametres|installation|aide [fr|en|zh]` (captures du README : `Images\launcher-<code>.png`), `--fenetre` (ouvre la fenêtre même en « lancement direct »).
  La version vient du BepInPlugin du 01 (fichier écrit par le 02).
- Deux éditions, compilées par le 02 : GitHub (`Programme\Jarvis Launcher.exe`) et Thunderstore / r2modman (`/define:THUNDERSTORE`,
  `Programme\Thunderstore\Jarvis Launcher.exe` : réglages et Jouer seulement, aucun accès à Internet ; Thunderstore refuse un mod qui télécharge
  du code). Mode d'emploi : `[mode_emploi]` ou `[mode_emploi_r2modman]` des Launcher.txt. Paquets Thunderstore : `Paquets\Thunderstore`,
  README trilingue `Scripts\Thunderstore`, `CHANGELOG.md` ; équipe Thunderstore « Zikfreed » (`13 -Equipe`).
- Pas de `DictationGrammar` : elle fait rater les commandes sur une vraie voix (mesuré).

## Wiki
- Sources : `Scripts\Thunderstore\Wiki\<code>\` (1 Démarrer, 2 Commandes, 3 Grands ordres, 4 Versions, écrits à la main, et `Détails.txt`).
  La page 2 reçoit toutes les commandes des Phrases.txt, dans l'ordre d'une partie. Versions : la plus récente en haut.
  Règle : les pages 1 à 3 décrivent TOUJOURS la dernière version (jamais rien de périmé, pas d'historique dedans) ;
  seule la page 4 dit ce qui a changé et quand (versions datées).
- `Scripts\Thunderstore\Faire le wiki.ps1` -> `Paquets\Wiki\Thunderstore\<code>` (pages à coller) et `Paquets\Wiki\GitHub` (onglet Wiki du dépôt).
  `$voix` = langues que la voix comprend dans la version publiée ; pour les autres, les phrases à dire sont les anglaises.
- Publier : GitHub = clone de `Jarvis-DSP.wiki.git`, contenu de `Paquets\Wiki\GitHub`, commit avec l'auteur noreply (jamais par le site, qui signe avec l'e-mail du compte).
  Thunderstore = une page par fichier, titre « Langue · n Titre », par `old.thunderstore.io` (le nouveau site met plusieurs minutes à montrer une page créée : ne pas la recréer). Les images viennent du wiki GitHub : le pousser d'abord.
- Chaque modification visible par le joueur : mettre à jour les sources du wiki, puis **les deux wikis** (GitHub et Thunderstore) à la publication, avec le `CHANGELOG.md` du paquet Thunderstore.
- Le wiki vit à part du dépôt et suit les versions. Une langue de plus = un dossier de plus : tout son wiki est refait.
  Langue que la voix ne connaît pas (ko, ru) : son `[manuel]` traduit va dans `Wiki\<code>\Manuel.txt` ; phrases à dire et captures anglaises.

## Essais hors jeu
`Outils\Essais\` : petits programmes qui testent des calculs sans le jeu (copilote, bips de distorsion…).

## Avant de publier
Chercher dans les fichiers ajoutés : noms, e-mails, chemins personnels. Rien de personnel dans le dépôt.
