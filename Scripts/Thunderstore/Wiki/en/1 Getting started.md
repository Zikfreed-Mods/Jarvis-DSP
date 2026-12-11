# Jarvis — Getting started (English)

> **Info · Next update (roadmap)**
> - A "Wiki" button in the launcher, to open this wiki in your language.
> - More natural voices for Jarvis and Cortex, offline, and a choice of effect for Jarvis's voice (none, radio, robot).

Jarvis is a voice assistant for Dyson Sphere Program. You talk to it while you play, and it answers out loud:
power, what is blocking your factory, a vein running out, the Dark Fog, the course to a planet, your fleet…

- **Everything stays on your PC**: speech recognition is the one built into Windows, offline. No account, nothing to pay, nothing sent.
- **It doesn't fly the mecha**: it sets the course and handles routes (it places the game's marker); you fly.
- **It acts only on your order**, and for anything that changes your game it asks first ("Shall I pave?").
- **No cheating**: it only tells you what your research shows you. When something is hidden, it tells you which research is missing.

Pages of this wiki: **1 Getting started** · **2 Commands** · **3 Big orders** · **4 Versions**.

## What you need

- Dyson Sphere Program 0.10.35, Windows 10 or 11, a microphone (a headset is better).
- **Windows speech recognition in your language**: Windows Settings > Time & language > Language & region >
  your language > Options > Speech recognition. An English Windows usually has it already.

## Install

Two ways, your choice. The mod is the same; only the installation and the launcher differ.

| | With r2modman (Thunderstore) | With GitHub |
|---|---|---|
| What you download | nothing by hand: r2modman does it | `Jarvis.Launcher.exe`, on its own |
| Who installs | r2modman | the launcher: it downloads BepInEx and Jarvis, unpacks them and installs them in a profile |
| Updates | r2modman | the launcher: "Check for updates", then "Update" |
| Starting the game | "Start modded" in r2modman, or "Play" in the launcher | "Play" in the launcher, without r2modman |
| Internet | r2modman only; its launcher never goes online | the launcher, only when you click |
| Cortex (for an AI) | search for **Jarvis Cortex DSP** (Jarvis comes with it) | "Jarvis + Cortex" option when installing |

Either way, the first time, Windows may say "Windows protected your PC": "More info", then "Run anyway"
(the programs are not signed). The voice starts and stops with the game.

### With r2modman

1. In r2modman (or the Thunderstore Mod Manager), choose Dyson Sphere Program and a profile.
2. Search for **Jarvis Voice DSP** and install it (BepInEx comes with it).
3. **Start modded**. Updates come through r2modman.

> **Jarvis Cortex** (the second mod, to connect an AI to your game) is on Thunderstore too:
> search for **Jarvis Cortex DSP** and install it; r2modman adds Jarvis with it. Jarvis works perfectly well without it.

### With GitHub

