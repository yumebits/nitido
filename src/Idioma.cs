// Nítido — idiomas. El texto original está en español dentro del código; cada archivo idiomas\xx.txt trae sus traducciones.
// Para agregar un idioma: copia en.txt con otro código (por ejemplo ja.txt), traduce las líneas que parten con ">" y compila.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;

namespace Nitido
{
    public static class L
    {
        static readonly Dictionary<string, string> names = new Dictionary<string, string> { { "es", "Español" }, { "en", "English" }, { "zh", "简体中文" }, { "ja", "日本語" }, { "ko", "한국어" }, { "pt", "Português" }, { "fr", "Français" }, { "de", "Deutsch" } };
        static Dictionary<string, string> d; static string code; static readonly object gate = new object();
        const string PRE = "idioma.", POST = ".txt";

        public static string Code { get { Init(); return code; } }
        public static string App { get { return Code == "es" ? "Nítido" : "Nitido"; } }      // la tilde solo va en español
        public static List<string> Codes { get { var l = new List<string> { "es" }; l.AddRange(Assembly.GetExecutingAssembly().GetManifestResourceNames().Where(n => n.StartsWith(PRE) && n.EndsWith(POST)).Select(n => n.Substring(PRE.Length, n.Length - PRE.Length - POST.Length)).OrderBy(x => x)); return l; } }
        public static string NameOf(string c) { string n; return names.TryGetValue(c, out n) ? n : c; }

        // Letra para los idiomas que no usan alfabeto latino. Chino, japonés y coreano comparten signos que se dibujan distinto en cada uno.
        public static string Fonts { get { switch (Code) { case "zh": return ", Microsoft YaHei UI, Noto Sans CJK SC"; case "ja": return ", Yu Gothic UI, Meiryo UI, Noto Sans CJK JP"; case "ko": return ", Malgun Gothic, Noto Sans CJK KR"; default: return ""; } } }
        public static string Sep { get { return Code == "zh" || Code == "ja" ? "\u3001" : ", "; } }   // entre elementos de una lista
        // Signos que el código agrega al final de una frase. Chino y japonés usan los suyos; en japonés y coreano la pregunta ya viene hecha en el texto.
        public static string Dot { get { return Code == "zh" || Code == "ja" ? "\u3002" : "."; } }
        public static string Par { get { return Code == "zh" || Code == "ja" ? "\uFF09" : ")"; } }
        public static string Ask { get { switch (Code) { case "zh": return "\uFF1F"; case "ja": case "ko": return ""; default: return "?"; } } }
        public static System.Windows.Markup.XmlLanguage Xml { get { string c = Code; return System.Windows.Markup.XmlLanguage.GetLanguage(c == "zh" ? "zh-CN" : c == "ja" ? "ja-JP" : c == "ko" ? "ko-KR" : c); } }

        static void Init()
        {
            if (code != null) return;
            lock (gate)
            {
                if (code != null) return;
                code = "es"; string want = null; bool old = File.Exists(Paths.Config);
                try { want = Config.Load().Lang; } catch { }
                // Quien ya usaba Nítido sigue en español. En un equipo nuevo se usa el idioma de Windows y, si no está, inglés.
                if (string.IsNullOrEmpty(want)) want = old ? "es" : CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
                var all = Codes; Use(all.Contains(want) ? want : all.Contains("en") ? "en" : "es");
            }
        }
        public static void Use(string c)
        {
            code = c; d = null; if (c == "es") return;
            using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream(PRE + c + POST)) { if (s == null) { code = "es"; return; } using (var r = new StreamReader(s, Encoding.UTF8)) d = Parse(r.ReadToEnd()); }
        }
        // Formato: una línea "< texto en español" y la siguiente "> traducción". \n es salto de línea.
        public static Dictionary<string, string> Parse(string t)
        {
            var o = new Dictionary<string, string>(); string key = null;
            foreach (string raw in t.Split('\n'))
            {
                string x = raw.TrimEnd('\r');
                if (x.StartsWith("< ")) key = x.Substring(2).Replace("\\n", "\n");
                else if (x.StartsWith("> ") && key != null) { if (x.Length > 2) o[key] = x.Substring(2).Replace("\\n", "\n"); key = null; }
            }
            return o;
        }
        public static string T(string s)
        {
            Init(); string v;
            if (d == null || string.IsNullOrEmpty(s)) return s;
            if (d.TryGetValue(s, out v)) return v;
#if TEST
            lock (Missing) Missing.Add(s);
#endif
            return s;
        }
#if TEST
        public static readonly HashSet<string> Missing = new HashSet<string>();
#endif
    }
}
