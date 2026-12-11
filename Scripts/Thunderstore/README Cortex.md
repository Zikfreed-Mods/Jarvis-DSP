**English** · **Français** (plus bas) · **中文**（见下文）

# Jarvis Cortex — for an AI connected to your game

An optional second mod for Jarvis Voice Command (installed with it). **Without an AI it does nothing**: these are commands for an AI, not for the voice.

While you play, Jarvis answers in text on `http://127.0.0.1:8770/` (your PC only). If you use [Claude Code](https://claude.com/claude-code)
with your own account (no paid API key), Cortex lets it understand and build in your game:

- `/planete`, `/recherches`, `/fiche`: the planet seen for building, your research, the game's recipes and buildings (read only).
- `/foreuse`, `/fantome`, `/fantomes`: the AI places ghosts; drones wait for your "yes".
- `/beton`, `/peindre`: foundations and free repainting, only when you ask.
- `/mecha`: design your mecha with the game's exact formula: best material for your stock, step-by-step upgrades, painting. It never applies a design for you.
- `/blocs`, `/lignes`, `/surveiller`: find your building bus, see who supplies whom between planets, have Jarvis announce a tower half full then full.
- `/erreurs`, `/voix`: the mod's errors (no screenshot needed: "I have an error, look") and what the voice misunderstands, day by day.
- `/raser`, `/espace`: empty a planet to rebuild it (after your two "yes"; `evacuer=1` sends the resources to temporary stations) and the cosmic messages of your galaxy. Cortex reads the whole game, a bit like an admin: some commands can spoil your discoveries, your AI only uses them if you ask.

**Connecting your AI**: with the game running, in the Jarvis launcher: **Set up Cortex** (orange button), then **Copy the connection prompt** and paste it into the AI you already use. No AI on this PC yet: **Install and connect** opens one in the `Documents\Dyson Sphere Program\Jarvis IA` folder created by Cortex (its instructions: `CLAUDE.md`, `AGENTS.md`) with "Hello".

The prompt makes your AI read `http://127.0.0.1:8770/guide`, which explains how to query the game and the rules (read only by default, your "yes" before any change, no cheating, never the starting pod).

**The manual** (English, French, Chinese, German, Spanish, Japanese, Korean, Russian): the `Manuel` folder next to `JarvisCortex.dll`. Open `Manuel Cortex.en.html` in your browser.

Nothing is sent anywhere until you ask your AI. Full guide: **[github.com/Zikfreed-Mods/Jarvis-DSP](https://github.com/Zikfreed-Mods/Jarvis-DSP)**.

---

# Jarvis Cortex — pour une IA branchée sur ta partie

Un second mod, facultatif, pour Jarvis Voice Command (installé avec lui). **Sans IA, il ne sert à rien** : ce sont des commandes pour une IA, pas pour la voix.
Avec [Claude Code](https://claude.com/claude-code) et ton propre compte (pas de clé payante), l'IA lit ta partie (planètes, recherches, recettes, ton mécha),
pose des fantômes que les drones construisent après ton « oui », et bétonne ou repeint à ta demande. Rien n'est envoyé tant que tu ne poses pas la question.
Elle conçoit aussi ton mécha (`/mecha` : calcul exact du jeu, meilleur matériau pour ton stock, amélioration par étapes, couleurs ; elle n'applique jamais un design à ta place).
Elle peut aussi vider une planète pour la reconstruire (`/raser`, après tes deux « oui » ; `evacuer=1` envoie les ressources dans des stations temporaires) et montrer les messages cosmiques (`/espace`). Cortex lit tout le jeu, un peu comme un admin : certaines commandes peuvent gâcher tes découvertes, ton IA ne s'en sert que si tu le demandes.
Elle lit aussi les erreurs du mod (`/erreurs` : plus besoin de capture) et ce que la voix comprend mal, jour par jour (`/voix`).

**Brancher ton IA** : jeu lancé, dans le launcher de Jarvis : **Configurer Cortex** (bouton orange), puis **Copier la phrase de branchement** et colle-la dans l'IA que tu utilises déjà. Pas encore d'IA sur ce PC : **Installer et connecter** en ouvre une dans le dossier `Documents\Dyson Sphere Program\Jarvis IA` créé par Cortex (ses instructions : `CLAUDE.md`, `AGENTS.md`) avec « Bonjour ».

La phrase fait lire à ton IA `http://127.0.0.1:8770/guide`, où elle trouve comment interroger la partie et les règles (lecture seule par défaut, ton « oui » avant toute modification, pas de triche, jamais le pod de départ).
**Le manuel** (8 langues) : le dossier `Manuel` à côté de `JarvisCortex.dll`. Ouvre `Manuel Cortex.fr.html` dans ton navigateur.

---

# Jarvis Cortex —— 供接入游戏的 AI 使用

Jarvis Voice Command 的可选第二个模组（会一起安装）。**没有 AI 时它没有用处**：这些是给 AI 的命令，不是给语音的。
使用你自己账号的 [Claude Code](https://claude.com/claude-code)（无需付费 API 密钥），AI 可以读取你的游戏（星球、研究、配方、你的机甲），
放置由无人机在你回答“是”之后建造的虚影，并按你的要求铺设或重新涂色地基。在你提问之前，不会发送任何内容。
它还能设计你的机甲（`/mecha`：游戏的精确公式、适合你库存的最佳材料、分步升级、涂色；它从不替你应用设计）。
它还能清空一颗行星以便重建（`/raser`，需要你说两次“是”；`evacuer=1` 把资源送进临时物流站），并显示宇宙讯息（`/espace`）。Cortex 能读取整个游戏，有点像管理员：某些命令可能破坏你的探索乐趣，只有你要求时 AI 才会使用。
它还能读取模组的错误（`/erreurs`：不用再截图）以及语音每天听错了什么（`/voix`）。

**接入你的 AI**：在游戏运行时，在 Jarvis 启动器中点 **配置 Cortex**（橙色按钮），再点 **复制接入语句**，粘贴到你已经在用的 AI 中。此电脑上还没有 AI：**安装并连接** 会在 Cortex 创建的 `Documents\Dyson Sphere Program\Jarvis IA` 文件夹（说明：`CLAUDE.md`、`AGENTS.md`）中打开一个 AI 并发送“你好”。

这句话会让你的 AI 读取 `http://127.0.0.1:8770/guide`，里面有查询游戏的方法和规则（默认只读、任何修改前需要你说“是”、不作弊、绝不拆除初始舱）。
**手册**（8 种语言）：`JarvisCortex.dll` 旁边的 `Manuel` 文件夹。用浏览器打开 `Manuel Cortex.zh.html`。
