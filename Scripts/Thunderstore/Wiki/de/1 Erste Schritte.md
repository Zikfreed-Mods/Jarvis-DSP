# Jarvis — Erste Schritte (Deutsch)

> **Info · Nächstes Update (Roadmap)**
> - Ein „Wiki“-Knopf im Launcher, um dieses Wiki in deiner Sprache zu öffnen.
> - Natürlichere Stimmen für Jarvis und Cortex, offline, und eine Auswahl des Effekts für Jarvis' Stimme (keiner, Funk, Roboter).
>
> Deutsch wurde mit KI aus dem Französischen übersetzt: Korrekturen sind willkommen.

Jarvis ist ein Sprachassistent für Dyson Sphere Program. Du sprichst während des Spiels mit ihm, und er antwortet laut:
Energie, was deine Fabrik bremst, eine Ader, die versiegt, der Dunkelnebel, der Kurs zu einem Planeten, deine Flotte…

- **Alles bleibt auf deinem PC**: Die Spracherkennung ist die von Windows, offline. Kein Konto, nichts zu bezahlen, nichts wird gesendet.
- **Er fliegt den Mech nicht**: Er setzt den Kurs und verwaltet die Routen (er setzt die Markierung des Spiels); du fliegst.
- **Er handelt nur auf deinen Befehl**, und bei allem, was dein Spiel verändert, fragt er zuerst („Soll ich betonieren?“).
- **Kein Schummeln**: Er sagt nur, was deine Forschung dir zeigt. Ist eine Info verborgen, sagt er dir, welche Forschung fehlt.

Seiten dieses Wikis: **1 Erste Schritte** · **2 Befehle** · **3 Große Befehle** · **4 Versionen**.

## Was du brauchst

- Dyson Sphere Program 0.10.35, Windows 10 oder 11, ein Mikrofon (ein Headset ist besser).
- **Die Windows-Spracherkennung für die Sprache von Jarvis**: Windows-Einstellungen > Zeit und Sprache > Sprache und Region >
  die Sprache > Optionen > Spracherkennung.

## Installieren

Zwei Wege, nach Wahl. Der Mod ist derselbe; nur die Installation und der Launcher unterscheiden sich.

| | Mit r2modman (Thunderstore) | Mit GitHub |
|---|---|---|
| Was du herunterlädst | nichts von Hand: r2modman erledigt das | nur `Jarvis.Launcher.exe` |
| Wer installiert | r2modman | der Launcher: Er lädt BepInEx und Jarvis herunter, entpackt sie und installiert sie in einem Profil |
| Updates | r2modman | der Launcher: „Nach Aktualisierungen suchen“, dann „Aktualisieren“ |
| Spiel starten | „Start modded“ in r2modman, oder „Spielen“ im Launcher | „Spielen“ im Launcher, ohne r2modman |
| Internet | nur r2modman; sein Launcher geht nie ins Internet | der Launcher, nur wenn du klickst |
| Cortex (für eine KI) | nach **Jarvis Cortex DSP** suchen (Jarvis kommt mit) | Option „Jarvis + Cortex“ beim Installieren |

Auf beiden Wegen zeigt Windows beim ersten Mal vielleicht „Der Computer wurde durch Windows geschützt“: „Weitere Informationen“,
dann „Trotzdem ausführen“ (die Programme sind nicht signiert). Die Stimme startet und endet mit dem Spiel.

### Mit r2modman

1. Wähle in r2modman (oder im Thunderstore Mod Manager) Dyson Sphere Program und ein Profil.
2. Such **Jarvis Voice DSP** und installiere es (BepInEx kommt mit).
3. **Start modded**. Updates kommen über r2modman.

> **Jarvis Cortex** (der zweite Mod, um eine KI mit deinem Spiel zu verbinden) ist auch auf Thunderstore:
> Suche nach **Jarvis Cortex DSP** und installiere ihn; r2modman installiert Jarvis mit. Jarvis funktioniert auch ohne ihn bestens.

### Mit GitHub

