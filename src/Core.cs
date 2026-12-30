// Nítido — motor: registro, servicios, tareas, bitácora de cambios (para poder deshacer) y procesos.
// Compatible con C# 5, para que se compile con el csc.exe que ya trae Windows.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Text;
using System.Web.Script.Serialization;
using Microsoft.Win32;

namespace Nitido
{
    public static class Paths
    {
        static string data;
        public static string Data
        {
            get
            {
                if (data == null)
                {
                    data = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Nitido");
                    Directory.CreateDirectory(data);
                }
                return data;
            }
        }
        public static string Journal { get { return Path.Combine(Data, "bitacora.json"); } }
        public static string Config { get { return Path.Combine(Data, "config.json"); } }
        public static string Log { get { return Path.Combine(Data, "nitido.log"); } }
        public static string Exe { get { return Process.GetCurrentProcess().MainModule.FileName; } }
        public static string Removed { get { return Path.Combine(Data, "quitados"); } }
    }

    public static class Log
    {
        static readonly object gate = new object();
        public static void Write(string s)
        {
            lock (gate)
            {
                try
                {
                    var f = new FileInfo(Paths.Log);
                    if (f.Exists && f.Length > 1000000) f.Delete();
                    File.AppendAllText(Paths.Log, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "  " + s + Environment.NewLine, Encoding.UTF8);
                }
                catch { }
            }
        }
    }

    public static class Json
    {
        public static string To(object o) { var s = new JavaScriptSerializer(); s.MaxJsonLength = int.MaxValue; return s.Serialize(o); }
        public static T From<T>(string t) { var s = new JavaScriptSerializer(); s.MaxJsonLength = int.MaxValue; return s.Deserialize<T>(t); }
        // Escribe a un temporal y reemplaza: si se corta la luz no queda un archivo a medias.
        public static void Save(string path, object o)
        {
            string tmp = path + ".tmp";
            File.WriteAllText(tmp, To(o), new UTF8Encoding(false));
            if (File.Exists(path)) File.Delete(path);
            File.Move(tmp, path);
        }
        public static T Load<T>(string path) where T : class, new()
        {
            if (!File.Exists(path)) return new T();
            try { return From<T>(File.ReadAllText(path, Encoding.UTF8)) ?? new T(); }
            catch (Exception ex)
            {
                Log.Write("No se pudo leer " + path + ": " + ex.Message);
                try { File.Copy(path, path + ".danado", true); } catch { }
                return new T();
            }
        }
    }

    public static class Sys
    {
        static int build = -1;
        public static int Build
        {
            get
            {
                if (build < 0)
                {
                    object v = Reg.Get("HKLM", @"SOFTWARE\Microsoft\Windows NT\CurrentVersion", "CurrentBuildNumber");
                    if (v == null || !int.TryParse(v.ToString(), out build)) build = Environment.OSVersion.Version.Build;
                }
                return build;
            }
            set { build = value; }
        }
        // Compilación con su revisión, que sube con cada actualización: 26200.7462
        public static string FullBuild { get { object u = Reg.Get("HKLM", @"SOFTWARE\Microsoft\Windows NT\CurrentVersion", "UBR"); return Build + (u is int ? "." + u : ""); } }
        public static bool IsWin11 { get { return Build >= 22000; } }
        public static string OsName
        {
            get
            {
                string p = Convert.ToString(Reg.Get("HKLM", @"SOFTWARE\Microsoft\Windows NT\CurrentVersion", "ProductName"));
                string d = Convert.ToString(Reg.Get("HKLM", @"SOFTWARE\Microsoft\Windows NT\CurrentVersion", "DisplayVersion"));
                if (IsWin11) p = p.Replace("Windows 10", "Windows 11");   // Microsoft nunca actualizó este valor
                return (p + " " + d).Trim();
            }
        }
        public static bool IsAdmin
        {
            get
            {
#if TEST
                if (Environment.GetEnvironmentVariable("NLIM") == "1") return false;
#endif
                try { return new WindowsPrincipal(WindowsIdentity.GetCurrent()).IsInRole(WindowsBuiltInRole.Administrator); }
                catch { return false; }
            }
        }
        public static string Size(long b)
        {
            if (b < 1024) return b + " B";
            double d = b; string[] u = { "B", "KB", "MB", "GB", "TB" }; int i = 0;
            while (d >= 1024 && i < 4) { d /= 1024; i++; }
            return d.ToString(d >= 100 || i < 2 ? "0" : "0.0") + " " + u[i];
        }

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        static extern IntPtr SendMessageTimeout(IntPtr h, uint msg, IntPtr w, string l, uint flags, uint timeout, out IntPtr res);
        public static void Broadcast()
        {
            IntPtr r;
            SendMessageTimeout((IntPtr)0xffff, 0x1A, IntPtr.Zero, "ImmersiveColorSet", 2, 400, out r);
            SendMessageTimeout((IntPtr)0xffff, 0x1A, IntPtr.Zero, "TraySettings", 2, 400, out r);
            SendMessageTimeout((IntPtr)0xffff, 0x1A, IntPtr.Zero, "Policy", 2, 400, out r);
        }
    }

