// Nítido — catálogo de ajustes. Cada uno dice qué toca exactamente; nada se aplica sin que lo enciendas.
// Muchas claves se contrastaron con WinUtil de Chris Titus Tech (licencia MIT).
using System.Collections.Generic;
using System.Linq;

namespace Nitido
{
    public static class Catalog
    {
        const string CV = @"Software\Microsoft\Windows\CurrentVersion\";
        const string ADV = CV + @"Explorer\Advanced";
        const string CDM = CV + "ContentDeliveryManager";
        const string POL = @"SOFTWARE\Policies\Microsoft\Windows\";
        const string EDGE = @"SOFTWARE\Policies\Microsoft\Edge";
        const string CHROME = @"SOFTWARE\Policies\Google\Chrome";
        const string WU = POL + "WindowsUpdate";
        public static readonly List<Tweak> All = new List<Tweak>();
        // Valores que cambiaban versiones anteriores y ya no: se conservan para poder deshacerlos.
        public static readonly RegOp[] Legacy = { new RegOp { Root = "HKLM", Path = WU + @"\AU", Name = "NoAutoRebootWithLoggedOnUsers" } };

        static Tweak A(string group, Level l, string id, string title, string desc)
        {
            var t = new Tweak { Group = group, Level = l, Id = id, Title = L.T(title), Desc = L.T(desc) };
            All.Add(t); return t;
        }
        public static IEnumerable<Tweak> Of(string group) { return All.Where(t => t.Applies && (group == null || t.Group == group)); }
        public static List<Tweak> Recommended(string group) { return Of(group).Where(t => t.Level == Level.Recomendado).ToList(); }

