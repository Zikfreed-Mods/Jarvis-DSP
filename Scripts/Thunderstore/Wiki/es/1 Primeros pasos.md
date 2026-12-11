# Jarvis — Primeros pasos (Español)

> **Info · Próxima actualización (hoja de ruta)**
> - Un botón «Wiki» en el launcher, para abrir este wiki en tu idioma.
> - Voces más naturales para Jarvis y Cortex, sin conexión, y elegir el efecto de la voz de Jarvis (ninguno, radio, robot).
>
> El español se tradujo con IA desde el francés: se agradecen las correcciones.

Jarvis es un asistente de voz para Dyson Sphere Program. Le hablas mientras juegas y te responde en voz alta:
la energía, lo que frena tu fábrica, una veta que se agota, la Niebla Oscura, el rumbo hacia un planeta, tu flota…

- **Todo se queda en tu PC**: el reconocimiento de voz es el de Windows, sin conexión. Sin cuenta, nada que pagar, nada se envía.
- **No pilota el mecha**: pone el rumbo y gestiona las rutas (coloca el marcador del juego); tú vuelas.
- **Solo actúa cuando se lo ordenas**, y para todo lo que cambia tu partida pregunta antes («¿Pavimento?»).
- **Sin trampas**: solo dice lo que tus investigaciones te muestran. Cuando una información está oculta, te dice qué investigación falta.

Páginas de este wiki: **1 Primeros pasos** · **2 Comandos** · **3 Grandes órdenes** · **4 Versiones**.

## Lo que necesitas

- Dyson Sphere Program 0.10.35, Windows 10 u 11, un micrófono (mejor unos auriculares con micrófono).
- **El reconocimiento de voz de Windows en el idioma de Jarvis**: Configuración de Windows > Hora e idioma > Idioma y región >
  el idioma > Opciones > Reconocimiento de voz.

## Instalar

Dos formas, a elegir. El mod es el mismo; solo cambian la instalación y el launcher.

| | Con r2modman (Thunderstore) | Con GitHub |
|---|---|---|
| Lo que descargas | nada a mano: r2modman se encarga | solo `Jarvis.Launcher.exe` |
| Quién instala | r2modman | el launcher: descarga BepInEx y Jarvis, los descomprime y los instala en un perfil |
| Actualizaciones | r2modman | el launcher: «Buscar actualizaciones» y luego «Actualizar» |
| Iniciar el juego | «Start modded» en r2modman, o «Jugar» en el launcher | «Jugar» en el launcher, sin r2modman |
| Internet | solo r2modman; su launcher nunca se conecta | el launcher, solo cuando haces clic |
| Cortex (para una IA) | busca **Jarvis Cortex DSP** (Jarvis viene con él) | opción «Jarvis + Cortex» al instalar |

En ambos casos, la primera vez Windows puede decir «Windows protegió su PC»: «Más información», y luego «Ejecutar de todas
formas» (los programas no están firmados). La voz arranca y se detiene con el juego.

### Con r2modman

1. En r2modman (o en el Thunderstore Mod Manager), elige Dyson Sphere Program y un perfil.
2. Busca **Jarvis Voice DSP** e instálalo (BepInEx viene con él).
3. **Start modded**. Las actualizaciones llegan por r2modman.

> **Jarvis Cortex** (el segundo mod, para conectar una IA a tu partida) también está en Thunderstore:
> busca **Jarvis Cortex DSP** e instálalo; r2modman añade Jarvis con él. Jarvis funciona perfectamente sin él.

### Con GitHub

