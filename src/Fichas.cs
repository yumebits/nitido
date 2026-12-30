// Nítido — para qué sirve cada app y qué es cada archivo pesado, en simple.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace Nitido
{
    public static class Fichas
    {
        public static readonly Dictionary<string, string> App = new Dictionary<string, string>();
        static void A(string list) { foreach (var l in list.Split('\n')) { int i = l.IndexOf('='); if (i > 0) App[l.Substring(0, i).Trim()] = L.T(l.Substring(i + 1).Trim()); } }
        public static string Of(AppItem a) { string s; return App.TryGetValue(a.Name, out s) ? s : ""; }

        static Fichas()
        {
            A(@"Google Chrome=El navegador de Google. El más compatible, pero consume mucha RAM.
Firefox=Navegador independiente, con buena privacidad.
Brave=Como Chrome, pero bloquea publicidad y rastreadores sin instalar nada.
Vivaldi=Navegador para personalizarlo todo: pestañas, paneles y atajos.
Zen Browser=Basado en Firefox, con pestañas al costado y diseño minimalista.
LibreWolf=Firefox sin telemetría y con la privacidad al máximo. Algunos sitios pueden fallar.
Tor Browser=Navegación anónima. Es lento; solo para cuando de verdad lo necesitas.
WhatsApp=Tus chats en el PC, con llamadas y archivos.
Discord=Chat de voz y texto por comunidades. El clásico para jugar.
Telegram=Mensajería con archivos grandes y canales.
Zoom=Videollamadas y clases.
Microsoft Teams=Reuniones y trabajo en grupo con una cuenta de estudios o de trabajo.
Slack=Chat de equipos de trabajo, por canales.
Signal=Mensajería privada: ni ellos pueden leer tus mensajes.
Thunderbird=Correo gratis para juntar varias cuentas. Alternativa a Outlook.
Obsidian=Notas enlazadas entre sí, guardadas en tu PC. Bueno para estudiar.
Zotero=Guarda papers y arma las citas y la bibliografía en Word.
LibreOffice=Alternativa gratis a Word, Excel y PowerPoint.
ONLYOFFICE=Otra alternativa gratis a Office; abre mejor los .docx y .xlsx.
Adobe Acrobat Reader=El lector de PDF oficial. Pesado, pero útil para firmar formularios.
Sumatra PDF=Lector de PDF mínimo: abre al instante y casi no gasta.
PDF24 Creator=Une, divide, comprime y convierte PDF sin subirlos a internet.
PDFgear=Edita PDF gratis: texto, firmas y conversiones.
Joplin=Notas sincronizadas y cifradas. Alternativa a Evernote.
Xournal++=Escribe a mano y marca PDF con lápiz o tableta.
Claude=Asistente de IA para escribir, estudiar y programar.
VS Code=Editor de código para casi todos los lenguajes.
Git=Guarda versiones de tu código. Lo piden muchas otras herramientas.
GitHub Desktop=Git con botones, sin escribir comandos.
Python 3.14=El lenguaje Python solo. Si ya usas Anaconda, no lo necesitas.
uv (entornos Python)=Instala librerías de Python muy rápido y separa cada proyecto.
Node.js LTS=Para ejecutar programas hechos en JavaScript.
Notepad++=Bloc de notas con pestañas y colores. Ideal para archivos de configuración.
Docker Desktop=Corre programas dentro de cajas aisladas. Solo si programas; ocupa bastante.
PowerShell 7=Versión moderna de la consola de Windows.
Windows Terminal=Ventana con pestañas para tus consolas. Windows 11 ya la trae.
Claude Code=Claude programando desde la consola.
Postman=Para probar conexiones entre programas (API). Solo si programas.
VLC=Reproduce cualquier video o audio, sin instalar códecs.
OBS Studio=Graba tu pantalla o transmite en vivo. Gratis y sin marca de agua.
Audacity=Graba y edita audio. Sirve para podcasts.
GIMP=Editor de fotos avanzado y gratis. Alternativa a Photoshop.
Krita=Para dibujar y pintar con tableta.
Blender=Modelado 3D, animación y renders. Gratis y muy completo.
HandBrake=Comprime o convierte videos.
ShareX=Capturas y grabación de pantalla con flechas, texto y atajos.
Paint.NET=Más que Paint, menos que Photoshop. Para ediciones rápidas.
ImageGlass=Visor de fotos ligero, para reemplazar el de Windows.
EarTrumpet=Controla el volumen de cada programa por separado desde la barra.
Steam=La tienda de juegos más grande para PC.
Epic Games=Tienda de Fortnite; regala juegos todas las semanas.
EA App=Para EA FC, Battlefield, Los Sims y Apex.
Ubisoft Connect=Para Assassin's Creed, Rainbow Six y Far Cry.
GOG Galaxy=Juegos sin protección anticopia; junta tus bibliotecas.
Battle.net=Para Overwatch, Diablo, WoW y Call of Duty.
Playnite=Junta los juegos de todas tus tiendas en una sola pantalla.
Heroic=Abre juegos de Epic, GOG y Amazon con una app más ligera.
Prism Launcher=Para tener varios Minecraft con mods distintos.
GeForce NOW=Juega por internet en un PC de NVIDIA. Útil en una laptop sin gráfica; si la tuya es buena, no lo necesitas.
7-Zip=Abre y crea .zip, .rar y .7z. Imprescindible.
NanaZip=7-Zip adaptado al clic derecho de Windows 11. Elige uno de los dos.
Everything=Encuentra cualquier archivo por su nombre al instante, en todo el PC.
PowerToys=Extras oficiales de Microsoft: ordenar ventanas, copiar texto de imágenes, renombrar en grupo.
WizTree=Muestra en segundos qué carpetas ocupan tu disco.
Bulk Crap Uninstaller=Desinstala varios programas de una vez y borra sus restos.
Bitwarden=Guarda tus contraseñas y las rellena solo, en PC y teléfono.
KeePassXC=Contraseñas en un archivo tuyo, sin internet. Más seguro, menos cómodo.
Google Drive=Tus archivos de Drive como si fueran un disco más.
Dropbox=Carpeta sincronizada en la nube.
LocalSend=Pasa archivos entre teléfono y PC por Wi-Fi, como AirDrop.
qBittorrent=Descarga torrents, sin publicidad.
AnyDesk=Controla otro PC a distancia. Nunca lo abras si te lo pide alguien por teléfono.
Parsec=Escritorio remoto de baja demora, bueno para jugar.
Rufus=Prepara una memoria USB para instalar Windows o Linux.
Ventoy=Una memoria USB con varios instaladores: solo copias las imágenes adentro.
UniGetUI=Ventana para instalar y actualizar programas con winget y otros.
MSI Afterburner=Ajusta la gráfica y muestra FPS y temperaturas en el juego.
HWiNFO=Todos los sensores del PC: temperaturas, voltajes y consumo.
CPU-Z=Ficha técnica de tu procesador, placa y RAM.
GPU-Z=Ficha técnica de tu gráfica.
CrystalDiskInfo=Dice si tu disco está sano o por fallar.
CrystalDiskMark=Mide la velocidad de tu disco.
Display Driver Uninstaller=Borra por completo el driver de video. Úsalo si cambias de marca de gráfica o el driver quedó dañado.
Autoruns=Muestra absolutamente todo lo que se inicia con Windows. Para expertos.
Process Explorer=Administrador de tareas avanzado, de Microsoft.
System Informer=Similar a Process Explorer, con más detalle y gráficos.
OpenRGB=Controla las luces de varias marcas desde una sola app.
Visual C++ 2015+ x64=Piezas que piden muchos juegos y programas. Instálalo si te sale un error de VCRUNTIME.
Visual C++ 2015+ x86=Lo mismo, para programas de 32 bits. Conviene tener los dos.
.NET Desktop 8=Pieza que piden algunos programas. Solo si uno te la pide.
.NET Desktop 9=Lo mismo, versión 9. Solo si un programa te la pide.
.NET Desktop 10=Lo mismo, versión 10. Solo si un programa te la pide.");
        }

        // ---------------- archivos pesados: qué son y si se pueden borrar
        public const int Si = 0, Programa = 1, Revisa = 2;
        static readonly string[][] known = {
            new[] { @"\Google\Play Games", "1", "Disco virtual de Google Play Games: ahí viven tus juegos de Android. Se recupera desinstalando el juego o Play Games." },
            new[] { @"\Docker\", "1", "Disco virtual de Docker. Se limpia desde Docker." },
            new[] { @"\Riot Games\", "1", "Archivos de un juego de Riot. Se va al desinstalarlo." },
            new[] { @"\steamapps\", "1", "Archivos de un juego de Steam. Desinstálalo desde Steam." },
            new[] { @"\Epic Games\", "1", "Archivos de un juego de Epic. Desinstálalo desde Epic." },
            new[] { @"\.minecraft\", "1", "Archivos de Minecraft. Cuidado: tus mundos están en esa carpeta." },
            new[] { @"\anaconda3\", "1", "Parte de Anaconda (Python). Se va al desinstalar Anaconda." },
            new[] { @"\miniconda3\", "1", "Parte de Miniconda (Python). Se va al desinstalarlo." },
            new[] { @"\.conda\", "1", "Entornos y paquetes de Conda (Python)." },
            new[] { @"\.ollama\", "1", "Modelo de IA descargado con Ollama. Bórralo desde Ollama." },
            new[] { @"\huggingface\", "0", "Modelo de IA descargado. Si lo borras, se vuelve a descargar cuando un programa lo necesite." },
            new[] { @"\AppData\Local\Temp\", "0", "Temporal de un programa. Se va con Limpieza." },
            new[] { @"\D3DSCache\", "0", "Caché de sombreadores. Se regenera al jugar." },
            new[] { @"\NVIDIA\", "1", "Caché o datos de NVIDIA. La caché se limpia en Limpieza." },
            new[] { @"\User Data\", "1", "Datos de un navegador. Usa la limpieza de caché; a mano podrías perder sesiones." },
            new[] { @"\Autodesk\", "1", "Archivos de Autodesk (AutoCAD, Revit). No los borres a mano." },
            new[] { @"\.xdman\", "2", "Descarga hecha con XDM." },
            new[] { @"\OneDrive", "2", "Está en OneDrive: si lo borras aquí, también se borra en la nube." },
        };
        public static string File(string path, out int verdict)
        {
            foreach (var k in known) if (path.IndexOf(k[0], StringComparison.OrdinalIgnoreCase) >= 0) { verdict = int.Parse(k[1]); return L.T(k[2]); }
            string ext = Path.GetExtension(path).ToLowerInvariant(); bool down = path.IndexOf(@"\Downloads\", StringComparison.OrdinalIgnoreCase) >= 0;
            var m = Regex.Match(path, @"\\AppData\\(?:Local|LocalLow|Roaming)\\(?:Packages\\)?([^\\]+)", RegexOptions.IgnoreCase);
            if (m.Success)
            {
                verdict = Programa; string who = Regex.Replace(m.Groups[1].Value, @"_[a-z0-9]{13}$", "");
                return (ext == ".vhdx" || ext == ".vhd" ? L.T("Disco virtual que usa ") : L.T("Datos que usa ")) + who + L.T(". Si no usas ese programa, desinstálalo; no lo borres a mano.");
            }
            verdict = Revisa;
            switch (ext)
            {
                case ".exe": case ".msi": case ".msix": if (down) { verdict = Si; return L.T("Instalador descargado. Si ya instalaste el programa, sobra."); } return L.T("Programa o instalador.");
                case ".iso": case ".img": return L.T("Imagen de disco (instalador de Windows, Linux o un juego). Si ya la usaste, sobra.");
                case ".zip": case ".rar": case ".7z": case ".gz": case ".tar": return L.T("Archivo comprimido. Si ya lo extrajiste, sobra.");
                case ".bin": case ".pak": case ".ucas": case ".wad": case ".vpk": case ".forge": case ".bundle": return L.T("Datos de un juego o programa. Bórralo solo si es la carpeta de un instalador que ya usaste.");
                case ".mp4": case ".mkv": case ".avi": case ".mov": case ".webm": case ".m4v": return L.T("Video.");
                case ".rvt": case ".rfa": return L.T("Proyecto de Revit. Los que terminan en .0001, .0002 son respaldos automáticos.");
                case ".dwg": case ".skp": case ".ifc": case ".nwd": case ".3dm": return L.T("Plano o modelo 3D.");
                case ".psd": case ".tif": case ".tiff": case ".raw": case ".dng": return L.T("Imagen en alta calidad.");
                case ".pst": case ".ost": verdict = Programa; return L.T("Buzón de Outlook. No lo borres a mano.");
                case ".wav": case ".flac": return L.T("Audio sin comprimir.");
                case ".vhdx": case ".vhd": case ".vmdk": case ".vdi": verdict = Programa; return L.T("Disco de una máquina virtual.");
                case ".pdf": case ".pptx": case ".docx": case ".xlsx": return L.T("Documento.");
                case ".crdownload": case ".part": case ".tmp": verdict = Si; return L.T("Descarga que quedó a medias.");
                default: return ext.Length > 1 ? L.T("Archivo ") + ext + L.T(" tuyo.") : L.T("Archivo sin tipo conocido.");
            }
        }
    }

    // Resume el informe de powercfg. Se guía por la forma de los datos y no por los textos, que cambian con el idioma de Windows.
    public class EnergyReport
    {
        static readonly string[][] names = { new[] { "LeagueClient", L.T("Cliente de League of Legends") }, new[] { "League of Legends", "League of Legends" }, new[] { "vgc", L.T("Vanguard (antitrampas de Riot)") }, new[] { "vgtray", L.T("Vanguard (antitrampas de Riot)") }, new[] { "RiotClient", "Riot Client" }, new[] { "claude", "Claude" }, new[] { "dwm", L.T("Windows: dibujo de ventanas") }, new[] { "System", L.T("Windows: núcleo y drivers") }, new[] { "svchost", L.T("Windows: servicios") }, new[] { "explorer", L.T("Windows: escritorio y barra") }, new[] { "MsMpEng", "Windows Defender" }, new[] { "SearchIndexer", L.T("Windows: indexado de búsqueda") }, new[] { "audiodg", L.T("Windows: audio") }, new[] { "steamwebhelper", "Steam" }, new[] { "msedgewebview2", L.T("Ventana web de otra app (WebView2)") }, new[] { "Nitido", "Nítido" } };
        static string Friendly(string exe) { string n = System.IO.Path.GetFileNameWithoutExtension(exe); foreach (var k in names) if (n.StartsWith(k[0], StringComparison.OrdinalIgnoreCase)) return k[1]; return n; }
        public List<KeyValuePair<string, double>> Cpu = new List<KeyValuePair<string, double>>(); public List<string> Awake = new List<string>();
        public static EnergyReport Read(string html)
        {
            var r = new EnergyReport(); var cpu = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);
            html = Regex.Replace(html, @"<(script|style).*?</\1>", "", RegexOptions.Singleline | RegexOptions.IgnoreCase);
            foreach (string part in Regex.Split(html, "class=\"log-entry\"").Skip(1))
            {
                var v = Regex.Replace(part, "<[^>]+>", "\n").Split('\n').Select(x => System.Net.WebUtility.HtmlDecode(x).Trim()).Where(x => x.Length > 0).ToList();
                var exes = v.Where(x => x.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)).ToList(); if (exes.Count == 0) continue;
                int at = v.IndexOf(exes[0]); double d;
                // nombre.exe, etiqueta, PID, etiqueta, porcentaje con decimales
                if (exes[0].IndexOf('\\') < 0 && at + 4 < v.Count && Regex.IsMatch(v[at + 2], @"^\d+$") && Regex.IsMatch(v[at + 4], @"^\d+[.,]\d+$") && double.TryParse(v[at + 4].Replace(',', '.'), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out d))
                { double o; string k = Friendly(exes[0]); cpu.TryGetValue(k, out o); cpu[k] = o + d; }
                // solicitud de "no te duermas": trae solo la ruta del programa, sin números
                else if (exes[0].StartsWith(@"\") && !v.Any(x => Regex.IsMatch(x, @"^\d+$"))) { string n = Friendly(exes[0].Substring(exes[0].LastIndexOf('\\') + 1)); if (!r.Awake.Contains(n, StringComparer.OrdinalIgnoreCase)) r.Awake.Add(n); }
            }
            r.Cpu = cpu.OrderByDescending(x => x.Value).Take(5).ToList(); return r;
        }
    }
}