    // ---------------------------------------------------------------- registro
    public class RegState
    {
        public bool Existed { get; set; }
        public string Kind { get; set; }
        public string Text { get; set; }
        public string Anchor { get; set; }   // clave más profunda que ya existía: de ahí para abajo la creamos nosotros
    }

    public static class Reg
    {
        static RegistryKey Root(string r)
        {
            RegistryHive h = r == "HKLM" ? RegistryHive.LocalMachine : r == "HKU" ? RegistryHive.Users : RegistryHive.CurrentUser;
            return RegistryKey.OpenBaseKey(h, Environment.Is64BitOperatingSystem ? RegistryView.Registry64 : RegistryView.Default);
        }
        public static RegistryKey Open(string root, string path, bool write)
        {
            using (var b = Root(root)) return b.OpenSubKey(path, write);
        }
        public static object Get(string root, string path, string name)
        {
            try
            {
                using (var k = Open(root, path, false))
                    return k == null ? null : k.GetValue(name, null, RegistryValueOptions.DoNotExpandEnvironmentNames);
            }
            catch { return null; }
        }
        public static int GetInt(string root, string path, string name, int def)
        {
            object v = Get(root, path, name);
            return v is int ? (int)v : def;
        }
        public static bool KeyExists(string root, string path)
        {
            using (var k = Open(root, path, false)) return k != null;
        }
        public static void Set(string root, string path, string name, object value, RegistryValueKind kind)
        {
            using (var b = Root(root))
            using (var k = b.CreateSubKey(path))
            {
                if (k == null) throw new InvalidOperationException(L.T("No se pudo abrir ") + root + "\\" + path);
                k.SetValue(name, value, kind);
            }
        }
        public static void Delete(string root, string path, string name)
        {
            using (var k = Open(root, path, true)) if (k != null) k.DeleteValue(name, false);
        }
        public static void DeleteTree(string root, string path)
        {
            using (var b = Root(root)) b.DeleteSubKeyTree(path, false);
        }
        // Borra una clave que creó Nítido y también las de arriba que hayan quedado vacías, hasta la que ya existía antes.
        public static void DropBack(string root, string key, RegState before)
        {
            DeleteTree(root, key);
            string a = before == null ? null : before.Anchor; int i = key.LastIndexOf('\\');
            if (i > 0 && !string.IsNullOrEmpty(a) && key.StartsWith(a + "\\", StringComparison.OrdinalIgnoreCase)) PruneEmpty(root, key.Substring(0, i), a);
        }
        static string Anchor(string root, string path)
        {
            while (path.Length > 0 && !KeyExists(root, path)) { int i = path.LastIndexOf('\\'); path = i < 0 ? "" : path.Substring(0, i); }
            return path;
        }
        // Sube borrando claves vacías, sin pasar de "anchor" (lo que ya existía antes).
        public static void PruneEmpty(string root, string path, string anchor)
        {
            try
            {
                while (path.Length > 0 && !path.Equals(anchor, StringComparison.OrdinalIgnoreCase))
                {
                    using (var k = Open(root, path, false)) if (k != null && (k.ValueCount > 0 || k.SubKeyCount > 0)) return;
                    using (var b = Root(root)) b.DeleteSubKey(path, false);
                    int i = path.LastIndexOf('\\'); if (i < 0) return; path = path.Substring(0, i);
                }
            }
            catch { }
        }
        public static RegState Capture(string root, string path, string name)
        {
            var s = new RegState { Anchor = Anchor(root, path) };
            using (var k = Open(root, path, false))
            {
                if (k == null) return s;
                object v = k.GetValue(name, null, RegistryValueOptions.DoNotExpandEnvironmentNames);
                if (v == null) return s;
                var kind = k.GetValueKind(name);
                s.Existed = true; s.Kind = kind.ToString();
                if (v is byte[]) s.Text = Convert.ToBase64String((byte[])v);
                else if (v is string[]) s.Text = Json.To(v);
                else s.Text = Convert.ToString(v, System.Globalization.CultureInfo.InvariantCulture);
            }
            return s;
        }
        public static void Restore(string root, string path, string name, RegState s)
        {
            if (!s.Existed) { Delete(root, path, name); PruneEmpty(root, path, s.Anchor ?? path); return; }
            var kind = (RegistryValueKind)Enum.Parse(typeof(RegistryValueKind), s.Kind);
            object v;
            var inv = System.Globalization.CultureInfo.InvariantCulture;
            switch (kind)
            {
                case RegistryValueKind.DWord: v = int.Parse(s.Text, inv); break;
                case RegistryValueKind.QWord: v = long.Parse(s.Text, inv); break;
                case RegistryValueKind.Binary: v = Convert.FromBase64String(s.Text); break;
                case RegistryValueKind.MultiString: v = Json.From<string[]>(s.Text); break;
                default: v = s.Text; break;
            }
            Set(root, path, name, v, kind);
        }
    }

