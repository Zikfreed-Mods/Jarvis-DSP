# Changelog

Full notes, downloads and older versions: [Releases](https://github.com/Zikfreed-Mods/Jarvis-DSP/releases).

## Jarvis Voice Command 1.3.1 — Jarvis Cortex 0.3.0 (2026-12-12)

- Fixed: the GitHub launcher could not install or update anything ("No answer" error). This affects the 1.2.0 and 1.3.0 launchers:
  they cannot update themselves, so download [Jarvis.Launcher.exe](https://github.com/Zikfreed-Mods/Jarvis-DSP/releases/latest/download/Jarvis.Launcher.exe) again.
- Launcher guide: Jarvis Cortex is now on Thunderstore too.
- This version is not on Thunderstore: with r2modman nothing is broken and nothing changes, so keep 1.3.0.

## Jarvis Voice Command 1.3.0 — Jarvis Cortex 0.3.0 (2026-12-11)

- Three new languages: German, Spanish and Japanese (voice, answers, manual, launcher). Translated with AI: corrections welcome.
- Options > Jarvis, "When Jarvis is off": stay silent (no announcement at all) and/or still listen to the "talk" key.
  Jarvis now stays off from one launch to the next.
- Warning wheel: right-click an item to hide its "missing item" icons and its items lying on the ground; right-click again to bring them back.
- New voice orders: "build a wind farm", "build a solar farm", "back to the previous planet".
- Cosmic messages: Jarvis announces when one is detected and when you find it.
- "Pave the planet" keeps the water next to your water pumps.
- "Resume the last game" (and the game's "Continue" button) loads the last game you loaded or saved, not an old state after a crash.
- The voice now keeps a day-by-day history of what it understood (`Historique\Voix`), to follow recognition over time.
- "Exploit the planet" on lava planets: geothermal plants on the lava first, never foundations on lava.
- Fixed: red error when hovering some option boxes; red error with geothermal plant ghosts.
- Jarvis Cortex (GitHub only): `/guide` (what an AI must know first), `/mecha` (design the mecha: the game's exact formula,
  step-by-step upgrades from your stock, painting), `/blocs`, `/lignes`, `/surveiller`, `/geothermie`, a wider `/ui`.
- Jarvis Cortex manual in 8 languages (English, French, Chinese, German, Spanish, Japanese, Korean, Russian), in the package.
- Jarvis Cortex creates `Documents\Dyson Sphere Program\Jarvis IA` with the AI's instructions (`CLAUDE.md`, `AGENTS.md`): open your AI there and it knows what to do.
- Launcher: **Set up Cortex** (orange button): **Copy the connection prompt** and paste it into the AI you already use (the Claude app, VS Code, ChatGPT Codex…); the game says "Cortex online". No AI on this PC yet: choose one (Claude Code, ChatGPT Codex, Qwen Code or another one) and **Install and connect** opens it in its folder with "Hello". Cortex also writes `QWEN.md`.
- Launcher: **Set up voices** (purple button): Jarvis's voice (radio effect on or off) and Cortex's voice in one place, each with "Listen"; never the same voice for both. Set up Jarvis keeps its name and the microphone test.
- **Cortex speaks in the game, with its own voice** (not Jarvis's): "Cortex online", the concreting question… What you trigger always answers you, even when Jarvis is silent. Concreting with Cortex is much faster and speaks in percentages (planet already done, foundations and sand). Fixed: with the "talk" key, an unknown sentence could launch the fleet.
- Jarvis Cortex: `/erreurs` (the mod's errors, no screenshot needed) and `/voix` (what the voice understood, day by day, and the least understood commands).
- Jarvis Cortex: `/raser` empties the planet you are on after two "yes" from the player (stations, starting pod, full storages
  and tanks kept; the rest goes into storage columns and tanks next to the mecha, nothing on the ground); `/raser?evacuer=1` then
  sends the resources into "Temporary" interstellar stations for your vessels to collect.
- Jarvis Cortex: `/espace` (cosmic messages: where, found or not, course). Cortex reads the whole game, a bit like an admin:
  some commands can spoil your discoveries, the AI only uses them when you ask.
- Jarvis Cortex: `/plans` is removed (it wrote blueprint files to a `99 Claude` folder); the AI now reads the game live.
- The wiki and the launcher's user guide ("How to use", choose the language at the top right) are now also in Korean and Russian (for these languages, the voice still uses English).

## Jarvis Voice Command 1.2.0 — Jarvis Cortex 0.2.0 (2026-12-08)

First public version.

- Offline voice assistant for Dyson Sphere Program 0.10.35, in English, French and Chinese: power, bottlenecks, items, veins,
  Dark Fog, routes to planets and beacons, fleet orders, system purge, "exploit the planet", "pave the planet".
- Launcher (GitHub download only): installs everything, starts the game with Jarvis without r2modman, voice set-up, settings, updates.
- Jarvis Cortex (optional): commands for an AI connected to your game.
