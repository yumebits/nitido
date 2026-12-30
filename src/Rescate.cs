// Nítido — repara lo que dejaron otros optimizadores, y bloquea una actualización puntual de Windows.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace Nitido
{
    // Algo que quedó puesto y que Windows no trae así de fábrica. "To" es lo que se deja; null = borrar el valor.
    public class Resto
    {
        public string Type = "reg", Root, Path, Name; public object Now, To; public RegistryValueKind Kind = RegistryValueKind.DWord;
        public string Where { get { return Type == "reg" ? Root + "\\" + Path + "\\" + Name : Name; } }
    }
    public class Bloqueo { public string Id, Title, Text; public bool Pick; public List<Resto> Items = new List<Resto>(); }

    public static class Rescate
    {
        const string WU = @"SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate", PM = @"SOFTWARE\Policies\Microsoft\", PW = PM + @"Windows\", CP = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\", UX = @"SOFTWARE\Microsoft\WindowsUpdate\UX\Settings", DF = PM + "Windows Defender";

        class Rule { public string Id, Title, Text; public bool Pick; public List<Func<IEnumerable<Resto>>> Find = new List<Func<IEnumerable<Resto>>>(); }
        static readonly List<Rule> rules = new List<Rule>();
        static readonly HashSet<string> known = new HashSet<string>(StringComparer.OrdinalIgnoreCase);     // claves que se pueden tocar; Engine.Safe lo consulta
        static readonly Dictionary<string, int> svcs = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        static readonly HashSet<string> tasks = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        static Rule cur;
        static void G(string id, bool pick, string title, string text) { cur = new Rule { Id = id, Pick = pick, Title = title, Text = text }; rules.Add(cur); }

        static bool Is(object v, int n) { return v != null && Convert.ToString(v) == n.ToString(); }
        // Valores puntuales. Si "bad" no se cumple, el valor no estorba y se ignora.
        static void V(string root, string path, Func<object, bool> bad, object to, params string[] names)
        {
            known.Add(root + "\\" + path);
            cur.Find.Add(() => names.Select(n => new Resto { Root = root, Path = path, Name = n, Now = Reg.Get(root, path, n), To = to }).Where(r => r.Now != null && (bad == null || bad(r.Now))));
        }
        // Todos los valores de una carpeta de directivas y de las que cuelgan de ella. De fábrica están vacías o no existen.
        static void K(string root, string path) { known.Add(root + "\\" + path); cur.Find.Add(() => All(root, path, 0)); }
        static IEnumerable<Resto> All(string root, string path, int deep)
        {
            var l = new List<Resto>();
            try
            {
                using (var k = Reg.Open(root, path, false))
                {
                    if (k == null) return l;
                    foreach (var n in k.GetValueNames()) l.Add(new Resto { Root = root, Path = path, Name = n, Now = k.GetValue(n, null, RegistryValueOptions.DoNotExpandEnvironmentNames) });
                    if (deep < 3) foreach (var s in k.GetSubKeyNames()) l.AddRange(All(root, path + "\\" + s, deep + 1));
                }
            }
            catch { }
            return l;
        }
        static void S(string name, int normal) { svcs[name] = normal; cur.Find.Add(() => Svc.Start(name) == 4 ? new[] { new Resto { Type = "svc", Name = name, Now = 4, To = normal } } : new Resto[0]); }
        static void T(string path) { tasks.Add(path); cur.Find.Add(() => SchTask.Enabled(path) == false ? new[] { new Resto { Type = "task", Name = path, Now = false, To = true } } : new Resto[0]); }
        static bool Far(object v) { DateTime d; return DateTime.TryParse(Convert.ToString(v), System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.AdjustToUniversal, out d) && d > DateTime.UtcNow.AddDays(60); }

        static Rescate()
        {
            G("wu", true, "Windows Update está bloqueado", "Sin él no llegan los parches de seguridad. Al quitar esto, Windows vuelve a buscar actualizaciones.");
            V("HKLM", WU + @"\AU", v => Is(v, 1), null, "NoAutoUpdate", "AUOptions", "UseWUServer");
            V("HKLM", WU, null, null, "DisableWindowsUpdateAccess", "DoNotConnectToWindowsUpdateInternetLocations", "WUServer", "WUStatusServer", "UpdateServiceUrlAlternate", "SetDisableUXWUAccess");
            V("HKCU", CP + "WindowsUpdate", v => Is(v, 1), null, "DisableWindowsUpdateAccess");
            V("HKCU", CP + "Explorer", v => Is(v, 1), null, "NoWindowsUpdate");
            V("HKLM", CP + "Explorer", v => Convert.ToString(v).IndexOf("windowsupdate", StringComparison.OrdinalIgnoreCase) >= 0, null, "SettingsPageVisibility");
            foreach (var r in new[] { "wuauserv>3", "UsoSvc>2", "BITS>3", "WaaSMedicSvc>3", "DoSvc>2" }) { var p = r.Split('>'); S(p[0], int.Parse(p[1])); }
            foreach (var t in new[] { @"WindowsUpdate\Scheduled Start", @"UpdateOrchestrator\Schedule Scan", @"InstallService\ScanForUpdates", @"InstallService\ScanForUpdatesAsUser" }) T(@"\Microsoft\Windows\" + t);

            G("pausa", true, "Actualizaciones en pausa por más de 2 meses", "Algún programa puso una fecha muy lejana. Windows solo permite 35 días por vez, y puedes volver a pausar desde Configuración.");
            V("HKLM", UX, Far, null, "PauseUpdatesExpiryTime", "PauseFeatureUpdatesEndTime", "PauseQualityUpdatesEndTime");

            G("version", true, "Windows está fijado en una versión", "Cuando esa versión deje de tener soporte, tu equipo se quedará sin parches.");
            V("HKLM", WU, null, null, "TargetReleaseVersion", "TargetReleaseVersionInfo", "ProductVersion");

            G("defender", true, "La protección de Windows está apagada", "Son directivas que apagan Windows Defender o SmartScreen. Si usas otro antivirus, Windows igual los coordina solo.");
            V("HKLM", DF, v => Is(v, 1), null, "DisableAntiSpyware", "DisableAntiVirus", "DisableRoutinelyTakingAction");
            V("HKLM", DF + @"\Real-Time Protection", v => Is(v, 1), null, "DisableRealtimeMonitoring", "DisableBehaviorMonitoring", "DisableOnAccessProtection", "DisableScanOnRealtimeEnable", "DisableIOAVProtection");
            V("HKLM", PW + "System", v => Is(v, 0), null, "EnableSmartScreen");
            foreach (var s in new[] { "mpssvc", "BFE" }) S(s, 2);

            G("uac", true, "Windows no te pregunta antes de dar permisos de administrador", "Con el Control de cuentas apagado, cualquier programa que abras puede cambiar todo el equipo sin avisar.");
            V("HKLM", CP + "System", v => Is(v, 0), 1, "EnableLUA");

            G("restaurar", true, "Restaurar sistema está apagado", "No se pueden crear ni usar puntos de restauración.");
            V("HKLM", PM + @"Windows NT\SystemRestore", v => Is(v, 1), null, "DisableSR", "DisableConfig"); foreach (var s in new[] { "VSS", "swprv", "SDRSVC" }) S(s, 3);

            G("oculto", true, "Hay partes de Windows ocultas o prohibidas", "Impiden abrir herramientas como el Administrador de tareas, el Panel de control o el Editor del registro.");
            foreach (var h in new[] { "HKCU", "HKLM" })
            {
                V(h, CP + "System", v => !Is(v, 0), null, "DisableTaskMgr", "DisableRegistryTools"); V(h, @"SOFTWARE\Policies\Microsoft\Windows\System", v => !Is(v, 0), null, "DisableCMD");
                V(h, CP + "Explorer", v => !Is(v, 0), null, "NoControlPanel", "NoRun", "NoFolderOptions", "NoViewContextMenu", "NoWinKeys", "NoTrayContextMenu", "NoClose", "HidePowerOptions");
            }
            V("HKLM", CP + "Explorer", v => Convert.ToString(v).Length > 0 && Convert.ToString(v).IndexOf("windowsupdate", StringComparison.OrdinalIgnoreCase) < 0, null, "SettingsPageVisibility");

            G("tienda", true, "La Microsoft Store está bloqueada", "Por eso no se pueden instalar ni actualizar apps como Fotos, Paint o la Calculadora.");
            K("HKLM", PM + "WindowsStore"); foreach (var s in new[] { "InstallService>3", "wlidsvc>3", "LicenseManager>3" }) { var p = s.Split('>'); S(p[0], int.Parse(p[1])); }

            // Lo de aquí para abajo puede estar así a propósito: se muestra, pero no viene marcado.
            foreach (var r in new[] {
                "Spooler>2>No se puede imprimir>El servicio de impresión está desactivado.", "bthserv>3>El Bluetooth está desactivado>Su servicio no puede encenderse. Si no usas Bluetooth, puede quedarse así.",
                "WlanSvc>2>El Wi-Fi está desactivado>Su servicio no puede encenderse. Si usas cable, puede quedarse así.", "Audiosrv>2>El sonido está desactivado>El servicio de audio no puede encenderse.",
                "WpnService>2>Las notificaciones están desactivadas>El servicio que las entrega no puede encenderse.", "WSearch>2>La búsqueda de Windows está desactivada>Buscar en Inicio y en el Explorador funciona lento o no encuentra archivos.",
                "SysMain>2>La carga anticipada de programas está desactivada>En un disco mecánico ayuda a abrir más rápido. En un SSD casi no se nota.", "Themes>2>Los temas de Windows están desactivados>Windows no puede aplicar colores ni fondos.",
                "FrameServer>3>Algunas cámaras no funcionan>El servicio que comparte la cámara entre apps está desactivado.", "WbioSrvc>3>La huella y la cara no funcionan>El servicio de Windows Hello está desactivado.",
                "DPS>2>Los solucionadores de problemas están desactivados>Windows no puede diagnosticar fallas por su cuenta.", "lfsvc>3>El servicio de ubicación está desactivado>Mapas y el clima no pueden ubicarte. Puede ser a propósito." })
            { var p = r.Split('>'); G("svc-" + p[0], false, p[2], p[3]); S(p[0], int.Parse(p[1])); }

            G("aplaza", false, "Actualizaciones aplazadas o con restricciones", "Parches que llegan más tarde, drivers excluidos o reinicios limitados. Muchas personas lo dejan así a propósito.");
            V("HKLM", WU, null, null, "DeferQualityUpdates", "DeferQualityUpdatesPeriodInDays", "DeferFeatureUpdates", "DeferFeatureUpdatesPeriodInDays", "BranchReadinessLevel", "ExcludeWUDriversInQualityUpdate", "SetDisablePauseUXAccess", "PauseFeatureUpdatesStartTime", "PauseQualityUpdatesStartTime");
            V("HKLM", WU + @"\AU", null, null, "NoAutoRebootWithLoggedOnUsers", "AUPowerManagement"); V("HKLM", WU + @"\AU", v => !Is(v, 1), null, "AUOptions", "NoAutoUpdate");
            K("HKLM", PW + "DriverSearching"); K("HKLM", PW + "Device Metadata"); K("HKLM", PW + "DeliveryOptimization");

            G("privacidad", false, "Directivas de privacidad", "Telemetría, ubicación, permisos de apps y sugerencias. Suelen estar puestas a propósito: quítalas solo si alguna opción de Configuración te aparece bloqueada y la necesitas.");
            foreach (var k in new[] { "DataCollection", "AppPrivacy", "LocationAndSensors", "CloudContent", "AppCompat", "OneDrive" }) K("HKLM", PW + k); K("HKCU", PW + "CloudContent"); K("HKLM", PM + "FindMyDevice"); K("HKLM", CP + "DataCollection"); K("HKLM", CP + "AppPrivacy");
            V("HKLM", PW + "System", null, null, "EnableActivityFeed", "PublishUserActivities", "UploadUserActivities", "AllowClipboardHistory", "AllowCrossDeviceClipboard", "EnableCdp"); V("HKLM", DF + @"\Spynet", null, null, "SpynetReporting", "SubmitSamplesConsent");

            G("ia", false, "Directivas contra la IA de Windows", "Copilot, Recall y Click to Do. Suelen estar puestas a propósito.");
            foreach (var h in new[] { "HKLM", "HKCU" }) { K(h, PW + "WindowsAI"); K(h, PW + "WindowsCopilot"); } K("HKLM", CP + "Paint"); K("HKLM", @"SOFTWARE\Policies\WindowsNotepad");

            G("interfaz", false, "Directivas de Inicio, la búsqueda y la barra de juegos", "Resultados web, Widgets, grabación de juegos y pantalla de bloqueo.");
            foreach (var k in new[] { "Explorer", "Windows Search", "GameDVR", "Personalization", "Windows Chat", "EdgeUI" }) { K("HKLM", PW + k); K("HKCU", PW + k); } K("HKLM", PM + "Dsh"); K("HKLM", PM + "Windows\\Windows Feeds");

            foreach (var b in new[] { "Edge>" + PM + "Edge", "Chrome>" + @"SOFTWARE\Policies\Google\Chrome", "Brave>" + @"SOFTWARE\Policies\BraveSoftware\Brave", "Firefox>" + @"SOFTWARE\Policies\Mozilla\Firefox" })
            { var p = b.Split('>'); G("nav-" + p[0].ToLowerInvariant(), false, p[0], null); K("HKLM", p[1]); K("HKCU", p[1]); }
        }

        // Un equipo de una empresa o universidad tiene bloqueos que no le tocan a Nítido.
        public static string Owner()
        {
            try
            {
                using (var k = Reg.Open("HKLM", @"SYSTEM\CurrentControlSet\Control\CloudDomainJoin\JoinInfo", false)) if (k != null && k.SubKeyCount > 0) return "Entra ID";
                if (Convert.ToString(Reg.Get("HKLM", @"SYSTEM\CurrentControlSet\Services\Tcpip\Parameters", "Domain")).Length > 0 && Reg.KeyExists("HKLM", @"SOFTWARE\Microsoft\Windows\CurrentVersion\Group Policy\DataStore\Machine\0") && Convert.ToString(Reg.Get("HKLM", @"SOFTWARE\Microsoft\Windows\CurrentVersion\Group Policy\History", "MachineDomain")).Length > 0) return Convert.ToString(Reg.Get("HKLM", @"SOFTWARE\Microsoft\Windows\CurrentVersion\Group Policy\History", "MachineDomain"));
                using (var k = Reg.Open("HKLM", @"SOFTWARE\Microsoft\Enrollments", false)) if (k != null) foreach (var n in k.GetSubKeyNames()) using (var e = k.OpenSubKey(n)) if (e != null && Convert.ToString(e.GetValue("ProviderID")).Length > 0 && Convert.ToString(e.GetValue("UPN")).Length > 0) return Convert.ToString(e.GetValue("ProviderID"));
            }
            catch { }
            return null;
        }
        // El Editor de directivas guarda su propia copia; lo que esté ahí, Windows lo vuelve a poner.
        public static bool HasLocalPolicy()
        {
            string d = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "GroupPolicy");
            try { return new[] { "Machine", "User" }.Any(x => { var f = new FileInfo(Path.Combine(d, x, "Registry.pol")); return f.Exists && f.Length > 8; }); } catch { return false; }
        }

        public static List<Bloqueo> Scan()
        {
            // Lo que activó Nítido se apaga desde su propio interruptor, así que aquí no aparece.
            var mine = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var t in Catalog.All) if (Engine.Active(t.Id) != null) { foreach (var r in t.Regs) mine.Add("reg|" + r.Root + "\\" + r.Path + "\\" + r.Name); foreach (var s in t.Svcs) mine.Add("svc|" + s.Name); foreach (var k in t.Tasks) mine.Add("task|" + k); }
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase); var l = new List<Bloqueo>();
            foreach (var r in rules)
            {
                var b = new Bloqueo { Id = r.Id, Pick = r.Pick, Title = L.T(r.Title), Text = r.Text == null ? null : L.T(r.Text) };
                foreach (var f in r.Find) foreach (var x in f()) { string k = x.Type + "|" + x.Where; if (!mine.Contains(k) && seen.Add(k)) b.Items.Add(x); }
                if (b.Items.All(x => x.Type == "task") && b.Items.Count < 3) continue;      // una o dos tareas apagadas no prueban nada
                if (r.Id.StartsWith("nav-"))
                {
                    b.Title = string.Format(L.T("{0} dice que lo administra una organización"), r.Title); bool forced = b.Items.Any(x => x.Path.EndsWith("ExtensionInstallForcelist", StringComparison.OrdinalIgnoreCase));
                    b.Text = forced ? L.T("Incluye extensiones instaladas a la fuerza, que tú no puedes quitar desde el navegador. Es típico de programas no deseados.") : L.T("Otro programa cambió opciones del navegador con directivas. Suelen ser de privacidad."); b.Pick = forced;
                }
                l.Add(b);
            }
            return l;
        }
        // Lo que Engine acepta deshacer de aquí: solo estas claves, servicios y tareas, y además con sello.
        public static bool Knows(Change c)
        {
            if (c.Type == "svc") return svcs.ContainsKey(c.Name) && c.Start >= 2 && c.Start <= 4;
            if (c.Type == "task") return tasks.Contains(c.Name);
            if (c.Type != "reg" || c.DropKey != null || c.Path == null) return false; string p = c.Root + "\\" + c.Path;
            return known.Contains(p) || known.Any(k => p.StartsWith(k + "\\", StringComparison.OrdinalIgnoreCase));
        }

        // Quita un bloqueo completo. Antes guarda cada valor; si algo falla, repone lo que alcanzó a quitar.
        public static void Clear(Bloqueo b)
        {
            var e = new Entry { Id = "rescate:" + b.Id, Title = L.T("Reparado: ") + b.Title, When = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"), Changes = new List<Change>() };
            foreach (var x in b.Items) e.Changes.Add(x.Type == "svc" ? new Change { Type = "svc", Name = x.Name, Start = Svc.Start(x.Name) } : x.Type == "task" ? new Change { Type = "task", Name = x.Name, Enabled = false } : new Change { Type = "reg", Root = x.Root, Path = x.Path, Name = x.Name, Before = Reg.Capture(x.Root, x.Path, x.Name) });
            Engine.Record(e); Seal.Put(e); var bad = new List<string>(); int done = 0;
            foreach (var x in b.Items)
            {
                try
                {
                    if (x.Type == "task") SchTask.Set(x.Name, true);
                    else if (x.Type == "svc") { if (x.Name == "WaaSMedicSvc") Reg.Set("HKLM", @"SYSTEM\CurrentControlSet\Services\" + x.Name, "Start", x.To, RegistryValueKind.DWord); else Svc.SetStart(x.Name, (int)x.To); }
                    else if (x.To == null) { Reg.Delete(x.Root, x.Path, x.Name); Reg.PruneEmpty(x.Root, x.Path, Stop(x.Path)); }
                    else Reg.Set(x.Root, x.Path, x.Name, x.To, x.Kind);
                    if (Still(x)) bad.Add(x.Name); else done++;
                }
                catch (Exception ex) { bad.Add(x.Name + " (" + ex.Message.Trim() + ")"); }
            }
            Log.Write("Rescate " + b.Id + ": " + done + " de " + b.Items.Count + (bad.Count > 0 ? "; quedaron: " + string.Join(", ", bad.ToArray()) : ""));
            if (done == 0) Engine.MarkUndone(e);      // no cambió nada: no hay qué deshacer
            if (bad.Count > 0) throw new InvalidOperationException(string.Format(L.T("Windows no permitió cambiar: {0}"), string.Join(", ", bad.ToArray())));
        }
        // Hasta dónde se borran carpetas que quedaron vacías: nunca más arriba de las carpetas de directivas.
        static string Stop(string path) { foreach (var s in new[] { PW, PM, CP, @"SOFTWARE\Policies\" }) if (path.StartsWith(s, StringComparison.OrdinalIgnoreCase)) return s.TrimEnd('\\'); return path; }
        static bool Still(Resto x)
        {
            if (x.Type == "svc") return Svc.Start(x.Name) == 4; if (x.Type == "task") return SchTask.Enabled(x.Name) == false;
            object v = Reg.Get(x.Root, x.Path, x.Name); return x.To == null ? v != null : Convert.ToString(v) != Convert.ToString(x.To);
        }
    }

    // ---------------------------------------------------------------- bloquear una actualización puntual
    public class Parche { public string Id, Kb, Title; public bool Hidden, Must, Driver, Security; public long Size; }

    public static class Parches
    {
        static readonly Regex guid = new Regex(@"^[0-9a-fA-F]{8}(-[0-9a-fA-F]{4}){3}-[0-9a-fA-F]{12}$");
        const string FIND = "$ErrorActionPreference='Stop';$n=(New-Object -ComObject Microsoft.Update.Session).CreateUpdateSearcher();";
        // Le pregunta al mismo Windows Update qué tiene pendiente. No descarga ni instala nada.
        public static List<Parche> List()
        {
            if (Svc.Start("wuauserv") == 4 || Reg.Get("HKLM", @"SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate", "DisableWindowsUpdateAccess") != null) throw new InvalidOperationException(L.T("Windows Update está apagado en este equipo, así que no hay ninguna actualización que bloquear. Si lo apagó otro programa, puedes reactivarlo desde ese programa o en Reparar."));
            var raw = new StringBuilder();
            int c = Run.Ps("try{" + FIND + "foreach($h in 0,1){foreach($u in $n.Search(\"IsInstalled=0 and IsHidden=$h\").Updates){$k='';foreach($x in $u.KBArticleIDs){$k='KB'+$x;break};$s=0;foreach($x in $u.Categories){if($x.CategoryID -eq '0fa1201d-4330-4fa8-8ae9-b877473b6441'){$s=1}};" +
                "\"P`t$h`t$($u.Identity.UpdateID)`t$k`t$([int64]$u.MaxDownloadSize)`t$([int][bool]$u.IsMandatory)`t$([int]$u.Type)`t$s`t$($u.Title)\"}}}catch{\"E`t$($_.Exception.Message)\";exit 1}", s => { lock (raw) raw.AppendLine(s); });
            string text = raw.ToString(); if (c != 0) { var m = Regex.Match(text, @"^E\t(.+?)\r?$", RegexOptions.Multiline); throw new InvalidOperationException(L.T("Windows Update no respondió. ") + (m.Success ? m.Groups[1].Value.Trim() : text.Trim())); }
            return Parse(text);
        }
        public static List<Parche> Parse(string text)
        {
            var l = new List<Parche>();
            foreach (var row in text.Split('\n'))
            {
                var p = row.TrimEnd('\r').Split(new[] { '\t' }, 9); long size; if (p.Length < 9 || p[0] != "P" || !guid.IsMatch(p[2])) continue; long.TryParse(p[4], out size);
                l.Add(new Parche { Hidden = p[1] == "1", Id = p[2], Kb = p[3], Size = size, Must = p[5] == "1", Driver = p[6] == "2", Security = p[7] == "1", Title = p[8].Trim() });
            }
            return l;
        }
        // Devuelve falso si esa actualización ya no se ofrece (la reemplazó otra): entonces no hay nada que cambiar.
        public static bool Set(string id, bool hide)
        {
            if (!guid.IsMatch(id ?? "")) throw new ArgumentException("id"); var raw = new StringBuilder();
            int c = Run.Ps("try{" + FIND + "$r=2;foreach($h in 0,1){foreach($u in $n.Search(\"UpdateID='" + id + "' and IsHidden=$h\").Updates){if($u.IsInstalled){continue};$u.IsHidden=$" + (hide ? "true" : "false") + ";if($u.IsHidden -eq $" + (hide ? "true" : "false") + "){$r=0}else{$r=1}}};exit $r}catch{\"E`t$($_.Exception.Message)\";exit 1}", s => { lock (raw) raw.AppendLine(s); });
            if (c == 1) { var m = Regex.Match(raw.ToString(), @"^E\t(.+?)\r?$", RegexOptions.Multiline); throw new InvalidOperationException(m.Success ? m.Groups[1].Value.Trim() : L.T("Windows no aceptó el cambio, así que quedó como estaba.")); }
            return c == 0;
        }
        public static void Change(Parche p, bool hide)
        {
            var e = new Entry { Id = (hide ? "parche:" : "parche-off:") + p.Id, Title = (hide ? L.T("Actualización bloqueada: ") : L.T("Actualización desbloqueada: ")) + (p.Kb.Length > 0 ? p.Kb : p.Title), When = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"), Changes = new List<Change> { new Change { Type = "wu", Name = p.Id, Enabled = p.Hidden } } };
            if (!Set(p.Id, hide)) throw new InvalidOperationException(L.T("Windows ya no ofrece esa actualización.")); Engine.Record(e); Log.Write(e.Title);
        }
        public static void Back(Change c) { Set(c.Name, c.Enabled); }
        public static bool Knows(Change c) { return c.Type == "wu" && guid.IsMatch(c.Name ?? ""); }
    }
}