1. Lade **[Jarvis.Launcher.exe](https://github.com/Zikfreed-Mods/Jarvis-DSP/releases/latest/download/Jarvis.Launcher.exe)**
   herunter (Versionsseite: [Releases](https://github.com/Zikfreed-Mods/Jarvis-DSP/releases)) und starte es.
2. **Install Jarvis** (Jarvis installieren): Wähle das Mod-Profil (gibt es keins, wird ein Profil „Jarvis“ angelegt), dann
   „Nur Jarvis“ oder „Jarvis + Cortex“, und **Install**. Bei geschlossenem Spiel: Der Launcher schließt sich
   ein paar Sekunden zum Installieren und kommt dann zurück.
3. **Play** (Spielen). Später wird derselbe Knopf zu **Update**.

![Der GitHub-Launcher]({images}/launcher-github-{langue}.png)

![Die Installation]({images}/installation-{langue}.png)

## Die Stimme einrichten

Der **Jarvis Launcher** (im Ordner des Mods, oder sag **„Jarvis, Einstellungen“**). Das ist der von r2modman; der von GitHub
hat zusätzlich den Knopf zum Installieren und Aktualisieren.

![Der Jarvis Launcher]({images}/launcher-{langue}.png)

- **Sprache** von Jarvis: oben (Erkennung und Antworten).
- **Play** (Spielen): startet das Spiel mit diesem Profil, ohne r2modman zu öffnen.
- **Jarvis einrichten (Name, Mikrofon)**, **Einstellungen** und **Anleitung**: siehe unten.
- **Cortex einrichten (deine KI)**, in Orange: die KI, die du schon nutzt, mit einem eingefügten Satz mit dem Spiel verbinden (optional, siehe unten).
- **Stimmen einrichten**, in Violett: die Stimme von Jarvis und die von Cortex (siehe unten).
- **Anleitung**: in 8 Sprachen (oben rechts wählen), zwei Reiter, Jarvis und Cortex (installieren, deine KI verbinden, benutzen), mit Links zu r2modman und zur Release-Seite.

**Jarvis einrichten**: sein Name und ein Mikrofontest mit ein paar Sätzen. Einmal machen:
Die Erkennung gewöhnt sich bei diesem Test an deine Stimme. Es wird nichts aufgenommen.

![Set up Jarvis]({images}/configurer-{langue}.png)

**Cortex einrichten** (mit Jarvis Cortex, installiert vom GitHub-Launcher): Bei laufendem Spiel auf **Verbindungssatz kopieren** klicken, ihn in die KI einfügen, die du schon nutzt (die Claude-App, VS Code, ChatGPT Codex…), und abschicken; fragt sie um Erlaubnis, das Spiel zu lesen (127.0.0.1:8770), antworte mit Ja, ohne erneutes Nachfragen. Das Spiel sagt „Cortex online“ und das Fenster zeigt „Cortex verbunden“. Noch keine KI auf diesem PC? Wähle unten eine (Claude Code, ChatGPT Codex, Qwen Code oder „Andere KI…“) und klicke auf **Installieren und verbinden**: Sie öffnet sich im Ordner `Documents\Dyson Sphere Program\Jarvis IA` mit „Hallo“ (sonst ihre Installationsseite). Bildschirme von Claude Code, auf Englisch: „1. Yes, I trust this folder“, dann zum Anmelden „1. Claude account with subscription“ (nicht die Console, nach Verbrauch abgerechnet). Beim Spielstart geht nichts an die KI: Sie arbeitet nur, wenn du mit ihr sprichst. Ein Chat im Browser (claude.ai, chatgpt.com) erreicht das Spiel nicht.

![Cortex einrichten]({images}/cortex-{langue}.png)

**Stimmen einrichten**: die Stimme von Jarvis (mit oder ohne Funkeffekt) und die von Cortex an einem Ort, jede mit „Anhören“. Nie dieselbe Stimme für beide: Nimmt Jarvis die Stimme von Cortex, geht Cortex zurück auf „Automatisch“. „+ Stimmen“ öffnet die Windows-Seite, um weitere zu installieren (Windows hat nur 2 oder 3 pro Sprache).

![Stimmen einrichten]({images}/voix-{langue}.png)

**Einstellungen**:
- **Combat orders by voice** (Kampfbefehle per Stimme): abwählen, wenn er die Flotte nicht anfassen soll.
- **Launcher beim Spielstart öffnen** (außer beim Start mit „Spielen“).
- **Beim Start den letzten Spielstand fortsetzen**: 10 s Countdown auf „Fortsetzen“, Abbruch mit einer Taste. Er lädt den Spielstand, den du zuletzt geladen oder gespeichert hast (der Knopf „Fortsetzen“ des Spiels auch).
- **Open the command manual at each launch** (Handbuch bei jedem Start öffnen).
- **I play with a headset** (Ich spiele mit Headset): Du kannst „ja“ oder „nein“ sagen, ohne auf den Piepton zu warten.
- **Desktop shortcut** (Verknüpfung auf dem Desktop), die das Spiel direkt starten kann (mit gedrückter Umschalttaste: öffnet den Launcher).
- **Check for updates when this window opens** (beim Öffnen nach Updates suchen): nur der GitHub-Launcher (er fragt GitHub).

![Settings]({images}/parametres-{langue}.png)

## Mit Jarvis sprechen

- Sag **„Jarvis“**, warte auf den kurzen Piepton, dann deinen Satz: **„Jarvis, Energiestatus“**.
  Sprich normal, du musst nicht schreien. Du kannst auch alles in einem Zug sagen.
- **Tasten** (ganz unten in den Tasteneinstellungen des Spiels): **Sprechen** (halten, um ohne „Jarvis“ zu sprechen),
  **An** und **Aus**. Standard: Maustaste „Zurück“ = Sprechen, „Vor“ = Aus, dann An.
  Wenn er aus ist, funktioniert „Sprechen“ trotzdem: Er hört dann nur zu, solange du drückst.
- **Fragen**: Antworte **„ja“** oder **„nein“**, ohne seinen Namen zu wiederholen. Mit Headset hake in den Einstellungen
  „Ich spiele mit Headset“ an: Dann kannst du antworten, während er spricht.
- **„Jarvis, stopp“** lässt ihn verstummen. **„Jarvis, Pause“**: Er wartet nur noch auf **„Jarvis, wach auf“**.
- **„Jarvis, öffne das Handbuch“**: alle Befehle in deinem Browser, mit Suche.

## Ansagen

Jarvis spricht auch ungefragt. Welche, wählst du in den Spieloptionen, Reiter **Jarvis** (wesentliche, wichtige oder alle).
- **Alarme des Spiels**: Angriff am Boden oder im All, ankommendes Relais, Planetenschild gefallen, Seed im Anflug,
  Gebäude zerstört, Ader oder Ölquelle erschöpft.
- **Flug**: Warp gestartet und Flugzeit, Ladestopps, Ankunft, Gefahr auf der Route, Treibstoff des Mechs.
- **Kampf**: feindliche Flotte unterwegs und Zeit bis zum Kontakt, Ende des Angriffs, kurzer Bericht, Verluste, erledigte Ziele
  („Was greifen wir an?“), Flotte an Bord.
- **Seeds**: ein Seed startet, in Reichweite, verpasst, zerstört, und die Pieptöne zum Abschalten des Warps.
- **Aufräumen**: Planet gesäubert, System gesäubert, nächstes Ziel der Säuberung.
- **Baustellen**: Produktion läuft, Betonieren fertig oder gestoppt.
- **Weltraum**: kosmische Botschaft entdeckt, dann gefunden.

## Einstellungen und Dateien

- **Spieloptionen, Reiter Jarvis**: Lautstärke, Ansagen, erschöpfte Adern, Kampfbefehle, ein Knopf zum Fenster der Stimme.
- **Wenn Jarvis aus ist** (Spieloptionen, Reiter Jarvis): schweigen (keine Ansagen mehr) und/oder trotzdem auf die Taste „Sprechen“ hören. Er bleibt von einem Start zum nächsten aus.
- **Warnrad**: Rechtsklick auf einen Gegenstand blendet seine Symbole „fehlender Gegenstand“ und seine am Boden liegenden Gegenstände aus; ein zweiter Rechtsklick zeigt sie wieder.
- **Launcher**: Name und Mikrofon (Jarvis einrichten), Stimmen (Stimmen einrichten), deine KI (Cortex einrichten), Einstellungen (siehe oben).
- Deine Dateien: `%APPDATA%\Jarvis DSP` (Einstellungen, Protokolle, Handbuch). Es wird nie Ton aufgenommen.
  `08 Réglages.txt` dort enthält alle Einstellungen, auch die ohne Knopf (Protokoll führen, Erkennungsschwelle…).

## Ein Problem?

- **Er versteht nichts**: Mach den Mikrofontest noch einmal (Jarvis einrichten), sprich näher am Mikrofon, prüfe, dass die
  Windows-Spracherkennung für die gewählte Sprache installiert ist. Mit Headset hört er sich nicht selbst.
- **Er antwortet gar nicht**: Wurde das Spiel mit dem Profil gestartet, in dem Jarvis ist?
- **„Der Computer wurde durch Windows geschützt“**: siehe Installieren, oben.
- **Einen Fehler melden**: Öffne ein Issue auf [GitHub](https://github.com/Zikfreed-Mods/Jarvis-DSP/issues) mit
  `JarvisVoix.log` und dem Protokoll des Tages (`Historique\<Spiel>\Commandes <Tag>.txt`), beide in `%APPDATA%\Jarvis DSP`.
  Schreib ruhig auf Deutsch.