1. Download **[Jarvis.Launcher.exe](https://github.com/Zikfreed-Mods/Jarvis-DSP/releases/latest/download/Jarvis.Launcher.exe)**
   (releases page: [Releases](https://github.com/Zikfreed-Mods/Jarvis-DSP/releases)) and run it.
2. **Install Jarvis**: choose the mod profile (a "Jarvis" profile is created if there is none), then "Jarvis only"
   or "Jarvis + Cortex", and **Install**. With the game closed: the launcher closes for a few seconds to install, then comes back.
3. **Play**. Later, the same button becomes **Update**.

![The GitHub launcher]({images}/launcher-github-{langue}.png)

![Installing]({images}/installation-{langue}.png)

## Set up the voice

The **Jarvis Launcher** (in the mod folder, or say "Jarvis, settings"). This is the r2modman one; the GitHub one
also has the install and update button.

![The Jarvis Launcher]({images}/launcher-{langue}.png)

- **Language** of Jarvis: at the top (recognition and answers).
- **Play**: starts the game with this profile without opening r2modman.
- **Set up Jarvis (name, microphone)**, **Settings** and **How to use**: see below.
- **Set up Cortex (your AI)**, in orange: connect the AI you already use to the game by pasting it a prompt (optional, see below).
- **Set up voices**, in purple: Jarvis's voice and Cortex's voice (see below).
- **How to use**: in 8 languages (choose at the top right), two tabs, Jarvis and Cortex (install, connect your AI, use), with links to r2modman and the releases page.

**Set up Jarvis**: its name and a microphone test with a few sentences. Do it once:
recognition gets used to your voice during this test. No sound is recorded.

![Set up Jarvis]({images}/configurer-{langue}.png)

**Set up Cortex** (with Jarvis Cortex, installed by the GitHub launcher): with the game running, click **Copy the connection prompt**, paste it into the AI you already use (the Claude app, VS Code, ChatGPT Codex…) and send it; if it asks permission to read the game (127.0.0.1:8770), answer yes, and don't ask again. The game says "Cortex online" and the window shows "Cortex connected". No AI on this PC yet? Choose one at the bottom (Claude Code, ChatGPT Codex, Qwen Code or "Other AI…") and click **Install and connect**: it opens in the folder `Documents\Dyson Sphere Program\Jarvis IA` with "Hello" (or its install page). Claude Code's screens: "1. Yes, I trust this folder", then, to sign in, "1. Claude account with subscription" (not the Console, billed per use). Nothing goes to the AI when the game starts: it only works when you talk to it. A chat in the browser (claude.ai, chatgpt.com) cannot reach the game.

![Set up Cortex]({images}/cortex-{langue}.png)

**Set up voices**: Jarvis's voice (with or without the radio effect) and Cortex's voice, in one place, each with "Listen". Never the same voice for both: if Jarvis takes Cortex's voice, Cortex goes back to "Automatic". "+ Voices" opens the Windows page to install more (Windows only has 2 or 3 per language).

![Set up voices]({images}/voix-{langue}.png)

**Settings**:
- **Combat orders by voice**: uncheck it if you don't want it to touch the fleet.
- **Open the launcher when the game starts** (unless you started it with "Play").
- **Resume the last game at launch**: 10 s countdown on "Continue", cancelled by any key. It loads the last game you loaded or saved (so does the game's "Continue" button).
- **Open the command manual at each launch.**
- **I play with a headset**: you can answer "yes" or "no" without waiting for the beep.
- **Desktop shortcut**, which can start the game directly (hold Shift: it opens the launcher).
- **Check for updates when this window opens**: GitHub launcher only (it asks GitHub).

![Settings]({images}/parametres-{langue}.png)

## Talking to Jarvis

- Say **"Jarvis"**, wait for the short beep, then your sentence: "Jarvis, power status". Speak normally, no need to shout.
  You can also say it all at once: "Jarvis, power status".
- **Keys** (bottom of the game's key settings): **talk** (hold to talk without saying "Jarvis"),
  **on** and **off**. By default: mouse "back" button = talk, "forward" = off, then on.
  When off, "talk" still works: it then listens only while you press it.
- **Questions**: answer **"yes"** or **"no"**, without saying its name again. With a headset, check "I play with a headset"
  in Settings: you can answer while it speaks.
- **"Jarvis, stop"** silences it. **"Jarvis, pause"**: it only listens for "Jarvis, wake up"
  (handy to talk to someone else).
- **"Jarvis, open the manual"**: every command in your browser, with a search box.

## Announcements

Jarvis also speaks without being asked. Choose which ones in the game options, **Jarvis** tab
(essential, important or all).
- **Game alerts**: ground or space attack, incoming relay, planetary shield down, approaching seed,
  building destroyed, vein or oil well depleted.
- **Flight**: warp engaged and flight time, stops to recharge, arrival, danger on the route, mecha fuel.
- **Combat**: enemy fleet on its way and time to contact, end of the attack, short report, losses, targets finished
  ("What do we attack?"), fleet aboard.
- **Seeds**: a seed leaving, in range, overshot, destroyed, and the warp cut-off beeps.
- **Cleaning up**: planet cleared, system cleared, next target of the purge.
- **Construction**: production up and running, paving finished or stopped.
- **Space**: cosmic message detected, then found.

## Settings and files

- **Game options, Jarvis tab**: volume, announcements, depleted veins, combat orders, a button to the voice window.
- **When Jarvis is off** (game options, Jarvis tab): stay silent (no announcement at all) and/or still listen to the "talk" key. It stays off from one launch to the next.
- **Warning wheel**: right-click an item to hide its "missing item" icons and its items lying on the ground; right-click again to bring them back.
- **Launcher**: name and microphone (Set up Jarvis), voices (Set up voices), your AI (Set up Cortex), Settings (see above).
- Your files: `%APPDATA%\Jarvis DSP` (settings, logs, manual). No sound is ever recorded.
  `08 Réglages.txt` there holds every setting, even those without a button (keep a log, recognition threshold…).

## A problem?

- **It doesn't understand**: redo the microphone test (Set up Jarvis), speak closer to the microphone, check that
  Windows speech recognition is installed for the chosen language. A headset stops it from hearing itself.
- **It doesn't answer at all**: was the game started with the profile that contains Jarvis?
- **"Windows protected your PC"**: see Install, above.
- **Report a bug**: open an issue on [GitHub](https://github.com/Zikfreed-Mods/Jarvis-DSP/issues) with
  `JarvisVoix.log` and the log of the day (`Historique\<game>\Commandes <day>.txt`), both in `%APPDATA%\Jarvis DSP`.
  Write in your own language, that's fine.