    // ---------------------------------------------------------------- procesos externos
    public static class Run
    {
        [DllImport("kernel32.dll")] static extern int GetOEMCP();

        // Las herramientas de Windows se abren por su ruta completa. Por nombre, Windows buscaría primero en la carpeta de Nítido,
        // y un "dism.exe" falso en Descargas terminaría corriendo como administrador.
        public static string Full(string exe)
        {
            if (exe.IndexOfAny(new[] { '\\', '/', ':' }) >= 0) return exe;
            foreach (string d in new[] { Environment.GetFolderPath(Environment.SpecialFolder.System), Environment.GetFolderPath(Environment.SpecialFolder.Windows) }) { string p = Path.Combine(d, exe); if (File.Exists(p)) return p; }
            return exe;
        }
        public static int Exec(string exe, string args, Action<string> line, bool utf8 = false)
        {
            var psi = new ProcessStartInfo(Full(exe), args);
            psi.UseShellExecute = false; psi.CreateNoWindow = true;
            psi.RedirectStandardOutput = true; psi.RedirectStandardError = true;
            Encoding enc;
            try { enc = utf8 ? new UTF8Encoding(false) : Encoding.GetEncoding(GetOEMCP()); } catch { enc = Encoding.Default; }
            psi.StandardOutputEncoding = enc; psi.StandardErrorEncoding = enc;
            using (var p = new Process())
            {
                p.StartInfo = psi;
                DataReceivedEventHandler h = delegate(object o, DataReceivedEventArgs e)
                {
                    if (e.Data == null || line == null) return;
                    string s = e.Data.Replace("\0", "").TrimEnd();   // sfc escribe en UTF-16
                    int cr = s.LastIndexOf('\r'); if (cr >= 0) s = s.Substring(cr + 1);
                    if (s.Trim().Length > 0) line(s);
                };
                p.OutputDataReceived += h; p.ErrorDataReceived += h;
                p.Start(); p.BeginOutputReadLine(); p.BeginErrorReadLine();
                p.WaitForExit();
                return p.ExitCode;
            }
        }
        public static string Capture(string exe, string args, bool utf8 = false)
        {
            var sb = new StringBuilder();
            Exec(exe, args, delegate(string s) { lock (sb) sb.AppendLine(s); }, utf8);
            return sb.ToString();
        }
        // El script viaja en base64: así no hay problemas de comillas ni de tildes.
        public static int Ps(string script, Action<string> line)
        {
            string full = "$ProgressPreference='SilentlyContinue';[Console]::OutputEncoding=[Text.Encoding]::UTF8;" + script;
            string b64 = Convert.ToBase64String(Encoding.Unicode.GetBytes(full));
            string exe = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), @"WindowsPowerShell\v1.0\powershell.exe");
            return Exec(exe, "-NoProfile -NonInteractive -ExecutionPolicy Bypass -EncodedCommand " + b64, line, true);
        }
        public static string Q(string s) { return s.Replace("'", "''").Replace("\u2019", "\u2019\u2019"); }      // texto dentro de comillas simples de PowerShell
        public static string PsCapture(string script)
        {
            var sb = new StringBuilder();
            Ps(script, delegate(string s) { lock (sb) sb.AppendLine(s); });
            return sb.ToString();
        }
        public static void Shell(string target, string args = "")
        {
            try { Process.Start(new ProcessStartInfo(Full(target), args) { UseShellExecute = true }); }
            catch (Exception ex) { Log.Write("No abrió " + target + ": " + ex.Message); }
        }
        // Nítido corre como administrador; el navegador no debe hacerlo. El Explorador abre la página con tus permisos normales.
        public static void Web(string url) { Shell("explorer.exe", "\"" + url + "\""); }
        public static void RestartExplorer()
        {
            foreach (var p in Process.GetProcessesByName("explorer")) { try { p.Kill(); p.WaitForExit(3000); } catch { } }
            System.Threading.Thread.Sleep(2500);
            if (Process.GetProcessesByName("explorer").Length == 0) Shell("explorer.exe");
        }
    }

    // ---------------------------------------------------------------- servicios y tareas programadas
    public static class Svc
    {
        public static int Start(string name) { return Reg.GetInt("HKLM", @"SYSTEM\CurrentControlSet\Services\" + name, "Start", -1); }
        public static bool Exists(string name) { return Start(name) >= 0; }
        public static void SetStart(string name, int start)
        {
            string t = start == 2 ? "auto" : start == 3 ? "demand" : start == 4 ? "disabled" : null;
            if (t == null) return;
            var sb = new StringBuilder();
            int c = Run.Exec("sc.exe", "config \"" + name + "\" start= " + t, delegate(string s) { sb.Append(s + " "); });
            if (c != 0) throw new InvalidOperationException(L.T("Servicio ") + name + ": " + (sb.ToString().Trim().Length > 0 ? sb.ToString().Trim() : "sc.exe " + c));
            if (start == 4) Run.Exec("sc.exe", "stop \"" + name + "\"", null);
            if (start == 2) Run.Exec("sc.exe", "start \"" + name + "\"", null);
        }
    }

    public static class Com
    {
        public static object New(string progId) { var t = Type.GetTypeFromProgID(progId); return t == null ? null : Activator.CreateInstance(t); }
        public static object Call(object o, string m, params object[] a) { return o.GetType().InvokeMember(m, System.Reflection.BindingFlags.InvokeMethod, null, o, a); }
        public static object Get(object o, string p, params object[] a) { return o.GetType().InvokeMember(p, System.Reflection.BindingFlags.GetProperty, null, o, a); }
        public static void Set(object o, string p, object v) { o.GetType().InvokeMember(p, System.Reflection.BindingFlags.SetProperty, null, o, new[] { v }); }
    }

    public static class SchTask
    {
        static object Get(string path)
        {
            try
            {
                object s = Com.New("Schedule.Service"); if (s == null) return null;
                Com.Call(s, "Connect", Type.Missing, Type.Missing, Type.Missing, Type.Missing);
                int i = path.LastIndexOf('\\');
                return Com.Call(Com.Call(s, "GetFolder", i == 0 ? "\\" : path.Substring(0, i)), "GetTask", path.Substring(i + 1));
            }
            catch { return null; }
        }
        public static bool? Enabled(string path)
        {
            object t = Get(path); if (t == null) return null;
            try { return Convert.ToBoolean(Com.Get(t, "Enabled")); } catch { return null; }
        }
        public static void Set(string path, bool on) { object t = Get(path); if (t != null) Com.Set(t, "Enabled", on); }
    }

    // ---------------------------------------------------------------- modelo de ajustes
    public enum Level { Recomendado, Opcional, Avanzado }
    public enum Need { Nada, Explorador, Sesion, Reinicio }

    public class RegOp
    {
        public string Root, Path, Name, DropKey; public RegistryValueKind Kind; public object On, Off;
        public bool Matches()
        {
            object v = Reg.Get(Root, Path, Name);
            return v != null && Convert.ToString(v) == Convert.ToString(On);
        }
    }
    public class SvcOp { public string Name; public int On, Off; }

    public class Tweak
    {
        public string Id, Title, Desc, Group; public Level Level; public Need Need;
        public int MinBuild, MaxBuild = int.MaxValue;
        public List<RegOp> Regs = new List<RegOp>();
        public List<SvcOp> Svcs = new List<SvcOp>();
        public List<string> Tasks = new List<string>();       // tareas que se desactivan
        public string CmdOn, CmdOff;                            // "exe|argumentos"
        // Las ramas "Policies" de tu usuario también están protegidas por Windows.
        public bool Admin { get { return Svcs.Count > 0 || Tasks.Count > 0 || CmdOn != null || Regs.Any(r => r.Root != "HKCU" || r.Path.IndexOf(@"\Policies\", StringComparison.OrdinalIgnoreCase) >= 0); } }
        bool? present;   // si el servicio o las tareas no existen en este equipo, el ajuste no se muestra
        public bool Applies
        {
            get
            {
                if (Sys.Build < MinBuild || Sys.Build > MaxBuild) return false;
                if (Regs.Count > 0) return true;
                if (present == null) present = Svcs.Any(s => Svc.Exists(s.Name)) || Tasks.Any(t => SchTask.Enabled(t) != null);
                return present.Value;
            }
        }

        public bool IsOn()
        {
            foreach (var r in Regs) if (!r.Matches()) return false;
            bool any = Regs.Count > 0;
            foreach (var s in Svcs) { int st = Svc.Start(s.Name); if (st < 0) continue; any = true; if (st != s.On) return false; }
            foreach (var t in Tasks) { bool? e = SchTask.Enabled(t); if (e == null) continue; any = true; if (e.Value) return false; }
            return any;
        }
        public Tweak R(string root, string path, string name, object on, object off)
        {
            Regs.Add(new RegOp { Root = root, Path = path, Name = name, On = on, Off = off, Kind = on is int ? RegistryValueKind.DWord : RegistryValueKind.String });
            return this;
        }
        public Tweak U(string path, string name, object on, object off) { return R("HKCU", path, name, on, off); }
        public Tweak M(string path, string name, object on, object off) { return R("HKLM", path, name, on, off); }
        public Tweak Drop(string key) { Regs[Regs.Count - 1].DropKey = key; return this; }
        public Tweak S(string name, int on, int off) { Svcs.Add(new SvcOp { Name = name, On = on, Off = off }); return this; }
        public Tweak T(params string[] t) { Tasks.AddRange(t); return this; }
        public Tweak C(string on, string off) { CmdOn = on; CmdOff = off; return this; }
        public Tweak N(Need n) { Need = n; return this; }
        public Tweak B(int min) { MinBuild = min; return this; }
        public Tweak BMax(int max) { MaxBuild = max; return this; }
    }

    // ---------------------------------------------------------------- bitácora: qué había antes de cada cambio
    public class Change
    {
        public string Type { get; set; }   // reg | svc | task | dns | wu | file (Path = lugar original, Name = copia guardada)
        public string Root { get; set; }
        public string Path { get; set; }
        public string Name { get; set; }
        public RegState Before { get; set; }
        public int Start { get; set; }
        public bool Enabled { get; set; }
        public string DropKey { get; set; }
    }
    public class Entry
    {
        public string Id { get; set; }
        public string Title { get; set; }
        public string When { get; set; }
        public bool Undone { get; set; }
        public List<Change> Changes { get; set; }
    }
    public class JournalFile { public List<Entry> Entries { get; set; } public JournalFile() { Entries = new List<Entry>(); } }

    // Marca de autenticidad para lo que afecta a todo el equipo. Se guarda donde solo un administrador puede escribir.
    public static class Seal
    {
        const string K = @"SOFTWARE\Nitido\Sellos";
        static string Hash(byte[] b) { using (var h = System.Security.Cryptography.SHA256.Create()) return BitConverter.ToString(h.ComputeHash(b)).Replace("-", ""); }
        static string Name(Entry e) { return Hash(Encoding.UTF8.GetBytes(e.Id + "|" + e.When)).Substring(0, 32); }
        static string Digest(Entry e) { string s = Json.To(e.Changes); foreach (var c in e.Changes) if (c.Type == "file" && File.Exists(c.Name)) s += Hash(File.ReadAllBytes(c.Name)); return Hash(Encoding.UTF8.GetBytes(s)); }
        public static void Put(Entry e) { try { Reg.Set("HKLM", K, Name(e), Digest(e), RegistryValueKind.String); } catch (Exception ex) { Log.Write("Sello: " + ex.Message); } }
        public static bool Ok(Entry e) { return Convert.ToString(Reg.Get("HKLM", K, Name(e))) == Digest(e); }
    }

    public static class Engine
    {
        static JournalFile journal;
        static readonly object gate = new object();
        public static JournalFile Journal { get { lock (gate) { if (journal == null) journal = Json.Load<JournalFile>(Paths.Journal); return journal; } } }

        public static void Record(Entry e)
        {
            lock (gate)
            {
                Journal.Entries.Add(e);
                while (Journal.Entries.Count > 600)
                {
                    int i = Journal.Entries.FindIndex(x => x.Undone);
                    if (i < 0) break;
                    Journal.Entries.RemoveAt(i);
                }
                Json.Save(Paths.Journal, Journal);
            }
        }
        public static Entry Active(string id) { lock (gate) return Journal.Entries.LastOrDefault(e => e.Id == id && !e.Undone); }

        // Lo último que pasó con un ajuste, se haya activado o apagado.
        public static Entry Last(string id) { lock (gate) return Journal.Entries.LastOrDefault(e => e.Id == id || e.Id == "off:" + id); }

        static Entry Snapshot(Tweak t, string id, string title)
        {
            var e = new Entry { Id = id, Title = title, When = DateTime.Now.ToString("yyyy-MM-dd HH:mm"), Changes = new List<Change>() };
            foreach (var r in t.Regs)
                e.Changes.Add(new Change { Type = "reg", Root = r.Root, Path = r.Path, Name = r.Name, Before = Reg.Capture(r.Root, r.Path, r.Name), DropKey = r.DropKey != null && !Reg.KeyExists(r.Root, r.DropKey) ? r.DropKey : null });
            foreach (var s in t.Svcs) if (Svc.Exists(s.Name)) e.Changes.Add(new Change { Type = "svc", Name = s.Name, Start = Svc.Start(s.Name) });
            foreach (var k in t.Tasks) { bool? b = SchTask.Enabled(k); if (b != null) e.Changes.Add(new Change { Type = "task", Name = k, Enabled = b.Value }); }
            return e;
        }
        internal static void MarkUndone(Entry e) { lock (gate) { e.Undone = true; Json.Save(Paths.Journal, Journal); } }

        // Aplica un ajuste. Primero guarda lo que había; si algo falla o Windows no lo acepta, revierte lo que alcanzó a cambiar.
        // Si ya estaba activado por Nítido y algo lo cambió por fuera, conserva el valor original: apagarlo devuelve lo de antes de Nítido.
        public static bool Apply(Tweak t)
        {
            var e = Snapshot(t, t.Id, t.Title); var last = Last(t.Id);
            bool again = last != null && !last.Undone && last.Id == t.Id && e.Changes.All(c => last.Changes.Any(o => o.Type == c.Type && o.Root == c.Root && o.Path == c.Path && o.Name == c.Name));
            if (!again) Record(e);
            try
            {
                foreach (var r in t.Regs) Reg.Set(r.Root, r.Path, r.Name, r.On, r.Kind);
                foreach (var s in t.Svcs) if (Svc.Exists(s.Name) && Svc.Start(s.Name) != s.On) Svc.SetStart(s.Name, s.On);
                foreach (var k in t.Tasks) if (SchTask.Enabled(k) == true) SchTask.Set(k, false);
                Command(t.CmdOn);
                if (!t.IsOn()) { Log.Write("Windows no aceptó " + t.Id); Restore(e, true); if (!again) MarkUndone(e); return false; }
                if (again) Estado.Edit(s => s.Ignored.RemoveAll(k => k.StartsWith(t.Id + "|")));
                Log.Write((again ? "Repuesto: " : "Aplicado: ") + t.Id); return true;
            }
            catch (Exception ex)
            {
                Log.Write("Falló " + t.Id + ": " + ex.Message);
                try { Restore(e, true); } catch (Exception ex2) { Log.Write("Reversión incompleta de " + t.Id + ": " + ex2.Message); }
                if (!again) MarkUndone(e);
                throw;
            }
        }

        static void Command(string c)
        {
            if (c == null) return;
            int i = c.IndexOf('|');
            var sb = new StringBuilder();
            int code = Run.Exec(c.Substring(0, i), c.Substring(i + 1), delegate(string s) { sb.Append(s + " "); });
            if (code != 0) throw new InvalidOperationException(sb.Length > 0 ? sb.ToString().Trim() : c + L.T(" devolvió ") + code);
        }

        // El historial vive en tu carpeta de usuario, donde cualquier programa puede escribir, y Nítido lo lee como administrador.
        // Por eso solo se restaura lo que Nítido sabe tocar; si alguien metió otra cosa en el archivo, se ignora.
        static bool Same(string a, string b) { return string.Equals(a, b, StringComparison.OrdinalIgnoreCase); }
        public static bool Safe(Entry e, Change c)
        {
            if (e.Id != null && e.Id.StartsWith("rescate:")) return Rescate.Knows(c) && Seal.Ok(e);
            if (c.Type == "wu") return Parches.Knows(c);
            if (c.Type == "reg")
            {
                if (c.Root == "HKCU" && c.DropKey == null) return true;
                if (Catalog.All.SelectMany(t => t.Regs).Concat(Catalog.Legacy).Any(r => Same(r.Root, c.Root) && Same(r.Path, c.Path) && Same(r.Name, c.Name) && (c.DropKey == null || Same(r.DropKey, c.DropKey)))) return true;
                return Startup.IsKey(c.Root, c.Path, false) || (Startup.IsKey(c.Root, c.Path, true) && Seal.Ok(e));
            }
            if (c.Type == "svc") return c.Start >= 2 && c.Start <= 4 && Catalog.All.SelectMany(t => t.Svcs).Any(s => Same(s.Name, c.Name));
            if (c.Type == "task") return Catalog.All.SelectMany(t => t.Tasks).Any(k => Same(k, c.Name));
            if (c.Type == "file")
            {
                try
                {
                    if (!Same(Path.GetDirectoryName(Path.GetFullPath(c.Name)), Path.GetFullPath(Paths.Removed))) return false; string to = Path.GetDirectoryName(Path.GetFullPath(c.Path));
                    return Same(to, Environment.GetFolderPath(Environment.SpecialFolder.Startup)) || (Same(to, Environment.GetFolderPath(Environment.SpecialFolder.CommonStartup)) && Seal.Ok(e));
                }
                catch { return false; }
            }
            return c.Type == "dns";      // Net valida cada dirección por su cuenta
        }
        public static void Restore(Entry e, bool trusted = false)
        {
            var errors = new List<string>();
            for (int i = e.Changes.Count - 1; i >= 0; i--)
            {
                var c = e.Changes[i];
                try
                {
                    if (!trusted && !Safe(e, c)) { Log.Write("Bloqueado al deshacer " + e.Id + ": " + c.Type + " " + c.Path + " " + c.Name); throw new InvalidOperationException(L.T("el historial contiene un cambio que Nítido no reconoce, así que no se aplicó")); }
                    if (c.Type == "reg") { if (c.DropKey != null) Reg.DropBack(c.Root, c.DropKey, c.Before); else Reg.Restore(c.Root, c.Path, c.Name, c.Before); }
                    else if (c.Type == "svc") { if (Svc.Start(c.Name) != c.Start) Svc.SetStart(c.Name, c.Start); }
                    else if (c.Type == "task") SchTask.Set(c.Name, c.Enabled);
                    else if (c.Type == "wu") Parches.Back(c);
                    else if (c.Type == "dns") Net.RestoreDns(c.Name, c.Path);
                    else if (c.Type == "file") { if (File.Exists(c.Name) && !File.Exists(c.Path)) File.Move(c.Name, c.Path); }
                }
                catch (Exception ex) { errors.Add(ex.Message); }
            }
            if (errors.Count > 0) throw new InvalidOperationException(string.Join("; ", errors.ToArray()));
        }

        // Apagar un ajuste: vuelve al valor previo guardado o, si no lo cambió esta app, al de fábrica de Windows.
        public static void Revert(Tweak t)
        {
            Entry e;
            while ((t.IsOn() || t.Regs.Any(r => r.Matches())) && (e = Active(t.Id)) != null) { Restore(e); MarkUndone(e); }
            if (t.IsOn())
            {
                Record(Snapshot(t, "off:" + t.Id, L.T("Apagado: ") + t.Title));
                foreach (var r in t.Regs)
                {
                    if (r.DropKey != null) Reg.DeleteTree(r.Root, r.DropKey);
                    else if (r.Off == null) Reg.Delete(r.Root, r.Path, r.Name);
                    else Reg.Set(r.Root, r.Path, r.Name, r.Off, r.Kind);
                }
                foreach (var s in t.Svcs) if (Svc.Exists(s.Name)) Svc.SetStart(s.Name, s.Off);
                foreach (var k in t.Tasks) SchTask.Set(k, true);
            }
            Command(t.CmdOff);
            Log.Write("Revertido: " + t.Id);
        }
        // Después de deshacer, comprueba que cada valor volvió de verdad a lo que había.
        static bool Equal(RegState a, RegState b) { return a.Existed == b.Existed && (!a.Existed || (a.Kind == b.Kind && a.Text == b.Text)); }
        static List<string> NotBack(Entry e)
        {
            var l = new List<string>(); var seen = new HashSet<string>();
            foreach (var c in e.Changes)
            {
                if (!seen.Add(c.Type + "|" + c.Root + "|" + c.Path + "|" + c.Name)) continue; bool ok = true;
                if (c.Type == "reg") ok = c.DropKey != null ? !Reg.KeyExists(c.Root, c.DropKey) : Equal(Reg.Capture(c.Root, c.Path, c.Name), c.Before);
                else if (c.Type == "svc") { int n = Svc.Start(c.Name); ok = n < 0 || n == c.Start; }
                else if (c.Type == "task") { bool? b = SchTask.Enabled(c.Name); ok = b == null || b.Value == c.Enabled; }
                if (!ok) l.Add(c.Name);
            }
            return l;
        }
        // Deshace una entrada puntual del historial, con su comando asociado si lo tiene.
        public static void Undo(Entry e)
        {
            Restore(e); var left = NotBack(e); if (left.Count > 0) throw new InvalidOperationException(L.T("Windows no devolvió este valor: ") + string.Join(", ", left.ToArray()));
            var t = Catalog.All.FirstOrDefault(x => e.Id == x.Id || e.Id == "off:" + x.Id);
            if (t != null) Command(e.Id == t.Id ? t.CmdOff : t.CmdOn);
            MarkUndone(e);
            Log.Write("Deshecho: " + e.Id);
        }

        public static int UndoAll(Action<string> line)
        {
            int n = 0;
            foreach (var e in Journal.Entries.Where(x => !x.Undone).Reverse().ToList())
            {
                try
                {
                    Undo(e);
                    n++; if (line != null) line(L.T("Deshecho: ") + e.Title);
                }
                catch (Exception ex) { if (line != null) line(L.T("No se pudo deshacer ") + e.Title + ": " + ex.Message); }
            }
            return n;
        }

        public static int RestorePoint(Action<string> line)
        {
            return Run.Ps(@"
$k='HKLM:\SOFTWARE\Microsoft\Windows NT\CurrentVersion\SystemRestore'
$old=(Get-ItemProperty $k -Name SystemRestorePointCreationFrequency -EA SilentlyContinue).SystemRestorePointCreationFrequency
try {
  Set-ItemProperty $k SystemRestorePointCreationFrequency 0 -Type DWord
  Enable-ComputerRestore -Drive ($env:SystemDrive+'\') -EA SilentlyContinue
  Checkpoint-Computer -Description 'Nitido' -RestorePointType MODIFY_SETTINGS -EA Stop -WarningAction Stop
  '" + Run.Q(L.T("Punto de restauración creado.")) + @"'
} catch { '" + Run.Q(L.T("No se pudo crear el punto de restauración: ")) + @"'+$_.Exception.Message; exit 1 }
finally { if($null -eq $old){Remove-ItemProperty $k SystemRestorePointCreationFrequency -EA SilentlyContinue}else{Set-ItemProperty $k SystemRestorePointCreationFrequency $old} }", line);
        }
    }

    // ---------------------------------------------------------------- configuración propia de la app
    public class Config
    {
        public string Lang { get; set; }         // código del idioma; vacío = según Windows
        public bool AutoCheck { get; set; }      // preguntar a GitHub por versiones nuevas al abrir; apagado de fábrica
        public string Theme { get; set; }
        public bool FollowWindows { get; set; }  // alterna claro/noche del mismo color según Windows
        public bool Agent { get; set; }          // lanzador / teclado en segundo plano
        public bool Launcher { get; set; }
        public bool WinKey { get; set; }
        public bool AltSpace { get; set; }
        public int Columns { get; set; }
        public int IconSize { get; set; }
        public bool Labels { get; set; }
        public bool SortByUse { get; set; }
        public List<string> Hidden { get; set; }
        public List<string> Pinned { get; set; }
        public Dictionary<string, int> Uses { get; set; }
        public bool Keys { get; set; }
        public Dictionary<string, string> KeyMap { get; set; }
        public List<string> KeyExclude { get; set; }
        public Config()
        {
            Theme = "auto"; Columns = 8; IconSize = 64; Labels = true; Launcher = true; WinKey = false; AltSpace = true;
            Hidden = new List<string>(); Pinned = new List<string>(); Uses = new Dictionary<string, int>();
            KeyMap = new Dictionary<string, string>();
            KeyExclude = new List<string> { "acad", "revit", "sketchup", "excel", "spyder", "pythonw", "code" };
        }
        public static Config Load()
        {
            var c = Json.Load<Config>(Paths.Config);
            if (c.Theme == "auto") { c.Theme = "xazul-noche"; c.FollowWindows = false; }     // la primera vez que se abre
            else if (c.Theme == "claro") c.Theme = "verde-claro"; else if (c.Theme == "oscuro") c.Theme = "verde-noche";
            return c;
        }
        public void Save() { Json.Save(Paths.Config, this); }
    }
}
