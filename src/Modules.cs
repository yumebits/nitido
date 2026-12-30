// Nítido — módulos: rendimiento en vivo, limpieza, arranque, programas instalados y red.
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace Nitido
{
    // ---------------------------------------------------------------- rendimiento
    public class Sample { public double Cpu, Ram, Gpu = -1, Disk = -1; public double Down, Up; public long RamUsed, RamTotal; }
    public class ProcRow { public int Pid { get; set; } public string Name { get; set; } public double Cpu; public long Mem; public int Count { get; set; }
        public string CpuText { get { return Cpu < 0.05 ? "—" : Cpu.ToString("0.0") + " %"; } } public string CountText { get { return Count > 1 ? "  ×" + Count : ""; } } public string MemText { get { return Sys.Size(Mem); } }
        public double CpuBar { get { return Math.Min(100, Cpu); } } public bool Critical { get; set; } public List<int> Pids = new List<int>(); }

    public class Perf
    {
        [StructLayout(LayoutKind.Sequential)] struct FT { public uint L, H; public ulong V { get { return ((ulong)H << 32) | L; } } }
        [DllImport("kernel32.dll")] static extern bool GetSystemTimes(out FT idle, out FT kernel, out FT user);
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        class MEM { public uint Len = 64; public uint Load; public ulong TotalPhys, AvailPhys, TotalPage, AvailPage, TotalV, AvailV, AvailExt; }
        [DllImport("kernel32.dll")] static extern bool GlobalMemoryStatusEx([In, Out] MEM m);
        [DllImport("pdh.dll", CharSet = CharSet.Unicode)] static extern uint PdhOpenQuery(string src, IntPtr user, out IntPtr q);
        [DllImport("pdh.dll", CharSet = CharSet.Unicode)] static extern uint PdhAddEnglishCounterW(IntPtr q, string path, IntPtr user, out IntPtr c);
        [DllImport("pdh.dll")] static extern uint PdhCollectQueryData(IntPtr q);
        [DllImport("pdh.dll", CharSet = CharSet.Unicode)] static extern uint PdhGetFormattedCounterArrayW(IntPtr c, uint fmt, ref uint size, out uint count, IntPtr buf);
        [DllImport("psapi.dll")] static extern bool EmptyWorkingSet(IntPtr h);

        ulong pi, pk, pu; long rx, tx; DateTime last = DateTime.MinValue;
        IntPtr query, cDisk, cGpu; bool pdh;
        readonly Dictionary<int, double> cpuPrev = new Dictionary<int, double>(); DateTime procLast = DateTime.MinValue;

        public Perf()
        {
            try
            {
                pdh = PdhOpenQuery(null, IntPtr.Zero, out query) == 0;
                if (pdh)
                {
                    if (PdhAddEnglishCounterW(query, @"\PhysicalDisk(_Total)\% Idle Time", IntPtr.Zero, out cDisk) != 0) cDisk = IntPtr.Zero;
                    if (PdhAddEnglishCounterW(query, @"\GPU Engine(*)\Utilization Percentage", IntPtr.Zero, out cGpu) != 0) cGpu = IntPtr.Zero;
                    PdhCollectQueryData(query);
                }
            }
            catch { pdh = false; }
        }

        Dictionary<string, double> ReadArray(IntPtr c)
        {
            var r = new Dictionary<string, double>();
            if (c == IntPtr.Zero) return null;
            uint size = 0, n;
            const uint FMT = 0x200;  // PDH_FMT_DOUBLE
            uint st = PdhGetFormattedCounterArrayW(c, FMT, ref size, out n, IntPtr.Zero);
            if (st != 0x800007D2 || size == 0) return null;      // PDH_MORE_DATA
            IntPtr buf = Marshal.AllocHGlobal((int)size);
            try
            {
                if (PdhGetFormattedCounterArrayW(c, FMT, ref size, out n, buf) != 0) return null;
                int item = IntPtr.Size == 8 ? 24 : 24, valOff = IntPtr.Size == 8 ? 16 : 16, stOff = 8;
                for (int i = 0; i < n; i++)
                {
                    IntPtr p = new IntPtr(buf.ToInt64() + i * item);
                    if (Marshal.ReadInt32(p, stOff) != 0 && Marshal.ReadInt32(p, stOff) != 1) continue;
                    string name = Marshal.PtrToStringUni(Marshal.ReadIntPtr(p));
                    double v = BitConverter.Int64BitsToDouble(Marshal.ReadInt64(p, valOff));
                    double o; r.TryGetValue(name, out o); r[name] = o + v;
                }
            }
            finally { Marshal.FreeHGlobal(buf); }
            return r;
        }

        readonly object gate = new object();
        public Sample Read() { lock (gate) return ReadCore(); }
        Sample ReadCore()
        {
            var s = new Sample();
            FT i, k, u;
            if (GetSystemTimes(out i, out k, out u))
            {
                double tot = (k.V - pk) + (u.V - pu);
                if (pk != 0 && tot > 0) s.Cpu = Math.Max(0, Math.Min(100, 100.0 * (tot - (i.V - pi)) / tot));
                pi = i.V; pk = k.V; pu = u.V;
            }
            var m = new MEM();
            if (GlobalMemoryStatusEx(m) && m.TotalPhys > 0) { s.RamTotal = (long)m.TotalPhys; s.RamUsed = (long)(m.TotalPhys - m.AvailPhys); s.Ram = 100.0 * s.RamUsed / s.RamTotal; }
            try
            {
                long r = 0, t = 0;
                foreach (var n in NetworkInterface.GetAllNetworkInterfaces())
                {
                    if (n.OperationalStatus != OperationalStatus.Up || n.NetworkInterfaceType == NetworkInterfaceType.Loopback || n.NetworkInterfaceType == NetworkInterfaceType.Tunnel) continue;
                    if (n.GetIPProperties().GatewayAddresses.Count == 0) continue;
                    var st = n.GetIPStatistics(); r += st.BytesReceived; t += st.BytesSent;
                }
                double dt = (DateTime.UtcNow - last).TotalSeconds;
                if (last != DateTime.MinValue && dt > 0) { s.Down = Math.Max(0, (r - rx) / dt); s.Up = Math.Max(0, (t - tx) / dt); }
                rx = r; tx = t; last = DateTime.UtcNow;
            }
            catch { }
            if (pdh)
            {
                try
                {
                    if (PdhCollectQueryData(query) == 0)
                    {
                        var d = ReadArray(cDisk);
                        if (d != null && d.Count > 0) s.Disk = Math.Max(0, Math.Min(100, 100 - d.Values.First()));
                        var g = ReadArray(cGpu);
                        // Igual que el Administrador de tareas: la carga de la GPU es la de su motor más ocupado.
                        if (g != null && g.Count > 0) s.Gpu = Math.Min(100, g.GroupBy(x => Regex.Replace(x.Key, @"^pid_\d+_", "")).Max(x => x.Sum(y => y.Value)));
                    }
                }
                catch { pdh = false; }
            }
            return s;
        }

        static readonly HashSet<string> critical = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        { "System", "Idle", "Registry", "smss", "csrss", "wininit", "winlogon", "services", "lsass", "svchost", "dwm", "fontdrvhost", "Memory Compression", "Secure System", "LsaIso", "MsMpEng", "explorer", "Nitido", "sihost", "ctfmon" };

        public List<ProcRow> Processes(bool byMem) { lock (gate) return ProcessesCore(byMem); }
        List<ProcRow> ProcessesCore(bool byMem)
        {
            var now = DateTime.UtcNow; double dt = (now - procLast).TotalSeconds; bool first = procLast == DateTime.MinValue; procLast = now;
            var map = new Dictionary<string, ProcRow>(StringComparer.OrdinalIgnoreCase); var seen = new HashSet<int>();
            foreach (var p in Process.GetProcesses())
            {
                using (p)
                {
                    try
                    {
                        if (p.Id == 0) continue;
                        string name = p.ProcessName; long mem = p.WorkingSet64; double cpu = 0;
                        try { double t = p.TotalProcessorTime.TotalSeconds; double o; if (!first && dt > 0 && cpuPrev.TryGetValue(p.Id, out o)) cpu = Math.Max(0, 100.0 * (t - o) / dt / Environment.ProcessorCount); cpuPrev[p.Id] = t; } catch { }
                        seen.Add(p.Id);
                        ProcRow r; if (!map.TryGetValue(name, out r)) { r = new ProcRow { Name = name, Pid = p.Id, Critical = critical.Contains(name) }; map[name] = r; }
                        r.Cpu += cpu; r.Mem += mem; r.Count++; r.Pids.Add(p.Id);
                    }
                    catch { }
                }
            }
            foreach (var id in cpuPrev.Keys.Where(x => !seen.Contains(x)).ToList()) cpuPrev.Remove(id);
            var q = byMem ? map.Values.OrderByDescending(x => x.Mem) : map.Values.OrderByDescending(x => Math.Round(x.Cpu, 1)).ThenByDescending(x => x.Mem);
            return q.Take(80).ToList();
        }

        public static long TrimMemory()
        {
            var a = new MEM(); GlobalMemoryStatusEx(a);
            foreach (var p in Process.GetProcesses()) using (p) { try { if (p.Id > 4) EmptyWorkingSet(p.Handle); } catch { } }
            System.Threading.Thread.Sleep(400);
            var b = new MEM(); GlobalMemoryStatusEx(b);
            return Math.Max(0, (long)b.AvailPhys - (long)a.AvailPhys);
        }
    }

    // ---------------------------------------------------------------- limpieza
    public class CleanItem
    {
        public string Id, Name, Desc; public bool Default; public int MinAgeHours; public Func<IEnumerable<string>> Dirs; public string Pattern = "*";
        public long Size; public int Files; public bool Recurse = true;
    }
    public static class Cleaner
    {
        static string Local { get { return Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData); } }
        static string Roaming { get { return Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData); } }
        static string Win { get { return Environment.GetFolderPath(Environment.SpecialFolder.Windows); } }
        static string ProgData { get { return Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData); } }

        static IEnumerable<string> Chromium()
        {
            foreach (var root in new[] { @"Google\Chrome\User Data", @"Microsoft\Edge\User Data", @"BraveSoftware\Brave-Browser\User Data", @"Vivaldi\User Data" })
            {
                string r = Path.Combine(Local, root); if (!Directory.Exists(r)) continue;
                foreach (var prof in SafeDirs(r)) foreach (var c in new[] { @"Cache\Cache_Data", "Code Cache", "GPUCache" }) yield return Path.Combine(prof, c);
            }
            string ff = Path.Combine(Local, @"Mozilla\Firefox\Profiles");
            if (Directory.Exists(ff)) foreach (var p in SafeDirs(ff)) yield return Path.Combine(p, "cache2");
        }
        static string[] SafeDirs(string d) { try { return Directory.GetDirectories(d); } catch { return new string[0]; } }

        public static List<CleanItem> Items()
        {
            return new List<CleanItem> {
                new CleanItem { Id="temp", Name=L.T("Temporales de tus programas"), Desc=L.T("Solo lo que lleva más de un día sin tocarse."), Default=true, MinAgeHours=24, Dirs=()=>new[]{ Path.Combine(Local,"Temp") } },
                new CleanItem { Id="wtemp", Name=L.T("Temporales de Windows"), Desc=L.T("Restos de instaladores y actualizaciones, de más de un día."), Default=true, MinAgeHours=24, Dirs=()=>new[]{ Path.Combine(Win,"Temp") } },
                new CleanItem { Id="wer", Name=L.T("Informes de errores y volcados"), Desc=L.T("Reportes de fallas que ya no sirven."), Default=true, MinAgeHours=24*7, Dirs=()=>new[]{ Path.Combine(Local,"CrashDumps"), Path.Combine(Local,@"Microsoft\Windows\WER"), Path.Combine(ProgData,@"Microsoft\Windows\WER\ReportArchive"), Path.Combine(ProgData,@"Microsoft\Windows\WER\ReportQueue") } },
                new CleanItem { Id="logs", Name=L.T("Registros antiguos de Windows"), Desc=L.T("Archivos de registro de más de 30 días."), Default=true, MinAgeHours=24*30, Dirs=()=>new[]{ Path.Combine(Win,@"Logs\CBS"), Path.Combine(Win,@"Logs\DISM"), Path.Combine(Win,"Panther") } },
                new CleanItem { Id="thumbs", Name=L.T("Miniaturas"), Desc=L.T("Windows las vuelve a crear al abrir cada carpeta."), MinAgeHours=0, Recurse=false, Pattern="thumbcache_*.db", Dirs=()=>new[]{ Path.Combine(Local,@"Microsoft\Windows\Explorer") } },
                new CleanItem { Id="browsers", Name=L.T("Caché de navegadores"), Desc=L.T("No borra contraseñas, historial ni sesiones. Cierra el navegador antes; la primera visita a cada sitio será más lenta."), Dirs=Chromium },
                new CleanItem { Id="shaders", Name=L.T("Caché de sombreadores"), Desc=L.T("Útil si un juego se ve corrupto tras cambiar de driver. Los juegos darán tirones mientras se regenera."), Dirs=()=>new[]{ Path.Combine(Local,"D3DSCache"), Path.Combine(Local,@"NVIDIA\DXCache"), Path.Combine(Local,@"NVIDIA\GLCache"), Path.Combine(Local,@"AMD\DxCache"), Path.Combine(Local,@"AMD\DxcCache") } },
                new CleanItem { Id="wu", Name=L.T("Descargas de Windows Update"), Desc=L.T("Instaladores ya usados. Si hay una actualización pendiente, se vuelve a descargar."), Dirs=()=>new[]{ Path.Combine(Win,@"SoftwareDistribution\Download") } },
                new CleanItem { Id="bin", Name=L.T("Papelera de reciclaje"), Desc=L.T("Revísala antes: esto no tiene vuelta atrás.") },
            };
        }

        // Recorre sin seguir enlaces ni uniones: nunca sale de la carpeta indicada.
        static IEnumerable<FileInfo> Walk(string dir, string pattern, bool recurse)
        {
            var stack = new Stack<DirectoryInfo>();
            var root = new DirectoryInfo(dir);
            if (!root.Exists || (root.Attributes & FileAttributes.ReparsePoint) != 0) yield break;
            stack.Push(root);
            while (stack.Count > 0)
            {
                var d = stack.Pop(); FileInfo[] fs = null; DirectoryInfo[] ds = null;
                try { fs = d.GetFiles(pattern); if (recurse) ds = d.GetDirectories(); } catch { }
                if (fs != null) foreach (var f in fs) if ((f.Attributes & FileAttributes.ReparsePoint) == 0) yield return f;
                if (ds != null) foreach (var x in ds) if ((x.Attributes & FileAttributes.ReparsePoint) == 0) stack.Push(x);
            }
        }
        static bool Old(FileInfo f, int hours)
        {
            if (hours == 0) return true;
            var t = DateTime.UtcNow.AddHours(-hours);
            try { return f.LastWriteTimeUtc < t && f.CreationTimeUtc < t; } catch { return false; }
        }
        public static void Scan(CleanItem c)
        {
            c.Size = 0; c.Files = 0;
            if (c.Id == "bin") { long n; c.Size = BinSize(out n); c.Files = (int)Math.Min(int.MaxValue, n); return; }
            foreach (var d in c.Dirs()) foreach (var f in Walk(d, c.Pattern, c.Recurse)) if (Old(f, c.MinAgeHours)) { try { c.Size += f.Length; c.Files++; } catch { } }
        }
        public static long Clean(CleanItem c, out int skipped)
        {
            long freed = 0; skipped = 0;
            if (c.Id == "bin") { long n; freed = BinSize(out n); if (n > 0) SHEmptyRecycleBin(IntPtr.Zero, null, 7); return freed; }
            if (c.Id == "wu") { Run.Exec("net.exe", "stop wuauserv", null); Run.Exec("net.exe", "stop bits", null); }
            try
            {
                foreach (var d in c.Dirs())
                {
                    foreach (var f in Walk(d, c.Pattern, c.Recurse).ToList())
                    {
                        if (!Old(f, c.MinAgeHours)) continue;
                        try { long l = f.Length; if (f.IsReadOnly) f.IsReadOnly = false; f.Delete(); freed += l; } catch { skipped++; }
                    }
                    if (c.Recurse) Prune(d, c.MinAgeHours, true);
                }
            }
            finally { if (c.Id == "wu") { Run.Exec("net.exe", "start bits", null); Run.Exec("net.exe", "start wuauserv", null); } }
            Log.Write("Limpieza " + c.Id + ": " + Sys.Size(freed) + ", omitidos " + skipped);
            return freed;
        }
        static void Prune(string dir, int hours, bool top)
        {
            try
            {
                var di = new DirectoryInfo(dir);
                if (!di.Exists || (di.Attributes & FileAttributes.ReparsePoint) != 0) return;
                foreach (var s in di.GetDirectories()) if ((s.Attributes & FileAttributes.ReparsePoint) == 0) Prune(s.FullName, hours, false);
                if (!top && (hours == 0 || di.CreationTimeUtc < DateTime.UtcNow.AddHours(-hours)) && di.GetFileSystemInfos().Length == 0) di.Delete(false);
            }
            catch { }
        }
        [StructLayout(LayoutKind.Sequential)] struct RBI { public int cb; public long size, num; }
        [StructLayout(LayoutKind.Sequential, Pack = 1)] struct RBI32 { public int cb; public long size, num; }
        [DllImport("shell32.dll", CharSet = CharSet.Unicode, EntryPoint = "SHQueryRecycleBinW")] static extern int Q64(string root, ref RBI i);
        [DllImport("shell32.dll", CharSet = CharSet.Unicode, EntryPoint = "SHQueryRecycleBinW")] static extern int Q32(string root, ref RBI32 i);
        [DllImport("shell32.dll", CharSet = CharSet.Unicode, EntryPoint = "SHEmptyRecycleBinW")] static extern int SHEmptyRecycleBin(IntPtr h, string root, uint flags);
        static long BinSize(out long n)
        {
            n = 0;
            try
            {
                if (IntPtr.Size == 8) { var i = new RBI(); i.cb = Marshal.SizeOf(typeof(RBI)); if (Q64(null, ref i) == 0) { n = i.num; return i.size; } }
                else { var i = new RBI32(); i.cb = Marshal.SizeOf(typeof(RBI32)); if (Q32(null, ref i) == 0) { n = i.num; return i.size; } }
            }
            catch { }
            return 0;
        }

        public class Big { public string Name { get; set; } public string Folder { get; set; } public string Full { get; set; } public string SizeText { get; set; } public string Date { get; set; } public string What { get; set; } public string Verdict { get; set; } }
        public static List<Big> Biggest(int count)
        {
            var top = new List<FileInfo>(); long min = 50L * 1024 * 1024;
            string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            foreach (var f in Walk(home, "*", true))
            {
                long l; try { l = f.Length; } catch { continue; }
                if (l < min) continue;
                top.Add(f);
                if (top.Count > count * 4) { top = top.OrderByDescending(x => x.Length).Take(count).ToList(); min = top[top.Count - 1].Length; }
            }
            return top.OrderByDescending(x => x.Length).Take(count).Select(f => { int v; string w = Fichas.File(f.FullName, out v); return new Big { Name = f.Name, Full = f.FullName, Folder = f.DirectoryName.Replace(home, "~"), SizeText = Sys.Size(f.Length), Date = f.LastWriteTime.ToString("dd-MM-yyyy"), What = w, Verdict = v == Fichas.Si ? L.T("Puedes borrarlo") : v == Fichas.Programa ? L.T("No a mano") : L.T("Tú decides") }; }).ToList();
        }
        // Pregunta a DISM cuánto ocupan los respaldos viejos de Windows. /English fija el idioma para poder leer la respuesta.
        public class Store { public long Backups = -1, Cache; public bool? Advised; public long Total { get { return Math.Max(0, Backups) + Cache; } } }
        public static Store ParseStore(string text)
        {
            var s = new Store(); var m = Regex.Match(text, @"Backups and Disabled Features\s*:\s*([\d.,]+)\s*(\w+)"); if (m.Success) s.Backups = Bytes(m);
            m = Regex.Match(text, @"Cache and Temporary Data\s*:\s*([\d.,]+)\s*(\w+)"); if (m.Success) s.Cache = Bytes(m);
            m = Regex.Match(text, @"Cleanup Recommended\s*:\s*(Yes|No)"); if (m.Success) s.Advised = m.Groups[1].Value == "Yes";
            return s;
        }
        static long Bytes(Match m)
        {
            double d; if (!double.TryParse(m.Groups[1].Value.Replace(',', '.'), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out d)) return 0;
            string u = m.Groups[2].Value.ToUpperInvariant(); return (long)(d * (u == "GB" ? 1073741824.0 : u == "MB" ? 1048576.0 : u == "KB" ? 1024.0 : 1.0));
        }
        public static long FreeSpace() { return new DriveInfo(Path.GetPathRoot(Win)).AvailableFreeSpace; }
    }

    // ---------------------------------------------------------------- arranque (igual que el Administrador de tareas: no borra nada)
    public class StartItem { public string Name { get; set; } public string Command { get; set; } public string Publisher { get; set; } public string Scope { get; set; } public bool On { get; set; }
        public string Root, ApprovedKey, ValueName, RunPath, File; public bool Missing { get; set; } }
    public static class Startup
    {
        const string RUN = @"Software\Microsoft\Windows\CurrentVersion\Run", R32 = @"SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Run";
        const string APP = @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\";
        // run = la lista de programas en sí; si no, solo la marca de encendido o apagado.
        public static bool IsKey(string root, string path, bool run) { foreach (string k in run ? new[] { RUN, R32 } : new[] { APP + "Run", APP + "Run32", APP + "StartupFolder" }) if (string.Equals(k, path, StringComparison.OrdinalIgnoreCase)) return root == "HKLM" || root == "HKCU"; return false; }
        public static List<StartItem> List()
        {
            var l = new List<StartItem>();
            Keys(l, "HKCU", RUN, APP + "Run", L.T("Tu usuario")); Keys(l, "HKLM", RUN, APP + "Run", L.T("Todo el equipo")); Keys(l, "HKLM", R32, APP + "Run32", L.T("Todo el equipo"));
            Folder(l, "HKCU", Environment.SpecialFolder.Startup, L.T("Tu usuario")); Folder(l, "HKLM", Environment.SpecialFolder.CommonStartup, L.T("Todo el equipo"));
            return l.OrderByDescending(x => x.On).ThenBy(x => x.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
        }
        static void Keys(List<StartItem> l, string root, string path, string approved, string scope)
        {
            try
            {
                using (var k = Reg.Open(root, path, false))
                {
                    if (k == null) return;
                    foreach (var n in k.GetValueNames())
                    {
                        if (n.Length == 0) continue;
                        Add(l, n, Convert.ToString(k.GetValue(n)), root, approved, n, scope).RunPath = path;
                    }
                }
            }
            catch { }
        }
        static void Folder(List<StartItem> l, string root, Environment.SpecialFolder f, string scope)
        {
            try
            {
                foreach (var p in Directory.GetFiles(Environment.GetFolderPath(f)))
                {
                    string n = Path.GetFileName(p); if (n.Equals("desktop.ini", StringComparison.OrdinalIgnoreCase)) continue;
                    Add(l, Path.GetFileNameWithoutExtension(p), Shortcut.Target(p) ?? p, root, APP + "StartupFolder", n, scope).File = p;
                }
            }
            catch { }
        }
        static StartItem Add(List<StartItem> l, string name, string cmd, string root, string approved, string val, string scope)
        {
            var b = Reg.Get(root, approved, val) as byte[];
            var it = new StartItem { Name = name, Command = cmd, Root = root, ApprovedKey = approved, ValueName = val, Scope = scope, On = b == null || b.Length == 0 || (b[0] & 1) == 0 };
            string exe = ExeOf(cmd);
            if (exe != null)
            {
                if (File.Exists(exe)) { try { var v = FileVersionInfo.GetVersionInfo(exe); it.Publisher = v.CompanyName; if (!string.IsNullOrWhiteSpace(v.FileDescription) && v.FileDescription.Length < 50) it.Name = v.FileDescription; } catch { } }
                else if (Path.IsPathRooted(exe) && Directory.Exists(Path.GetPathRoot(exe))) it.Missing = true;   // si falta el disco completo, puede estar desconectado
            }
            if (string.IsNullOrWhiteSpace(it.Publisher)) it.Publisher = it.Missing ? L.T("El programa ya no existe") : L.T("Editor desconocido");
            l.Add(it); return it;
        }
        public static string ExeOf(string cmd)
        {
            if (string.IsNullOrWhiteSpace(cmd)) return null;
            cmd = Environment.ExpandEnvironmentVariables(cmd.Trim());
            if (cmd[0] == '"') { int e = cmd.IndexOf('"', 1); return e > 0 ? cmd.Substring(1, e - 1) : cmd.Trim('"'); }
            var m = Regex.Match(cmd, @"^(.+?\.(exe|cmd|bat|lnk|com))(\s|$)", RegexOptions.IgnoreCase);
            return m.Success ? m.Groups[1].Value : cmd;
        }
        public static void Set(StartItem s, bool on)
        {
            var e = new Entry { Id = "arranque:" + s.Root + ":" + s.ValueName, Title = L.T("Arranque: ") + s.Name, When = DateTime.Now.ToString("yyyy-MM-dd HH:mm"), Changes = new List<Change> { new Change { Type = "reg", Root = s.Root, Path = s.ApprovedKey, Name = s.ValueName, Before = Reg.Capture(s.Root, s.ApprovedKey, s.ValueName) } } };
            var b = new byte[12]; b[0] = (byte)(on ? 2 : 3);
            if (!on) BitConverter.GetBytes(DateTime.UtcNow.ToFileTimeUtc()).CopyTo(b, 4);
            Reg.Set(s.Root, s.ApprovedKey, s.ValueName, b, RegistryValueKind.Binary);
            s.On = on; Engine.Record(e);
        }
        // Borra la línea de arranque de un programa que ya no existe. Queda en Historial y se puede deshacer.
        public static void Remove(StartItem s)
        {
            var e = new Entry { Id = "huerfano:" + s.Root + ":" + s.ValueName, Title = L.T("Arranque huérfano borrado: ") + s.Name, When = DateTime.Now.ToString("yyyy-MM-dd HH:mm"), Changes = new List<Change>() };
            string keep = null;
            if (s.File != null) { string dir = Paths.Removed; Directory.CreateDirectory(dir); keep = Path.Combine(dir, Guid.NewGuid().ToString("N") + "-" + Path.GetFileName(s.File)); e.Changes.Add(new Change { Type = "file", Path = s.File, Name = keep }); }
            else e.Changes.Add(new Change { Type = "reg", Root = s.Root, Path = s.RunPath, Name = s.ValueName, Before = Reg.Capture(s.Root, s.RunPath, s.ValueName) });
            e.Changes.Add(new Change { Type = "reg", Root = s.Root, Path = s.ApprovedKey, Name = s.ValueName, Before = Reg.Capture(s.Root, s.ApprovedKey, s.ValueName) });
            Engine.Record(e);
            try { if (keep != null) File.Move(s.File, keep); else Reg.Delete(s.Root, s.RunPath, s.ValueName); Reg.Delete(s.Root, s.ApprovedKey, s.ValueName); if (s.Root == "HKLM") Seal.Put(e); Log.Write("Huérfano borrado: " + s.ValueName + " -> " + s.Command); }
            catch { try { Engine.Restore(e, true); } catch { } Engine.MarkUndone(e); throw; }
        }
    }

    public static class Shortcut
    {
        public static string Target(string lnk)
        {
            if (!lnk.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase)) return null;
            try { string t = Convert.ToString(Com.Get(Com.Call(Com.New("WScript.Shell"), "CreateShortcut", lnk), "TargetPath")); return string.IsNullOrEmpty(t) ? null : t; } catch { return null; }
        }
        public static void Create(string lnk, string exe, string args, string desc)
        {
            object s = Com.Call(Com.New("WScript.Shell"), "CreateShortcut", lnk);
            Com.Set(s, "TargetPath", exe); Com.Set(s, "Arguments", args); Com.Set(s, "Description", desc); Com.Set(s, "WorkingDirectory", Path.GetDirectoryName(exe)); Com.Set(s, "IconLocation", exe + ",0");
            Com.Call(s, "Save");
        }
    }

    // ---------------------------------------------------------------- programas instalados
    public class Installed { public string Name { get; set; } public string Publisher { get; set; } public string Version { get; set; } public long Size; public string SizeText { get { return Size > 0 ? Sys.Size(Size) : ""; } }
        public string Uninstall, Key; public string Sub { get { return string.Join(" · ", new[] { Publisher, Version }.Where(x => !string.IsNullOrWhiteSpace(x)).ToArray()); } } }
    public static class Programs
    {
        public static List<Installed> List()
        {
            var l = new Dictionary<string, Installed>();
            foreach (var r in new[] { new[] { "HKLM", @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall" }, new[] { "HKLM", @"SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall" }, new[] { "HKCU", @"Software\Microsoft\Windows\CurrentVersion\Uninstall" } })
            {
                try
                {
                    using (var k = Reg.Open(r[0], r[1], false))
                    {
                        if (k == null) continue;
                        foreach (var n in k.GetSubKeyNames())
                            using (var s = k.OpenSubKey(n))
                            {
                                if (s == null) continue;
                                string name = s.GetValue("DisplayName") as string, un = s.GetValue("UninstallString") as string;
                                if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(un)) continue;
                                if (s.GetValue("SystemComponent") is int && (int)s.GetValue("SystemComponent") == 1) continue;
                                if (s.GetValue("ParentKeyName") != null) continue;
                                object sz = s.GetValue("EstimatedSize");
                                var it = new Installed { Name = name.Trim(), Publisher = s.GetValue("Publisher") as string, Version = s.GetValue("DisplayVersion") as string, Uninstall = un, Key = n, Size = sz is int ? (long)(int)sz * 1024 : 0 };
                                l[it.Name + "|" + it.Version] = it;
                            }
                    }
                }
                catch { }
            }
            return l.Values.OrderBy(x => x.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
        }
        // Abre el desinstalador propio del programa; la decisión final queda en su ventana.
        public static void Uninstall(Installed i)
        {
            string u = Environment.ExpandEnvironmentVariables(i.Uninstall.Trim());
            var m = Regex.Match(u, @"msiexec(\.exe)?""?\s+.*?(\{[0-9A-Fa-f\-]{36}\})", RegexOptions.IgnoreCase);
            if (m.Success) { Run.Shell("msiexec.exe", "/x" + m.Groups[2].Value); return; }
            string exe = Startup.ExeOf(u); int at = u.IndexOf(exe, StringComparison.OrdinalIgnoreCase);
            string args = at >= 0 ? u.Substring(at + exe.Length).TrimStart('"', ' ') : "";
            Run.Shell(exe, args);
        }
    }

    public static class Winget
    {
        static string exe;
        public static string Exe
        {
            get
            {
                if (exe != null) return exe;
                string p = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Microsoft\WindowsApps\winget.exe");
                return File.Exists(p) ? (exe = p) : null;
            }
        }
        public static HashSet<string> InstalledIds()
        {
            var h = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (Exe == null) return h;
            string f = Path.Combine(Paths.Data, "winget-export.json");
            try
            {
                Run.Exec(Exe, "export -o \"" + f + "\" --accept-source-agreements --disable-interactivity", null, true);
                foreach (Match m in Regex.Matches(File.ReadAllText(f), "\"PackageIdentifier\"\\s*:\\s*\"([^\"]+)\"")) h.Add(m.Groups[1].Value);
            }
            catch (Exception ex) { Log.Write("winget export: " + ex.Message); }
            return h;
        }
        public static int Install(string id, Action<string> line)
        {
            if (!Regex.IsMatch(id, @"^(msstore:)?[A-Za-z0-9][A-Za-z0-9._+\-]*$")) throw new ArgumentException(L.T("ID no válido: ") + id);
            string src = id.StartsWith("msstore:") ? "msstore" : "winget"; id = id.Replace("msstore:", "");
            return Run.Exec(Exe, "install --id " + id + " -e --source " + src + " --silent --accept-package-agreements --accept-source-agreements --disable-interactivity", Filter(line), true);
        }
        public static Action<string> Filter(Action<string> line)
        {
            return delegate(string s) { if (line != null && !Regex.IsMatch(s, @"^[\s\-\\|/█▒▓░]*$") && s.IndexOf('█') < 0 && s.IndexOf('▒') < 0) line(s); };
        }
        public static bool Good(int code) { switch (unchecked((uint)code)) { case 0: case 0x8A15002B: case 0x8A150061: case 0x8A150109: return true; default: return false; } }
        public static string Explain(int code)
        {
            switch (unchecked((uint)code))
            {
                case 0: return "listo";
                case 0x8A15002B: return L.T("ya estaba al día");
                case 0x8A150061: return L.T("ya estaba instalado");
                case 0x8A150014: return L.T("no se encontró en winget");
                case 0x8A150011: return L.T("la descarga no coincide con la firma esperada; no se instaló");
                case 0x8A150109: return L.T("instalado, falta reiniciar");
                default: return L.T("falló (código 0x") + code.ToString("X8") + L.Par;
            }
        }
    }

    // ---------------------------------------------------------------- red
    public class DnsChoice { public string Name, Desc; public string[] V4, V6; public double Ms = -1;
        public static readonly DnsChoice[] All = {
            new DnsChoice { Name=L.T("Automático"), Desc=L.T("El que entrega tu router o compañía de internet."), V4=new string[0], V6=new string[0] },
            new DnsChoice { Name="Cloudflare", Desc=L.T("Rápido y con buena política de privacidad."), V4=new[]{"1.1.1.1","1.0.0.1"}, V6=new[]{"2606:4700:4700::1111","2606:4700:4700::1001"} },
            new DnsChoice { Name="Google", Desc=L.T("Muy estable. Google ve tus consultas."), V4=new[]{"8.8.8.8","8.8.4.4"}, V6=new[]{"2001:4860:4860::8888","2001:4860:4860::8844"} },
            new DnsChoice { Name="Quad9", Desc=L.T("Bloquea dominios maliciosos."), V4=new[]{"9.9.9.9","149.112.112.112"}, V6=new[]{"2620:fe::fe","2620:fe::9"} },
            new DnsChoice { Name="AdGuard", Desc=L.T("Bloquea publicidad y rastreadores en todo el equipo."), V4=new[]{"94.140.14.14","94.140.15.15"}, V6=new[]{"2a10:50c0::ad1:ff","2a10:50c0::ad2:ff"} },
            new DnsChoice { Name="Cloudflare Malware", Desc=L.T("Cloudflare más bloqueo de sitios peligrosos."), V4=new[]{"1.1.1.2","1.0.0.2"}, V6=new[]{"2606:4700:4700::1112","2606:4700:4700::1002"} },
        }; }

    public static class Net
    {
        const string T4 = @"SYSTEM\CurrentControlSet\Services\Tcpip\Parameters\Interfaces\", T6 = @"SYSTEM\CurrentControlSet\Services\Tcpip6\Parameters\Interfaces\";
        public static List<NetworkInterface> Active()
        {
            try { return NetworkInterface.GetAllNetworkInterfaces().Where(n => n.OperationalStatus == OperationalStatus.Up && (n.NetworkInterfaceType == NetworkInterfaceType.Ethernet || n.NetworkInterfaceType == NetworkInterfaceType.Wireless80211 || n.NetworkInterfaceType == NetworkInterfaceType.GigabitEthernet) && n.GetIPProperties().GatewayAddresses.Count > 0).ToList(); }
            catch { return new List<NetworkInterface>(); }
        }
        static string Static(string guid)
        {
            string a = Convert.ToString(Reg.Get("HKLM", T4 + guid, "NameServer")), b = Convert.ToString(Reg.Get("HKLM", T6 + guid, "NameServer"));
            return string.Join(",", (a + "," + b).Split(new[] { ',', ' ' }, StringSplitOptions.RemoveEmptyEntries));
        }
        public static DnsChoice Current()
        {
            var a = Active(); if (a.Count == 0) return null;
            string s = Static(a[0].Id); if (s.Length == 0) return DnsChoice.All[0];
            string first = s.Split(',')[0];
            return DnsChoice.All.FirstOrDefault(d => d.V4.Contains(first));
        }
        public static void SetDns(DnsChoice d)
        {
            var a = Active(); if (a.Count == 0) throw new InvalidOperationException(L.T("No hay una conexión activa."));
            var e = new Entry { Id = "dns", Title = "DNS: " + d.Name, When = DateTime.Now.ToString("yyyy-MM-dd HH:mm"), Changes = new List<Change>() };
            foreach (var n in a) e.Changes.Add(new Change { Type = "dns", Name = n.Id, Path = Static(n.Id) });
            Engine.Record(e);
            foreach (var n in a) RestoreDns(n.Id, string.Join(",", d.V4.Concat(n.Supports(NetworkInterfaceComponent.IPv6) ? d.V6 : new string[0]).ToArray()));
        }
        // servers vacío = automático (DHCP). Se valida que cada valor sea una IP antes de armar el comando.
        public static void RestoreDns(string guid, string servers)
        {
            Guid g; if (!Guid.TryParse(guid, out g)) throw new ArgumentException(L.T("Adaptador no válido"));
            var ips = (servers ?? "").Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
            foreach (var i in ips) { IPAddress x; if (!IPAddress.TryParse(i, out x)) throw new ArgumentException(L.T("DNS no válido: ") + i); }
            string act = ips.Length == 0 ? "-ResetServerAddresses" : "-ServerAddresses @('" + string.Join("','", ips) + "')";
            var sb = new StringBuilder();
            int c = Run.Ps("try{ $n=Get-NetAdapter | ?{$_.InterfaceGuid -eq '" + g.ToString("B") + "'}; if(-not $n){throw 'adaptador no encontrado'}; Set-DnsClientServerAddress -InterfaceIndex $n.ifIndex " + act + " -EA Stop; Clear-DnsClientCache }catch{ $_.Exception.Message; exit 1 }", delegate(string s) { sb.Append(s + " "); });
            if (c != 0) throw new InvalidOperationException(sb.ToString().Trim());
        }
        // Mide el DNS de verdad: envía consultas y toma la mediana.
        public static double Latency(string server)
        {
            string[] hosts = { "www.google.com", "www.microsoft.com", "www.youtube.com", "www.wikipedia.org", "github.com" };
            var ms = new List<double>(); var rnd = new Random();
            foreach (var h in hosts)
            {
                try
                {
                    var q = new List<byte> { (byte)rnd.Next(256), (byte)rnd.Next(256), 1, 0, 0, 1, 0, 0, 0, 0, 0, 0 };
                    foreach (var part in h.Split('.')) { q.Add((byte)part.Length); q.AddRange(Encoding.ASCII.GetBytes(part)); }
                    q.AddRange(new byte[] { 0, 0, 1, 0, 1 });
                    using (var u = new UdpClient())
                    {
                        u.Client.ReceiveTimeout = 1200; u.Connect(server, 53);
                        var w = Stopwatch.StartNew(); var b = q.ToArray(); u.Send(b, b.Length);
                        IPEndPoint ep = null; var r = u.Receive(ref ep);
                        if (r.Length > 12 && r[0] == b[0] && r[1] == b[1]) ms.Add(w.Elapsed.TotalMilliseconds);
                    }
                }
                catch { }
            }
            if (ms.Count < 3) return -1;
            ms.Sort(); return ms[ms.Count / 2];
        }
    }

    // ---------------------------------------------------------------- energía
    public static class Power
    {
        public class Plan { public string Name, Guid; public bool Active; }
        public static List<Plan> Plans()
        {
            var l = new List<Plan>();
            foreach (Match m in Regex.Matches(Run.Capture("powercfg.exe", "/list"), @"([0-9a-f]{8}-[0-9a-f\-]{27})\s+\((.+?)\)\s*(\*)?", RegexOptions.IgnoreCase))
                l.Add(new Plan { Guid = m.Groups[1].Value, Name = m.Groups[2].Value, Active = m.Groups[3].Success });
            return l;
        }
        public static void Use(string guid) { Run.Exec("powercfg.exe", "/setactive " + guid, null); }
    }
}
