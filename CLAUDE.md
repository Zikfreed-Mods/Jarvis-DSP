# Jarvis DSP — notes pour contribuer (humain ou IA)

Deux mods BepInEx pour Dyson Sphere Program 0.10.35. Le jeu doit tourner avec le mod pour que les commandes répondent.

Dossiers : `Code` (sources .cs), `Scripts` (02, 03, 04, 12, 13, 22), `06 Langues`, `Outils`, `Images`. `Programme` et `Paquets` = refaits, ignorés par Git.
README : `README.md` (anglais, la page d'accueil), `README.fr.md`, `README.zh.md` : les trois à tenir à jour ensemble.

- **A = Jarvis Voice Command** (fichiers 01 à 13, `JarvisDSP.dll`, GUID `zikfreed.dsp.jarvis`) : tout ce qui marche sans Internet ni IA.
  Voix locale (`JarvisVoix.exe`, reconnaissance de Windows), lecture de la partie, annonces, ordres vocaux, les deux journaux.
- **B = Jarvis Cortex** (fichiers 2x, `JarvisCortex.dll`, GUID `zikfreed.dsp.jarvis.cortex`, a besoin de A) : la passerelle
  pour une IA branchée sur la partie (plans, fiches, `/planete`, chantier, béton complet, peinture). Sans IA, il ne sert à rien.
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
- `06 Langues\<code>\Phrases.txt` (voix : textes, commandes, manuel) et `Réponses.txt` (réponses du mod).
- Le code écrit ses réponses en français dans `T("...")` (`01o Langue.cs`). Le 02 refait `fr\Réponses.txt` et range en/zh
  dans le même ordre (nouvelles phrases vides). Traduire dans `Outils\Traductions réponses.txt` (fr ||| en ||| zh),
  puis lancer `Outils\14 Remplir les traductions.ps1`.
- Annonces : phrases `annonce_<code>` des Phrases.txt, variantes séparées par `;;`. Toute nouvelle commande vocale
  reçoit sa ligne dans `[manuel]`. Modifier ces fichiers avec un éditeur qui garde l'UTF-8, jamais par `sed ... a\`.

## Lire le code du jeu
- `Outils\15 Qui utilise.ps1` : qui lit, écrit ou appelle un membre du jeu. `Outils\16 Lire une methode.ps1` : ce que fait une méthode.
  Chemin du jeu Steam par défaut, `-jeu` sinon.
- `/fiche?quoi=recettes|batiments|objets&nom=` (B) : fiche technique tirée du jeu (marche au menu). Réponse longue : `curl -o`.
- `/ui?chemin=&profondeur=` (B) : arbre d'une fenêtre du jeu.

## Voix
- `05 JarvisVoix.cs`, `05a Réglage vocal.cs` (« Configurer » : nom, voix, essai du micro), `05b Manuel.cs` -> `JarvisVoix.exe`. 100 % local.
- `--test` (voix de synthèse, couper `AdaptationOn`), `--rejouer` (enregistrements réels), `--manuel`, `--configurer`,
  `--image fichier.png` (photo de « Configurer » sans l'afficher). Messages UDP locaux (port 8771) du launcher : `configurer`, `relire`, `langue <code>`.

## Launcher
- `04a Jarvis Launcher.cs` -> `Jarvis Launcher.exe` (publié seul sous `Jarvis.Launcher.exe`). Léger : ses textes seulement,
  `06 Langues\<code>\Launcher.txt` glissés dans le .exe (le 02 vérifie que chaque langue a tous les textes et un mode d'emploi).
- Langues, Jouer (Steam + `--doorstop-target` du profil, comme le 04 ; pose `winhttp.dll` et `doorstop_config.ini` dans le
  dossier du jeu s'ils manquent, avec accord), Configurer (la voix), Paramètres (08 Réglages, partagé avec la voix), Installer /
  Mettre à jour (BepInExPack depuis Thunderstore si aucun profil ; dernière release GitHub ; installation par les scripts 12 et 22
  du paquet, jeu fermé), Mode d'emploi, raccourci sur le bureau. Internet seulement sur clic (ou case cochée).
- `--image fichier.png launcher|parametres|installation|aide [fr|en|zh]` (captures du README : `Images\launcher-<code>.png`), `--fenetre` (ouvre la fenêtre même en « lancement direct »).
  La version vient du BepInPlugin du 01 (fichier écrit par le 02).
- Pas de `DictationGrammar` : elle fait rater les commandes sur une vraie voix (mesuré).

## Essais hors jeu
`Outils\Essais\` : petits programmes qui testent des calculs sans le jeu (copilote, bips de distorsion…).

## Avant de publier
Chercher dans les fichiers ajoutés : noms, e-mails, chemins personnels. Rien de personnel dans le dépôt.
