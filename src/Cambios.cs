// Nítido — vigila lo que ya aplicó: qué ajustes cambiaron por fuera, qué apps volvieron, y mide el equipo antes y después.
using System;
using System.Collections.Generic;
using System.Diagnostics.Eventing.Reader;
using System.IO;
using System.Linq;
using System.Management;
using System.Text;
using System.Text.RegularExpressions;

namespace Nitido
{
    // Lo que Nítido recuerda entre una vez y otra. Vive en tu carpeta y solo sirve para avisarte; nada de aquí se ejecuta.
    public class Estado
    {
        public string Build { get; set; }            // compilación de Windows la última vez que se abrió Nítido
        public string BuildBefore { get; set; }      // la anterior, si cambió
        public string BuildWhen { get; set; }
        public List<string> Ignored { get; set; }    // cambios que la persona decidió dejar así
        public List<string> RemovedApps { get; set; }
        public List<Medida> Measures { get; set; }   // la primera es el "antes"; la última, el "después"
        public Estado() { Ignored = new List<string>(); RemovedApps = new List<string>(); Measures = new List<Medida>(); }

        static readonly object gate = new object();
        static string File { get { return Path.Combine(Paths.Data, "estado.json"); } }
        public static Estado Load() { lock (gate) { var e = Json.Load<Estado>(File); if (e.Ignored == null) e.Ignored = new List<string>(); if (e.RemovedApps == null) e.RemovedApps = new List<string>(); if (e.Measures == null) e.Measures = new List<Medida>(); return e; } }
        public static Estado Edit(Action<Estado> change) { lock (gate) { var e = Load(); change(e); Json.Save(File, e); return e; } }
    }

    public class Drift
    {
        public class Diff { public string What; public object Left, Now; }
        public class Item { public Tweak Tweak; public Entry Entry; public List<Diff> Diffs = new List<Diff>(); public string Key { get { return Tweak.Id + "|" + Entry.When; } } }
        public class Result { public List<Item> Tweaks = new List<Item>(); public List<Bloat> Apps = new List<Bloat>(); public int Kept; public bool Updated; public string From, To; }

        // Compara lo que Nítido dejó con lo que hay ahora. Solo mira los valores que él mismo cambió y que no se han deshecho.
        public static List<Item> Tweaks(ICollection<string> ignored, out int kept)
        {
            var l = new List<Item>(); kept = 0;
            foreach (var t in Catalog.All)
            {
                var e = Engine.Last(t.Id); if (e == null || e.Undone || e.Id != t.Id || !t.Applies) continue;
                var it = new Item { Tweak = t, Entry = e };
                foreach (var r in t.Regs) if (e.Changes.Any(c => c.Type == "reg" && c.Root == r.Root && c.Path == r.Path && c.Name == r.Name) && !r.Matches()) it.Diffs.Add(new Diff { What = r.Name, Left = r.On, Now = Reg.Get(r.Root, r.Path, r.Name) });
                foreach (var s in t.Svcs) { int n = Svc.Start(s.Name); if (n >= 0 && n != s.On && e.Changes.Any(c => c.Type == "svc" && c.Name == s.Name)) it.Diffs.Add(new Diff { What = s.Name, Left = s.On, Now = n }); }
                foreach (var k in t.Tasks) if (e.Changes.Any(c => c.Type == "task" && c.Name == k) && SchTask.Enabled(k) == true) it.Diffs.Add(new Diff { What = k.Substring(k.LastIndexOf('\\') + 1), Left = L.T("apagada"), Now = L.T("encendida") });
                if (it.Diffs.Count == 0) kept++; else if (!ignored.Contains(it.Key)) l.Add(it);
            }
            return l;
        }

        // Los paquetes instalados de tu usuario, leídos del registro: es instantáneo y no abre PowerShell.
        const string PKG = @"Software\Classes\Local Settings\Software\Microsoft\Windows\CurrentVersion\AppModel\Repository\Packages";
        public static HashSet<string> Installed()
        {
            var h = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            try { using (var k = Reg.Open("HKCU", PKG, false)) if (k != null) foreach (var n in k.GetSubKeyNames()) { int i = n.IndexOf('_'); if (i > 0) h.Add(n.Substring(0, i)); } } catch { }
            return h;
        }
        public static List<Bloat> Apps(ICollection<string> removed)
        {
            if (removed.Count == 0) return new List<Bloat>(); var have = Installed();
            return Bloat.All.Where(b => removed.Contains(b.Pkg) && have.Contains(b.Pkg)).ToList();
        }

