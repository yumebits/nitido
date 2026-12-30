// Nítido — por qué un PC puede estar lento, con lo que Windows ya sabe de sí mismo. Solo lee.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Management;
using System.Runtime.InteropServices;

namespace Nitido
{
    public class Hallazgo { public string Id, Title, Text, Button, Go; public int Level; }   // 2 importante, 1 revisar, 0 bien

    // Los datos crudos van aparte de las reglas, para poder probar las reglas sin tener ese PC.
    public class Equipo
    {
        public string DiskKind = ""; public bool DiskSick; public long Free = -1, Size; public double RamGb, RamUse, Cpu; public string RamTop = "", CpuTop = ""; public int Starts; public double UpDays; public bool Pending, Saver, BasicGpu; public int OtherAv, Blocks;
        public int Hz, MaxHz; public string Screen = "";
    }

    public static class Diagnostico
    {
        static IEnumerable<ManagementObject> Q(string scope, string query) { using (var s = new ManagementObjectSearcher(scope, query)) return s.Get().Cast<ManagementObject>().ToList(); }
        static void Try(string what, Action a) { try { a(); } catch (Exception ex) { Log.Write("Diagnóstico " + what + ": " + ex.Message); } }

        public static Equipo Read(Perf perf)
        {
            var e = new Equipo(); string win = Environment.GetFolderPath(Environment.SpecialFolder.Windows); const string ST = @"\\.\root\Microsoft\Windows\Storage";
            Try("disco", delegate
            {
                char c = win[0]; var part = Q(ST, "SELECT DiskNumber FROM MSFT_Partition WHERE DriveLetter='" + c + "'").FirstOrDefault(); if (part == null) return; string n = Convert.ToString(part["DiskNumber"]);
                foreach (var d in Q(ST, "SELECT DeviceId, MediaType, HealthStatus FROM MSFT_PhysicalDisk")) { int h = Convert.ToInt32(d["HealthStatus"]); if (h == 1 || h == 2) e.DiskSick = true; if (Convert.ToString(d["DeviceId"]) == n) { int m = Convert.ToInt32(d["MediaType"]); e.DiskKind = m == 3 ? "HDD" : m == 4 ? "SSD" : ""; } }
            });
            Try("espacio", delegate { var d = new DriveInfo(Path.GetPathRoot(win)); e.Free = d.AvailableFreeSpace; e.Size = d.TotalSize; });
            Try("memoria", delegate
            {
                perf.Read(); perf.Processes(true); var cpu = new List<double>(); Sample s = null; for (int i = 0; i < 4; i++) { System.Threading.Thread.Sleep(700); s = perf.Read(); cpu.Add(s.Cpu); } cpu.Sort(); e.Cpu = cpu[1];
                e.RamGb = s.RamTotal / 1073741824.0; e.RamUse = s.Ram; var p = perf.Processes(true).Where(x => !x.Critical).ToList(); e.RamTop = string.Join(L.Sep, p.Take(3).Select(x => x.Name + " (" + x.MemText + ")").ToArray()); var c = p.OrderByDescending(x => x.Cpu).FirstOrDefault(); if (c != null && c.Cpu > 5) e.CpuTop = c.Name;
            });
            Try("arranque", delegate { e.Starts = Startup.List().Count(x => x.On && !x.Missing); });
            Try("encendido", delegate { e.UpDays = ((uint)Environment.TickCount) / 86400000.0; });
            Try("reinicio", delegate { e.Pending = Reg.KeyExists("HKLM", @"SOFTWARE\Microsoft\Windows\CurrentVersion\WindowsUpdate\Auto Update\RebootRequired") || Reg.KeyExists("HKLM", @"SOFTWARE\Microsoft\Windows\CurrentVersion\Component Based Servicing\RebootPending"); });
            Try("energía", delegate { e.Saver = Power.Plans().Any(p => p.Active && p.Guid.Equals("a1841308-3541-4fab-bc81-f71556f20b4a", StringComparison.OrdinalIgnoreCase)); });
            Try("gráfica", delegate { var l = Q(@"\\.\root\cimv2", "SELECT Name, PNPDeviceID FROM Win32_VideoController").ToList(); e.BasicGpu = l.Count > 0 && l.All(g => Convert.ToString(g["Name"]).IndexOf("Basic Display", StringComparison.OrdinalIgnoreCase) >= 0); });
            Try("antivirus", delegate { e.OtherAv = Q(@"\\.\root\SecurityCenter2", "SELECT displayName FROM AntiVirusProduct").Select(a => Convert.ToString(a["displayName"])).Where(a => a.Length > 0 && a.IndexOf("Defender", StringComparison.OrdinalIgnoreCase) < 0).Distinct().Count(); });
            Try("pantalla", delegate { Pantalla.Read(e); });
            Try("bloqueos", delegate { if (Rescate.Owner() == null) e.Blocks = Rescate.Scan().Count(b => b.Pick); });
            return e;
        }

