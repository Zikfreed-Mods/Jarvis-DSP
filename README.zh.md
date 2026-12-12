[English](README.md) | [Français](README.fr.md) | **中文**

# Jarvis —— 戴森球计划的语音助手

游戏时直接对游戏说话，它会大声回答你：电力、工厂卡在哪里、快要枯竭的矿脉、黑雾、飞往某颗星球或信标的航线、你的舰队……

### [⬇ 下载 Jarvis（Jarvis.Launcher.exe）](https://github.com/Zikfreed-Mods/Jarvis-DSP/releases/latest/download/Jarvis.Launcher.exe)

双击即可：启动器会安装其余的一切，并带着 Jarvis 启动游戏。

![启动器](Images/launcher-zh.png)

- **一切都留在你的电脑上**：语音识别使用 Windows 自带的离线功能。无需账号，无需付费，不发送任何数据。
  唯一的例外是你点击时：启动器会联网安装或更新（GitHub、Thunderstore）。
- **它从不驾驶机甲。** 它只读取你的游戏。只有在你下令并回答“是”之后才会行动（设置目的地标记、战斗指令、为星球铺地基……）。
- **不作弊**：它只说你的研究能让你看到的内容。信息被隐藏时，它会告诉你缺少哪项研究。
- 语言：中文、英语、法语、德语、西班牙语、日语。Jarvis 用你为语音选择的语言回答。德语、西班牙语和日语由 AI 翻译，尚未用真人语音测试，欢迎指正。

**[🔧 开发进度与想法：路线图](ROADMAP.zh.md)**

适用于戴森球计划 **0.10.35**，Windows 10 或 11。

> 本模组由一位不会英语和中文的法语使用者借助 AI（Anthropic 的 Claude）编写。
> 英文和中文文本由 AI 翻译：如果某句话听起来不对，请提交 *Issue*，我们会修正。

## 三步安装

1. **需要什么**：Steam 上的戴森球计划、一个麦克风，以及你的语言的 Windows 语音识别
   （Windows 设置 > 时间和语言 > 语言和区域 > 你的语言 > 选项 > 语音识别）。
2. **下载 [`Jarvis.Launcher.exe`](https://github.com/Zikfreed-Mods/Jarvis-DSP/releases/latest/download/Jarvis.Launcher.exe)**，双击，选择语言，然后点击 **安装 Jarvis**。
   不需要 r2modman：如果没有模组配置文件，启动器会创建一个（“Jarvis”）并下载模组加载器 BepInEx。
3. **开始游戏**。第一次时，启动器会请求在游戏文件夹中放两个小文件（`winhttp.dll`、`doorstop_config.ini`），r2modman 也是这样做的。
   从 Steam 启动时，游戏仍然不带模组。

在 **选项** 中：在桌面创建快捷方式，如果愿意，可以让它直接启动游戏。
**更新** 总是获取最新版本。

如果 Windows 显示“Windows 已保护你的电脑”：点击“更多信息”，然后点击“仍要运行”。程序没有签名（签名很贵），仅此而已。
有些杀毒软件会怀疑一个监听麦克风的陌生程序：如果某个文件消失了，请查看隔离区。

<details>
<summary>用 r2modman 手动安装</summary>

1. 在 [r2modman](https://thunderstore.io/c/dyson-sphere-program/p/ebkr/r2modman/) 中：选择 **Dyson Sphere Program**，创建一个配置文件。
2. **Online** 选项卡：安装 *xiaoye97* 的 **BepInExPack**。
3. 在 [版本页面](https://github.com/Zikfreed-Mods/Jarvis-DSP/releases/latest) 下载 `Jarvis_Voice_DSP-<版本>.zip`
   （**不是** “Source code”）。解压（右键 > 全部解压缩），双击 `Installer Jarvis.cmd`。
   或者在 r2modman 中：Settings > Import local mod > 选择该 zip。
4. 在 r2modman 中用 **Start modded** 启动游戏。语音随游戏启动和关闭。
</details>

## 第一句话

说“**Jarvis**”，等短促的提示音，然后说出你的句子。完整命令见 **命令手册**（说“Jarvis，打开手册”，或在启动时自动打开）。

- **按键**：游戏按键设置页的最下方（橙色）新增三个按键：**说话**（按住即可说话，无需说“Jarvis”）、**开启** 和 **关闭**。
- **游戏选项中的 Jarvis 选项卡**：音量、播报（必要、重要或全部）、枯竭的矿脉、战斗指令、继续上一次存档、语音窗口。
  如果游戏也会朗读自己的播报（音频 > 系统广播音量），请设为 0，以免听到两次。

## 你的文件

全部位于 `%APPDATA%\Jarvis DSP`（把此路径粘贴到 Windows 资源管理器中）：

- `08 Réglages.txt`：你的选择（名字、语音、语言……）。
- `JarvisVoix.log`：语音识别到的内容。从不录音。
- `Historique\<存档>`：两份自动记录的日志，不含任何个人信息（只有你存档中的名称）：
  每 5 分钟一次的游戏快照（`<日期>.csv`）和 Jarvis 做过的事（`Commandes <日期>.txt`）。
- `11 Manuel.html`：命令手册。

## 报告问题

提交 *Issue*，并附上：

1. 你说了什么、发生了什么；
2. `%APPDATA%\Jarvis DSP\JarvisVoix.log`；
3. 当天的 Jarvis 日志：`%APPDATA%\Jarvis DSP\Historique\<存档>\Commandes <日期>.txt`；
4. 游戏日志：模组配置文件中的 `BepInEx\LogOutput.log`（下次启动时会被清除：请在重启游戏前复制）。

## 添加或修正语言

每种语言在 [`06 Langues`](06%20Langues) 中有自己的文件夹：`fr`、`en`、`zh`、`de`、`es`、`ja`。其中有三个文本文件：
`Phrases.txt`（语音说的和能听懂的话、手册）、`Réponses.txt`（模组的回答：每行法语 `fr:` 后面是它的翻译）和 `Launcher.txt`（启动器）。

## 配合 AI（可选）

游戏时，模组也会在 `http://127.0.0.1:8770/` 上以文本回答（仅限你的电脑；列表：`/aide`）。
如果你用自己的账号使用 [Claude Code](https://claude.com/claude-code)，它可以读取你的游戏并帮助你。在你向 Claude 提问之前，不会发送任何内容。

**Jarvis Cortex**（可选，开发中）是供接入游戏的 AI 使用的第二个模组。它需要 Jarvis：在启动器的 **更新** 窗口中选择“Jarvis + Cortex”。没有 AI 时它没有用处。它还能读取模组的错误（`/erreurs`：不用再截图）以及语音每天听错了什么（`/voix`）。 Cortex 手册（8 种语言）：[`Cortex`](Cortex) 文件夹（也在安装包中）。它还能清空一颗行星以便重建（`/raser`，需要你说两次“是”），并显示宇宙讯息（`/espace`）。注意：Cortex 能读取整个游戏，有点像管理员；某些命令可能破坏你的探索乐趣，只有你要求时 AI 才会使用。 接入方法：在游戏运行时，在启动器中点击 **配置 Cortex**（橙色按钮），再点 **复制接入语句**，粘贴到你已经在用的 AI 中。此电脑上还没有 AI？**安装并连接** 会在正确的文件夹中打开一个 AI 并发送“你好”。

AI 代理的安装说明和开发者信息见 [英文 README](README.md)。代码及注释为法语。
