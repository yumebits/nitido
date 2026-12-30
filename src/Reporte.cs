// Nítido — reporte de fallas y aviso de versiones. Nada se envía solo: el usuario ve el texto, lo copia y decide dónde pegarlo.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;

namespace Nitido
{
    public static class Reporte
    {
        public static readonly string[] Files = { "falla.md", "idea.md", "traduccion.md" };
        public static string Version { get { var v = Assembly.GetExecutingAssembly().GetName().Version; return v.Major + "." + v.Minor + (v.Build > 0 ? "." + v.Build : ""); } }

        // Quita lo que podría identificar a la persona: usuario, nombre del equipo, correos, IP y direcciones MAC.
        public static string Clean(string t)
        {
            if (string.IsNullOrEmpty(t)) return "";
            string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            if (home.Length > 3) t = Replace(t, home, "%USERPROFILE%");
            t = Regex.Replace(t, @"([A-Za-z]:\\Users\\)[^\\\r\n""]+", "$1<user>", RegexOptions.IgnoreCase);
            foreach (string s in new[] { Environment.UserName, Environment.MachineName }) if (s.Length > 2) t = Regex.Replace(t, @"(?<![\p{L}\p{N}])" + Regex.Escape(s) + @"(?![\p{L}\p{N}])", "<user>", RegexOptions.IgnoreCase);
            t = Regex.Replace(t, @"[\w.+-]+@[\w-]+\.[\w.-]+", "<email>");
            t = Regex.Replace(t, @"\b(?:[0-9A-F]{2}[-:]){5}[0-9A-F]{2}\b", "<mac>", RegexOptions.IgnoreCase);
            t = Regex.Replace(t, @"\b(?:\d{1,3}\.){3}\d{1,3}\b", "<ip>");
            return Regex.Replace(t, @"S-1-5-21-[\d-]+", "<sid>");
        }
        static string Replace(string t, string a, string b) { return Regex.Replace(t, Regex.Escape(a), b.Replace("$", "$$"), RegexOptions.IgnoreCase); }

        // Los datos técnicos van en inglés a propósito: así los entiende cualquiera que ayude en el proyecto.
        public static string Tech(bool admin, string error)
        {
            var sb = new StringBuilder(); double ram = 0; try { ram = new Perf().Read().RamTotal / 1073741824.0; } catch { }
            sb.AppendLine("Nitido " + Version + " | " + Sys.OsName + " | build " + Sys.Build + " | UI " + System.Globalization.CultureInfo.InstalledUICulture.Name + " | app " + L.Code + " | admin " + (admin ? "yes" : "no") + " | RAM " + ram.ToString("0") + " GB");
            sb.AppendLine("Active tweaks: " + string.Join(", ", Catalog.Of(null).Where(t => { try { return t.IsOn(); } catch { return false; } }).Select(t => t.Id).ToArray()));
            if (!string.IsNullOrEmpty(error)) { sb.AppendLine(); sb.AppendLine("Last job:"); sb.AppendLine(error.Trim()); }
            try
            {
                var all = File.ReadAllLines(Paths.Log); sb.AppendLine(); sb.AppendLine("Log:");
                foreach (string s in all.Skip(Math.Max(0, all.Length - 25))) sb.AppendLine(s.Length > 300 ? s.Substring(0, 300) + "…" : s);
            }
            catch { }
            return Clean(sb.ToString()).TrimEnd();
        }
        public static string Build(string text, string tech) { return (text ?? "").Trim() + (string.IsNullOrEmpty(tech) ? "" : "\r\n\r\n```\r\n" + tech + "\r\n```\r\n"); }
    }

    public static class Updates
    {
        public class Found { public Version Number; public string Tag; }
        public static string Page { get { return "https://github.com/" + Info.Repo + "/releases/latest"; } }
        public static Version Parse(string tag) { var m = Regex.Match(tag ?? "", @"^v?(\d+)\.(\d+)(?:\.(\d+))?$"); return m.Success ? new Version(int.Parse(m.Groups[1].Value), int.Parse(m.Groups[2].Value), m.Groups[3].Success ? int.Parse(m.Groups[3].Value) : 0) : null; }
        // Solo pregunta el número de la última versión. No descarga ni instala nada. null = ya tienes la última.
        public static Found Check()
        {
            ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072;   // TLS 1.2
            var q = (HttpWebRequest)WebRequest.Create("https://api.github.com/repos/" + Info.Repo + "/releases/latest"); q.UserAgent = "Nitido"; q.Accept = "application/vnd.github+json"; q.Timeout = 8000;
            string t; using (var r = q.GetResponse()) using (var s = new StreamReader(r.GetResponseStream(), Encoding.UTF8)) t = s.ReadToEnd();
            object tag; Json.From<Dictionary<string, object>>(t).TryGetValue("tag_name", out tag); return Newer(tag as string);
        }
        public static Found Newer(string tag)
        {
            var v = Parse(tag); if (v == null) throw new FormatException(L.T("GitHub no entregó un número de versión válido.")); var me = Assembly.GetExecutingAssembly().GetName().Version;
            return v > new Version(me.Major, me.Minor, Math.Max(0, me.Build)) ? new Found { Number = v, Tag = tag } : null;
        }
    }
}