        static Catalog()
        {
            const Level R = Level.Recomendado, O = Level.Opcional, X = Level.Avanzado;
            string g = "Privacidad";
            A(g, R, "telemetria", "Reducir telemetría al mínimo", "Pide a Windows enviar lo menos posible. En Home y Pro Microsoft igual conserva los datos \"requeridos\"; cero absoluto solo existe en Enterprise.")
                .M(POL + "DataCollection", "AllowTelemetry", 0, null);
            A(g, R, "diagtrack", "Apagar el servicio de telemetría", "Desactiva \"Experiencias del usuario y telemetría asociadas\" (DiagTrack).")
                .S("DiagTrack", 4, 2);
            A(g, R, "tareas-ceip", "Apagar tareas de recolección", "Desactiva las tareas programadas que inventarían tu equipo y lo reportan. También suelen causar disco al 100 % en equipos lentos.")
                .T(@"\Microsoft\Windows\Application Experience\Microsoft Compatibility Appraiser", @"\Microsoft\Windows\Application Experience\Microsoft Compatibility Appraiser Exp", @"\Microsoft\Windows\Application Experience\ProgramDataUpdater", @"\Microsoft\Windows\Customer Experience Improvement Program\Consolidator", @"\Microsoft\Windows\Customer Experience Improvement Program\UsbCeip");
            A(g, R, "id-publicidad", "Quitar el ID de publicidad", "Las apps ya no pueden usar un identificador único para seguirte.")
                .U(CV + "AdvertisingInfo", "Enabled", 0, 1);
            A(g, R, "exp-personalizadas", "Sin anuncios según tus datos de diagnóstico", "Windows deja de usar tu diagnóstico para sugerirte productos.")
                .U(CV + "Privacy", "TailoredExperiencesWithDiagnosticDataEnabled", 0, 1);
            A(g, R, "actividad", "No guardar historial de actividad", "Windows no registra ni sube qué apps y documentos abres.")
                .M(POL + "System", "PublishUserActivities", 0, null).M(POL + "System", "UploadUserActivities", 0, null);
            A(g, R, "voz", "Sin reconocimiento de voz en la nube", "Tu voz no se envía a Microsoft. El dictado con Win+H deja de funcionar.")
                .U(@"Software\Microsoft\Speech_OneCore\Settings\OnlineSpeechPrivacy", "HasAccepted", 0, 1);
            A(g, R, "escritura", "No aprender de lo que escribes", "Desactiva la recolección de escritura, entrada de lápiz y contactos.")
                .U(@"Software\Microsoft\InputPersonalization", "RestrictImplicitInkCollection", 1, 0)
                .U(@"Software\Microsoft\InputPersonalization", "RestrictImplicitTextCollection", 1, 0)
                .U(@"Software\Microsoft\InputPersonalization\TrainedDataStore", "HarvestContacts", 0, 1)
                .U(@"Software\Microsoft\Input\TIPC", "Enabled", 0, 1);
            A(g, R, "opinion", "No pedir tu opinión", "Windows deja de mostrar encuestas y solicitudes de comentarios.")
                .U(@"Software\Microsoft\Siuf\Rules", "NumberOfSIUFInPeriod", 0, null);
            A(g, R, "bing", "Búsqueda sin Bing", "Al buscar en Inicio aparecen solo tus cosas, no resultados web. Además se siente más rápido.")
                .U(CV + "Search", "BingSearchEnabled", 0, 1).U(@"Software\Policies\Microsoft\Windows\Explorer", "DisableSearchBoxSuggestions", 1, null).N(Need.Explorador);
            A(g, R, "copilot", "Desactivar Copilot integrado", "Quita el botón y la integración del sistema. La app Copilot se desinstala aparte, en Apps.")
                .U(@"Software\Policies\Microsoft\Windows\WindowsCopilot", "TurnOffWindowsCopilot", 1, null).U(ADV, "ShowCopilotButton", 0, 1).N(Need.Explorador).B(22621);
            A(g, R, "recall", "Bloquear Recall y Click to Do", "Impide las capturas periódicas de pantalla con IA. Solo existe en equipos Copilot+, pero queda bloqueado por si llega.")
                .M(POL + "WindowsAI", "DisableAIDataAnalysis", 1, null).M(POL + "WindowsAI", "AllowRecallEnablement", 0, null).M(POL + "WindowsAI", "DisableClickToDo", 1, null).N(Need.Reinicio).B(22621);
            A(g, R, "apps-silenciosas", "Sin apps instaladas a escondidas", "Evita que Windows instale juegos y apps promocionales por su cuenta.")
                .U(CDM, "SilentInstalledAppsEnabled", 0, 1).U(CDM, "SystemPaneSuggestionsEnabled", 0, 1).U(CDM, "SubscribedContent-338388Enabled", 0, 1);
            A(g, R, "consejos", "Sin consejos ni sugerencias", "Apaga las notificaciones de \"consejos\" y las sugerencias dentro de Configuración.")
                .U(CDM, "SubscribedContent-338389Enabled", 0, 1).U(CDM, "SubscribedContent-338393Enabled", 0, 1).U(CDM, "SubscribedContent-353694Enabled", 0, 1).U(CDM, "SubscribedContent-353696Enabled", 0, 1);
            A(g, R, "bienvenida", "Sin \"termina de configurar tu equipo\"", "Quita la pantalla que insiste con Microsoft 365, OneDrive y Edge después de actualizar.")
                .U(CDM, "SubscribedContent-310093Enabled", 0, 1).U(CV + "UserProfileEngagement", "ScoobeSystemSettingEnabled", 0, 1);
            A(g, R, "bloqueo-ads", "Pantalla de bloqueo sin avisos", "Mantiene la foto, pero sin textos ni promociones encima.")
                .U(CDM, "RotatingLockScreenOverlayEnabled", 0, 1).U(CDM, "SubscribedContent-338387Enabled", 0, 1);
            A(g, R, "explorador-ads", "Explorador sin publicidad", "Quita los avisos de OneDrive y Microsoft 365 dentro del Explorador.")
                .U(ADV, "ShowSyncProviderNotifications", 0, 1);
            A(g, R, "inicio-ads", "Menú Inicio sin recomendaciones promocionales", "Quita las apps sugeridas y los avisos de cuenta Microsoft.")
                .U(ADV, "Start_IrisRecommendations", 0, 1).U(ADV, "Start_AccountNotifications", 0, 1).B(22621);
            A(g, R, "idiomas-web", "No mostrar tu lista de idiomas a sitios web", "Un dato menos para identificarte en internet.")
                .U(@"Control Panel\International\User Profile", "HttpAcceptLanguageOptOut", 1, null);
            A(g, R, "p2p", "No compartir actualizaciones con otros equipos", "Windows deja de usar tu conexión para repartir actualizaciones a otros PC.")
                .M(POL + "DeliveryOptimization", "DODownloadMode", 0, null);
            A(g, R, "asist-remota", "Desactivar Asistencia remota", "Cierra una puerta de acceso antigua que casi nadie usa. No afecta a AnyDesk ni a Escritorio remoto.")
                .M(@"SYSTEM\CurrentControlSet\Control\Remote Assistance", "fAllowToGetHelp", 0, 1);
            A(g, R, "office", "Reducir telemetría de Office", "Office deja de enviar datos de diagnóstico opcionales y requeridos.")
                .U(@"Software\Policies\Microsoft\office\common\clienttelemetry", "sendtelemetry", 3, null);
            A(g, O, "edge", "Edge sin extras", "Quita compras, recompensas, noticias, recomendaciones y diagnóstico de Edge. Edge mostrará \"administrado por tu organización\": es normal.")
                .M(EDGE, "PersonalizationReportingEnabled", 0, null).M(EDGE, "ShowRecommendationsEnabled", 0, null).M(EDGE, "HideFirstRunExperience", 1, null)
                .M(EDGE, "UserFeedbackAllowed", 0, null).M(EDGE, "ConfigureDoNotTrack", 1, null).M(EDGE, "EdgeShoppingAssistantEnabled", 0, null)
                .M(EDGE, "ShowMicrosoftRewards", 0, null).M(EDGE, "DiagnosticData", 0, null).M(EDGE, "DefaultBrowserSettingsCampaignEnabled", 0, null)
                .M(EDGE, "StartupBoostEnabled", 0, null).M(EDGE, "BackgroundModeEnabled", 0, null);
            A(g, O, "notepad-ia", "Bloc de notas sin IA", "Quita el botón de Copilot del Bloc de notas.")
                .M(@"SOFTWARE\Policies\WindowsNotepad", "DisableAIFeatures", 1, null).B(22621);
            A(g, O, "paint-ia", "Paint sin IA", "Quita Cocreador, el creador de imágenes, el relleno y borrado generativos y la opción de quitar fondos.")
                .M(@"Software\Microsoft\Windows\CurrentVersion\Policies\Paint", "DisableCocreator", 1, null).M(@"Software\Microsoft\Windows\CurrentVersion\Policies\Paint", "DisableImageCreator", 1, null).M(@"Software\Microsoft\Windows\CurrentVersion\Policies\Paint", "DisableGenerativeFill", 1, null).M(@"Software\Microsoft\Windows\CurrentVersion\Policies\Paint", "DisableGenerativeErase", 1, null).M(@"Software\Microsoft\Windows\CurrentVersion\Policies\Paint", "DisableRemoveBackground", 1, null).B(22621);
            A(g, O, "copilot-vuelve", "Que Copilot no vuelva solo", "Impide que Windows lo ofrezca, lo fije en la barra o lo instale en cuentas nuevas. También quita \"Preguntar a Copilot\" del clic derecho.")
                .M(@"SOFTWARE\Policies\Microsoft\Windows\CloudContent", "DisableCloudOptimizedContent", 1, null)
                .U(CV + @"Explorer\AutoInstalledPWAs", "CopilotPWAPreinstallCompleted", 1, null).U(CV + @"Explorer\AutoInstalledPWAs", "Microsoft.Copilot_8wekyb3d8bbwe", 1, null)
                .U(ADV, "CopilotPWAPin", 0, null).U(ADV, "ShowCopilotNudges", 0, null).U(ADV, "TaskbarCompanion", 0, null)
                .M(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Shell Extensions\Blocked", "{CB3B0003-8088-4EDE-8769-8B354AB2FF8C}", "", null).N(Need.Explorador).B(22621);
            A(g, O, "ia-servicio", "Servicio de IA solo cuando se pida", "El servicio de IA de Windows deja de encenderse junto con el equipo. Si una app lo necesita, todavía puede llamarlo.")
                .S("WSAIFabricSvc", 3, 2).N(Need.Reinicio);
            A(g, O, "ia-edge", "Edge sin IA", "Quita Copilot, la barra lateral, la redacción con IA y el modelo que Edge descarga a tu disco. Edge mostrará \"administrado por tu organización\": es normal.")
                .M(EDGE, "HubsSidebarEnabled", 0, null).M(EDGE, "Microsoft365CopilotChatIconEnabled", 0, null).M(EDGE, "CopilotPageContext", 0, null).M(EDGE, "CopilotCDPPageContext", 0, null).M(EDGE, "EdgeEntraCopilotPageContext", 0, null)
                .M(EDGE, "CopilotNewTabPageEnabled", 0, null).M(EDGE, "CopilotAddressBarSuggestionsEnabled", 0, null).M(EDGE, "NewTabPageBingChatEnabled", 0, null).M(EDGE, "ShareBrowsingHistoryWithCopilotSearchAllowed", 0, null)
                .M(EDGE, "EdgeHistoryAISearchEnabled", 0, null).M(EDGE, "ComposeInlineEnabled", 0, null).M(EDGE, "AIGenThemesEnabled", 0, null).M(EDGE, "BuiltInAIAPIsEnabled", 0, null).M(EDGE, "GenAILocalFoundationalModelSettings", 1, null);
            A(g, O, "ia-chrome", "Chrome sin IA", "Quita Gemini, el modo IA de la barra de direcciones, la ayuda para escribir y el modelo que Chrome descarga a tu disco. Chrome mostrará \"administrado por tu organización\": es normal.")
                .M(CHROME, "GeminiSettings", 1, null).M(CHROME, "AIModeSettings", 1, null).M(CHROME, "HelpMeWriteSettings", 2, null).M(CHROME, "FindAndFillWithGeminiSettings", 2, null).M(CHROME, "GenAILocalFoundationalModelSettings", 1, null)
                .M(CHROME, "HistorySearchSettings", 2, null).M(CHROME, "TabCompareSettings", 2, null).M(CHROME, "CreateThemesSettings", 2, null).M(CHROME, "DevToolsGenAiSettings", 2, null).M(CHROME, "SearchContentSharingSettings", 1, null);
            A(g, O, "errores", "No enviar informes de errores", "Windows deja de reportar los programas que fallan. A Microsoft le será más difícil detectar y corregir esa falla.")
                .M(@"SOFTWARE\Microsoft\Windows\Windows Error Reporting", "Disabled", 1, null);
            A(g, O, "ubicacion", "Bloquear la ubicación", "Ninguna app podrá ubicarte. Deja de funcionar \"Encontrar mi dispositivo\": piénsalo bien si es una laptop.")
                .M(CV + @"CapabilityAccessManager\ConsentStore\location", "Value", "Deny", "Allow");
            A(g, O, "rastreo-apps", "No contar qué apps abres", "Se pierden las listas de \"más usadas\" y el historial de Ejecutar.")
                .U(ADV, "Start_TrackProgs", 0, 1);

            g = "Rendimiento";
            A(g, R, "modo-juego", "Modo Juego activado", "Prioriza el juego en primer plano y frena tareas de fondo mientras juegas.")
                .U(@"Software\Microsoft\GameBar", "AutoGameModeEnabled", 1, null);
            A(g, R, "retraso-inicio", "Quitar la espera artificial al iniciar", "Windows demora a propósito tus programas de inicio; esto elimina esa pausa. Mejor no, si tienes disco mecánico.")
                .U(CV + @"Explorer\Serialize", "StartupDelayInMSec", 0, null).U(CV + @"Explorer\Serialize", "WaitForIdleState", 0, null).N(Need.Sesion);
            A(g, R, "menus", "Menús que abren más rápido", "Windows espera casi medio segundo antes de abrir un submenú. Esto acorta esa espera de 400 a 100 milisegundos.")
                .U(@"Control Panel\Desktop", "MenuShowDelay", "100", "400").N(Need.Sesion);
            A(g, O, "grabacion", "Apagar grabación de juegos en segundo plano", "Libera GPU y RAM. Pierdes los clips con Win+Alt+G de Xbox Game Bar.")
                .U(@"System\GameConfigStore", "GameDVR_Enabled", 0, 1).U(CV + "GameDVR", "AppCaptureEnabled", 0, 1);
            A(g, O, "fondo", "Apps de la Store sin segundo plano", "Útil con 8 GB de RAM. Correo, WhatsApp y Alarmas pueden dejar de avisarte si están cerradas.")
                .U(CV + "BackgroundAccessApplications", "GlobalUserDisabled", 1, 0);
            A(g, O, "transparencias", "Sin transparencias", "Alivia la gráfica integrada.")
                .U(CV + @"Themes\Personalize", "EnableTransparency", 0, 1);
            A(g, O, "animaciones", "Sin animaciones de ventanas", "Todo aparece de golpe: se siente más rápido en equipos modestos.")
                .U(@"Control Panel\Desktop\WindowMetrics", "MinAnimate", "0", "1").U(ADV, "TaskbarAnimations", 0, 1).N(Need.Sesion);
            A(g, O, "hags", "Programación de GPU por hardware", "Requisito para DLSS Frame Generation. En gráficas antiguas puede no cambiar nada o empeorar.")
                .M(@"SYSTEM\CurrentControlSet\Control\GraphicsDrivers", "HwSchMode", 2, 1).N(Need.Reinicio).B(19041);
            A(g, O, "raton", "Mouse sin aceleración", "El puntero se mueve siempre igual para la misma distancia. Preferible para juegos de disparos.")
                .U(@"Control Panel\Mouse", "MouseSpeed", "0", "1").U(@"Control Panel\Mouse", "MouseThreshold1", "0", "6").U(@"Control Panel\Mouse", "MouseThreshold2", "0", "10").N(Need.Sesion);
            A(g, O, "inicio-rapido", "Apagado completo de verdad", "Desactiva el Inicio rápido. Arregla equipos que se despiertan solos o periféricos que fallan; el encendido tarda un poco más.")
                .M(@"SYSTEM\CurrentControlSet\Control\Session Manager\Power", "HiberbootEnabled", 0, 1);
            A(g, O, "mapas-fondo", "Mapas sin conexión solo cuando los uses", "Deja en manual el servicio que actualiza mapas descargados. Casi nadie los usa en un PC.")
                .S("MapsBroker", 3, 2);
            A(g, X, "svchost", "Agrupar los servicios de Windows", "Verás muchos menos procesos \"svchost\" y se libera algo de RAM. Es más orden que velocidad: no sube los FPS.")
                .M(@"SYSTEM\CurrentControlSet\Control", "SvcHostSplitThresholdInKB", int.MaxValue, 3670016).N(Need.Reinicio);
            A(g, X, "impresora", "Apagar el servicio de impresión", "Solo si nunca imprimes desde este PC. También deja de funcionar \"Imprimir en PDF\".")
                .S("Spooler", 4, 2);
            A(g, X, "hibernacion", "Eliminar la hibernación", "Recupera varios GB en C:. No lo uses en una laptop: con batería agotada perderías lo que tenías abierto.")
                .M(@"SYSTEM\CurrentControlSet\Control\Power", "HibernateEnabled", 0, 1).C("powercfg.exe|/hibernate off", "powercfg.exe|/hibernate on");
            A(g, X, "indexado", "Apagar el indexado de búsqueda", "Solo si tienes disco duro mecánico y siempre está al 100 %. Las búsquedas de archivos quedan mucho más lentas.")
                .S("WSearch", 4, 2);

            g = "Interfaz";
            A(g, R, "extensiones", "Mostrar extensiones de archivo", "Ves si algo es .pdf o .pdf.exe. También es una medida de seguridad.")
                .U(ADV, "HideFileExt", 0, 1).N(Need.Explorador);
            A(g, R, "este-equipo", "Explorador abre en \"Este equipo\"", "En vez de Inicio o Acceso rápido.")
                .U(ADV, "LaunchTo", 1, null);
            A(g, R, "finalizar", "\"Finalizar tarea\" en la barra", "Clic derecho en una app bloqueada y la cierras ahí mismo, sin Administrador de tareas.")
                .U(ADV + @"\TaskbarDeveloperSettings", "TaskbarEndTask", 1, null).B(22631);
            A(g, R, "widgets", "Quitar Widgets", "Quita el clima y las noticias de la barra, junto con sus procesos.")
                .M(@"SOFTWARE\Policies\Microsoft\Dsh", "AllowNewsAndInterests", 0, null).N(Need.Explorador).B(22000);
            A(g, R, "noticias10", "Quitar Noticias e intereses", "Quita el clima y las noticias de la barra.")
                .M(POL + "Windows Feeds", "EnableFeeds", 0, null).N(Need.Explorador).BMax(21999);
            A(g, R, "teclas-especiales", "Sin aviso de Teclas especiales", "Presionar Shift cinco veces ya no abre el cuadro que te saca del juego.")
                .U(@"Control Panel\Accessibility\StickyKeys", "Flags", "506", "510").N(Need.Sesion);
            A(g, O, "oscuro", "Tema oscuro", "Para Windows y las apps que lo respetan.")
                .U(CV + @"Themes\Personalize", "AppsUseLightTheme", 0, 1).U(CV + @"Themes\Personalize", "SystemUsesLightTheme", 0, 1);
            A(g, O, "menu-clasico", "Menú contextual clásico", "El clic derecho muestra todo de una vez, sin \"Mostrar más opciones\".")
                .U(@"Software\Classes\CLSID\{86ca1aa0-34aa-4e8b-a509-50c905bae2a2}\InprocServer32", "", "", null).Drop(@"Software\Classes\CLSID\{86ca1aa0-34aa-4e8b-a509-50c905bae2a2}").N(Need.Explorador).B(22000);
            A(g, O, "barra-izq", "Barra de tareas a la izquierda", "Inicio vuelve a la esquina.")
                .U(ADV, "TaskbarAl", 0, 1).B(22000);
            A(g, O, "busqueda-barra", "Ocultar búsqueda de la barra", "Sigues buscando con la tecla Windows.")
                .U(CV + "Search", "SearchboxTaskbarMode", 0, 2);
            A(g, O, "vista-tareas", "Ocultar Vista de tareas", "Win+Tab sigue funcionando.")
                .U(ADV, "ShowTaskViewButton", 0, 1);
            A(g, O, "segundos", "Reloj con segundos", "Gasta un poco más de batería.")
                .U(ADV, "ShowSecondsInSystemClock", 1, null).N(Need.Explorador);
            A(g, O, "ocultos", "Mostrar archivos ocultos", "Verás AppData, .git y similares.")
                .U(ADV, "Hidden", 1, 2).N(Need.Explorador);
            A(g, O, "compacta", "Explorador en vista compacta", "Menos espacio entre archivos.")
                .U(ADV, "UseCompactMode", 1, 0).N(Need.Explorador).B(22000);
            A(g, O, "galeria", "Ocultar Galería e Inicio del Explorador", "Panel izquierdo más limpio.")
                .U(@"Software\Classes\CLSID\{e88865ea-0e1c-4e20-9aa6-edcd0212c87c}", "System.IsPinnedToNameSpaceTree", 0, null)
                .U(@"Software\Classes\CLSID\{f874310e-b6b7-47dc-bc84-b9e6b38f5903}", "System.IsPinnedToNameSpaceTree", 0, null).N(Need.Explorador).B(22621);
            A(g, O, "mas-pines", "Inicio con más anclados", "Reduce \"Recomendaciones\" y deja más espacio a tus apps.")
                .U(ADV, "Start_Layout", 1, 0).B(22000);
            A(g, O, "ducking", "No bajar el volumen durante las llamadas", "Windows baja la música y el juego cuando detecta una llamada. Esto lo evita.")
                .U(@"Software\Microsoft\Multimedia\Audio", "UserDuckingPreference", 3, null).N(Need.Sesion);
            A(g, O, "sonido-inicio", "Sin sonido al encender", "Windows deja de sonar cada vez que enciendes el PC.")
                .M(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Authentication\LogonUI\BootAnimation", "DisableStartupSound", 1, 0).M(@"SOFTWARE\Microsoft\Windows\CurrentVersion\EditionOverrides", "UserSetting_DisableStartupSound", 1, 0).B(22000);
            A(g, O, "fondo-hd", "Fondo de pantalla sin compresión", "Windows comprime los JPG al 85 %. Se nota al volver a poner el fondo.")
                .U(@"Control Panel\Desktop", "JPEGImportQuality", 100, null);
            A(g, O, "numlock", "Bloq Num encendido al iniciar", "También en la pantalla de contraseña.")
                .R("HKU", @".DEFAULT\Control Panel\Keyboard", "InitialKeyboardIndicators", "2", "2147483648").U(@"Control Panel\Keyboard", "InitialKeyboardIndicators", "2", "0");

            g = "Sistema";
            A(g, R, "sin-reinicio", "Avisar antes de instalar actualizaciones", "Windows descarga las actualizaciones y te avisa; tú decides cuándo instalarlas. No las dejes para siempre: traen parches de seguridad.")
                .M(WU + @"\AU", "AUOptions", 3, null);
            A(g, R, "aplazar", "Actualizaciones con calma", "Parches de seguridad 4 días después y versiones nuevas un año después: otros se topan antes con los errores. En Windows Home no tiene efecto.")
                .M(WU, "DeferQualityUpdates", 1, null).M(WU, "DeferQualityUpdatesPeriodInDays", 4, null).M(WU, "DeferFeatureUpdates", 1, null).M(WU, "DeferFeatureUpdatesPeriodInDays", 365, null);
            A(g, O, "sin-drivers", "Drivers fuera de Windows Update", "Evita que Windows reemplace tu driver de NVIDIA o AMD. Tendrás que actualizarlos tú.")
                .M(WU, "ExcludeWUDriversInQualityUpdate", 1, null);
            A(g, O, "apps-fabricante", "Bloquear apps automáticas de fabricantes", "Windows no descarga por su cuenta los programas de tu mouse, impresora o teclado.")
                .M(POL + "Device Metadata", "PreventDeviceMetadataFromNetwork", 1, null);
            A(g, O, "wpbt", "Bloquear software incrustado en la BIOS", "Impide que la placa o la laptop reinstale programas del fabricante después de formatear.")
                .M(@"SYSTEM\CurrentControlSet\Control\Session Manager", "DisableWpbtExecution", 1, null).N(Need.Reinicio);
            A(g, O, "rutas-largas", "Permitir rutas de más de 260 caracteres", "Útil con Python, Git o Node en carpetas profundas. Solo sirve en programas que lo soportan.")
                .M(@"SYSTEM\CurrentControlSet\Control\FileSystem", "LongPathsEnabled", 1, 0).N(Need.Reinicio);
            A(g, O, "bsod", "Pantalla azul con detalles técnicos", "Muestra los parámetros del error, no solo la carita triste.")
                .M(@"SYSTEM\CurrentControlSet\Control\CrashControl", "DisplayParameters", 1, null);
            A(g, O, "verboso", "Mensajes detallados al encender y apagar", "Dice qué está haciendo en vez de \"Espere…\". Sirve para encontrar qué demora.")
                .M(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\System", "VerboseStatus", 1, null);
            A(g, X, "ipv4", "Preferir IPv4 sobre IPv6", "Solo si tu conexión tiene IPv6 defectuoso (páginas que tardan en empezar a cargar). No lo desactiva.")
                .M(@"SYSTEM\CurrentControlSet\Services\Tcpip6\Parameters", "DisabledComponents", 32, null).N(Need.Reinicio);
        }
    }

    public class Preset { public string Id, Name, Icon, Desc, Cost; public string[] Extra; public string Only; public bool NoBase;
        public List<Tweak> Items() {
            var l = NoBase ? new List<Tweak>() : Catalog.Recommended(Only);
            if (Extra != null) foreach (var id in Extra) { var t = Catalog.Of(null).FirstOrDefault(x => x.Id == id); if (t != null && !l.Contains(t)) l.Add(t); }
            return l;
        }
        // Qué modo le conviene a este equipo, según su RAM y su gráfica.
        public static string Suggest(double ramGb, string gpu)
        {
            if (ramGb > 0 && ramGb < 8.5) return "modesto"; gpu = gpu ?? "";
            bool own = System.Text.RegularExpressions.Regex.IsMatch(gpu, @"GeForce|\bRTX\b|\bGTX\b|Radeon\s*(\(TM\))?\s*(RX|VII)|Arc\s*(\(TM\))?\s*[AB]\d", System.Text.RegularExpressions.RegexOptions.IgnoreCase) && !System.Text.RegularExpressions.Regex.IsMatch(gpu, @"Vega\s*\d+\s*Graphics", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            return own ? "gamer" : "recomendado";
        }
        public static readonly Preset[] All = {
            new Preset { Id = "recomendado", Name = L.T("Recomendado"), Icon = "sparkles", Desc = L.T("Privacidad, menos ruido y mejoras que no rompen nada."), Cost = L.T("Pierdes el dictado por voz, los Widgets y los resultados web de Inicio.") },
            new Preset { Id = "modesto", Name = L.T("PC modesto"), Icon = "memory-stick", Desc = L.T("Para 8 GB de RAM o menos: lo recomendado, con menos efectos y menos apps de fondo."), Cost = L.T("Pierdes también transparencias, animaciones y avisos de apps de la Store cerradas."), Extra = new[] { "fondo", "transparencias", "animaciones", "grabacion", "edge", "mapas-fondo" } },
            new Preset { Id = "gamer", Name = L.T("Gamer"), Icon = "gamepad-2", Desc = L.T("Lo recomendado, sin grabación de fondo y con la GPU organizando su propio trabajo."), Cost = L.T("Pierdes también los clips de Game Bar."), Extra = new[] { "grabacion", "hags", "ducking" } },
            new Preset { Id = "privacidad", Name = L.T("Máxima privacidad"), Icon = "shield", Desc = L.T("Todo lo que limita telemetría, anuncios, IA y rastreo. No toca apariencia ni rendimiento."), Cost = L.T("Pierdes la ubicación, Encontrar mi dispositivo y la lista de apps más usadas."), Only = "Privacidad", Extra = new[] { "edge", "copilot-vuelve", "ia-servicio", "ia-edge", "ia-chrome", "notepad-ia", "paint-ia", "errores", "ubicacion", "rastreo-apps" } },
            new Preset { Id = "sin-ia", Name = L.T("Sin IA"), Icon = "eye-off", Desc = L.T("Solo apaga la IA: Copilot, Recall, Click to Do, el servicio de IA, y la de Edge, Chrome, el Bloc de notas y Paint."), Cost = L.T("Pierdes la barra lateral de Edge. La app Copilot se desinstala aparte: Apps > Quitar apps de Windows."), NoBase = true, Extra = new[] { "copilot", "copilot-vuelve", "recall", "ia-servicio", "ia-edge", "ia-chrome", "notepad-ia", "paint-ia" } },
            new Preset { Id = "procesos", Name = L.T("Menos procesos"), Icon = "cpu", Desc = L.T("Solo apaga lo que trabaja de fondo sin que lo pidas: telemetría, Widgets, Edge y apps de la Store."), Cost = L.T("Libera algo de RAM. No sube los FPS por sí solo."), NoBase = true, Extra = new[] { "diagtrack", "tareas-ceip", "widgets", "noticias10", "edge", "fondo", "grabacion", "mapas-fondo" } },
        };
    }

    public class AppItem { public string Cat { get; set; } public string Name { get; set; } public string Id { get; set; } }
    public static class AppCatalog
    {
        public static List<AppItem> All = new List<AppItem>();
        static void C(string cat, string list)
        {
            foreach (var s in list.Split(';')) { int i = s.IndexOf('='); All.Add(new AppItem { Cat = L.T(cat), Name = s.Substring(0, i).Trim(), Id = s.Substring(i + 1).Trim() }); }
        }
        static AppCatalog()
        {
            C("Navegadores", "Google Chrome=Google.Chrome;Firefox=Mozilla.Firefox;Brave=Brave.Brave;Vivaldi=Vivaldi.Vivaldi;Zen Browser=Zen-Team.Zen-Browser;LibreWolf=LibreWolf.LibreWolf;Tor Browser=TorProject.TorBrowser");
            C("Comunicación", "WhatsApp=msstore:9NKSQGP7F2NH;Discord=Discord.Discord;Telegram=Telegram.TelegramDesktop;Zoom=Zoom.Zoom;Microsoft Teams=Microsoft.Teams;Slack=SlackTechnologies.Slack;Signal=OpenWhisperSystems.Signal;Thunderbird=Mozilla.Thunderbird");
            C("Estudio y documentos", "Obsidian=Obsidian.Obsidian;Zotero=DigitalScholar.Zotero;LibreOffice=TheDocumentFoundation.LibreOffice;ONLYOFFICE=ONLYOFFICE.DesktopEditors;Adobe Acrobat Reader=Adobe.Acrobat.Reader.64-bit;Sumatra PDF=SumatraPDF.SumatraPDF;PDF24 Creator=geeksoftwareGmbH.PDF24Creator;PDFgear=PDFgear.PDFgear;Joplin=Joplin.Joplin;Xournal++=Xournal++.Xournal++;Claude=Anthropic.Claude");
            C("Desarrollo", "VS Code=Microsoft.VisualStudioCode;Git=Git.Git;GitHub Desktop=GitHub.GitHubDesktop;Python 3.14=Python.Python.3.14;uv (entornos Python)=astral-sh.uv;Node.js LTS=OpenJS.NodeJS.LTS;Notepad++=Notepad++.Notepad++;Docker Desktop=Docker.DockerDesktop;PowerShell 7=Microsoft.PowerShell;Windows Terminal=Microsoft.WindowsTerminal;Claude Code=Anthropic.ClaudeCode;Postman=Postman.Postman");
            C("Multimedia", "VLC=VideoLAN.VLC;OBS Studio=OBSProject.OBSStudio;Audacity=Audacity.Audacity;GIMP=GIMP.GIMP.3;Krita=KDE.Krita;Blender=BlenderFoundation.Blender;HandBrake=HandBrake.HandBrake;ShareX=ShareX.ShareX;Paint.NET=dotPDN.PaintDotNet;ImageGlass=DuongDieuPhap.ImageGlass;EarTrumpet=File-New-Project.EarTrumpet");
            C("Juegos", "Steam=Valve.Steam;Epic Games=EpicGames.EpicGamesLauncher;EA App=ElectronicArts.EADesktop;Ubisoft Connect=Ubisoft.Connect;GOG Galaxy=GOG.Galaxy;Battle.net=Blizzard.BattleNet;Playnite=Playnite.Playnite;Heroic=HeroicGamesLauncher.HeroicGamesLauncher;Prism Launcher=PrismLauncher.PrismLauncher;GeForce NOW=Nvidia.GeForceNow");
            C("Utilidades", "7-Zip=7zip.7zip;NanaZip=M2Team.NanaZip;Everything=voidtools.Everything;PowerToys=Microsoft.PowerToys;WizTree=AntibodySoftware.WizTree;Bulk Crap Uninstaller=Klocman.BulkCrapUninstaller;Bitwarden=Bitwarden.Bitwarden;KeePassXC=KeePassXCTeam.KeePassXC;Google Drive=Google.GoogleDrive;Dropbox=Dropbox.Dropbox;LocalSend=LocalSend.LocalSend;qBittorrent=qBittorrent.qBittorrent;AnyDesk=AnyDesk.AnyDesk;Parsec=Parsec.Parsec;Rufus=Rufus.Rufus;Ventoy=Ventoy.Ventoy;UniGetUI=Devolutions.UniGetUI");
            C("Diagnóstico y hardware", "MSI Afterburner=Guru3D.Afterburner;HWiNFO=REALiX.HWiNFO;CPU-Z=CPUID.CPU-Z;GPU-Z=TechPowerUp.GPU-Z;CrystalDiskInfo=CrystalDewWorld.CrystalDiskInfo;CrystalDiskMark=CrystalDewWorld.CrystalDiskMark;Display Driver Uninstaller=Wagnardsoft.DisplayDriverUninstaller;Autoruns=Microsoft.Sysinternals.Autoruns;Process Explorer=Microsoft.Sysinternals.ProcessExplorer;System Informer=WinsiderSS.SystemInformer;OpenRGB=OpenRGB.OpenRGB");
            C("Componentes", "Visual C++ 2015+ x64=Microsoft.VCRedist.2015+.x64;Visual C++ 2015+ x86=Microsoft.VCRedist.2015+.x86;.NET Desktop 8=Microsoft.DotNet.DesktopRuntime.8;.NET Desktop 9=Microsoft.DotNet.DesktopRuntime.9;.NET Desktop 10=Microsoft.DotNet.DesktopRuntime.10");
        }
    }

    public class Bloat
    {
        public string Name { get; set; } public string Pkg { get; set; } public string Store { get; set; } public string Note { get; set; }
        public bool Suggested { get; set; }
        static Bloat B(string n, string p, string s, bool sug, string note = "") { return new Bloat { Name = L.T(n), Pkg = p, Store = s, Suggested = sug, Note = L.T(note) }; }
        public static readonly Bloat[] All = {
            B("Copilot","Microsoft.Copilot","9NHT9RB2F4HD",true,"El asistente de IA de Microsoft."), B("Centro de opiniones","Microsoft.WindowsFeedbackHub","9NBLGGH4R32N",true,"Para enviar comentarios a Microsoft."),
            B("Obtener ayuda","Microsoft.GetHelp","9PKDZBMV1H3T",true,"Ayuda oficial de Microsoft. Algunos solucionadores de problemas la abren."), B("Noticias (Bing)","Microsoft.BingNews","9WZDNCRFHVFW",true,"Portal de noticias."),
            B("El Tiempo (Bing)","Microsoft.BingWeather","9WZDNCRFJ3Q2",true,"El pronóstico del tiempo."), B("Búsqueda de Bing","Microsoft.BingSearch","9NZBF4GT040C",true,"Agrega Bing a la búsqueda de Windows."),
            B("Solitario","Microsoft.MicrosoftSolitaireCollection","9WZDNCRFHWD2",true,"Juegos de cartas. Trae publicidad."), B("Microsoft 365 (portal)","Microsoft.MicrosoftOfficeHub","9WZDNCRD29V9",true,"Acceso a Office en la web. No borra Word ni Excel."),
            B("Clipchamp","Clipchamp.Clipchamp","9P1J8S7CCWWT",true,"Editor de video simple."), B("Dev Home","Microsoft.Windows.DevHome","9N8MHTPHNGVV",true,"Panel para programadores."),
            B("Power Automate","Microsoft.PowerAutomateDesktop","9NFTCH6J7FHV",true,"Automatiza tareas repetitivas."), B("Películas y TV","Microsoft.ZuneVideo","9WZDNCRFJ3P2",true,"Reproductor de video antiguo."),
            B("Start Experiences","Microsoft.StartExperiencesApp","9PC1H9VN18CM",true,"Noticias para Widgets. Alimenta las noticias de Widgets."),
            B("Outlook nuevo","Microsoft.OutlookForWindows","9NRX63209R7B",false,"Correo y calendario."), B("Microsoft Teams","MSTeams","XP8BT8DW290MPQ",false,"Reuniones y chat."),
            B("To Do","Microsoft.Todos","9NBLGGH5R558",false,"Listas de tareas."), B("Notas rápidas","Microsoft.MicrosoftStickyNotes","9NBLGGH4QGHW",false,"Notas adhesivas en el escritorio. Respalda tus notas antes."),
            B("Enlace móvil","Microsoft.YourPhone","9NMPJ99VJBWV",false,"Conecta tu teléfono: mensajes, fotos y llamadas."), B("Dispositivos móviles","MicrosoftWindows.CrossDevice","9NTXGKQ8P7N0",false,"Complemento de Enlace móvil."),
            B("Asistencia rápida","MicrosoftCorporationII.QuickAssist","9P7BP5VNWKX5",false,"Deja que otra persona te ayude a distancia."), B("Grabadora de sonidos","Microsoft.WindowsSoundRecorder","9WZDNCRFHWKN",false,"Graba con el micrófono."),
            B("Reloj","Microsoft.WindowsAlarms","9WZDNCRFJ3PR",false,"Alarmas, cronómetro y temporizador."), B("Cámara","Microsoft.WindowsCamera","9WZDNCRFJBBG",false,"Usa la webcam."),
            B("Xbox","Microsoft.GamingApp","9MV0B5HZVK9Z",false,"Tienda y juegos de Xbox. Necesaria para Game Pass."), B("Xbox Game Bar","Microsoft.XboxGamingOverlay","9NZKPSTSNW4P",false,"Panel de Win+G: grabar y ver rendimiento. Sin ella, Win+G muestra un aviso."),
        };
    }
}
