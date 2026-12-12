**English** | [Français](README.fr.md) | [中文](README.zh.md)

# Jarvis — voice assistant for Dyson Sphere Program

Talk to your game while you play, and it answers out loud: power, what is blocking your factory, a vein running out,
the Dark Fog, the course to a planet or a beacon, your fleet…

### [⬇ Download Jarvis (Jarvis.Launcher.exe)](https://github.com/Zikfreed-Mods/Jarvis-DSP/releases/latest/download/Jarvis.Launcher.exe)

Double-click it: the launcher installs everything else and starts the game with Jarvis.

![The launcher](Images/launcher-en.png)

- **Everything stays on your PC**: speech recognition is the one built into Windows, offline. No account, nothing to pay, nothing sent.
  The only exception, when you click it: the launcher goes online to install or update (GitHub, Thunderstore).
- **It never flies the mecha.** It reads your game. It acts only on your order (set the destination marker, combat orders, fill the planet with foundations…), after your "yes".
- **No cheating**: it only tells you what your research shows you. When something is hidden, it tells you which research is missing.
- Languages: English, French, Chinese, German, Spanish, Japanese. Jarvis answers in the language chosen for its voice. German, Spanish and Japanese were translated with AI and not yet tried with a real voice: corrections welcome.

**[🔧 In progress and ideas: the roadmap](ROADMAP.md)**

Works with Dyson Sphere Program **0.10.35**, on Windows 10 or 11.

> Written with the help of an AI (Claude, by Anthropic) by a French speaker who speaks neither English nor Chinese.
> The English and Chinese texts were translated by the AI: if a sentence sounds wrong, open an *Issue* and we will fix it.

## Install in 3 steps

1. **What you need**: Dyson Sphere Program on Steam, a microphone, and Windows speech recognition in your language
   (Windows Settings > Time & language > Language & region > your language > Options > Speech recognition).
