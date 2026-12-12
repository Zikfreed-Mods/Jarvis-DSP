[English](README.md) | **Français** | [中文](README.zh.md)

# Jarvis — assistant vocal pour Dyson Sphere Program

Tu parles à ton jeu pendant la partie, il te répond à voix haute : l'énergie, ce qui bloque l'usine, un filon qui s'épuise,
la Nuée des ombres, le cap vers une planète ou une balise, la flotte…

### [⬇ Télécharger Jarvis (Jarvis.Launcher.exe)](https://github.com/Zikfreed-Mods/Jarvis-DSP/releases/latest/download/Jarvis.Launcher.exe)

Double-clique dessus : le launcher installe tout le reste et lance le jeu avec Jarvis.

![Le launcher](Images/launcher-fr.png)

- **Tout reste sur ton PC** : la reconnaissance vocale est celle de Windows, hors ligne. Aucun compte, rien à payer, rien d'envoyé.
  Seule exception, quand tu cliques : le launcher va sur Internet pour installer ou mettre à jour (GitHub, Thunderstore).
- **Il ne pilote jamais le mécha.** Il lit ta partie. Il n'agit que sur ton ordre (repère de destination, ordres de combat, bétonner la planète…), après ton « oui ».
- **Pas de triche** : il ne dit que ce que tes recherches te montrent. Quand une info est cachée, il te dit quelle recherche il manque.
- Langues : français, anglais, chinois, allemand, espagnol, japonais. Jarvis répond dans la langue choisie pour sa voix. L'allemand, l'espagnol et le japonais sont traduits par IA et pas encore essayés avec une vraie voix : corrections bienvenues.

**[🔧 En cours de développement et idées : la feuille de route](ROADMAP.fr.md)**

Pour Dyson Sphere Program **0.10.35**, sous Windows 10 ou 11.