        static Hallazgo H(int level, string id, string title, string text, string button = null, string go = null) { return new Hallazgo { Level = level, Id = id, Title = title, Text = text, Button = button, Go = go }; }
        public static List<Hallazgo> Rules(Equipo e)
        {
            var l = new List<Hallazgo>();
            if (e.DiskSick) l.Add(H(2, "salud", L.T("Un disco avisa que está fallando"), L.T("Respalda tus archivos hoy, antes de seguir probando cosas. Después, cambia ese disco."), L.T("Revisar el disco"), "reparar"));
            if (e.DiskKind == "HDD") l.Add(H(2, "hdd", L.T("Windows está en un disco mecánico"), L.T("Suele ser lo que más frena a un PC: todo espera a que el disco gire y busque. Cambiarlo por un SSD se nota mucho más que cualquier ajuste.")));
            if (e.Free >= 0 && e.Size > 0 && (e.Free < 10L << 30 || e.Free < e.Size / 20)) l.Add(H(2, "lleno", string.Format(L.T("Queda poco espacio: {0} libres"), Sys.Size(e.Free)), L.T("Windows necesita espacio para trabajar y actualizarse. Con el disco casi lleno, todo se pone lento y las actualizaciones fallan."), L.T("Ir a Limpieza"), "limpieza"));
            else if (e.Free >= 0 && e.Size > 0 && e.Free < e.Size / 10) l.Add(H(1, "lleno", string.Format(L.T("Queda poco espacio: {0} libres"), Sys.Size(e.Free)), L.T("Todavía alcanza, pero conviene liberar algo antes de la próxima actualización grande."), L.T("Ir a Limpieza"), "limpieza"));
            if (e.RamGb > 0 && e.RamGb < 5) l.Add(H(2, "ram", string.Format(L.T("Hay poca memoria: {0} GB"), Math.Round(e.RamGb)), L.T("Windows ocupa buena parte solo para funcionar. Ayuda usar el modo PC modesto y pocas pestañas; agregar memoria ayuda más, si tu equipo lo permite.") + (e.RamTop.Length > 0 ? " " + string.Format(L.T("Lo que más ocupa ahora: {0}."), e.RamTop) : ""), L.T("Ver qué la usa"), "rendimiento"));
            else if (e.RamUse >= 85) l.Add(H(2, "ram", string.Format(L.T("La memoria está casi llena: {0} %"), Math.Round(e.RamUse)), L.T("Cuando se acaba, Windows usa el disco en su lugar, que es mucho más lento.") + (e.RamTop.Length > 0 ? " " + string.Format(L.T("Lo que más ocupa ahora: {0}."), e.RamTop) : ""), L.T("Ver qué la usa"), "rendimiento"));
            if (e.Cpu >= 50) l.Add(H(1, "cpu", string.Format(L.T("El procesador está ocupado: {0} %"), Math.Round(e.Cpu)), (e.CpuTop.Length > 0 ? string.Format(L.T("El que más lo usa ahora es {0}."), e.CpuTop) + " " : "") + L.T("Si acabas de encender el PC o se está actualizando, espera unos minutos y revisa de nuevo."), L.T("Ver qué lo usa"), "rendimiento"));
            if (e.Hz > 0 && e.MaxHz >= e.Hz + 20) l.Add(H(1, "hz", string.Format(L.T("Tu pantalla está a {0} Hz y puede llegar a {1}"), e.Hz, e.MaxHz), L.T("Más Hz son más imágenes por segundo: el mouse, las ventanas y los juegos se ven más fluidos. En una laptop, también gasta más batería.") + (e.Screen.Length > 0 ? " (" + e.Screen + ")" : ""), L.T("Cambiarlo"), "ms-settings:display-advanced"));
            if (e.BasicGpu) l.Add(H(2, "gpu", L.T("Falta el driver de la gráfica"), L.T("Windows está usando uno básico, sin aceleración. Descarga el correcto desde la página de NVIDIA, AMD, Intel o de la marca de tu equipo."), L.T("Buscar en Windows Update"), "ms-settings:windowsupdate"));
            if (e.Blocks > 0) l.Add(H(2, "bloqueos", e.Blocks == 1 ? L.T("Quedó un bloqueo puesto por otro programa") : string.Format(L.T("Quedaron {0} bloqueos puestos por otros programas"), e.Blocks), L.T("Afectan a Windows Update, la protección u otras partes importantes de Windows. Puedes ver cuáles son y quitarlos."), L.T("Ver cuáles"), "rescate"));
            if (e.OtherAv >= 2) l.Add(H(1, "av", L.T("Hay más de un antivirus instalado"), L.T("Revisan lo mismo dos veces y a veces se estorban. Deja uno solo; el que trae Windows es suficiente para la mayoría."), L.T("Ver programas"), "apps"));
            if (e.Starts > 8) l.Add(H(1, "arranque", string.Format(L.T("{0} programas se abren junto con Windows"), e.Starts), L.T("Compiten por el disco y la memoria justo al encender. Apaga los que no necesitas al instante; los podrás abrir igual."), L.T("Ir a Arranque"), "arranque"));
            if (e.Pending) l.Add(H(1, "reinicio", L.T("Windows espera un reinicio"), L.T("Hay cambios a medio aplicar. Reinicia antes de sacar conclusiones sobre la velocidad.")));
            else if (e.UpDays > 7) l.Add(H(1, "encendido", string.Format(L.T("Lleva {0} días sin reiniciar"), (int)e.UpDays), L.T("Apagar no siempre cuenta: con Inicio rápido, Windows guarda su estado. Usa Reiniciar para empezar limpio.")));
            if (e.Saver) l.Add(H(1, "energia", L.T("Está activo el plan de ahorro de energía"), L.T("Limita el procesador a propósito. Sirve con batería; enchufado, conviene Equilibrado."), L.T("Cambiar el plan"), "plan"));
            return l.OrderByDescending(x => x.Level).ToList();
        }
        // Lo que se miró y está bien, para que también se sepa.
        public static List<string> Fine(Equipo e, List<Hallazgo> bad)
        {
            var l = new List<string>(); Func<string, bool> no = id => bad.All(b => b.Id != id);
            if (e.DiskKind == "SSD" && no("salud")) l.Add(L.T("disco SSD")); if (no("lleno") && e.Free >= 0) l.Add(L.T("espacio libre")); if (no("ram") && e.RamGb > 0) l.Add(L.T("memoria")); if (no("cpu")) l.Add(L.T("procesador"));
            if (e.Hz > 0 && no("hz")) l.Add(L.T("pantalla")); if (no("arranque")) l.Add(L.T("programas al inicio")); if (no("reinicio") && no("encendido")) l.Add(L.T("reinicios")); return l;
        }