2. **Download [`Jarvis.Launcher.exe`](https://github.com/Zikfreed-Mods/Jarvis-DSP/releases/latest/download/Jarvis.Launcher.exe)**, double-click it, choose your language, then **Install Jarvis**.
   No r2modman needed: if you have no mod profile, the launcher creates one ("Jarvis") and downloads BepInEx, the mod loader.
3. **Play**. The first time, the launcher asks to put two small files in the game folder (`winhttp.dll`, `doorstop_config.ini`), as r2modman does.
   Started from Steam, the game stays without mods.

In **Settings**: create a desktop shortcut, and if you want, let it start the game directly.
**Update** always fetches the latest version.

If Windows shows "Windows protected your PC": click "More info", then "Run anyway". The programs are not signed (signing is expensive), that's all.
Some antivirus programs distrust an unknown program that listens to the microphone: if a file disappears, look in the quarantine.

<details>
<summary>Install by hand, with r2modman</summary>

1. In [r2modman](https://thunderstore.io/c/dyson-sphere-program/p/ebkr/r2modman/): choose **Dyson Sphere Program**, create a profile.
2. **Online** tab: install **BepInExPack** by *xiaoye97*.
3. On the [Releases page](https://github.com/Zikfreed-Mods/Jarvis-DSP/releases/latest), download `Jarvis_Voice_DSP-<version>.zip`
   (**not** "Source code"). Unzip it (right-click > Extract all), double-click `Installer Jarvis.cmd`.
   Or in r2modman: Settings > Import local mod > choose the zip.
4. Start the game from r2modman with **Start modded**. The voice starts and stops with the game.
</details>

## First words

Say "**Jarvis**", wait for the short beep, then your sentence. A few examples:

| You say | It does |
|---|---|
| Jarvis, power status | Power status |
| Jarvis, what is blocked | What slows your factory the most |
| Jarvis, how many iron ingots | Stock and production of an item |
| Jarvis, the vein | Time left on the nearest vein |
| Jarvis, the threat | The most dangerous Dark Fog hives |
| Jarvis, purge the system | Where to start cleaning the whole system, then the next target each time |
| Jarvis, exploit the planet | Prepares the planet's mining as ghosts; nothing is built before your "yes" |
| Jarvis, pave the planet | Foundations on the whole planet, in the color of your foundation tool, after your "yes" |
| Jarvis, route to Dyson 1 | Sets the game's marker (you fly) |
| Jarvis, stop | It goes quiet |
| Jarvis, open the manual | Every command, in your browser |

All the commands are in the **manual** (it can also open at each launch).

- **Keys**: three keys are added at the bottom of the game's key settings (in orange): **talk** (hold to talk without saying "Jarvis"), **on** and **off**.
- **Game options, Jarvis tab**: volume, announcements (essential, important or all), depleted veins, combat orders, resume the last game, voice window.
  If the game also reads its own announcements (Audio > system broadcast volume), set it to 0 so you don't hear them twice.

<details>
<summary>More: purge, exploit the planet, pave the planet</summary>

**Purge the system**: Jarvis never flies. It chooses where to start (a young hive first, before it levels up, or the planet you are on),
sets the marker when you answer "yes", then offers the next target each time a planet is clean.
"Start with the hive" or "start with the planets" to choose yourself.

**Exploit the planet** (work in progress): on the planet you are on, Jarvis prepares everything as **ghosts**: a geothermal plant in each
crater of a razed base, a large miner on each deposit, a row of interstellar stations at the equator, then Tesla towers, using your existing grid.
Buried or underwater veins: it first asks "Shall I bring them back up?" and lays purple foundations around them.
Then "Shall I send the drones?": "yes" = production, "no" = all its ghosts are removed. Only its ghosts are touched, never yours.
You need the items in the mecha.

**Pave the planet**: first choose the color and pattern in the mecha's foundation tool. Jarvis tells you the cost, then after your "yes"
covers the whole planet. Foundations already laid in another color are repainted **for free**; only bare cells cost foundations.
If foundations run out or you leave the planet, it stops: say the sentence again later and it carries on. "Stop paving" stops it.
</details>

## Your files

Everything is in `%APPDATA%\Jarvis DSP` (paste this path into Windows Explorer):

- `08 Réglages.txt`: your choices (name, voice, language…).
- `JarvisVoix.log`: what the voice understood. No sound is ever recorded.
- `Historique\<game>`: two logs, kept automatically, with nothing personal (only your game's names):
  a snapshot of your game every 5 minutes (`<day>.csv`) and what Jarvis did (`Commandes <day>.txt`).
- `11 Manuel.html`: the manual.

## Report a problem

Open an *Issue* with:

1. what you said and what happened;
2. `%APPDATA%\Jarvis DSP\JarvisVoix.log`;
3. Jarvis's log of the day: `%APPDATA%\Jarvis DSP\Historique\<game>\Commandes <day>.txt`;
4. the game's log: `BepInEx\LogOutput.log` in your mod profile (erased at the next launch: copy it before restarting the game).

## Add or fix a language

Each language has its folder in [`06 Langues`](06%20Langues): `fr`, `en`, `zh`, `de`, `es`, `ja`. Inside, three text files:
`Phrases.txt` (what the voice says and understands, the manual), `Réponses.txt` (the mod's answers: each French line `fr:` is followed by its translation)
and `Launcher.txt` (the launcher). For a new language, copy the `fr` folder under the language code (`pt`, `it`…) and translate the files.

## With an AI (optional)

While you play, the mod also answers in text on `http://127.0.0.1:8770/` (your PC only; list: `/aide`).
If you use [Claude Code](https://claude.com/claude-code) with your own account, it can read your game and help you:
"look at my game, what should I improve?". Nothing is sent until you ask Claude.

**Jarvis Cortex** (optional, work in progress) is a second mod for an AI connected to your game: it reads your planets, research and mecha, and places ghosts the drones build after your "yes".
It needs Jarvis: choose "Jarvis + Cortex" in the launcher's **Update** window. Without an AI it does nothing. It can also read the mod's errors (`/erreurs`: no screenshot needed) and what the voice misunderstands, day by day (`/voix`). Cortex manual, in 8 languages: [`Cortex`](Cortex) folder (also in the package). It can also empty a planet to rebuild it (`/raser`, after your two "yes") and show the cosmic messages (`/espace`). Careful: Cortex reads the whole game, a bit like an admin; some commands can spoil your discoveries, so your AI only uses them if you ask. To connect it: with the game running, click **Set up Cortex** (orange button) in the launcher, then **Copy the connection prompt**, and paste it into the AI you already use. No AI on this PC yet? **Install and connect** opens one in the right folder with "Hello".

<details>
<summary>For an AI agent installing Jarvis for someone</summary>

1. Check: Windows, DSP installed by Steam. The game must be **closed**.
2. Mod profiles: `%APPDATA%\r2modmanPlus-local\DysonSphereProgram\profiles\<profile>`. A valid profile contains `BepInEx\core\BepInEx.dll`.
   Without one, let the person run `Jarvis.Launcher.exe` (it creates the profile), or create one in r2modman with `xiaoye97-BepInExPack`.
3. Download the latest `Jarvis_Voice_DSP-<version>.zip` (`gh release download --repo Zikfreed-Mods/Jarvis-DSP --pattern "*.zip"`) and unzip it into an empty folder.
4. Install: `powershell -NoProfile -ExecutionPolicy Bypass -File "Installer Jarvis.ps1" -Profil "<profile path>" -SansPause`.
5. Speech recognition: `Add-Type -AssemblyName System.Speech; [System.Speech.Recognition.SpeechRecognitionEngine]::InstalledRecognizers() | % { $_.Culture.Name }`
   must list `en-US`, `fr-FR`, `zh-CN`, `de-DE`, `es-ES` or `ja-JP`. Otherwise explain how to add it (Windows setting, see step 1 of the install).
6. Once the game runs with the profile: `BepInEx\LogOutput.log` contains `Jarvis écoute sur http://127.0.0.1:8770/` and `curl -s http://127.0.0.1:8770/resume` answers.
7. Never call `/combat`, `/oui`, `/graines?cap=1` or `/fantomes?valider=1` without an explicit order from the person: they act on their game.
   To follow the paving, use `/betonner?etat=1` (without `etat=1`, the command asks "Shall I pave?").
8. Jarvis Cortex (only if asked): `Jarvis_Cortex_DSP-<version>.zip`, then `Installer Jarvis Cortex.ps1 -Profil "<profile path>" -SansPause`.
</details>

## For developers

| Folder | Contents |
|---|---|
| [`Code`](Code) | C# sources. `01…` = the mod (Jarvis Voice Command), `04a` = launcher, `05…` = voice, `21…` = Jarvis Cortex |
| [`Scripts`](Scripts) | `02` build, `03` install into the "Jarvis" profile, `13` make the packages, `12`/`22` installers shipped in the zips |
| [`06 Langues`](06%20Langues) | All texts, one folder per language |
| [`Outils`](Outils) | Translation filler, tools to read the game's code, small tests |

Build: `Scripts\02 Compiler.ps1` (the C# compiler that comes with Windows, C# 5 only), then `Scripts\13 Faire le paquet.ps1`.
It needs the game in Steam's default folder and BepInEx in a mod profile. Notes for contributors (human or AI): [`CLAUDE.md`](CLAUDE.md).
What changed in each version: [`Suivi des versions.md`](Suivi%20des%20versions.md) and the [Releases](https://github.com/Zikfreed-Mods/Jarvis-DSP/releases).

The code and its comments are in French: the author's language.