> Écrit avec l'aide d'une IA (Claude, d'Anthropic), par un francophone qui ne parle ni anglais ni chinois.
> Les textes anglais et chinois ont été traduits par l'IA : si une phrase sonne faux, ouvre un ticket (*Issue*), on la corrige.

## Installer en 3 étapes

1. **Ce qu'il faut** : Dyson Sphere Program sur Steam, un micro, et la reconnaissance vocale de Windows dans ta langue
   (Paramètres Windows > Heure et langue > Langue et région > ta langue > Options > Reconnaissance vocale).
2. **Télécharge [`Jarvis.Launcher.exe`](https://github.com/Zikfreed-Mods/Jarvis-DSP/releases/latest/download/Jarvis.Launcher.exe)**, double-clique dessus, choisis ta langue, puis **Installer Jarvis**.
   Pas besoin de r2modman : s'il n'y a pas de profil de mods, le launcher en crée un (« Jarvis ») et télécharge BepInEx, le chargeur de mods.
3. **Jouer**. La première fois, le launcher demande à poser deux petits fichiers dans le dossier du jeu (`winhttp.dll`, `doorstop_config.ini`), comme r2modman.
   Lancé depuis Steam, le jeu reste sans mods.

Dans **Paramètres** : crée le raccourci sur le bureau et, si tu veux, fais-lui lancer directement le jeu.
**Mettre à jour** va toujours chercher la dernière version.

Si Windows affiche « Windows a protégé votre ordinateur » : « Informations complémentaires », puis « Exécuter quand même ». Les programmes ne sont pas signés (ça coûte cher), c'est tout.
Certains antivirus se méfient d'un programme inconnu qui écoute le micro : si un fichier disparaît, regarde la quarantaine.

<details>
<summary>Installer à la main, avec r2modman</summary>

1. Dans [r2modman](https://thunderstore.io/c/dyson-sphere-program/p/ebkr/r2modman/) : choisis **Dyson Sphere Program**, crée un profil.
2. Onglet **Online** : installe **BepInExPack** de *xiaoye97*.
3. Sur la [page des versions](https://github.com/Zikfreed-Mods/Jarvis-DSP/releases/latest), télécharge `Jarvis_Voice_DSP-<version>.zip`
   (**pas** « Source code »). Décompresse-le (clic droit > Extraire tout), double-clique sur `Installer Jarvis.cmd`.
   Ou dans r2modman : Settings > Import local mod > choisis le zip.
4. Lance le jeu depuis r2modman avec **Start modded**. La voix démarre et se ferme avec le jeu.
</details>

## Premiers mots

Dis « **Jarvis** », attends le petit bip, puis la phrase. Quelques exemples :

| Tu dis | Il fait |
|---|---|
| Jarvis, l'énergie | État du courant |
| Jarvis, qu'est-ce qui bloque | Ce qui freine le plus ton usine |
| Jarvis, combien de plaque de fer | Stock et production d'un objet |
| Jarvis, le filon | Temps restant du filon le plus proche |
| Jarvis, la menace | Les Ruches les plus dangereuses |
| Jarvis, purge du système | Par où commencer pour nettoyer tout le système, puis la cible suivante à chaque fois |
| Jarvis, exploite la planète | Prépare en fantômes l'exploitation de la planète ; rien ne se construit avant ton « oui » |
| Jarvis, bétonne la planète | Fondations sur toute la planète, de la couleur de ton outil de fondations, après ton « oui » |
| Jarvis, cap sur Dyson 1 | Pose le repère du jeu (c'est toi qui pilotes) |
| Jarvis, stop | Il se tait |
| Jarvis, ouvre le manuel | Toutes les commandes, dans ton navigateur |

Toutes les commandes sont dans le **manuel** (il peut aussi s'ouvrir à chaque lancement).

- **Touches** : trois touches sont ajoutées tout en bas de la page des touches du jeu (en orange) : **parler** (maintenir pour parler sans dire « Jarvis »), **marche** et **arrêt**.
- **Options du jeu, onglet Jarvis** : volume, annonces (essentielles, importantes ou toutes), filons épuisés, ordres de combat, reprise de la dernière partie, fenêtre de la voix.
  Si le jeu lit aussi ses propres annonces (Audio > volume de diffusion système), mets-le à 0 pour ne pas les entendre deux fois.

<details>
<summary>Plus : purge, exploite la planète, bétonne la planète</summary>

**Purge du système** : Jarvis ne pilote jamais. Il choisit par où commencer (une jeune ruche d'abord, avant qu'elle monte de niveau,
ou la planète où tu es posé), pose le repère quand tu réponds « oui », puis te propose la cible suivante à chaque planète nettoyée.
« Commence par la ruche » ou « commence par les planètes » pour choisir toi-même.

**Exploite la planète** (en chantier) : sur la planète où tu es posé, Jarvis prépare tout en **fantômes** : une centrale géothermique dans chaque
trou de base rasée, une grande foreuse sur chaque gisement, une rangée de stations interstellaires à l'équateur, puis les tours de Tesla, en se servant de ton réseau.
Filons enterrés ou sous l'eau : il demande d'abord « Je les fais ressortir ? » et pose des fondations mauves autour.
Puis « Je lance les drones ? » : « oui » = mise en production, « non » = tous ses fantômes sont retirés. Seuls ses fantômes sont touchés, jamais les tiens.
Il te faut les objets dans le mécha.

**Bétonne la planète** : choisis d'abord la couleur et le motif dans l'outil de fondations du mécha. Jarvis dit le coût, puis au « oui »
couvre toute la planète. Les fondations déjà posées d'une autre couleur sont repeintes **gratuitement** ; seules les cases nues coûtent des fondations.
S'il en manque, ou si tu quittes la planète, il s'arrête : redis la phrase plus tard, il reprend. « Arrête le bétonnage » pour l'arrêter.
</details>

## Tes fichiers

Tout est dans `%APPDATA%\Jarvis DSP` (colle ce chemin dans l'explorateur Windows) :

- `08 Réglages.txt` : tes choix (nom, voix, langue…).
- `JarvisVoix.log` : ce que la voix a compris. Rien n'est enregistré en son.
- `Historique\<partie>` : deux journaux, tenus tout seuls, sans rien de personnel (seulement les noms de ta partie) :
  un relevé de ta partie toutes les 5 minutes (`<jour>.csv`) et ce que Jarvis a fait (`Commandes <jour>.txt`).
- `11 Manuel.html` : le manuel.

## Signaler un problème

Ouvre un ticket (*Issue*) avec :

1. ce que tu as dit et ce qui s'est passé ;
2. `%APPDATA%\Jarvis DSP\JarvisVoix.log` ;
3. le journal de Jarvis du jour : `%APPDATA%\Jarvis DSP\Historique\<partie>\Commandes <jour>.txt` ;
4. le journal du jeu : `BepInEx\LogOutput.log` dans ton profil de mods (effacé au lancement suivant : copie-le avant de relancer le jeu).

## Ajouter ou corriger une langue

Chaque langue a son dossier dans [`06 Langues`](06%20Langues) : `fr`, `en`, `zh`, `de`, `es`, `ja`. Dedans, trois fichiers texte :
`Phrases.txt` (ce que dit et comprend la voix, le manuel), `Réponses.txt` (les réponses du mod : chaque ligne française `fr:` est suivie de sa traduction)
et `Launcher.txt` (le launcher). Pour une nouvelle langue : copie le dossier `fr` sous le code de la langue (`pt`, `it`…) et traduis les fichiers.

## Avec une IA (facultatif)

Pendant la partie, le mod répond aussi en texte sur `http://127.0.0.1:8770/` (ton PC seulement ; liste : `/aide`).
Si tu utilises [Claude Code](https://claude.com/claude-code) avec ton propre compte, il peut lire ta partie et t'aider :
« regarde ma partie, qu'est-ce que je devrais améliorer ? ». Rien n'est envoyé tant que tu ne poses pas la question à Claude.

**Jarvis Cortex** (facultatif, en chantier) est un second mod pour une IA branchée sur ta partie : elle lit tes planètes, tes recherches et ton mécha, et pose des fantômes que les drones construisent après ton « oui ».
Il a besoin de Jarvis : choisis « Jarvis + Cortex » dans la fenêtre **Mettre à jour** du launcher. Sans IA, il ne sert à rien. Elle lit aussi les erreurs du mod (`/erreurs` : plus besoin de capture) et ce que la voix comprend mal, jour par jour (`/voix`). Manuel de Cortex, en 8 langues : dossier [`Cortex`](Cortex) (aussi dans le paquet). Elle peut aussi vider une planète pour la reconstruire (`/raser`, après tes deux « oui ») et montrer les messages cosmiques (`/espace`). Attention : Cortex lit tout le jeu, un peu comme un admin ; certaines commandes peuvent gâcher tes découvertes, ton IA ne s'en sert que si tu le demandes. Pour la brancher : jeu lancé, clique sur **Configurer Cortex** (bouton orange) dans le launcher, puis sur **Copier la phrase de branchement**, et colle-la dans l'IA que tu utilises déjà. Pas encore d'IA sur ce PC ? **Installer et connecter** en ouvre une dans le bon dossier avec « Bonjour ».

Les instructions pour un agent IA qui installe Jarvis et le détail pour les développeurs sont dans le [README anglais](README.md).
Le code et ses commentaires sont en français.