        // 1 = encendida, 0 = apagada, -1 = Windows no lo dice.
        public static int MemoryIntegrity()
        {
            try { foreach (var o in Q(@"\\.\root\Microsoft\Windows\DeviceGuard", "SELECT SecurityServicesRunning FROM Win32_DeviceGuard")) { var a = o["SecurityServicesRunning"] as Array; if (a != null) return a.Cast<object>().Any(x => Convert.ToInt32(x) == 2) ? 1 : 0; } } catch (Exception ex) { Log.Write("Integridad de memoria: " + ex.Message); }
            return -1;
        }
    }

    // Cuántas veces por segundo se dibuja cada pantalla, y cuántas podría con la misma resolución.
    static class Pantalla
    {
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        struct DEVMODE
        {
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string Name; public short Spec, Drv, Size, Extra; public int Fields, X, Y, Orient, Fixed; public short Color, Duplex, YRes, TT, Collate;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string Form; public short LogPixels; public int Bits, W, H, Flags, Hz, a, b, c, d, e, f, g, h;
        }
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        struct DEV { public int cb; [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string Name; [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string Text; public int State; [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string Id; [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string Key; }
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern bool EnumDisplayDevices(string dev, uint i, ref DEV d, uint flags);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern bool EnumDisplaySettings(string dev, int mode, ref DEVMODE m);
        public static void Read(Equipo e)
        {
            for (uint i = 0; i < 16; i++)
            {
                var d = new DEV(); d.cb = Marshal.SizeOf(typeof(DEV)); if (!EnumDisplayDevices(null, i, ref d, 0)) break; if ((d.State & 1) == 0) continue;
                var now = new DEVMODE(); now.Size = (short)Marshal.SizeOf(typeof(DEVMODE)); if (!EnumDisplaySettings(d.Name, -1, ref now) || now.Hz < 24) continue; int max = now.Hz;
                for (int k = 0; k < 4000; k++) { var m = new DEVMODE(); m.Size = (short)Marshal.SizeOf(typeof(DEVMODE)); if (!EnumDisplaySettings(d.Name, k, ref m)) break; if (m.W == now.W && m.H == now.H && m.Bits == now.Bits && (m.Flags & 2) == 0 && m.Hz > max) max = m.Hz; }
                if (e.Hz == 0 || max - now.Hz > e.MaxHz - e.Hz) { e.Hz = now.Hz; e.MaxHz = max; e.Screen = now.W + " × " + now.H; }
            }
        }
    }
}
