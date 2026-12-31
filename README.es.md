<picture>
  <source media="(prefers-color-scheme: dark)" srcset="docs/portada-dark.png">
  <img src="docs/portada.png" alt="Nítido: un Windows más limpio, y que además entiendes">
</picture>

<a href="../../releases/latest/download/Nitido.zip"><img src="docs/descargar.png" width="372" alt="Descargar Nítido para Windows"></a>

**[Read in English](README.md)** · **[Avisar de una falla o proponer algo](../../issues/new/choose)**

Quería algo como WinUtil, pero que me dijera qué hace cada cambio antes de hacerlo, así que terminé armando uno. Nítido quita anuncios, telemetría, IA y apps preinstaladas de Windows 10 y 11, y cada ajuste se puede deshacer.

> **Beta.** Solo he podido probarlo en muy pocos equipos. Crea antes un punto de restauración (la app te lo ofrece) y cuéntame qué falla.

## Pruébalo

1. Descarga [`Nitido.zip`](../../releases/latest/download/Nitido.zip). El botón verde **Code** solo trae el código, sin el programa.
2. Haz clic derecho en el archivo, elige **Extraer todo** y abre `Nitido.exe` dentro de la carpeta `Nitido`. Todavía no está firmado, así que SmartScreen puede mostrar una advertencia: **Más información > Ejecutar de todas formas**.
3. Elige el modo sugerido para tu PC. Ves la lista completa y puedes desmarcar lo que quieras antes de aplicar.

¿Te arrepentiste? **Historial > Deshacer todo** devuelve cada valor a como estaba. No recupera archivos borrados ni apps quitadas.

## Qué hace

- **Seis modos**: Recomendado, PC modesto, Gamer, Máxima privacidad, Sin IA y Menos procesos. Cada uno dice qué pierdes.
- **Más de 70 ajustes en Windows 11.** Cada uno muestra el valor exacto del registro, qué dice ahora y qué diría.
- **Menos IA**: apaga Copilot, Recall, Click to Do, el servicio de IA de Windows y la IA de Edge, Chrome, el Bloc de notas y Paint.
- **Te avisa si algo cambió**: si una actualización movió un ajuste o trajo de vuelta una app, lo ves al abrir Nítido y tú decides.
- **Limpieza, arranque, apps, DNS y reparación**, además de un inicio a pantalla completa y otra función para las teclas F.

### Ordena lo que dejaron otros optimizadores

Windows Update apagado, opciones en gris, servicios desactivados: Nítido los encuentra, muestra cada valor y te deja elegir qué quitar. También puede bloquear una sola actualización problemática sin apagar las demás.

![Lista de bloqueos que dejaron otros programas, con casillas](docs/rescate.png)

### Te dice por qué el PC está lento

Disco mecánico en vez de SSD, poca memoria, disco lleno, pantalla por debajo de sus Hz. También mide memoria, procesos y arranque antes y después, y te avisa cuando en realidad no cambió nada.

![Página de diagnóstico](docs/diagnostico.png)

### 90 temas

Claro, oscuro o igual que Windows, fondo con color, puro o de cristal, 15 colores.

![Cuatro de los temas](docs/temas.png)

## Qué no hace

- Apagar Windows Defender, el firewall o Windows Update para siempre.
- Apagar la integridad de memoria. Te muestra su estado, lo que protege y lo que puede costar.
- "Limpiar" el registro ni prometer FPS sin evidencia. Apagar cosas de fondo libera algo de RAM; rara vez sube los FPS.

## Confianza

- **Sin telemetría, cuentas ni publicidad.** Solo usa internet cuando instalas programas, buscas actualizaciones de Windows, mides el DNS o buscas una versión nueva (apagado de fábrica).
- **Los reportes nunca se envían solos.** Ves el texto, lo copias y lo pegas tú.
- **Puedes compilarlo tú**: `Compilar.cmd` usa el compilador que ya trae Windows.
- **Los archivos publicados los construye GitHub Actions a partir de este código.** Para comprobar una descarga: `gh attestation verify Nitido.zip --repo yumebits/nitido`

No soy programador de profesión: yo decido qué hace Nítido y cómo se siente, y la IA me ayuda a escribir el código. Por eso el código es abierto, cada valor está a la vista y cada ajuste se puede deshacer. Si conoces bien Windows, míralo y dime en qué me equivoqué.

## Ayudar

Está en español, inglés, chino (简体中文), japonés (日本語) y coreano (한국어). Los tres últimos se tradujeron con IA y necesitan la revisión de una persona nativa. Las traducciones son archivos de texto: mira [CONTRIBUTING.md](CONTRIBUTING.md).

## Licencia

[GPL-3.0](LICENSE). Avisos de terceros en [AVISOS.md](AVISOS.md).
