// Nítido — la explicación de cada ajuste: qué pasa por dentro y qué se nota de verdad.
using System.Collections.Generic;

namespace Nitido
{
    public class Why { public string How, Feel; }
    public static class Explica
    {
        public static readonly Dictionary<string, Why> D = new Dictionary<string, Why>();
        static void E(string id, string how, string feel) { D[id] = new Why { How = L.T(how), Feel = L.T(feel) }; }
        static Explica()
        {
            // ---------------- conceptos
            E("registro", "Windows guarda miles de sus opciones en una base de datos interna llamada registro. Es como una libreta gigante: cada línea tiene una ubicación, un nombre y un valor. Windows y los programas leen esas líneas y actúan según lo que dicen. Muchas no tienen botón en Configuración, pero existen igual.\n\nNítido anota el valor que tienes, escribe uno nuevo y listo: no instala nada ni modifica archivos de Windows. Por eso se puede deshacer, basta con volver a escribir lo que decía antes.",
                "Hay tres tipos de cambio. Un valor del registro es una opción. Un servicio es un programa sin ventana que Windows mantiene corriendo de fondo. Una tarea programada es algo que Windows ejecuta solo cada cierto tiempo. Si la ruta dice \"Policies\", es una directiva: el mismo mecanismo con que las empresas administran sus PC, y tiene prioridad sobre lo que diga Configuración.");

            // ---------------- privacidad
            E("telemetria", "Las partes de Windows que reportan datos consultan primero este valor para saber cuánto pueden enviar. El 0 pide el nivel más bajo. Windows Home y Pro no aceptan el cero total y lo tratan como \"solo lo requerido\": datos del equipo, versión y errores básicos.",
                "Nada en el día a día. Se envían menos datos y en Configuración esa opción aparecerá administrada.");
            E("diagtrack", "DiagTrack es el programa de fondo que junta los datos de diagnóstico, los empaqueta y los envía a Microsoft. Cada servicio tiene un número que dice cómo arranca: 2 es automático y 4 es desactivado. Al ponerlo en 4, Windows ya no lo inicia.",
                "Un proceso menos y algo menos de uso de disco y red. No esperes un salto de velocidad.");
            E("tareas-ceip", "Son tareas que Windows ejecuta por su cuenta cuando el PC está quieto. Una recorre tus programas y drivers para ver si sirven en la próxima versión de Windows y otra envía estadísticas de uso. Apagarlas es como quitar esas citas del calendario: el programa sigue ahí, pero nadie lo llama.",
                "En un disco mecánico se puede notar, porque leían muchos archivos. En un SSD, casi nada. Windows podría tardar más en ofrecerte la próxima versión.");
            E("id-publicidad", "Windows crea un código único para tu usuario. Si dos apps lo leen, sus redes de publicidad saben que eres la misma persona y juntan lo que hiciste en ambas. Con el valor en 0, Windows no les entrega ese código.",
                "Verás la misma cantidad de anuncios, pero menos personalizados. No afecta a los anuncios del navegador, que usan otros métodos.");
            E("exp-personalizadas", "Microsoft puede usar tus datos de diagnóstico para decidir qué sugerirte. Este permiso conecta ambas cosas y aquí se corta: los datos dejan de usarse para eso.",
                "Menos sugerencias a la medida. Nada más cambia.");
            E("actividad", "Windows puede llevar una lista de apps, archivos y sitios que abriste para mostrártela en tus otros equipos. Son dos permisos: uno para anotar y otro para subirlo a tu cuenta. Se apagan los dos.",
                "Nada si no usabas esa función, que Microsoft fue retirando. Los archivos recientes del Explorador siguen igual.");
            E("voz", "Para reconocer mejor lo que dices, Windows graba el audio y lo procesa en servidores de Microsoft. Ese permiso queda en \"no aceptado\", así que el audio no sale por esta vía.",
                "Deja de funcionar el dictado de Win+H. El micrófono sigue normal en Zoom, Discord y juegos.");
            E("escritura", "Windows arma un diccionario personal mirando lo que escribes y tus contactos, para adivinar la próxima palabra. Los valores \"Restrict\" en 1 le prohíben juntar texto y trazos nuevos, y \"HarvestContacts\" en 0 le impide leer tus contactos.",
                "Las sugerencias del teclado en pantalla serán menos personales. Con teclado físico no notas nada.");
            E("opinion", "Windows revisa cuántas veces puede pedirte opinión en un período. Al dejar esa cuota en 0, nunca le toca preguntar.",
                "Desaparecen avisos del tipo \"¿qué tan probable es que recomiendes Windows?\".");
            E("bing", "Cada letra que escribes en la búsqueda de Inicio se envía a Bing para traer resultados web, y el panel espera esa respuesta. Los dos valores le dicen al buscador que se quede solo con lo que hay en tu PC.",
                "Este sí se nota: resultados más rápidos y sin páginas web que no pediste. Pierdes el clima y las cuentas rápidas que respondía Bing.");
            E("copilot", "Una directiva le dice a Windows que no cargue su panel de Copilot, y el otro valor esconde el botón. En versiones nuevas Copilot pasó a ser una app común, y a esa la directiva no siempre le hace efecto.",
                "Se va el botón. Si la app sigue ahí, quítala en Apps > Quitar apps de Windows.");
            E("recall", "Recall toma fotos de tu pantalla cada pocos segundos y las indexa con IA para que después busques lo que viste. Tres directivas lo bloquean: una impide guardar las capturas, otra no deja activar la función y la tercera apaga Click to Do, que analiza lo que hay en pantalla.",
                "Hoy, nada: solo funciona en laptops Copilot+ con un chip especial. Es una precaución.");
            E("apps-silenciosas", "Windows tiene un \"entregador de contenido\" que descarga apps promocionales y pone sus íconos en Inicio. Estos valores son sus permisos, y en 0 deja de instalar cosas nuevas.",
                "No aparecerán juegos ni apps que no instalaste. Las que ya llegaron se quitan en Apps.");
            E("consejos", "El mismo entregador de contenido tiene canales numerados. Los que se apagan aquí son los de consejos en notificaciones y las sugerencias que aparecen dentro de Configuración.",
                "Menos notificaciones inútiles. Se nota a los pocos días.");
            E("bienvenida", "Después de algunas actualizaciones, Windows revisa dos permisos y, si están en 1, te muestra a pantalla completa la invitación a configurar OneDrive, Microsoft 365 y Edge. En 0, se salta ese paso.",
                "No más pantalla azul de \"terminemos de configurar\" justo cuando ibas a usar el PC.");
            E("bloqueo-ads", "La pantalla de bloqueo carga una foto y, encima, una capa de texto con datos y promociones. Se apaga solo esa capa.",
                "La foto se mantiene, sin textos encima.");
            E("explorador-ads", "OneDrive y otros servicios de nube pueden poner avisos dentro del Explorador, y Microsoft usa ese espacio para ofrecer suscripciones. El valor en 0 cierra ese espacio.",
                "Sin franjas de publicidad en tus carpetas. También se ocultan avisos de sincronización legítimos, pero OneDrive sigue funcionando.");
            E("inicio-ads", "El menú Inicio reserva espacio para apps recomendadas de la Store y avisos de tu cuenta Microsoft. Son dos permisos separados, y se apagan ambos.",
                "Inicio muestra solo tus archivos y apps recientes.");
            E("idiomas-web", "Windows puede entregar a los sitios la lista de idiomas que tienes instalados. Sirve para mostrarte la página en tu idioma, pero sumado a otros datos ayuda a reconocer tu PC entre miles.",
                "Casi nada: tu navegador maneja su propia lista de idiomas.");
            E("p2p", "Para ahorrar ancho de banda, Windows puede descargar actualizaciones desde otros PC y también repartir las que ya tienes. Según tu versión, eso ocurre solo dentro de tu red o también con equipos de internet. El modo 0 significa descargar solo desde los servidores de Microsoft, sin compartir.",
                "Tu conexión no se usa para subir actualizaciones. Si tienes varios PC en casa, cada uno descarga lo suyo.");
            E("asist-remota", "Asistencia remota deja que otra persona vea y controle tu PC si la invitas. Al ponerlo en 0, Windows rechaza esas invitaciones.",
                "Nada, salvo que la uses. AnyDesk, Parsec y Escritorio remoto son otra cosa y siguen igual.");
            E("office", "Word, Excel y las demás apps de Office leen esta directiva antes de enviar datos de uso. Hay tres niveles: 1 envía lo requerido, 2 agrega lo opcional y 3 no envía ninguno de los dos.",
                "Nada en el uso diario. Office aún se conecta para validar tu licencia y usar OneDrive.");
            E("edge", "Edge revisa una carpeta de directivas al abrirse, la misma que usan las empresas. Cada valor apaga una función: compras, puntos, recomendaciones y diagnóstico. Además se apagan dos que lo mantienen vivo cuando está cerrado: el arranque anticipado y las tareas de fondo.",
                "Edge más limpio y sin procesos cuando no lo usas, lo que ayuda con poca RAM. Tardará un poco más en abrir la primera vez y dirá que está administrado por una organización. Esa organización eres tú.");
            E("copilot-vuelve", "Quitar la app la borra de tu usuario, pero Windows puede volver a ofrecerla. Una directiva le prohíbe traer desde internet los íconos y apps que Microsoft elige para Inicio y la barra. Dos marcas le dicen al instalador automático que Copilot ya pasó por aquí. El resto apaga sus avisos y su opción del clic derecho.",
                "Copilot deja de aparecer por su cuenta. Las cuentas nuevas parten con una barra más vacía. Si lo quieres de vuelta, igual puedes instalarlo desde la Store.");
            E("ia-servicio", "WSAIFabricSvc es el servicio que reparte las funciones de IA de Windows. De fábrica arranca con el equipo. Con el valor 3, queda en espera y solo se enciende si algo lo llama.",
                "Un proceso menos al encender. Solo existe en versiones recientes de Windows 11; si no lo tienes, este ajuste no aparece.");
            E("ia-edge", "Son directivas de Edge, las mismas que usan las empresas. Cada una apaga una función: el botón de Copilot, que lea la página abierta, la ayuda para escribir, la búsqueda con IA en tu historial y los temas generados. La última impide que descargue su propio modelo de IA.",
                "Desaparecen el botón de Copilot y toda la barra lateral, también si la usabas para otras apps. Si el modelo ya estaba descargado, Edge lo borra.");
            E("ia-chrome", "Son directivas de Chrome, las mismas que usan las empresas. Cada una apaga una función: Gemini, el modo IA, la ayuda para escribir, la búsqueda con IA en tu historial y los temas generados. Otra impide que descargue su propio modelo de IA.",
                "Desaparecen esos botones y Chrome deja de descargar un modelo que ocupa unos 4 GB. Si no usas Chrome, no cambia nada.");
            E("notepad-ia", "El Bloc de notas consulta esta directiva al abrirse. Si está en 1, no carga sus funciones de IA.",
                "Desaparece el botón de Copilot del Bloc de notas.");
            E("paint-ia", "Paint consulta cinco directivas al abrirse, una por cada función de IA. En 1, esa función no se carga.",
                "Desaparecen esos botones de Paint. Dibujar, recortar y editar sigue igual.");
            E("errores", "Cuando un programa se cae, Windows arma un informe con lo que estaba haciendo y lo envía a Microsoft para buscar una solución. En 1, ese informe no se envía.",
                "Después de una falla el programa se cierra más rápido. A cambio, si algo falla seguido tendrás menos pistas.");
            E("ubicacion", "Cada permiso (cámara, micrófono, ubicación) se guarda como \"Allow\" o \"Deny\". Este es el permiso general de ubicación para todo el equipo: en \"Deny\", ninguna app recibe tu posición por Windows.",
                "Mapas y clima te pedirán escribir la ciudad. No podrás encontrar el equipo si se pierde.");
            E("rastreo-apps", "El Explorador lleva la cuenta de cada programa que abres para ordenar tus \"más usadas\". En 0, deja de contar.",
                "Inicio deja de sugerir tus apps frecuentes y Win+R no recuerda lo que escribiste.");

            // ---------------- rendimiento
            E("modo-juego", "Cuando Windows detecta un juego en pantalla, le da prioridad en el procesador y evita que Windows Update instale drivers o pida reiniciar en ese momento.",
                "Lo más probable es que ya lo tuvieras activo, porque viene encendido. Ayuda a tener menos tirones si hay cosas corriendo de fondo; no sube los FPS por sí solo.");
            E("retraso-inicio", "Al entrar a tu sesión, Windows no abre tus programas de inicio de inmediato: espera un tiempo fijo y además que el equipo esté desocupado, para que el escritorio responda primero. Son dos valores, uno para cada espera, y en 0 se las salta.",
                "Tus programas de inicio aparecen antes. El precio es que todo abre a la vez: con poca RAM o disco mecánico, los primeros segundos pueden sentirse más pesados. Microsoft no documenta estos valores, así que una actualización podría dejarlos sin efecto.");
            E("menus", "Cuando pasas el mouse sobre una opción con flecha (como \"Nuevo\" en el escritorio), Windows no abre el submenú enseguida: espera por si solo ibas de pasada. Esa espera es un número guardado en milisegundos, y de fábrica es 400, casi medio segundo. Nítido lo cambia a 100. El PC no trabaja más rápido; simplemente deja de esperar.",
                "Los submenús clásicos salen más rápido. Los menús nuevos de Windows 11 y las apps modernas tienen sus propios tiempos y no cambian. No lo pongo en 0 porque se abrirían submenús sin querer.");
            E("grabacion", "Xbox Game Bar puede grabar todo el tiempo los últimos segundos de tu partida, por si quieres guardarlos. Eso exige codificar video sin parar. Los dos valores apagan esa captura.",
                "Algo menos de carga en juegos, sobre todo en equipos modestos. Si no tenías la grabación de fondo activa, no notarás diferencia.");
            E("fondo", "Las apps de la Store pueden seguir despiertas aunque las cierres, para actualizarse y avisarte. Este interruptor general les quita ese permiso a todas juntas.",
                "Se libera algo de RAM y batería. Pueden dejar de llegar avisos de apps de la Store cerradas. No afecta a programas normales como Chrome o Steam.");
            E("transparencias", "El efecto de vidrio de la barra y los menús obliga a la gráfica a desenfocar lo que hay detrás cada vez que algo se mueve. En 0, Windows pinta un color sólido.",
                "En una gráfica integrada puede sentirse más fluido. Con una dedicada es solo cuestión de gusto.");
            E("animaciones", "Al minimizar o abrir una ventana, Windows dibuja una transición de un par de décimas de segundo. Estos valores le dicen que muestre directamente el resultado final.",
                "Todo se siente más seco e inmediato. No libera recursos importantes: ahorra la espera de ver la animación.");
            E("hags", "Normalmente el procesador ordena la fila de trabajos que hará la gráfica. Con esto, la gráfica administra su propia fila con un componente dedicado. El valor 2 es encendido y 1 apagado.",
                "Suele dar una diferencia mínima en FPS. Se usa sobre todo porque la generación de cuadros de NVIDIA lo exige. Si notas parpadeos o tirones, apágalo.");
            E("raton", "Windows mueve el puntero más lejos si mueves el mouse rápido, aunque recorras la misma distancia en la mesa. Los dos umbrales y la velocidad controlan ese efecto; en 0 queda siempre proporcional. Es lo mismo que desmarcar \"Mejorar la precisión del puntero\".",
                "Los primeros días se siente raro y quizás tengas que ajustar la velocidad. Después la mano aprende distancias fijas. Muchos juegos ya ignoran la aceleración.");
            E("inicio-rapido", "Con Inicio rápido, apagar el PC no lo apaga del todo: guarda en disco el corazón de Windows y sus drivers, y al encender lo recupera. Por eso un error de driver puede sobrevivir al apagado. En 0, cada encendido empieza desde cero.",
                "Encender tarda unos segundos más (poco en SSD). A cambio, apagar arregla lo mismo que reiniciar.");
            E("mapas-fondo", "MapsBroker es un servicio que mantiene al día los mapas descargados para verlos sin internet. De fábrica se inicia solo; en manual (3), Windows lo abre únicamente si una app lo pide.",
                "Un servicio menos en segundo plano. Google Maps y otros mapas en el navegador no lo usan.");
            E("svchost", "Windows mete sus servicios dentro de procesos llamados svchost. Si el PC tiene más de unos 3,5 GB de RAM, le da un proceso propio a casi cada servicio, para que una falla no arrastre a los demás. Este número es ese límite: al subirlo por encima de tu RAM, Windows vuelve a agruparlos.",
                "El Administrador de tareas muestra muchas líneas menos y se recupera algo de RAM. A cambio, si un servicio falla puede arrastrar a los de su grupo, y es más difícil saber cuál consume. Tener menos procesos no hace más rápido al PC por sí solo.");
            E("impresora", "Spooler es el servicio que recibe lo que mandas a imprimir y lo pone en fila. En 4, Windows no lo inicia.",
                "Un proceso menos y una puerta menos: este servicio ha tenido fallas de seguridad graves. No podrás imprimir, ni en papel ni en PDF, hasta encenderlo de nuevo.");
            E("hibernacion", "Hibernar guarda toda la memoria en el archivo hiberfil.sys, que ocupa espacio en C: aunque no lo uses. El comando de Windows \"powercfg /hibernate off\" apaga la función y borra ese archivo.",
                "Recuperas varios GB, según cuánta RAM tengas. Desaparecen la opción Hibernar y el Inicio rápido.");
            E("indexado", "Windows Search lee tus archivos poco a poco y arma un índice, como el de un libro, para encontrar cosas al instante. Al desactivar el servicio, ese índice no se actualiza más.",
                "Alivia un disco mecánico, pero buscar archivos o correos pasa de segundos a minutos. Con SSD no te conviene.");

            // ---------------- interfaz
            E("extensiones", "El Explorador esconde el final del nombre de los archivos conocidos. Un virus puede llamarse \"factura.pdf.exe\" y tú verías \"factura.pdf\". En 0, muestra el nombre completo.",
                "Verás .docx, .pdf o .exe siempre. Al renombrar, cuida no borrar esa parte.");
            E("este-equipo", "Es un número que dice qué abrir con Win+E: 1 es \"Este equipo\", con tus discos, y 2 es la página de inicio con archivos recientes.",
                "Llegas directo a tus discos y carpetas.");
            E("finalizar", "Windows ya trae esta opción, pero escondida entre las de programadores. El valor la hace visible en el menú de clic derecho de la barra.",
                "Cuando algo se pega: clic derecho en su ícono, \"Finalizar tarea\". Cierra a la fuerza, así que pierdes lo no guardado.");
            E("widgets", "Es una directiva que desactiva el panel de Widgets completo. No solo esconde el botón: Windows deja de cargar los procesos que traen noticias y clima.",
                "Se va el clima de la barra y se libera algo de RAM.");
            E("noticias10", "Es una directiva que apaga el panel de noticias de Windows 10. Al no estar permitido, la barra no lo carga.",
                "Se va el clima de la barra y se libera algo de RAM.");
            E("teclas-especiales", "Las opciones de Teclas especiales se guardan sumadas en un solo número. De fábrica es 510, y dentro de esa suma un 4 significa \"activar con Shift cinco veces\". 506 es lo mismo sin ese 4.",
                "Puedes presionar Shift muchas veces sin que aparezca el cuadro. Si necesitas la función, sigue en Configuración > Accesibilidad.");
            E("oscuro", "Hay dos valores: uno para las apps y otro para la barra, Inicio y menús. En 0 significan \"no uses el tema claro\". Es exactamente lo mismo que elegir Oscuro en Configuración.",
                "Se ve al momento. Los programas antiguos siguen claros porque no consultan este valor.");
            E("menu-clasico", "El menú nuevo de Windows 11 es una pieza con un código propio, el que ves en la ruta. Al registrar ese mismo código vacío en tu usuario, Windows intenta cargar el menú nuevo, no encuentra nada y muestra el clásico, que nunca se fue.",
                "El clic derecho trae todo de una vez, igual que en Windows 10. Es un truco no oficial: una actualización podría dejarlo sin efecto, pero no rompe nada.");
            E("barra-izq", "Un número indica la alineación de la barra: 0 es izquierda y 1 es centro. Es la misma opción que está en Configuración.", "Los íconos se mueven al momento.");
            E("busqueda-barra", "Un número dice cómo mostrar la búsqueda: 0 oculta, 1 solo ícono y 2 cuadro completo. Se esconde el botón, no la función.", "Más espacio en la barra. Presiona Windows y escribe para buscar.");
            E("vista-tareas", "El valor en 0 le dice a la barra que no dibuje ese botón. La función sigue cargada.", "Un ícono menos en la barra.");
            E("segundos", "La barra actualiza el reloj una vez por minuto. Con este valor en 1, lo redibuja cada segundo.", "Ves los segundos. En laptop gasta un poco más, porque el procesador despierta más seguido.");
            E("ocultos", "Algunos archivos llevan una marca que dice \"no me muestres\". El valor 1 le pide al Explorador ignorarla y 2 respetarla.", "Aparecen carpetas semitransparentes como AppData. Si no sabes qué es una, no la borres.");
            E("compacta", "Windows 11 separó más las filas para usarlas con el dedo. En 1, usa el espaciado de antes.", "Caben más archivos en pantalla.");
            E("galeria", "Inicio y Galería no son carpetas reales, sino accesos con un código propio anclados al panel izquierdo. El valor en 0 los desancla para tu usuario.", "Panel izquierdo más corto. Tus fotos siguen en Imágenes.");
            E("mas-pines", "Inicio tiene tres distribuciones: 0 normal, 1 con más anclados y 2 con más recomendaciones.", "Una fila más para tus apps. En las versiones más nuevas, con el Inicio rediseñado, puede no cambiar nada.");
            E("ducking", "Cuando una app avisa que empezó una llamada, Windows baja lo demás un 80 % para que escuches la voz. Son cuatro opciones numeradas, y 3 significa \"no hacer nada\".", "El volumen del juego o la música no cambia al entrar a una llamada. Si te cuesta escuchar a los demás, apágalo.");
            E("sonido-inicio", "Son dos valores: uno que Windows trae de fábrica y otro con tu elección en Configuración. En 1, no reproduce el sonido de bienvenida.", "Silencio al encender. No cambia ningún otro sonido.");
            E("fondo-hd", "Cuando pones una foto JPG de fondo, Windows guarda una copia comprimida al 85 % de calidad y muestra esa. Con 100, la copia casi no pierde detalle.", "Solo se nota en fotos con degradados suaves o mucho detalle. Vuelve a poner el fondo para que se rehaga la copia.");
            E("numlock", "Windows recuerda el estado de Bloq Num en dos lugares: tu usuario y el perfil que usa la pantalla de contraseña. El valor 2 significa encendido, y se escribe en ambos.", "Puedes escribir un PIN con el teclado numérico en cuanto enciendes. Con Inicio rápido activo a veces no se respeta.");

            // ---------------- sistema
            E("sin-reinicio", "Windows Update tiene varios modos. El 3 significa \"descarga, avisa y espera\": no instala hasta que tú lo digas, y como no instala solo, tampoco llega al punto de reiniciar por su cuenta.",
                "Verás el aviso de que hay actualizaciones listas. Si eliges instalarlas, ahí sí puede pedirte reiniciar. Hazlo al menos una vez al mes: traen parches de seguridad.");
            E("aplazar", "Son directivas de empresa. Le dicen a Windows Update que ignore un parche de seguridad hasta que cumpla 4 días publicado y una versión nueva hasta que cumpla 365. Si un parche sale malo, Microsoft suele retirarlo en esos días.",
                "Menos probabilidad de recibir una actualización fallida. Requiere Pro o superior; en Home el valor queda escrito, pero Windows no lo mira.");
            E("sin-drivers", "Junto con sus parches, Windows Update ofrece drivers. Esta directiva lo hace saltárselos y dejar los que tú instalaste.",
                "Tu driver de video no cambia solo. Si conectas un dispositivo raro, quizás tengas que buscar su driver a mano.");
            E("apps-fabricante", "Al conectar un dispositivo, Windows consulta a Microsoft por su foto, su información y a veces la app del fabricante. La directiva corta esa consulta.",
                "Conectar un mouse ya no te instala su programa. El dispositivo funciona igual con el driver básico.");
            E("wpbt", "Algunos fabricantes graban un pequeño programa en la BIOS y Windows lo ejecuta en cada arranque, incluso después de formatear. Por ahí se reinstalan solos los asistentes de la marca. Con 1, Windows no lo ejecuta.",
                "Los programas del fabricante no vuelven a aparecer. En un PC armado normalmente no hay diferencia. En algunas laptops, el rastreo antirrobo depende de esto.");
            E("rutas-largas", "Por herencia de los años 90, una ruta completa no podía pasar de 260 caracteres. Windows ya sabe manejar más, pero viene con el permiso apagado. En 1, se activa.",
                "Evita errores de \"ruta demasiado larga\" en Python, Git o Node. Solo sirve en programas preparados para eso; Revit, AutoCAD y el propio Explorador pueden seguir con el límite.");
            E("bsod", "En una pantalla azul, Windows conoce el código del error y cuatro datos técnicos más, pero solo muestra el resumen. En 1, los escribe en pantalla.",
                "Nada hasta que tengas una pantalla azul. Ahí una foto sirve mucho más para encontrar la causa.");
            E("verboso", "Al encender y apagar, Windows hace varios pasos y los resume en \"Espere…\". En 1, muestra cada paso por su nombre.",
                "Si el PC demora en apagarse, verás en qué paso está detenido. No lo hace más rápido.");
            E("ipv4", "Hay dos sistemas de direcciones en internet, y Windows prueba primero el nuevo (IPv6). Si tu compañía lo tiene mal configurado, espera a que falle antes de usar el antiguo. El valor 32 invierte ese orden.",
                "Si las páginas tardaban en cargar por esta causa, mejora bastante. Si tu IPv6 funciona bien, no ganas nada.");

            // ---------------- limpieza
            E("clean:temp", "Los programas dejan archivos de trabajo en una carpeta temporal y muchas veces olvidan borrarlos. Nítido elimina los que nadie ha tocado en más de un día. Los que están en uso, Windows no deja borrarlos y se saltan.", "Espacio libre. No acelera el PC, salvo que el disco estuviera casi lleno.");
            E("clean:wtemp", "Es lo mismo, pero en la carpeta temporal del sistema, donde escriben los instaladores y Windows Update.", "Espacio libre.");
            E("clean:wer", "Cuando un programa falla, Windows guarda una foto de la memoria de ese programa para analizarla. Pueden pesar cientos de MB cada una. Se borran las de más de una semana.", "Espacio libre. Si estás investigando una falla, espera antes de limpiar.");
            E("clean:logs", "Son diarios de texto que Windows escribe al instalar y reparar. Se borran los de más de 30 días.", "Espacio libre, normalmente poco.");
            E("clean:thumbs", "Para no abrir cada foto cuando entras a una carpeta, Windows guarda copias en miniatura. Si se dañan, ves miniaturas en blanco o equivocadas; al borrarlas, las rehace.", "Las carpetas con fotos cargarán más lento la primera vez.");
            E("clean:browsers", "El navegador guarda copias de imágenes y código de los sitios para no descargarlos otra vez. Solo se borran esas copias. Contraseñas, historial y sesiones están en otros archivos que no se tocan.", "Libera espacio, pero los sitios cargan más lento la primera vez. Hazlo solo si necesitas espacio o una página se ve rota.");
            E("clean:shaders", "Cada juego traduce sus efectos visuales al idioma de tu gráfica y guarda el resultado. Si el driver cambia, esas traducciones pueden quedar dañadas; al borrarlas, el juego las hace de nuevo.", "Tirones en las primeras partidas mientras se rehacen. No lo uses como limpieza de rutina.");
            E("clean:wu", "Después de instalar, Windows Update deja los paquetes descargados por un tiempo. Nítido detiene el servicio, borra la carpeta y lo vuelve a encender.", "Puede liberar varios GB justo después de una actualización grande.");
            E("clean:bin", "Al borrar un archivo, solo se mueve a la Papelera y sigue ocupando lo mismo. Vaciarla libera ese espacio de verdad.", "Espacio libre, pero ya no podrás restaurar esos archivos.");
            E("big", "Recorre tu carpeta de usuario, mide cada archivo y ordena los más grandes. Por la carpeta y el tipo deduce de qué programa es. No abre ni modifica ninguno.", "Suele ser la forma más efectiva de ganar espacio. \"Puedes borrarlo\" es seguro, \"No a mano\" significa que hay que desinstalar el programa dueño, y \"Tú decides\" son archivos tuyos.");
            E("dism", "Cuando Windows se actualiza, guarda la versión anterior de cada archivo por si hay que volver atrás. Primero, Nítido le pregunta a DISM, la herramienta de Microsoft, cuánto ocupan esos respaldos y te lo muestra. Solo si aceptas, borra los que ya fueron reemplazados.", "Normalmente entre nada y unos pocos GB. Al terminar te dice cuánto recuperaste de verdad. Después no podrás desinstalar algunas actualizaciones antiguas.");

            // ---------------- arranque, apps, red
            E("arranque", "Windows tiene varias listas de programas que abre al iniciar sesión. Apagar uno aquí no borra la línea: pone al lado una marca de \"desactivado\", la misma que usa el Administrador de tareas. Si lo enciendes, la marca cambia y vuelve a abrirse solo.", "Menos programas compitiendo al encender y más RAM libre. Es de lo que más se nota en un equipo con 8 GB.");
            E("bloat", "Estas apps vienen instaladas para tu usuario. Nítido le pide a Windows que las desinstale, tal como si hicieras clic derecho > Desinstalar en cada una.", "Menos íconos y, en algunas, menos actividad de fondo. Ocupan poco disco. Si marcas la opción de cuentas nuevas, Windows anota que no debe reponerlas al cambiar de versión; aun así Microsoft puede ofrecer alguna otra vez.");
            E("winget", "winget es el instalador oficial de Microsoft por comandos. Tiene una lista pública con la dirección de descarga de cada programa y la huella digital del archivo; si lo descargado no coincide con esa huella, no lo instala. Nítido solo le dice cuáles quieres.", "Instalas varios programas de una vez, sin buscar cada página ni presionar Siguiente.");
            E("dns", "Piénsalo como una guía de teléfonos. Tu PC conoce los sitios por su nombre, pero para conectarse necesita su número. Cada vez que entras a un sitio, le pregunta ese número a una guía: el servidor DNS. Hoy usas la de tu compañía de internet; aquí puedes elegir otra. Las que bloquean publicidad o virus simplemente se niegan a dar el número de los sitios malos.\n\n\"Medir velocidad\" le hace cinco preguntas a cada guía y cronometra cuánto tarda en responder. Menos milisegundos es mejor, pero una diferencia de menos de 10 no se nota.", "Las páginas pueden empezar a cargar un poco antes. Tu velocidad de descarga y tu ping en juegos quedan iguales. Quien elijas verá qué sitios consultas, igual que hoy lo ve tu compañía. Si algo falla, vuelve a Automático.");
            E("flushdns", "Tu PC anota los números que ya preguntó, para no preguntar dos veces. Si un sitio cambió de número, puedes quedarte con el antiguo. Esto borra las anotaciones y obliga a preguntar de nuevo.", "Úsalo cuando una página no te abre en el PC pero sí en el teléfono. Si todo funciona bien, no ganas nada.");
            E("netreset", "Windows guarda en el registro cómo se conectan los programas a la red. VPN, antivirus y malware pueden dejar esa parte dañada. Los comandos netsh la reescriben con los valores de fábrica.", "Solo sirve si la conexión está fallando. Quizás tengas que reinstalar tu VPN.");
            E("ipconfig", "Ejecuta \"ipconfig /all\", que lista tus adaptadores de red. Solo lee; no cambia nada.", "Útil para saber tu IP o cuando soporte técnico te la pide.");
            E("trim", "Le pide a cada programa que suelte la memoria que no está usando en este instante. Windows la deja en espera, y cuando el programa la necesita, la vuelve a tomar.", "El número baja y al poco tiempo sube de nuevo. La RAM libre no hace más rápido al PC: Windows la llena a propósito.");

            // ---------------- reparar
            E("sfc", "Windows guarda una copia de referencia de sus propios archivos. Primero, DISM compara esa copia con la de Microsoft y descarga lo que esté dañado. Después, SFC revisa cada archivo de Windows contra la referencia y reemplaza los malos. Por eso el orden importa.", "Arregla errores extraños, cierres y actualizaciones que fallan. No toca tus archivos ni tus programas.");
            E("rescate", "Muchos optimizadores escriben directivas, que son las reglas que usan las empresas para bloquear opciones. Al desinstalarlos, esas reglas quedan. Nítido compara una lista de reglas, servicios y tareas conocidas con lo que Windows trae de fábrica, y te muestra lo que sobra. Lo que activaste en Nítido no aparece: eso se apaga en su propio interruptor.",
                "Vuelven las opciones que estaban en gris, desaparece \"administrado por tu organización\" y Windows Update revive. Si quitas reglas de privacidad, Windows vuelve a enviar lo que envía de fábrica. No recupera apps borradas ni archivos del sistema: para eso está Reparar archivos de Windows.");
            E("parche", "Windows Update guarda una marca de \"oculta\" para cada actualización. Nítido le pregunta qué tiene pendiente y pone esa marca en las que elijas, igual que la herramienta oficial de Microsoft para ocultar actualizaciones.",
                "Esa actualización deja de instalarse sola y el resto sigue normal. Cuando Microsoft publica otra que la reemplaza, la nueva sí llega.");
            E("wu", "A veces una descarga queda a medias y Windows Update insiste con el archivo dañado. Se detienen sus servicios, se cambia de nombre su carpeta de trabajo y se vuelven a encender: empieza con una carpeta limpia.", "Se vacía el historial visible de actualizaciones, pero siguen instaladas. La próxima búsqueda tarda más.");
            E("wingetfix", "winget es parte de una app de la Store. Si su registro en Windows se daña, el comando deja de responder. Esto la registra otra vez, sin descargarla.", "Solo sirve si la sección Instalar no funciona.");
            E("icons", "El Explorador guarda los íconos ya dibujados en unos archivos. Si se dañan, ves íconos blancos o cambiados. Se cierra el Explorador, se borran y se abre de nuevo.", "La barra desaparece unos segundos y vuelve. No se borra ningún acceso directo.");
            E("battery", "Windows anota cada carga y descarga. El informe junta esos datos y compara la capacidad de fábrica con la que tiene hoy la batería.", "Si \"Full charge\" está bajo la mitad de \"Design capacity\", conviene cambiarla.");
            E("energy", "Durante 60 segundos, Windows mira qué programas trabajan y cuáles le piden al equipo que no se duerma. Al terminar, Nítido te lo resume. El informe completo queda como página web, en el idioma de tu Windows.", "Sirve para encontrar qué gasta procesador sin que te des cuenta o por qué el PC no se suspende. Los \"errores\" del informe hablan de consumo eléctrico, no de fallas.");
            E("disk", "Los discos llevan un registro de su propia salud, y Windows lo lee aquí. Luego chkdsk revisa que el índice de archivos de C: no tenga errores, sin reiniciar.", "Si no dice \"Healthy\", respalda tus cosas cuanto antes.");
            E("point", "Windows guarda una copia de sus archivos importantes y del registro completo en un momento dado. Si algo sale mal, \"Restaurar sistema\" devuelve todo a ese punto.", "Es un segundo seguro, aparte del Historial de Nítido. No respalda tus documentos.");

            // ---------------- diagnóstico
            E("cambios", "Cada vez que activas un ajuste, Nítido anota el valor que dejó. Al abrirse, vuelve a leer esos mismos valores y los compara. Si alguno es distinto, te lo muestra. No puede saber quién lo cambió: pudo ser una actualización de Windows, otro programa o tú desde Configuración.", "Nada se repone solo. Si vuelves a activar uno, después podrás apagarlo y regresará al valor que tenías antes de usar Nítido.");
            E("medir", "Durante 30 segundos, Nítido lee la memoria y el procesador una vez por segundo y se queda con el valor del medio, para que un salto suelto no engañe. También cuenta procesos, servicios y programas de inicio. El tiempo de arranque lo anota Windows por su cuenta; en algunos equipos no existe.", "Para que la comparación sea justa, reinicia, espera 5 minutos sin abrir nada y recién ahí mide, las dos veces igual. Los cambios pequeños aparecen como \"sin cambio apreciable\", porque dos mediciones del mismo PC nunca salen idénticas.");
            E("diag", "Lee datos que Windows ya tiene: tipo y salud del disco, espacio, memoria, programas de inicio, reinicios pendientes, plan de energía, antivirus y pantalla. Los compara con límites simples. No cambia nada ni envía nada.", "No puede ver la temperatura, el polvo, una memoria dañada ni un mal cable. Si todo sale bien y el PC sigue lento, revisa eso primero.");
            E("hvci", "Windows puede usar la virtualización del procesador para revisar los drivers en un lugar apartado, donde un programa malicioso no llega. Eso es la integridad de memoria. Cada revisión cuesta un poco de tiempo del procesador.", "En pruebas publicadas entre 2021 y 2023, el costo en juegos fue de casi nada a cerca de 15 %, con promedios cercanos a 5 % en una gráfica de gama alta. Varios juegos en línea piden tenerla encendida para su antitrampas. Nítido te muestra cómo está, pero no la apaga: es una protección real y la decisión es tuya.");

            // ---------------- inicio y teclas
            E("agent", "Para reaccionar al teclado, tiene que haber un programa escuchando. Es el mismo Nitido.exe funcionando sin ventana. Revisa cada tecla solo para saber si es una de las que configuraste; no guarda ni envía lo que escribes. Se inicia con Windows mediante un acceso directo en tu carpeta de Inicio.", "Usa algo de RAM mientras está activo. Si lo apagas, se cierra y se borra ese acceso directo.");
            E("winkey", "Windows abre su menú cuando sueltas la tecla Windows sin haber tocado otra. Nítido se da cuenta antes, abre su inicio y mete en medio una tecla que no existe, así Windows cree que hiciste una combinación y no abre el suyo.", "Con una ventana de administrador al frente no funciona: Windows no deja que un programa común vea esas teclas.");
            E("fkeys", "Cuando presionas una F configurada, Nítido la detiene antes de que llegue al programa y envía en su lugar la tecla multimedia, por ejemplo Subir volumen. Si tienes Ctrl, Alt o Shift presionados, o el programa está en la lista de excepciones, la deja pasar.", "En laptops, la BIOS suele tener su propia opción para esto (en HP, \"Action Keys Mode\"). Si la usas, no necesitas activar esta.");
        }
    }
}