1. Descarga **[Jarvis.Launcher.exe](https://github.com/Zikfreed-Mods/Jarvis-DSP/releases/latest/download/Jarvis.Launcher.exe)**
   (página de versiones: [Releases](https://github.com/Zikfreed-Mods/Jarvis-DSP/releases)) y ejecútalo.
2. **Install Jarvis** (instalar Jarvis): elige el perfil de mods (si no hay ninguno, se crea un perfil «Jarvis»), luego
   «Solo Jarvis» o «Jarvis + Cortex», e **Install**. Con el juego cerrado: el launcher se cierra unos segundos
   para instalar y luego vuelve.
3. **Play** (jugar). Más adelante, el mismo botón se convierte en **Update**.

![El launcher de GitHub]({images}/launcher-github-{langue}.png)

![La instalación]({images}/installation-{langue}.png)

## Ajustar la voz

El **Jarvis Launcher** (en la carpeta del mod, o di **«Jarvis, ajustes»**). Este es el de r2modman; el de GitHub tiene
además el botón de instalar y actualizar.

![El Jarvis Launcher]({images}/launcher-{langue}.png)

- **Idioma** de Jarvis: arriba (reconocimiento y respuestas).
- **Play** (jugar): inicia el juego con este perfil sin abrir r2modman.
- **Configurar Jarvis (nombre, micrófono)**, **Ajustes** e **Instrucciones**: ver más abajo.
- **Configurar Cortex (tu IA)**, en naranja: conectar a la partida la IA que ya usas, pegándole una frase (opcional, ver más abajo).
- **Configurar las voces**, en violeta: la voz de Jarvis y la de Cortex (ver más abajo).
- **Instrucciones**: en 8 idiomas (se elige arriba a la derecha), dos pestañas, Jarvis y Cortex (instalar, conectar tu IA, usar), con enlaces a r2modman y a la página de versiones.

**Configurar Jarvis**: su nombre y una prueba del micrófono con unas frases. Hazla una vez:
el reconocimiento se acostumbra a tu voz durante esta prueba. No se graba nada.

![Set up Jarvis]({images}/configurer-{langue}.png)

**Configurar Cortex** (con Jarvis Cortex, instalado por el launcher de GitHub): con el juego en marcha, haz clic en **Copiar la frase de conexión**, pégala en la IA que ya usas (la aplicación de Claude, VS Code, ChatGPT Codex…) y envíala; si te pide permiso para leer el juego (127.0.0.1:8770), responde que sí, sin volver a preguntar. El juego dice «Cortex en línea» y la ventana muestra «Cortex conectado». ¿Aún no tienes IA en este PC? Elige una abajo (Claude Code, ChatGPT Codex, Qwen Code u «Otra IA…») y haz clic en **Instalar y conectar**: se abre en la carpeta `Documents\Dyson Sphere Program\Jarvis IA` con «Hola» (si no, su página de instalación). Pantallas de Claude Code, en inglés: «1. Yes, I trust this folder» y, para iniciar sesión, «1. Claude account with subscription» (no la Console, que se factura por uso). Al iniciar el juego no se envía nada a la IA: solo trabaja cuando le hablas. Un chat en el navegador (claude.ai, chatgpt.com) no puede llegar al juego.

![Configurar Cortex]({images}/cortex-{langue}.png)

**Configurar las voces**: la voz de Jarvis (con o sin efecto de radio) y la de Cortex en un mismo lugar, cada una con «Escuchar». Nunca la misma voz para los dos: si Jarvis toma la de Cortex, Cortex vuelve a «Automática». «+ Voces» abre la página de Windows para instalar más (Windows solo tiene 2 o 3 por idioma).

![Configurar las voces]({images}/voix-{langue}.png)

**Ajustes**:
- **Combat orders by voice** (órdenes de combate por voz): desmárcala si no quieres que toque la flota.
- **Abrir el launcher al iniciar el juego** (salvo si lo iniciaste con «Jugar»).
- **Continuar la última partida al iniciar**: cuenta atrás de 10 s sobre «Continuar», se cancela con una tecla. Carga la última partida que cargaste o guardaste (el botón «Continuar» del juego también).
- **Open the command manual at each launch** (abrir el manual en cada inicio).
- **I play with a headset** (juego con auriculares): puedes responder «sí» o «no» sin esperar el pitido.
- **Desktop shortcut** (acceso directo en el escritorio), que puede iniciar el juego directamente (con Mayús pulsada: abre el launcher).
- **Check for updates when this window opens** (buscar actualizaciones al abrir): solo el launcher de GitHub (pregunta a GitHub).

![Settings]({images}/parametres-{langue}.png)

## Hablar con Jarvis

- Di **«Jarvis»**, espera el pitido corto y luego tu frase: **«Jarvis, estado de la energía»**.
  Habla con normalidad, no hace falta gritar. También puedes decirlo todo de una vez.
- **Teclas** (al final de la configuración de teclas del juego): **hablar** (mantener para hablar sin decir «Jarvis»),
  **encender** y **apagar**. Por defecto: botón «atrás» del ratón = hablar, «adelante» = apagar, y luego encender.
  Apagado, «hablar» sigue funcionando: entonces solo escucha mientras pulsas.
- **Preguntas**: responde **«sí»** o **«no»**, sin repetir su nombre. Con auriculares, marca en los Ajustes
  «Juego con auriculares»: puedes responder mientras habla.
- **«Jarvis, para»** lo calla. **«Jarvis, pausa»**: solo espera **«Jarvis, despierta»**.
- **«Jarvis, abre el manual»**: todos los comandos en tu navegador, con un buscador.

## Los anuncios

Jarvis también habla sin que se lo pidas. Elige cuáles en las opciones del juego, pestaña **Jarvis** (esenciales, importantes o todos).
- **Alertas del juego**: ataque en tierra o en el espacio, relé que llega, escudo planetario caído, semilla que se acerca,
  edificio destruido, veta o pozo de petróleo agotado.
- **Vuelo**: salto warp iniciado y tiempo de vuelo, paradas para recargar, llegada, peligro en la ruta, combustible del mecha.
- **Combate**: flota enemiga en camino y tiempo hasta el contacto, fin del ataque, informe corto, pérdidas, objetivos terminados
  («¿Qué atacamos?»), flota a bordo.
- **Semillas**: una semilla sale, a tiro, nos hemos pasado, destruida, y los pitidos para cortar el warp.
- **Limpieza**: planeta limpio, sistema limpio, siguiente objetivo de la purga.
- **Obras**: producción en marcha, pavimentado terminado o detenido.
- **Espacio**: mensaje cósmico detectado, y luego encontrado.

## Ajustes y archivos

- **Opciones del juego, pestaña Jarvis**: volumen, anuncios, vetas agotadas, órdenes de combate, un botón hacia la ventana de la voz.
- **Cuando Jarvis está en pausa** (opciones del juego, pestaña Jarvis): callarse (ningún anuncio) y/o escuchar igualmente la tecla «hablar». Sigue en pausa de un inicio al siguiente.
- **Rueda de alertas**: clic derecho sobre un objeto para ocultar sus iconos «objeto que falta» y sus objetos tirados en el suelo; un segundo clic derecho los vuelve a mostrar.
- **Launcher**: nombre y micrófono (Configurar Jarvis), voces (Configurar las voces), tu IA (Configurar Cortex), Ajustes (ver más arriba).
- Tus archivos: `%APPDATA%\Jarvis DSP` (ajustes, registros, manual). Nunca se graba sonido.
  Allí, `08 Réglages.txt` contiene todos los ajustes, incluso los que no tienen botón (llevar un registro, umbral de reconocimiento…).

## ¿Un problema?

- **No entiende**: repite la prueba del micrófono (Configurar Jarvis), habla más cerca del micrófono, comprueba que el
  reconocimiento de voz de Windows está instalado para el idioma elegido. Con auriculares no se oye a sí mismo.
- **No responde nada**: ¿se inició el juego con el perfil que contiene a Jarvis?
- **«Windows protegió su PC»**: ver Instalar, más arriba.
- **Informar de un error**: abre un issue en [GitHub](https://github.com/Zikfreed-Mods/Jarvis-DSP/issues) con
  `JarvisVoix.log` y el registro del día (`Historique\<partida>\Commandes <día>.txt`), ambos en `%APPDATA%\Jarvis DSP`.
  Escribe en español, no hay problema.