        public static Result Check()
        {
            string now = Sys.FullBuild; var r = new Result { To = now };
            var st = Estado.Load();
            if (st.Build != now) { r.Updated = !string.IsNullOrEmpty(st.Build); st = Estado.Edit(e => { if (!string.IsNullOrEmpty(e.Build)) { e.BuildBefore = e.Build; e.BuildWhen = DateTime.Now.ToString("yyyy-MM-dd"); } e.Build = now; }); }
            DateTime d; if (!string.IsNullOrEmpty(st.BuildBefore) && DateTime.TryParse(st.BuildWhen, out d) && (DateTime.Now - d).TotalDays < 30) r.From = st.BuildBefore;
            r.Tweaks = Tweaks(st.Ignored, out r.Kept); r.Apps = Apps(st.RemovedApps); return r;
        }
    }

    // ---------------------------------------------------------------- medición
    public class Medida
    {
        public string When { get; set; }
        public string Build { get; set; }
        public double Ram { get; set; }          // MB en uso, valor del medio de la muestra
        public double RamTotal { get; set; }
        public double Cpu { get; set; }
        public int Procs { get; set; }
        public int Servs { get; set; }           // -1 = no se pudo leer
        public int Starts { get; set; }
        public double Boot { get; set; }         // segundos según Windows; -1 = no hay registro
        public string BootWhen { get; set; }
        public double Free { get; set; }         // MB libres en la unidad de Windows
        public double Up { get; set; }           // minutos encendido
    }

    public class MedidaFila { public string Name, Before, After, Change; public int Verdict; }   // -1 mejor, 0 sin cambio apreciable, 1 peor, 2 sin dato

    public static class Medir
    {
#if TEST
        public static int Seconds = 3;
#else
        public const int Seconds = 30;
#endif
        static double Mid(List<double> v) { if (v.Count == 0) return 0; v.Sort(); int n = v.Count; return n % 2 == 1 ? v[n / 2] : (v[n / 2 - 1] + v[n / 2]) / 2; }

        // Una sola lectura engaña: la memoria sube y baja a cada segundo. Se toma el valor del medio de la muestra.
        public static Medida Take(Action<string> line)
        {
            var p = new Perf(); p.Read(); var ram = new List<double>(); var cpu = new List<double>(); double total = 0;
            for (int i = 0; i < Seconds; i++)
            {
                System.Threading.Thread.Sleep(1000); var s = p.Read(); ram.Add(s.RamUsed / 1048576.0); cpu.Add(s.Cpu); total = s.RamTotal / 1048576.0;
                if (line != null && i % 5 == 0) line(string.Format(L.T("Midiendo: quedan {0} segundos. No abras nada mientras tanto."), Seconds - i));
            }
            var m = new Medida { When = DateTime.Now.ToString("yyyy-MM-dd HH:mm"), Build = Sys.FullBuild, Ram = Math.Round(Mid(ram)), RamTotal = Math.Round(total), Cpu = Math.Round(Mid(cpu), 1), Servs = -1, Boot = -1 };
            var ps = System.Diagnostics.Process.GetProcesses(); m.Procs = ps.Length; foreach (var x in ps) x.Dispose();
            try { using (var q = new ManagementObjectSearcher("SELECT Name FROM Win32_Service WHERE State='Running'")) m.Servs = q.Get().Count; } catch (Exception ex) { Log.Write("Medir servicios: " + ex.Message); }
            try { m.Starts = Startup.List().Count(x => x.On && !x.Missing); } catch { }
            try { m.Free = Math.Round(Cleaner.FreeSpace() / 1048576.0); } catch { }
            DateTime at; double b = LastBoot(out at); if (b > 0) { m.Boot = b; m.BootWhen = at.ToString("yyyy-MM-dd HH:mm:ss"); }
            m.Up = Math.Round(UpMinutes()); return m;
        }

