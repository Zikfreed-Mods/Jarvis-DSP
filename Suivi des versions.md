# Suivi des versions

Pour chaque version : ce qui a été ajouté, ce qui a été essayé en jeu, ce qui reste à essayer et les bugs connus.
Un joueur qui signale un bug joint son journal `Commandes <jour>.txt` (voir README) : la 1re ligne du chargement donne les versions.

## Jarvis Voice Command 1.3.0 + Jarvis Cortex 0.3.0 : allemand, espagnol, japonais (prête le 9/12, PAS publiée)

### Ajouté
- **`/guide`** (Cortex, `21b Guide.cs`) : ce qu'une IA doit savoir en se branchant (qui fait quoi, comment interroger, règles, outils
  par besoin). Les README et le README de Cortex disent de le lire en premier.
- **Manuel de Cortex** (`Cortex\Manuel Cortex.<langue>.html`, 9/12) : page HTML (recherche, blocs à déplier, commandes « lecture » ou « écrit », « (Jarvis) » et « Cortex en plus », règles, mécha, « Prévu »). Français relu par Zikfreed le 10/12 ; traduit en en, zh, de, es, ja le 10/12 ; ko et ru à faire. Où le livrer (paquet ou servi par Cortex) : pas encore décidé.
- **Surveiller une tour** (9/12, `01zc Surveiller.cs`, commande de Cortex `/surveiller?planete=&station=&objet=`) : Jarvis relève
  le stock toutes les 10 s et annonce tout seul la tour à moitié (temps restant d'après ce qui arrive vraiment sur la dernière
  heure ; annonce 184, ou 186 sans débit) puis pleine (185). Gardé d'une partie à l'autre (`Surveillances.txt`). Essayé : relu au
  rechargement (corrigé : le nom de la partie arrive après le chargement). Annonces à moitié et pleine : PAS ENCORE ENTENDUES.
- **Masquer les alertes d'un objet** (9/12, `01zd Alertes masquees.cs`) : clic GAUCHE sur un objet de la liste des alertes (roue en
  haut) : ses icônes « objet manquant » disparaissent de l'écran, l'icône s'estompe ; 2e clic = elles reviennent. Affichage
  seulement (éteintes le temps de `WarningSystem.DrawFocusDetail`, signal 405 ; la fenêtre capte les clics : souris lue dans
  `UIWarningWindow._OnUpdate`). ESSAYÉ le 9/12 : marche (panneaux masqués).
- **Muet à l'arrêt** et **touche « parler » à l'arrêt** (9/12, Options > Jarvis, `arret_muet` et `parler_arret` du 08) : à l'arrêt, plus aucune annonce ni bip ; la touche « parler »
  au choix (cochée par défaut). Erreur rouge au survol des cases avec bulle corrigée (UIButton sans transitions, bug de la 1.2.0).
- **Pod de départ** : `/raser` ne démonte jamais un bâtiment que le joueur ne peut pas poser (le pod : multijoueur, succès Steam).
- **Fantômes géothermiques** : toujours un paramètre
  (erreur rouge UIRemoveBasePitButton corrigée, réparés au chargement).