        // Windows anota cuánto tardó cada arranque hasta quedar tranquilo (evento 100). En algunos equipos no existe, y entonces no se inventa.
        public static double LastBoot(out DateTime at)
        {
            at = DateTime.MinValue; try { return ReadBoot(ref at); } catch (Exception ex) { Log.Write("Medir arranque: " + ex.Message); return -1; }
        }
        static double ReadBoot(ref DateTime at)
        {
            var q = new EventLogQuery("Microsoft-Windows-Diagnostics-Performance/Operational", PathType.LogName, "*[System[EventID=100]]") { ReverseDirection = true };
            using (var r = new EventLogReader(q)) using (var e = r.ReadEvent()) { if (e == null) return -1; if (e.TimeCreated.HasValue) at = e.TimeCreated.Value; return ParseBoot(e.ToXml()); }
        }
        public static double ParseBoot(string xml) { var m = Regex.Match(xml ?? "", @"Name=['""]BootTime['""]>\s*(\d+)\s*<"); double ms; return m.Success && double.TryParse(m.Groups[1].Value, out ms) && ms > 0 ? Math.Round(ms / 1000, 1) : -1; }
        // Con Inicio rápido, Windows cree que nunca se apagó. Por eso también se mira cuándo fue el último encendido.
        public static double UpMinutes() { double u = ((uint)Environment.TickCount) / 60000.0; DateTime at; if (LastBoot(out at) > 0) { double b = (DateTime.Now - at).TotalMinutes; if (b >= 0 && b < u) u = b; } return u; }

        static MedidaFila Row(string n, double a, double b, double min, bool moreIsGood, Func<double, string> f)
        {
            double d = b - a; int v = Math.Abs(d) < min ? 0 : (d < 0) == !moreIsGood ? -1 : 1;
            return new MedidaFila { Name = n, Before = f(a), After = f(b), Verdict = v, Change = v == 0 ? L.T("Sin cambio apreciable") : (d > 0 ? "+" : "−") + f(Math.Abs(d)) };
        }
        static string Mb(double m) { return Sys.Size((long)(m * 1048576)); }

        // Cada dato tiene un mínimo para contar como cambio, porque dos mediciones del mismo PC nunca salen idénticas.
        public static List<MedidaFila> Compare(Medida a, Medida b)
        {
            Func<double, string> n = x => x.ToString("0"); var l = new List<MedidaFila>();
            l.Add(Row(L.T("Memoria en uso"), a.Ram, b.Ram, Math.Max(200, a.Ram * .05), false, Mb));
            l.Add(Row(L.T("Procesos"), a.Procs, b.Procs, 8, false, n));
            if (a.Servs >= 0 && b.Servs >= 0) l.Add(Row(L.T("Servicios funcionando"), a.Servs, b.Servs, 4, false, n));
            l.Add(Row(L.T("Programas que abren con Windows"), a.Starts, b.Starts, 1, false, n));
            if (a.Boot > 0 && b.Boot > 0 && a.BootWhen != b.BootWhen) l.Add(Row(L.T("Arranque hasta quedar en calma"), a.Boot, b.Boot, Math.Max(3, a.Boot * .1), false, x => x.ToString("0") + " s"));
            else l.Add(new MedidaFila { Name = L.T("Arranque hasta quedar en calma"), Before = a.Boot > 0 ? a.Boot.ToString("0") + " s" : "—", After = "—", Verdict = 2, Change = a.Boot > 0 && b.Boot > 0 ? L.T("Falta reiniciar") : L.T("Windows no lo registró") });
            l.Add(Row(L.T("Espacio libre"), a.Free, b.Free, 500, true, Mb));
            return l;
        }
        // Lo que haría injusta la comparación. Mejor decirlo que mostrar un número bonito.
        public static List<string> Warnings(Medida a, Medida b)
        {
            var l = new List<string>();
            if (a.Up < 5 || b.Up < 5) l.Add(L.T("Una de las mediciones se hizo antes de 5 minutos de encendido, cuando Windows todavía está cargando cosas."));
            else if (Math.Max(a.Up, b.Up) > 120 && Math.Max(a.Up, b.Up) > 6 * Math.Min(a.Up, b.Up)) l.Add(L.T("Una se hizo recién encendido y la otra después de horas de uso. Para comparar bien, mide las dos unos minutos después de reiniciar."));
            if (a.Cpu > 15 || b.Cpu > 15) l.Add(L.T("El procesador estaba trabajando durante la medición. Cierra tus programas y repite."));
            if (a.Build != b.Build) l.Add(L.T("Windows se actualizó entre las dos mediciones, así que parte del cambio puede venir de ahí."));
            return l;
        }
        public static string Text(Medida a, Medida b)
        {
            var sb = new StringBuilder(); sb.AppendLine(L.App + " " + Reporte.Version + " · " + Sys.OsName + " (" + b.Build + ") · " + Mb(b.RamTotal) + " RAM"); sb.AppendLine(a.When + " → " + b.When);
            foreach (var r in Compare(a, b)) sb.AppendLine(r.Name + ": " + r.Before + " → " + r.After + " (" + r.Change + ")"); foreach (var w in Warnings(a, b)) sb.AppendLine("* " + w); return sb.ToString().TrimEnd();
        }
    }
}