- **Concevoir le mécha** (9/12, `01ze Mecha.cs`, commande de Cortex `/mecha`) : l'outil de l'IA pour l'éditeur du mécha.
  `guide=1` = tout le savoir (calcul du jeu `MechaAppearance.CalculateProperty` lu dans le code 0.10.35, structure d'un plan,
  règles) pour qu'une IA n'ait rien à refaire. `/mecha` : appliqué et éditeur, os par os (cubes, remplissage, multiplicateur,
  apport), 8 emplacements (matériau + couleurs), 30 matériaux et « tout le plan dans ce matériau » avec le coût ; ligne
  « Vérification » (formule de Jarvis = jeu). `ouvrir=1`, `charger=<plan>` (jamais appliqué : c'est le clic du joueur),
  `etapes=<matériau>[&budget=]` (amélioration os par os, la plus rentable d'abord, avec le stock du joueur : début de partie),
  `creer=<matériau>&nom=[&etapes=k]` (copie enregistrée dans Customize\Mecha, couleurs gardées, ne remplace rien).
  ESSAYÉ le 9/12 : formule = jeu (7344 et 3938 hp) ; Icarus II en 39 étapes de lentilles = 6142 hp prévus et lus dans le jeu.
  Découverte : les plans fournis sont remplis à 200-2000 % (au-delà de 100 %, un cube rapporte presque rien).
  `peindre=<empl.>:#RRGGBB,...&nom=[&zone=<parties>&de=&vers=]` : copie repeinte, deux tons par partie du corps ; règles du « beau » dans le guide.
  Réserve du design (`Mecha.diyItems`, affichée) : le transfert sac -> réserve est sans retour ; appliquer un design rend l'ancienne armure à la réserve (on paie la différence), lu dans `UIMechaEditor.ApplyMechaAppearance`. PAS INSTALLÉ (jeu ouvert).
  ESSAYÉ : « Rempart Braise » (orange 60 %, rouge 31 % sur épaules, bras, avant-bras, jambes, genoux ; graphite ; or), 7344 hp inchangés. Rendu validé par Zikfreed le 9/12 (« Il me plaît »).
- **Ferme mixte lave + solaire** (9/12, `01zb Lave.cs`, essais sur Gamma Pegasi I) : sur une planète de lave (waterItemId = -1),
  `/exploiter?solaire=1` pose d'abord la géothermie sur la lave (force du jeu, `PowerSystem.CalculateGeothermalStrength`,
  meilleure orientation sur 4, 12,5 m entre deux, `ecartlave=` pour essayer), puis les panneaux au sec. Prévision = jeu au 0,1 %
  près (48 centrales bâties, 131 % en moyenne) ; aucune gêne entre centrales sur la lave (SetGeothermalAffectStrength ne joue
  qu'autour des trous de la Nuée). Gamma Pegasi I : 334 places, 1,47 GW + 31 500 panneaux ≈ 6,4 GW. Jamais de socle ni de béton
  sur une planète de lave ; la tour et les stations jamais sur la lave ; les colonnes d'échangeurs sautent la lave, les tapis
  passent dessus (une seule tour d'énergie, règle de Zikfreed). Codé après le 3e essai : PAS ENCORE ESSAYÉ.
  `/geothermie` (Cortex, lecture) : centrales, force, carte de la lave (`carte=1`). Des centrales géothermiques seules ne
  rendent plus une planète « déjà colonisée ». Cortex : `/exploiter?minerais=fer,silice` ; la voix (Jarvis) mine tout.
  `/lignes?objet=` (Cortex, lecture) : qui livre qui entre planètes (portée, départ minimum, vaisseaux).
- **`/blocs`** (Cortex, 9/12, `01z Blocs.cs`, essayé sur Craft, validé par Zikfreed) : peint le **bus des bâtiments** en rouge et le
  **bloc des fondations** en jaune, pour les repérer en volant. Bloc = ce qui est relié par tapis et trieurs, bordé par les tours ;
  bus = au moins la moitié des machines font des bâtiments, avec les tours à 35 m d'une machine ou d'un entrepôt et les petits
  groupes reliés à ces tours (distributeur + entrepôt + trieur : bus à drones de Craft, 180 × 96 m) ; coffres reliés compris ;
  rectangle en latitude × longitude, tours avec leur largeur. `voir=1` (liste), `tous=1` (les 261 blocs : trop de rouge),
  `zone=` (lecture). Question puis « oui » ; repeint seulement les fondations posées (gratuit). Idée suivante : le pixel art.
- **Voix (9/12, à installer)** : « fais une ferme éolienne » / « fais une ferme solaire » (`/exploiter?voix=1&eolien=1`,
  `&solaire=1`, mêmes deux « oui » qu'« exploite la planète », le nombre d'éoliennes ou de panneaux dit à l'oreille).
  « Retour à la dernière planète » depuis une planète = celle d'avant (01g retient la précédente) ; + « planète précédente ».
  Eta Octantis I : ferme lancée le 9/12 (4 517 éoliennes prévues, 1 266 posées d'un coup, le reste attend les objets).
- **Ferme à éoliennes** (A, 9/12, `/exploiter?eolien=1`, `01x Eoliennes.cs`, réglages dans `01s` et `01u`) : essayée sur
  Resource 1 IV (vent 150 %, rayon 200 m), bâtie en essai : 4 484 éoliennes prévues
  (4 400 posées, 84 faute de stock), 1,98 GW, 34 échangeurs en charge, 29 tours de Tesla, satisfaction 100 %.
  Première disposition (anneaux tous les 10,55 m) : 4 280 éoliennes, 32 échangeurs. Tour d'énergie : vides demandés sans limite.
- **`/raser`** : phrase vocale « rase la planète » (6 langues, manuel) ; ce qui ne rentre pas dans l'inventaire va dans
  des entrepôts MK II posés à côté du mécha (payés par le stock), le reste reste au sol. Pas encore essayé.
- **`/raser`** (A, 9/12, `01w Raser.cs`) : démonte tout sur la planète où l'on est, sauf les stations logistiques
  (les mines avancées, qui ont aussi une « station » `isVeinCollector`, sont démontées). Même geste que le joueur
  (`PlayerAction_Build.DoDismantleObject`) : objets dans l'inventaire, le reste perdu. Question puis « oui ». Pas encore de phrase vocale.
  Essayé sur Resource 1 IV : 101 bâtiments démontés, la station interstellaire gardée, aucune erreur.
- **Bug** : le bilan du bétonnage (« 49,2k fondations posées ») sous-compte : 61,9k cases réellement couvertes.
- Trois langues complètes, traduites par IA depuis le français : `de` (de-DE), `es` (es-ES), `ja` (ja-JP), chacune avec
  `Phrases.txt` (voix, commandes, manuel, annonces, lecture), `Réponses.txt` (430/430) et `Launcher.txt` (2 modes d'emploi).
  Noms d'objets, bâtiments et termes de combat pris dans les fichiers de langue du jeu (`Locale\1031`, `3082`, `1041`).
  Ce sont les langues du jeu que la reconnaissance de Windows sait écouter (pas le coréen ni le russe).
- Mod : la langue du jeu allemande, espagnole ou japonaise est reconnue quand la voix n'en impose pas ; nombres en
  « 1,5 » en allemand et en espagnol, « 1.5 » en japonais.
- Launcher : 6 boutons de langue, police réduite pour que chaque nom tienne.
- Wiki Thunderstore (`Faire le wiki.ps1`, `Wiki\de|es|ja.md`), README (4) et script 12 : les six langues.
- `de`, `es`, `ja` : réponses remplies directement dans leur `Réponses.txt` (le 14 ne gère que en/zh).
- Wiki à part (Thunderstore + onglet Wiki de GitHub), 4 pages par langue, captures : `Scripts\Thunderstore\Faire le wiki.ps1`.
  Captures dans les 6 langues, prises sur la version en cours (6 boutons de langue). À la sortie : ajouter `de`, `es`, `ja`
  à `$voix` (phrases à dire dans leur langue) et retirer la ligne de la roadmap sur les langues.
  Wikis publiés le 9/12 (GitHub : 24 pages + 36 images ; Thunderstore : 24 pages).
- À la sortie : mettre à jour **les deux wikis** (page 4 Versions, et tout ce qui a changé) et faire un `CHANGELOG.md`
  propre à Thunderstore (celui de la 1.2.0 parle de Cortex, qui n'y est pas).
- **Raser en deux « oui »** (Zikfreed, 10/12) : « Je rase ? », oui, puis « Sûr ? Tout sera démonté… Je rase vraiment ? », oui (`01w`, `RaserConfirmer`). PAS essayé en jeu (sur Craft, sauvegarde avant).
- **Historique de la voix jour par jour** (Zikfreed, 10/12 : « pour que Cortex puisse analyser » ; c'était l'idée du « livre de Jarvis »,
  jamais faite jusque-là) : `05 Journal` écrit aussi `Historique\Voix\<aaaa-mm-jj>.txt` (gardé), avec la clé de la commande
  (`0.45 [cle] texte (durée)`) et « Démarré, seuil, langue ». Cortex : `/voix?jours=7&detail=1` (par jour : phrases, score moyen,
  sous le seuil ; commandes les moins bien comprises). Le JarvisVoix.log reste (effacé au-delà de 200 Ko).
- Le 02 prend aussi les `T("...")` de Cortex (fichiers 2x) dans les Réponses.txt.
- **Essais du 10/12 après-midi** (partie « plopy AVANT CORTEX », Départ) :
  - Raser en deux « oui » : 17,9k bâtiments démontés en ~15 s de jeu figé, 0 erreur, 31 stations gardées. MAIS 42 entrepôts posés
    n'ont pas suffi : « 26 120 déchets jetés » au sol. À faire : assez d'entrepôts (ou s'arrêter avant), et ne pas recompter au
    « raser » suivant les entrepôts posés par Jarvis.
  - Bétonnage : bug du sous-compte PAS reproduit. 11k posées = 11k cases couvertes, puis 29k = 29k (mesure directe ajoutée au
    bilan). L'écart avec les « fondations parties du stock » vient des fondations rajoutées par le joueur ou la logistique du
    mécha pendant le travail. Il reste 551 cases nues = la piscine de Zikfreed et sa marge (eau à < 40 m d'une pompe à eau gardée,
    `PresDeLEau`, « déconseillé, pas interdit » : la pompe continue à pomper sous le béton, mais on ne pourrait plus la poser).
    Question corrigée (« sauf l'eau près de tes N pompes à eau »), à vérifier à l'œil par Zikfreed.
  - `/espace?spoil=1` : 21 messages cosmiques, 0 détecté, communicateur de la Nuée près du Soleil, 500 doodads (139 stations
    abandonnées, 126 cargos, 123 monolithes noirs, 112 météorites). À corriger : les noms des messages sortent en « 坐标99 »
    (nom interne non traduit : afficher « n° 99 ») ; l'étoile la plus proche est souvent « ? » (objet loin des étoiles : chercher la
    plus proche soi-même). Les deux phrases nouvelles du béton sont à traduire (02 jeu fermé).
  - `/espace` corrigé : « Message n° 99 » au lieu du nom interne, et l'étoile la plus proche calculée (« dans le vide, à 6 al
    d'Eta Octantis ») : les messages et les épaves flottent loin des étoiles, le jeu ne leur en donne pas.
  - Béton relancé avec la marge de 14 m : question juste (« sauf l'eau près de tes 43 pompes à eau »), 12,3k posées = 12,3k
    couvertes, puis 27,4k = 27,4k ; 745 cases nues gardées : piscine INTACTE (vu par Zikfreed, photo du 10/12).
- **Messages cosmiques, essai du 10/12** : n° 99 = « Dédale » (prototype endommagé). « Obtenir l'objet » ajoute une DÉCORATION
  (Player.vegetableCollection, à poser depuis le menu de construction, partie « végétation »), puis un délai d'environ 2 h
  (DoodadManager.TryCollectDecoration, seulement après le tutoriel). `/espace` montre maintenant ce que donne chaque objet
  (« donne 1 × …, délai 2 h ») et le vrai nom du message. Jarvis n'avait rien annoncé en approchant : ajout des annonces
  187 (« Message cosmique détecté : {lieu}, à {distance} ») et 188 (trouvé), `01zf Espace.cs`, niveau « importante ».
  ESSAYÉ le 10/12 : l'approche du Dédale n° 11 a bien déclenché l'annonce. La voix lit « distance= » tel quel (05).
  Demande de Zikfreed : une commande pour TOUT récolter à distance (voir ce que donne chaque objet) = triche ; la lecture
  (`/espace?spoil=1`) répond déjà à « que donne chaque objet ». À décider avec lui.
- **Récolte de tous les objets de l'espace** (`/espace?recolter=1&spoil=1`, OUTIL DE DÉVELOPPEMENT, triche, jamais public),
  essayée le 10/12, 0 erreur : 521 objets récoltés d'un coup (TryCollectDecoration(d, ignoreDistance: true)). Ce que chacun donne :
  station abandonnée = 50 × 4 plantes (herbe-lampe, fleur à bordure verte, herbe des rochers, lotus méduse), délai 0,5 h ;
  cargo abandonné = 100 rambardes holographiques, 20 lanceurs de feux d'artifice, 10 blocs étranges, 50 fleurs spiralées, 0,5 h ;
  monolithe noir = 1 monolithe, 0,5 h ; météorite = 50 cristaux de météorite, 0,5 h ; messages cosmiques : Dédale (1, 2 h),
  Satellite mystérieux (10 terminaux, 1 h), Débris lunaires (4 rovers lunaires, 1 h), Avion en papier (4, 1 h) ;
  communicateur de la Nuée = 1 Statue de la paix. Tout est décoratif (collection de végétation).
- **« Reprendre la dernière partie » prenait un vieil état** (Zikfreed, 10/12) : le bouton « Continuer » du jeu ne charge que
  `_lastexit_` (écrit seulement quand on QUITTE le jeu normalement) ; après une sauvegarde manuelle puis une fermeture brutale
  (Claude qui ferme le jeu pour installer), il reprenait un état ancien (ex. Départ rasé). Corrigé : le compte à rebours charge la
  dernière partie chargée ou sauvegardée (manuelle, auto ou `_lastexit_`, retenue dans `%APPDATA%\Jarvis DSP\Derniere partie.txt` par `01zg Reprendre.cs`, Harmony), sinon la plus récente. PAS essayé (Zikfreed a annulé le compte à rebours).
- **Raser, suite de l'essai** (Zikfreed, 10/12) : s'arrête dès que ce qui tombe au sol ne tient plus dans les entrepôts
  disponibles (inventaire, MK II puis MK I, y compris ceux démontés), vérifié tous les 20 bâtiments ; garde les entrepôts non
  vides (dont ceux qu'il vient de remplir). ESSAYÉ le 10/12 sur Départ : 2080 bâtiments démontés sur 17,9k, arrêt « plus de place », 4 entrepôts posés, rien au sol, 0 erreur, instantané.
- **Raser, 3e version** (Zikfreed, 10/12, après l'essai : « 4 entrepôts seulement alors que j'en avais 48 + 38 ») :
  - la place restante comptait chaque déchet à part (le jeu en jette un par bâtiment) : il s'arrêtait bien trop tôt. Regroupés par objet ;
  - ordre : d'abord tapis, trieurs, répartiteurs, panneaux solaires, foreuses ; puis l'industrie ; puis ce qui contient (entrepôts,
    réservoirs) ; le courant (pylônes, tours, centrales, accumulateurs) et la défense en DERNIER ; par sorte de bâtiment dans chaque temps ;
  - entrepôts posés en colonnes aussi hautes que la recherche le permet (`storageLevel`, liaison 14 -> 15 comme l'outil du jeu), MK II puis MK I,
    objets triés par sorte (un entrepôt = une sorte, sauf aux jointures).
  ESSAYÉ le 10/12 sur Départ : 17,9k -> 1143 restants, 93 entrepôts posés, 0 erreur ; gel d'environ 10 s (la réponse HTTP s'est perdue).
  À voir en jeu : les colonnes, le message final (non reçu).
- **Raser, 4e version** (10/12, après l'essai : 171 500 objets au sol) : place vérifiée après CHAQUE bâtiment (compteur
  incrémental des déchets) et AVANT chaque réservoir (son fluide compté d'avance : vingt réservoirs démontés d'un coup entre deux
  vérifications avaient tout jeté au sol) ; entrepôts tombés au sol utilisés comme coffres avant d'être rangés ; `/raser?etat=1` =
  dernier bilan, objets au sol de la planète par sorte, cases libres des entrepôts (la réponse HTTP se perd pendant le gel).
  ESSAYÉ le 10/12 sur Départ (sauvegarde intacte, 0 objet au sol avant) : 16,7k démontés, arrêt « plus de place », 78 entrepôts
  posés en colonnes, **0 objet au sol**, 163 cases libres sur 4170, 1160 bâtiments restent, 0 erreur.
- **Bouton « Continuer » du jeu** : passe aussi par la dernière partie retenue (Harmony sur `UIMainMenu.OnContinueButtonClick`, 01zg).
  Compte à rebours ESSAYÉ le 10/12 : a chargé « plopy AVANT CORTEX ». Le bouton lui-même : pas encore essayé.
- **Idée de Zikfreed pour raser++ (10/12, après la 1.3.0)** : la vraie cible est Lave (raser puis `/exploiter`), pas Départ (essai,
  le pire cas : laboratoires pleins, des dizaines de sortes d'objets). Méthode « humaine » : poser les stocks, mesurer la place, ne
  toucher ni aux stocks de la planète (entrepôts, réservoirs) ni aux stations ; ou mieux : poser des stations « temporaires » près du
  mécha (dégager la place si besoin), des piles d'entrepôts dessous, regrouper les ressources dedans, priorité élevée pour qu'elles
  soient vidées en premier par le réseau logistique.
- **Raser pour évacuer** (`/raser?evacuer=1`, Zikfreed 10/12, deux « oui ») : raser comme d'habitude, puis ce qui est rangé à moins
  de 60 m du mécha (entrepôts MK I/II, réservoirs) ET demandé par une station (télérécepteur d'une autre planète, récepteur local
  ici) part dans des stations interstellaires « Temporaire » (inventaire), au nord du mécha, en télépourvoyeur et pourvoyeur local :
  les vaisseaux des stations qui demandent viennent vider (comme un collecteur orbital, sans courant) ; entrepôts vidés démontés.
  Fluides en réservoirs (10 000 par réservoir) ; réservoirs pleins de la planète gardés. ESSAYÉ le 10/12 sur Départ (1er coup) :
  17,9k démontés, 36 entrepôts + 5 réservoirs, puis 12 stations temporaires, 223,3k objets de 54 sortes, 36 entrepôts/réservoirs
  vidés démontés, 0 au sol, 0 erreur. À vérifier en jeu : les vaisseaux viennent-ils vider ? Priorité : pas de « priorité de
  pourvoyeur » dans le jeu (`routePriority` = routes désignées). À faire : phrase vocale, manuel, wiki ; prendre les stations
  rendues par le démontage ; ne pas vider les entrepôts du joueur dans les 60 m (seulement ceux posés par Jarvis).
  Bugs vus par Zikfreed (photos) et corrigés le 10/12 : même objet dans plusieurs cases d'une station (interdit par le jeu) ->
  une case par objet et par station ; stations chevauchées (16 m) -> 26 m ; entrepôts flottants (bas de colonne démonté sous un
  entrepôt encore plein) -> jamais sous un autre qui reste ; petits stocks (< 1/10 de case) n'ouvrent plus de station ;
  l'inventaire : ce que le démontage y a mis hors bâtiments et demandé part aussi. Vidange observée (une case à 12 000 sur 20 000).
  Stations sans courant (« Recharge impossible ») : les vaisseaux des stations qui demandent viennent quand même.
  Évacuer prend maintenant TOUTE la planète (Zikfreed : « pas besoin d'être près des entrepôts ») et complète d'abord les stations
  qui ont déjà l'objet. ESSAYÉ le 10/12 (raser?evacuer=1 depuis la sauvegarde intacte) : 17,9k démontés, ~11,9k objets dans les
  stations existantes, 8 stations temporaires, 324,9k objets de 31 sortes, 46 entrepôts/réservoirs vidés démontés, 0 au sol, 0 erreur.
  2e passe : 4 entrepôts vides démontés SOUS des pleins (flottants, photo de Zikfreed) -> raser ne démonte plus un entrepôt ou
  réservoir sous un autre plein ; plateaux des stations temporaires qui se touchaient -> 34 m.
  Puis (Zikfreed) : TOUTES les ressources partent en stations (demandées d'abord, puis les gros stocks), jamais les bâtiments
  (ils vont dans l'inventaire, le joueur les range) ; pas de 2e passe tant que les stations « Temporaire » sont pleines à plus de
  50 %. DERNIER ESSAI du 10/12 : 17,9k démontés, 14 stations temporaires, 332,6k objets de 58 sortes dont 51 demandées,
  48 entrepôts/réservoirs vidés démontés, ~9,4k objets dans les stations existantes, 0 au sol, 0 erreur.
  Plus tard : relier par tapis des entrepôts à une station (idée de Zikfreed) ; regrouper les stations presque vides.
  Garde-fou de la 2e passe : la mesure « plein à 50 % de la capacité » ne marchait pas (petites quantités) ; remplacé par « les
  vaisseaux ont emporté moins de 10 % de ce que Jarvis a mis » (retenu jusqu'à la fermeture du jeu). Installé, PAS essayé.
  Accumulateurs chargés en priorité dans les stations, avec ce qui est demandé (Zikfreed). Onglet « Priorités » des stations : non
  réglé (routes désignées). Bilan de Zikfreed : essai réussi ; il ne reste que des stations et des entrepôts de bâtiments ; Départ
  était le mauvais exemple (planète du début, très chargée).
- **Incident du 10/12, 22 h 10** : au lancement, le jeu a démarré avec ses paramètres par défaut (choix de la langue, musique,
  résolution) alors que `options.xml` était intact. Rien dans les journaux. Probable : fermetures de force (Stop-Process) à répétition.
  Copie dans `Perso\Sauvegardes du jeu` ; un nouveau lancement a tout relu. À surveiller.
- **Raser++, suite des idées de Zikfreed (10/12)** : trois façons de raser, au choix du joueur :
  1. « à la baraki » : tout tombe au sol, le joueur ne garde que les bâtiments (les ressources au sol sont détruites) ;
  2. « stocker » (la 1.3.0) : entrepôts en colonnes à côté du mécha ;
  3. « évacuer » : stations temporaires, priorité élevée, vidées par le réseau logistique (voir plus haut).
  Améliorations de « stocker » : les fluides (pétrole, hydrogène…) dans des RÉSERVOIRS (10 000 par réservoir contre 1200 dans un
  MK II) ; l'inventaire ne reçoit que les bâtiments démontés, les ressources vont directement en coffres ; se servir de ce que le
  démontage rend (réservoirs, entrepôts, stations) ; réservoirs, stations et stocks pleins en DERNIER ; pousser : une station
  remplie d'une ressource, ses entrepôts reliés par tapis. Exemple de l'essai : il restait 16 entrepôts MK I, 27 réservoirs et 20 stations sur le mécha.
- **Objets de l'espace : décision de Zikfreed (10/12)** : pas d'annonce des épaves par défaut (coupée) ; `/espace` reste dans Cortex
  avec `spoil=1` et `recolter=1&spoil=1` DOCUMENTÉS (aide, guide, instructions de l'IA) : c'est le joueur qui décide. Avertissement
  partout : Cortex lit tout le jeu, comme un admin ; mal utilisé, il gâche la découverte. À reporter dans le README de Cortex, le wiki, le CHANGELOG.
- **Jarvis à l'arrêt, essayé le 10/12** : se tait ; n'écoute que la touche « parler ». La seule réponse inattendue suivait un
  appui sur la touche (« cap sur Lave » compris « qu'est-ce qui ne va pas », 0,60) : reconnaissance, pas le mode.
- **Idée de Zikfreed (10/12), après la 1.3.0, priorité basse** (« les skins, je m'en fous ») : annoncer aussi les épaves
  (« Station spatiale abandonnée détectée », cargo, monolithe, météorite), à une distance qui dépend de la recherche
  « Exploration de l'univers » : niveau 1 = rien ; 2 = dans le système où l'on est ; 3 = la plus petite distance entre deux
  systèmes ; 4 = le double. Peut-être un réglage. Aucune recherche du jeu ne touche ces objets (vérifié dans l'arbre par Zikfreed).
  Avis des joueurs (recherche du 10/12, anglais, chinois, français) : surtout de l'indifférence (que du décor), personne ne
  réclame d'alerte ; le jeu les montre déjà sur le panneau de vol. Conseil retenu : annonce des épaves COUPÉE par défaut (sinon
  ~500 objets = Jarvis bavard), portée « le système » si on l'active ; garder celle des messages ; communicateur à part.
  Mod existant : FlotsamForager (liste tout, pose le repère, ne prévient pas). Communicateur : métadonnées pour l'agressivité ou
  une trêve (baisser l'agressivité réduit pour toujours le gain de métadonnées) ; astuce chinoise : trêve, défenses, puis rompre.
- **Communicateur de la Nuée des ombres** (à mettre dans le guide de Cortex et le prévu) : un par partie, en bordure du système de
  départ (ici près du Soleil, 4,5 UA). Avec des **métadonnées**, il permet de changer en partie certains réglages de la Nuée
  (agressivité, croissance, menace…) ; succès Steam « Gotcha » (le trouver). Stratégies (Zikfreed) : à étudier, idée = Cortex
  conseille quand l'utiliser (calmer la Nuée pour construire, la relancer pour plus de butin).

### Prévu (roadmap annoncée dans le wiki)
- **Instructions de l'IA posées à l'installation de Cortex** (VALIDÉ par Zikfreed le 10/12 : « moins l'humain doit chipoter, plus ça
  marche ») : un dossier « Jarvis Cortex – IA » avec `CLAUDE.md` et `AGENTS.md` (lis `/guide` d'abord, règles, comment interroger) ;
  le joueur ouvre son IA dans ce dossier et elle sait quoi faire. FAIT le 10/12 pour la 1.3.0 (`21c IA.cs`) : `Documents\Dyson Sphere Program\Jarvis IA`, refait par Cortex à chaque lancement (marche aussi par r2modman), `NOTES.md` jamais touché. Reste : bouton du launcher « Ouvrir le dossier de l'IA ».
- **Manuel de Cortex** (relecture de Zikfreed, 10/12) : marquer chaque commande de base de Jarvis (entre parenthèses) et dire ce que
  Cortex y ajoute, sinon on ne voit pas l'intérêt de Cortex. FAIT le 10/12 (étiquette « (Jarvis) », lignes « Cortex en plus », bloc « Prévu »).
- **Raser ++ et reboucher ++** (Cortex, idée de Zikfreed, 10/12) : Jarvis fait tout ou rien ; Cortex choisit. Raser une zone, tout
  sauf les tours (exemple de Zikfreed), un seul type de bâtiment ; reboucher seulement certains trous (près des filons, place d'un
  chantier). PAS codé.
- **Erreurs en temps réel** (Cortex, idée de Zikfreed, 10/12) : l'IA lit les erreurs du mod pendant la partie (journal de BepInEx)
  et peut proposer, voire faire, la correction. AVERTIR le joueur : une correction locale fait une version différente de l'officielle
  (écrasée à la mise à jour) ; l'inviter à renvoyer la correction (rapport de bug ou proposition sur GitHub). Argument pour Cortex :
  « ton IA peut corriger un bug qu'on n'a pas vu ». FAIT le 10/12 pour la 1.3.0 : `/erreurs?n=10` (blocs [Error/Fatal du LogOutput.log, [Jarvis] = ils citent Jarvis).
- **Tout lire du jeu** (Cortex, demande de Zikfreed, 10/12 : « si Cortex sait lire le jeu, il sait répondre »). Une commande par
  sujet (choix de Zikfreed : une erreur reste dans sa commande, plus simple à réparer). PAS codé :
  - `/inventaire` : l'inventaire du mécha, combustible, énergie, drones, et les cases de logistique du mécha avec leurs filtres
    (les cases « réservées » de gauche que Zikfreed a montrées).
  - Réglages bâtiment par bâtiment : recette de chaque assembleur, proliférateur, trieurs, répartiteurs, distributeurs, coffres ;
    et « les recettes d'un plan posé » (demande déjà faite par Zikfreed).
  - Les tapis : ce qui circule et à quel débit (« pourquoi ce tapis est lent ? »).
  - La sphère de Dyson en détail (couches, nœuds, cadres, coques, voiles), puis COMPOSER ou modifier des plans de sphère pour un
    réglage optimum. Comparaison : 2 ou 3 plans de sphère que Zikfreed télécharge LUI-MÊME (dysonsphereblueprints.com interdit les
    outils automatiques), Claude les étudie dans son dossier.
  - Les réglages de la partie (ressources, difficulté, agressivité de la Nuée) : les LIRE pour adapter les conseils (« partie
    difficile : la nuit, fais attention »). Pas les changer.
  - L'histoire du jeu : le jeu garde ses statistiques jusqu'à 100 h (`ProductStat.count/cursor/total`) ; la lire pour comparer au
    journal de Jarvis et affiner.
  - Ce que le joueur fait en ce moment (bâtiment sélectionné, souris) : pas de travail prévu.
- **Mode défense** (idée de Zikfreed, 10/12) : déclencher la « Supernova » des tourelles (`TurretComponent.SetSupernova`, par groupe
  `group`) au fur et à mesure que les ennemis approchent ; « je passe en mode défense ». Action sur la partie : ordre du joueur.
  À étudier (voix, donc Jarvis, ou Cortex). PAS codé.
- **Coréen et russe** (devenus plus prioritaires, 10/12, marketing) : estimation donnée à Zikfreed le 10/12 (voir la conversation) ;
  la reconnaissance vocale de Windows ne les connaît pas.
- **`/plans` RETIRÉ (10/12, Zikfreed)** : plus d'intérêt depuis que Cortex lit le jeu en direct (la commande : route,
  guide, manuels, README, notes). Manque connu : le détail des tapis (commande dédiée, dans « Tout lire du jeu »). Le CODE est gardé, compilé, sans commande (`21a Plans.cs`) : il servira à concevoir ou modifier des plans.
- **Plan trop gros, posé en deux fois (idée de Zikfreed, 10/12, PAS codé)** : quand la recherche ne permet de poser que N objets
  par plan (ex. 300) et que le plan en a plus (ex. 600), Zikfreed le pose en deux fois : 1) une copie SANS les convoyeurs,
  2) une copie avec SEULEMENT les convoyeurs (posée par-dessus). L'IA ferait les deux copies toute seule (« Plan X - bâtiments »,
  « Plan X - convoyeurs »), en vérifiant la limite de sa recherche. À voir : où vont les trieurs (avec les convoyeurs, sans
  doute) et les liens entre objets du plan à renuméroter. Code de base : `21a Plans.cs` (gardé exprès, sans commande).
  Généralisé par Zikfreed (10/12) : découper un plan en PLUSIEURS morceaux, chacun sous la limite lue dans SA recherche
  (pas de triche : chaque pose respecte la règle du jeu, l'IA fait juste le découpage manuel à sa place). Découpes possibles :
  par sorte (bâtiments puis convoyeurs) ou par zone (blocs voisins), dans l'ordre de pose qui garde les liens (bâtiments
  avant convoyeurs et trieurs). Jamais un morceau au-dessus de la limite.
- **Dates (10/12, Zikfreed)** : chaque version datée (wiki page 4, CHANGELOG, ISO `2026-12-10`) ; bas de chaque page du wiki
  « Wiki mis à jour le <date> » mis par `Faire le wiki.ps1`. Si la 1.3.0 sort un autre jour : changer sa date (2026-12-10) partout.
- **Linux (décidé le 10/12, APRÈS la 1.3.0)** : PAS de mod Linux à part (Zikfreed : « le meilleur coup pour qu'il ne soit
  jamais mis à jour »). La MÊME voix, avec un moteur au choix derrière une même porte : Windows sous Windows ; Vosk (oreilles)
  et Piper (bouche) sous Linux / Steam Deck, et pour le coréen et le russe partout. Ce qui intéresse Zikfreed : que ce chantier
  apporte le coréen et le russe. Le mod tourne sous Proton (option de lancement pour winhttp) ; launcher à vérifier. Il faudra
  un joueur testeur Linux. 3 à 5 séances pour les oreilles, un peu plus avec la bouche. Dans une autre conversation.
- **Décisions du 10/12 (Zikfreed)** :
  - Dossier des plans de Cortex renommé **`99 IA`** (était `99 Claude` : tout le monde n'a pas Claude). Code fait ; le dossier
    existant chez Zikfreed (`Blueprint\99 Claude`) est à renommer à la prochaine partie lancée.
  - `/inventaire` : lire, et aussi gérer et déplacer les filtres des cases de l'inventaire (sur ordre du joueur).
  - Mode défense : à implémenter rapidement.
  - Journal de l'histoire : enregistrer les statistiques du jeu (jusqu'à 100 h) dans un journal, en plus de celui de ce que fait
    le joueur, pour que l'IA ait tout depuis le début d'une partie (« plus on lui donne, moins elle fait d'erreurs »).
  - **Pour la 1.3.0** : le manuel de Cortex dans toutes les langues (fr, en, zh, de, es, ja, puis ko, ru), et le wiki en coréen
    et en russe. Voix : le joueur installe la langue de Windows, comme pour l'allemand (VÉRIFIÉ le 10/12 : la reconnaissance de bureau
    de Windows n'existe pas en coréen ni en russe, même installée).
  - Voix en coréen et en russe : essayer **Microsoft Speech Platform 11** (gratuit, hors ligne, langues ko-KR et ru-RU, API
    `Microsoft.Speech` presque identique à `System.Speech`) dans la voix (A) ; plan B : **Vosk** (hors ligne, très bon en russe,
    petit modèle coréen). Le joueur installe le moteur et sa langue (lien dans le launcher). Modèles faits pour le téléphone :
    qualité au micro inconnue.
  - **Cortex surveille la reconnaissance vocale** : de temps en temps, lire dans le journal de la voix les phrases ratées ou
    confondues, et proposer au joueur de refaire l'essai du micro ou d'ajouter une façon de dire la commande (comme au début du projet).
  - Wiki ET manuel de Cortex : les **8 langues** (fr, en, zh, de, es, ja, ko, ru). FAIT le 10/12 (pas publié) : manuel en 8 langues, wiki ko et ru (texte traduit, phrases et boutons en anglais).
  - **Voix à plusieurs moteurs** (Zikfreed, 10/12) : la voix choisit son moteur selon la langue (Windows, Speech Platform,
    Vosk…), derrière une même porte « écouter ces phrases ». Moteurs locaux seulement (règle de A : sans Internet) ; Google,
    Yandex, Naver = en ligne, donc pas dans A. Qualité ko/ru : Zikfreed ne peut pas la juger : chercher des joueurs testeurs.
  - **Pour la 1.3.0 (Zikfreed)** : Cortex vérifie la reconnaissance (essai du micro à refaire, façons de dire ajoutées).
    Argument d'**accessibilité** à mettre en avant : dyslexie, difficultés à prononcer (l'IA adapte les commandes à la
    personne), difficultés aux mains (Jarvis soulage la souris et le clavier).
- **Énergie de l'Empire (9/12)** : les vaisseaux partent à 100 % (2 000) ; une tour qui demande 2 000 pleins ou moins n'est
  servie qu'à vide (Gamma Pegasi II, Tir 1, Sargas II, Eta Octantis II à 0). Pool d'accumulateurs ≈ 264k pour 191k places de
  pleins : ne pas baisser les vides des fermes sous ~120k au total (blocage en cascade). Cortex, à faire : chercher dans la
  galaxie les planètes de lave (une planète 100 % lave = « bingo »), et le plafond de 80 échangeurs (Gamma Pegasi I en
  alimenterait ~140). Creuser la lave : impossible (les fondations aplanissent ou restaurent, jamais plus bas que l'origine).
- **Ferme solaire** (A, PRÉ-CODÉE le 9/12, pas essayée : `/exploiter?solaire=1`, `01y Solaire.cs`) : comme la ferme à éoliennes,
  avec des panneaux à 3,55 m (aucun écart imposé ; ils se relient entre eux, 6,75 m) ; une tour de Tesla par bâtiment à alimenter
  (foreuse, station), posée avant les panneaux (Zikfreed, 9/12) ; échangeurs comptés sur la production moyenne d'une journée
  (0,45 du pic : 164 Piscium I donne 0,41 ; à revoir après l'essai). Candidate : CorSepentis I (lumière 126 %, vent 160 %, vierge).
- **Cortex, recherche de place pour une ferme** (prévu) : toutes les planètes connues (selon l'exploration de l'univers) avec vent,
  lumière, taille, Nuée et état (vierge ou non), classées pour l'éolien et pour le solaire. Idée de Zikfreed (9/12) : Cortex se
  distinguera de Jarvis par des commandes nées de ces calculs. Le rapport d'énergie doit aussi compter les échangeurs qui chargent.
  Idée de Zikfreed (11/12) : repérer les planètes à rotation synchrone (même face toujours au soleil, visibles en vue UV) :
  pour une planète d'énergie, le solaire y produit sans nuit sur la face éclairée. À calculer et à proposer par Cortex.
- **Cortex, « pourquoi ma livraison n'arrive pas »** (Zikfreed, 11/12) : PAS une alerte générale « tour sans distorseurs »
  (pas intéressante partout). Ce qui a servi : le joueur attend une livraison, Cortex lit `/lignes` et trouve la cause
  (Craft station 62, seule offre de fondations, 0 distorseur exigé ; la tour d'Eta Octantis II, batterie à 2 %, devait tout faire seule).
  L'IA doit faire ce diagnostic d'elle-même quand le joueur attend quelque chose qui n'arrive pas (« le genre de problème que tu peux me relever »).
- **« Rapport énergie »** (A, demande de Zikfreed, 9/12) : les planètes en panne et la cause (aucune centrale,
  sans combustible, capacité trop faible). PAS codé.
- **Ferme à éoliennes** (A, voix, nom distinct de « exploite la planète » ; demande de Zikfreed, 9/12, essai sur Resource 1 IV,
  vent 150 %) : retirer les stations satellites (720 kW chacune, à vide), puis une éolienne sur toute place libre
  (pas dans la zone des échangeurs ni sous les stations), en respectant l'écart minimal entre éoliennes que le jeu impose
  (`BuildTool_Click.CheckBuildConditions` : 10,5 m entre deux éoliennes ou fantômes d'éolienne, 110,25 = 10,5² ; le wiki dit ≈ 11 m). Éoliennes à 10,5 m en quinconce = tout le sol dans leur zone de courant (7,2 m), donc pas de pylônes. Partir d'un pôle, par anneaux ; attention aux pôles. Doit aussi exploiter toutes les ressources, comme « exploite la planète ». Variante panneaux solaires : pas d'écart, mais ne distribuent pas le courant et s'arrêtent la nuit.
  Les mines restent servies ; échangeurs = (production − demande) ÷ 54 MW, arrondi en dessous ; une éolienne = 300 kW × vent.
  Annonce puis « oui », comme « exploite la planète ». Démontage : stations satellites (pas les stations interstellaires, gardées) ; ce qui est rendu va dans le stockage d'une station de la planète, pas dans le mécha (inventaire plein). Règle de Zikfreed : Jarvis doit pouvoir démonter n'importe quoi sur la planète, sur son ordre. Codé le 9/12 : `/exploiter?eolien=1` (`01x Eoliennes.cs`), anneaux en bandes en quinconce (4 698 places au lieu de 4 490 sur 200 m de rayon), échangeurs selon le vent, socle mauve si les fondations suffisent. À FAIRE : planète qui a déjà des éoliennes = les démonter (et les tours de courant) puis tout refaire au mieux (Zikfreed, 9/12). Et repartir des tours déjà posées (gardées par `/raser`, à cause de leur contenu) : la station existante devient la tour d'énergie, la base se construit autour d'elle, ses réglages sont refaits ; les autres stations servent aux minerais.
- **(FAIT : `/blocs`, voir Ajouté)** Cortex, peindre les blocs de production (demande de Zikfreed, 9/12, pour Craft) : partir de chaque tour (station),
  suivre tout ce qui y est relié (tapis, trieurs, machines, coffres) jusqu'à la tour suivante, peindre le rectangle
  qui englobe le bloc (petite marge). Rouge = tout bloc qui fabrique ; jaune = seulement le bloc qui fabrique les fondations.
  Deux couleurs vives, différentes du sol. Repeindre = gratuit, reste de la planète intact, annonce puis « oui ». PAS codé.
- **Bouton « Wiki » dans le launcher** (demande de Zikfreed, 9/12) : ouvre le wiki dans la langue choisie, dans le navigateur.
  Les deux éditions (une simple page web : pas de téléchargement, permis sur Thunderstore). PAS codé.

### Titre (Zikfreed, 11/12)
- Titre accrocheur avec le nombre de langues, du genre « Jarvis 1.3.0 — now in 6 languages » (« en 6 langues ») : notes,
  page 4 du wiki, release. À reproposer à Zikfreed au moment de compiler la version pour de bon.

### Essayé
- **`/beton` sur Eta Octantis II (11/12)**, planète à 93 % sous l'eau, 25 pompes à eau en ligne droite : passe 1 arrêtée seule
  faute de fondations (92,1k posées sur 311,8k, 13,6k repeintes, 38,1k prises au stock ; la tour de la planète sert bien de
  réserve, comme prévu). Eau gardée près des pompes : VU sur photo (bassin sous les pompes, anneau autour d'une pompe isolée ;
  bassin peut-être plus large que la marge de 14 m, à juger par Zikfreed).
  **BUG : estimation du sable ~3,5 fois trop haute** (`EstimerSable`, 01v) : annonce 149,6M pour 311,8k fondations (480 chacune),
  réel ~135 chacune (30,6M pour ~226k sur cette planète à 93 % d'eau ; planète entière ≈ 42M). Cause probable : chaque dalle
  mesurée seule compte tout l'aplanissement autour d'elle, alors que les dalles voisines le partagent. Corriger avec la mesure réelle.
  Planète FINIE (passe 2 vue, 322,5k cases ; bassins des pompes gardés, jugé « plutôt correct » par Zikfreed). Puis Zikfreed a
  bétonné à la main une bande au milieu du bassin et relancé : **BUG de la question** : « 2870 cases à bétonner, Je bétonne ? »,
  puis 0 posée. Le compte inclut l'eau gardée près des pompes, que la pose refuse : enlever ces cases du compte (et dire
  « rien à faire » s'il ne reste qu'elles). Idée (plus tard) : avancer par bandes entières comme un joueur, au lieu de dalles qui se chevauchent.
  **Question en pourcentages (Zikfreed, 11/12, Cortex d'abord)** : au lieu de « 311,8k fondations, 149,62M de sable » (chiffres
  absurdes), dire « avec les fondations de la planète et du mécha, environ un tiers de la planète » et « tu vas consommer environ
  50 % de ton sable ». Arrondi grossier (un cinquième, un tiers…), le joueur ne chipote pas. Plus tard, voir ce qui descend dans Jarvis.
  **FAIT le 11/12 (Cortex `/beton` seulement, PAS essayé en jeu)** : question en pourcentages (planète bétonnée à X %, part de
  ce qu'il reste que les fondations permettent, part du sable ; « (Détail : …) » en fin pour l'IA) ; sable estimé × 0,3 (aussi pour
  la voix) ; eau gardée retirée du compte (« Rien à bétonner : il ne reste que l'eau… ») ; 1re passe de Cortex en pas de 9 cases
  (1 case de chevauchement, idée de Zikfreed) au lieu de 2 ; la voix garde le pas de 2 tant que l'essai n'est pas fait.
  À essayer : la sauvegarde d'Eta Octantis II à ~49 % ; comparer le temps, et vérifier que la passe 2 bouche bien les trous.
  **Essayé le 11/12** (sauvegarde à 50 %) : question juste (« bétonnée à 50 %, environ 70 % de ce qu'il reste, environ 90 % de ton
  sable, lac autour des 25 pompes ») ; « drôlement plus vite » (Zikfreed) : 110,9k fondations posées avant de manquer, si vite
  que la tour n'a pas eu le temps d'être réapprovisionnée. Sable réel : 162 par fondation (18,01M). Lac « un peu plus grand, ça va ».
  **Voix de Cortex PAS entendue** : Jarvis était à l'arrêt avec « muet » (relancé à l'arrêt, comme au dernier lancement) → la
  question (annonce 190) a été jetée comme les autres annonces. À décider : la voix de Cortex passe-t-elle malgré « muet » ?
  Prochain essai : 3 tours pleines de fondations en plus (manquent ~55-60k), passe 2 à voir.
  **Essai final du 11/12** : question dite en jeu par la voix de Cortex (« annonce intéressante ») ; 131k fondations en ~1,5 min
  (passe 1, arrêt faute de fondations), 169 de sable chacune ; même lac autour des pompes. Passe 2 pas revue (« on sait qu'elle
  marche »). **La voix de Cortex est « horrible »** (Paul sans radio, sans doute) : choisir mieux (essayer les voix, ou radio
  différente) avant de la livrer. Paramètres du jeu « cassés » une 2e fois au lancement de 16 h (options.xml intact, même
  empreinte que la copie, rien dans les journaux) : piste = relances rapides ; options.xml toujours intact après la fermeture.
  **Fait le 11/12** : ce que le joueur déclenche passe le « muet » (annonces 190, 182, 183) ; `/sable?valeur=` (Cortex, outil
  de développement caché : pas dans `/aide`, jamais dans le wiki ni les notes). À faire : 3 niveaux pour la voix de Cortex
  (muet / sur demande / toujours) dans l'onglet Jarvis des options.
  **Branchement, FAIT le 11/12 (Cortex, `21c`)** : à chaque lancement, Cortex refait CLAUDE.md, AGENTS.md et
  `.claude\settings.json` (lecture du jeu permise par `curl -s --max-time 12 …` et `curl -sG --max-time 12 …` ; refusés :
  /oui, /combat, /graines?cap, /fantomes?valider, /sable) ; crée `Perso\` ; ne touche jamais NOTES.md, Perso, ni
  `.claude\settings.local.json`. La 1re lecture de `/guide` fait dire « Cortex en ligne » (voix de Cortex, une fois par 10 min).
  Essai `claude -p "Bonjour"` dans le dossier : (1) Claude Code IGNORE les autorisations d'un dossier pas encore « approuvé » :
  le joueur doit l'ouvrir une fois en interactif et accepter « faire confiance à ce dossier » (un clic, à mettre dans le wiki ;
  ne JAMAIS l'approuver à sa place) ; (2) le `claude` en ligne de commande de Zikfreed n'est pas connecté (session expirée) :
  pour « demande à Cortex », il faudra `claude` connecté. Essai à faire par Zikfreed : nouvelle session Claude Code dans
  `Jarvis IA`, accepter la confiance, « Bonjour » → entendre « Cortex en ligne », aucune fenêtre d'autorisation pour lire.
  **Trop compliqué pour un débutant (Zikfreed, 11/12)** : « nouvelle session, choisir le dossier, faire confiance » = trop
  d'étapes. Idée retenue : un « point de départ » en un clic, bouton « Parler à Cortex » du launcher : ouvre un terminal dans
  `Jarvis IA` avec `claude "Bonjour"` (Claude démarre avec la 1re phrase déjà envoyée ; seule étape : accepter la confiance du
  dossier, une touche) → l'IA lit /guide → « Cortex en ligne » en jeu. Si `claude` manque ou n'est pas connecté, le bouton dit
  quoi faire. Le lien `claude://` de l'application existe (registre) mais son format pour ouvrir une session dans un dossier
  n'est pas documenté : à creuser. Aussi : bouton « Tester le branchement » (sans IA : dossier, IA installée, jeu qui répond).
  **FAIT le 11/12 (launcher, PAS essayé pour de vrai)** : bouton orange « Configurer Cortex (ton IA) » sous « Configurer
  Jarvis » (grisé sans Cortex) → fenêtre : choix de l'IA (Claude Code par défaut, ChatGPT/Codex, Qwen Code), état en vert/rouge
  (Cortex, dossier de l'IA, IA installée, jeu lancé), gros bouton orange « Initier Cortex » (ouvre `cmd` dans `Jarvis IA` avec
  l'IA et « Bonjour » ; IA absente → sa page d'installation), « Cortex branché ✓ » quand le mod répond `/branche` = oui
  (route cachée), phrase type à copier pour une autre IA, mise en garde « un chat dans le navigateur ne joint pas le jeu ».
  Cortex écrit aussi QWEN.md. Textes : en FRANÇAIS dans toutes les langues pour l'essai (à traduire). Photos dans le scratchpad.
  **Ajouté le 11/12 (même fenêtre)** : « Autre IA… » (nom + commande retenus), « Sa voix » (Automatique ou une voix installée
  **11/12 suite** : nom de Cortex modifiable (`nom_cortex`), textes traduits (6 langues), message r2modman à part (Cortex pas sur Thunderstore), section « Ton IA » du mode d'emploi, doc à jour (notes, CHANGELOG x2, README x4, wiki p1 et p4 x8, photos). « Configurer les voix » (fenêtre commune) et Piper : APRÈS la 1.3.0 (Zikfreed : première chose à faire ensuite).
  **11/12 soir** : « Configurer les voix » (bouton violet, `FenetreVoix`) : voix de Jarvis + effet radio, voix de Cortex, Écouter, + Voix ; retirées de « Configurer Jarvis » (05a : nom + micro) et de « Configurer Cortex » (nom + IA). Mode d'emploi en deux onglets Jarvis / Cortex (`[mode_emploi_cortex]`, vérifié par le 02), partie « Utiliser Jarvis ». « Autre IA… » : plus de tiret, aide avec exemple Gemini. BUG corrigé : la voix (05 `Reglages.Sauver`) effaçait les clés de Cortex de 08 Réglages (ia_cortex, nom_cortex, voix_cortex) ; elle garde maintenant les clés qu'elle ne connaît pas. Paramètres du jeu qui sautent : `GameOption.LoadGlobal` prend les valeurs par défaut si la lecture d'options.xml échoue ; le mod note maintenant au 1er Update « Options du jeu : … lues / VALEURS PAR DÉFAUT » (BepInEx + journal Commandes) et garde une copie du dernier bon fichier (`%APPDATA%\Jarvis DSP\options.xml.bak`). Hypothèse : relance rapide après fermeture. À regarder à la prochaine fois que ça saute.
  **11/12, avant publication** : mode d'emploi du launcher en 8 langues : `06 Langues\ko\Mode d'emploi.txt` et `ru` (3 sections, noms de boutons et commandes vocales en anglais, phrase « bientôt dans ta langue »), glissés dans le launcher sous `Aide.<code>.txt` (02, vérifiés) ; liste des langues en haut à droite de la fenêtre Mode d'emploi (ne change que le texte ; Windows en ko/ru l'ouvre dans sa langue ; `--image f.png aide ko`). Ces dossiers ko/ru n'ont ni Phrases.txt ni Launcher.txt : ignorés par la voix, le mod et le choix de langue du launcher.
  **11/12, dernière vérification** : restes corrigés : manuel de Cortex (8 langues) et README (GitHub, Cortex) qui donnaient encore « ouvre ton IA dans Jarvis IA / lis /guide » comme chemin principal (maintenant : Configurer Cortex > Copier la phrase) ; menu de l'icône de la voix « Réglage de la voix » -> « Configurer Jarvis (nom, micro) » ; wiki Détails et Manuel ko/ru, README Thunderstore (voix et micro -> nom, micro, voix, IA) ; date de la 1.3.0 mise au 11/12 ; roadmap du wiki : voix naturelles (Piper) et effet aucun/radio/robot.
  **11/12 soir, PUBLIÉE** : commit unique ee352a6 « Jarvis 1.3.0 — Cortex 0.3.0 » sur main, tag v1.3.0, release GitHub « Jarvis 1.3.0 — now in 6 languages / maintenant en 6 langues » (Latest, launcher + 2 zips). Thunderstore : Jarvis_Voice_DSP 1.3.0 envoyé, aussitôt « Package rejected — Invalid submission » (filtre automatique des .exe, comme la 1.2.0) : paquet masqué jusqu'à la revalidation d'un modérateur (fil Discord rejected-uploads « Jarvis_Voice_DSP »). Wikis : GitHub (e73e9fb) et Thunderstore (24 pages mises à jour + 8 créées ko/ru, toutes vérifiées identiques).
  **11/12 soir, Cortex sur Thunderstore** : Jarvis_Cortex_DSP 0.3.0 envoyé (Zikfreed), visible tout de suite (pas d'exe, pas de rejet), catégories Info, Logistics, Quality of Life ; dépend de BepInEx et de Jarvis_Voice_DSP 1.3.0 (encore en attente de revalidation). **À TESTER VITE** : (1) launcher « Installer / Mettre à jour » avec « Jarvis + Cortex » sur un profil r2modman vide (télécharge, installe les deux, relance) ; (2) Cortex installé par r2modman (Jarvis 1.3.0 tiré comme dépendance, une fois revalidé). **Périmé depuis** : « Cortex pas encore sur Thunderstore » dans le wiki page 1 (8 langues), le mode d'emploi Cortex du launcher (6 langues + ko/ru) et `cortex_absent_r2modman` (dans le .exe : patch 1.3.1).
  **11/12 soir** : nouveau post « Jarvis_Voice_DSP » dans rejected-uploads (Discord Thunderstore, fil 1581013267290259517) pour revalider la 1.3.0 ; l'ancien fil est « solved ». Cortex : catégories Info, Logistics, Mecha, Quality of Life (Jarvis inchangé : Info, Quality of Life).
  **11/12 nuit** : « Configurer Cortex » refaite : chemin principal « Copier la phrase de branchement » (à coller dans l'IA déjà utilisée : application Claude, VS Code, ChatGPT Codex… ; permission de lire 127.0.0.1:8770 → oui sans redemander), chemin secondaire en bas « Pas encore d'IA sur ce PC ? » + « Installer et connecter » (l'ancien « Initier Cortex », clé `cortex_initier` retirée). 8 textes traduits (6 langues), `[mode_emploi_cortex]` réécrit (écrans anglais de Claude Code : « 1. Yes, I trust this folder », « 1. Claude account with subscription », pas la Console), doc à jour (wiki p1 et p4 x8, notes 1.3.0, CHANGELOG x2, README x4, CLAUDE.md).
  de la langue, jamais celle de Jarvis ; si Jarvis prend celle de Cortex, Cortex en prend une autre), « Écouter »
  (`JarvisVoix.exe --ecouter <voix> <texte>`, sans radio), « + Voix » (Paramètres Windows > Voix). Idée de Zikfreed : Jarvis
  robotique (radio), Cortex naturel. Voix naturelles de Windows 11 : réservées au Narrateur ; NaturalVoiceSAPIAdapter
  (GitHub gexgd0419) ne marche plus avec leur dernière version : pas pour nous. Piste pour plus tard : voix locales libres (Piper).
  **« Accouplement » (Zikfreed, 11/12, presque prioritaire, à regarder après l'essai du béton)** : comment un joueur qui
  télécharge Jarvis + Cortex par le launcher branche SON IA (projet, dossier `Jarvis IA`, Claude Code ou une autre ; un
  simple chat sur le web ne peut pas joindre 127.0.0.1) ; et vérifier que Jarvis et Cortex installés vont bien ensemble.
  **Reconnaissance (Zikfreed, 11/12, après la 1.3.0)** : il trouve que la voix se déclenche plus souvent quand il ne faut pas ;
  il coupe Jarvis avec la touche quand ils parlent entre eux. Analyser `/voix` (déclenchements à tort) après la sortie.
  **Voix de Cortex (rappel de Zikfreed, 11/12)** : prévue depuis le début (« Jarvis, demande à Claude », 2e voix, Jarvis = analyste,
  Claude = scientifique), JAMAIS codée. Aujourd'hui l'IA répond dans le chat seulement. 1re étape proposée, après la 1.3.0 :
  `/dire?texte=` (Cortex) = l'IA parle en jeu avec une 2e voix Windows (ex. la question de `/beton`, le diagnostic Craft sans
  distorseurs), sans Alt+Tab. 2e étape, plus dure : poser une question libre à l'IA à la voix (reconnaissance de la parole libre, délai).
  Règle de Zikfreed (11/12) : sur les 3 voix proposées, Jarvis parle avec celle choisie et Cortex avec une AUTRE (des 2 meilleures).
  Une commande lancée par Jarvis quand Cortex est branché : ce que Cortex calcule en plus, c'est la voix de Cortex qui le dit.
  Si Jarvis sait le calculer seul, ça va dans le paquet Jarvis, pas dans Cortex.
  Décisions de Zikfreed (11/12) : Jarvis seul = Jarvis ; Jarvis + Cortex SANS IA = comme sans Cortex ; avec une IA branchée,
  Cortex passe devant (détection proposée : une commande venue d'ailleurs que de la voix dans les 10-15 dernières minutes).
  Le `/beton` en pourcentages et en pas de 9 descend dans Jarvis (pur calcul) après l'essai. « Pourquoi mes fondations
  n'arrivent pas » : un diagnostic à règles (aucune offre, vaisseaux sans distorseurs au-delà de la distance de distorsion,
  stock sous le seuil de départ, portée, batterie ou vaisseaux de la tour qui demande) se calcule → Jarvis. Ce qui reste à
  Cortex : « Jarvis, demande à Cortex … » = question libre mise en file (`/questions`), l'IA ouverte la lit et répond par
  `/dire` (bonne raison d'installer Cortex). Après la 1.3.0 (probablement en tête de la version suivante).
  Conception discutée le 11/12 : réveil en deux temps, « Jarvis, demande à Cortex » → la voix de Cortex répond « Cortex en
  ligne » (retour au joueur, ou « Cortex n'est branché à aucune IA ») → question libre (dictée dans une écoute SÉPARÉE, seulement
  à ce moment) → « Je regarde » → l'IA lancée sans fenêtre (`claude -p` dans `Jarvis IA`, `curl` vers le jeu seulement) répond
  par `/dire`. Reste en ligne ~30 s pour une question de suite (même conversation : `--continue`), puis se tait ; une
  commande Jarvis pendant ce temps le fait taire aussitôt ; si on continue à lui parler, il reste attentif (Zikfreed, 11/12). Zéro token
  sans question. `claude` est installé chez Zikfreed (`.local\bin`).
- **Bug voix (11/12, corrigé dans le code, PAS compilé : jeu ouvert)** : avec la touche « parler », le seuil baissait à 0,45 pour
  tout ; « cap vers la dernière planète » (phrase inconnue) a été pris pour « lance la flotte » à 0,56 et la flotte est sortie.
  Les ordres à la flotte gardent leur seuil normal même avec la touche (05). Ajouté à `cap_dernier` (fr) : « cap vers la dernière
  planète », « mets le cap sur la dernière planète » (les autres langues : à voir). Beaucoup de phrases notées aujourd'hui viennent
  de la conversation avec Claude (dictée), Jarvis écoutant : 145 sur 171 sous le seuil.
  **Lacs d'acide (Zikfreed, 11/12, à regarder quand le cas arrivera)** : précieux. Sur une planète à acide sulfurique, bétonner
  SANS reboucher aucun lac (les éviter tous) ; le joueur relance la commande s'il veut les écraser.
  (Ancien) Deuxième passe (nord→sud sur les cases oubliées) PAS encore vue : la passe 1 s'arrête à chaque fois faute de fondations et la
  relance repart en passe 1. Pour la voir : assez de fondations dans le mécha pour finir la passe 1 d'un coup.
- `/raser` (Cortex) bien listé dans `/aide` (11/12).
- Compilation (02 : 430/430 partout, manuel et launcher complets), paquets (13), wiki ; photos du launcher et des
  paramètres en de, es, ja ; règles `[lecture]` passées sur des phrases types.

### À essayer
- **Reconnaissance vocale en allemand, espagnol et japonais : impossible ici** (seuls fr-FR et en-US installés).
  Il faut un joueur, ou installer ces reconnaissances de Windows, puis `--test` / un essai en jeu. Points douteux :
  - japonais : l'ordre « commande puis nom » (« 在庫 石炭 », « 航路設定 地球 ») n'est pas naturel ; les noms en lettres
    latines (étoiles, « NTR J2159-14 ») avec la reconnaissance japonaise ;
  - prononciation de « Jarvis » : `Dscharwis` (de), `Yarvis` (es), `ジャービス` (ja) ;
  - allemand : « Hive » (mot du jeu) dit à l'allemande ou à l'anglaise.
- Annonces et réponses lues par les voix de synthèse allemande, espagnole et japonaise de Windows.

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

- **Tri de la liste par Zikfreed (11/12, après la 1.3.0)** : 1.4 autour de Piper. Wikis (« Cortex pas encore sur Thunderstore ») : à corriger dès la fin de la limite (2 s) ; la ligne du launcher attend la 1.4 (pas de version pour une ligne). Plus prioritaire : bétonnage (déjà assez optimisé), pixel art (plus tard). Raser++ : une partie redescendra dans Jarvis, une autre dans Cortex. Erreurs en temps réel : attendre d'en avoir une. Reboucher++ : intérêt douteux (fantômes de géothermie partout, ou le trou devant soi = bouton du joueur) : PAS abandonné, en attente d'un cas d'usage. Mode défense (Supernova) : intéressant, surtout en début de partie avec 1 ou 2 tourelles. % de `/beton` dans Jarvis : oui. Nouveau : passerelle Linux pour Jarvis et Cortex (Piper tourne sous Linux) ; reconnaissance coréenne et russe : piste Vosk (hors ligne, Windows et Linux, à vérifier) plutôt que la reconnaissance Windows.
- **Idée de Zikfreed (11/12) pour la 1.4, reconnaissance double** : Windows et Vosk écoutent en même temps quand la langue le permet (ex. français), le micro est lu une seule fois et envoyé aux deux. Arbitrage dans A (local, sans IA) : d'accord = on exécute ; un seul sûr = on exécute ; désaccord = le score pondéré gagne, ou rien. Les deux scores vont dans le journal de la voix ; les poids s'ajustent sur l'historique (celui qui se trompe souvent compte moins). Cortex peut analyser ce journal (`/voix`) et proposer des poids. Réglage : Windows / Vosk / les deux. Vérifier d'abord le coût en mémoire et en processeur avec le jeu lancé, et le comparatif `--rejouer`.
- **Précision de Zikfreed (11/12)** : les poids de la reconnaissance double, c'est Cortex qui les juge (Jarvis peut au mieux compter les « non » / « annule » qui suivent une commande : indice grossier). **Mesure des ressources (1.4)** : essai de référence sans mod (DSP par Steam), puis profil Jarvis, puis Jarvis + Vosk ; Claude mesure processeur et mémoire de DSP et de JarvisVoix, FPS/UPS du jeu. **Idée : moniteur de performances** : temps du mod par image (chronomètre dans Update), processeur et mémoire de la voix, à côté des FPS du jeu ; affichage par-dessus le jeu (option de Jarvis) et commande pour Cortex (`/perf`), pour voir ce qui pèse et l'améliorer. Le jeu a déjà un onglet « Performances » dans ses statistiques : à lire d'abord.
- **Essais Piper et Vosk (11/12 au soir, Claude seul)**, fichiers dans `Atelier\Piper` et `Atelier\Vosk` (pas publiés).
  - Wikis : « Cortex est aussi sur Thunderstore » (page 1, 8 langues). GitHub poussé (5caf894). Thunderstore PAS fait : Claude in Chrome déconnecté, et le navigateur intégré n'est pas connecté au compte (Jarvis encore masqué, 404) : à refaire.
  - Piper : le programme Windows autonome (rhasspy/piper 2023.11.14-2, 22 Mo, sans Python) marche : 8 s de parole calculées en 0,6 s (chargement compris : 1,8 s). Il ne lit que les ANCIENNES voix (piper-voices v1.0.0) ; les voix mises à jour (et la coréenne `ko_KR-kss-medium`, qui n'existe qu'en nouveau format) demandent le nouveau Piper (OHF-Voice/piper1-gpl 1.9.1 : paquet Python, ou sa bibliothèque `libpiper` à compiler). Voix essayées : fr tom et siwis, en_GB alan, ru dmitri ; exemples dans `Atelier\Piper\essais`. Voix d'environ 63 Mo chacune.
  - Vosk 0.3.45 (`libvosk.dll`, appelé depuis C# 5 par DllImport : ça marche) + petits modèles (fr 40 Mo, en 39, ru 44, ko 83 ; il en existe aussi de, es, ja, cn). Programme d'essai : `Atelier\Vosk\Essai\EssaiVosk.cs` (grammaire faite des phrases de [commandes] + 185 objets).
  - Comparatif sur les 12 enregistrements de `voix-test` (français) : Windows 8/10 (rate « recherche » → la sphère, et « processeur » → seulement « Jarvis ») ; Vosk 8/10 (rate « le filon », sans « Jarvis » entendu, et « processeur » pareil). Leurres : refusés par les deux. Ils ne ratent PAS les mêmes : à deux, 9 sur 10 (l'enregistrement « processeur » semble coupé : les deux n'entendent que « Jarvis »). Va dans le sens de la reconnaissance double. Le journal Voix ne garde que du texte, pas le son : pour plus d'essais, il faut de nouveaux enregistrements.
  - Vosk : 30 à 50 ms par phrase avec la grammaire ; modèle chargé en 0,3 s ; mémoire : 178 Mo (fr), 507 Mo (ko). Avec la grammaire, sa confiance vaut presque toujours 1,00 : peu utile pour arbitrer (à revoir : alternatives, ou score sans grammaire).
  - Vosk ne connaît pas certains mots : antimatière, kimberlite, excitateur, superalliage, nanotube, néguentropique, recombinateur, stalagmite… et les mots à trait d'union (« mets-moi », « concentre-toi »). Remède : écrire ces mots comme ils se prononcent (« anti matière »), ou un modèle plus gros.
  - Russe : Piper (dmitri) dit « Джарвис, угроза / сколько угля / где исследование », Vosk ru comprend les trois sans grammaire. Coréen : pas essayé (pas de voix coréenne pour l'ancien Piper ni dans Windows ici).
- **Décisions de Zikfreed (12/12) pour Piper et Vosk** : 1.4 démarre avec l'ancien Piper (rhasspy/piper, voix v1.0.0, 6 langues) ; nouveau Piper (OHF-Voice/piper1-gpl, GPL : toujours en programme À PART, jamais lié dans JarvisVoix) compilé par une recette GitHub Actions (Build Tools en local seulement si ça coince), pour le coréen et le japonais. Thunderstore : **choix B** = un troisième paquet « Jarvis Voices » (Piper + Vosk, dépend de Jarvis, comme Cortex) ; le paquet Jarvis reste léger. L'édition Thunderstore du launcher ne télécharge pas de code : seulement des voix et modèles (données), à vérifier dans les règles de Thunderstore. Licences des voix à vérifier une par une.
- **Dépôt `Zikfreed-Mods/piper-windows` (12/12, décision de Zikfreed)** : PUBLIC dès le départ (la GPL l'aurait demandé à la distribution). Règles : un seul commit par envoi, essais numérotés, README court en français avec lien vers Jarvis-DSP, aucune donnée personnelle ; ménage de l'historique plus tard, sur son accord. Travail confié à une session à part (« Compiler le nouveau Piper pour Windows »).
- **1.3.1 (12/12), PUBLIÉE sur GitHub seulement** (Thunderstore : rien de cassé, on garde la 1.3.0) : BUG GRAVE trouvé en testant enfin la mise à jour (le « à tester prestement » du 11/12). `Installation.Derniere()` lisait `assets` comme `object[]`, or JavaScriptSerializer rend un `ArrayList` : erreur « Pas de réponse », donc ni installation ni mise à jour par le launcher GitHub, dans la 1.2.0 ET la 1.3.0 publiées (vérifié en cliquant « Vérifier les mises à jour » dans le launcher téléchargé). Corrigé par `System.Collections.IEnumerable`. Essayé avec le launcher corrigé sur deux faux profils (`Atelier\Essai launcher`, `essai.ps1`) : profil vide → BepInEx + Jarvis 1.3.0 + Cortex 0.3.0 ; profil 1.2.0 + 0.2.0 → 1.3.0 + 0.3.0. Les anciens launchers ne peuvent pas se réparer seuls : le joueur doit retélécharger le .exe. Textes « Cortex pas encore sur Thunderstore » corrigés aussi (8 langues). À refaire avant CHAQUE publication : cet essai.
- **Nouveau Piper compilé (12/12)** par la session « Compiler le nouveau Piper pour Windows » : dépôt public `Zikfreed-Mods/piper-windows`, commit 6642178 (essai 2) ; zip 15,2 Mo dans `Atelier\Piper\nouveau`, sans Python. Français (tom, siwis) et coréen (kss) parlent. Vitesse proche de l'ancien, mais charge la voix plus lentement (0,74 s contre 0,18 s, siwis) : Jarvis doit le garder OUVERT (mode prévu, moins de 0,1 s par phrase courte). Accents dans les chemins acceptés (l'ancien plante). Donc partir directement sur celui-ci pour la 1.4, plus besoin de l'ancien (proposé, à confirmer par Zikfreed). Restes : coréen à juger par un Coréen, japonais (voix + dictionnaire à part), PC sans Visual C++, une release du dépôt le jour de l'intégration (accord de Zikfreed).
