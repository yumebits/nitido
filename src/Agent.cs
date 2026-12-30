// Nítido — proceso en segundo plano (sin permisos de administrador): inicio a pantalla completa y teclas F.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using WF = System.Windows.Forms;

namespace Nitido
{
    public static class AgentCtl
    {
        public static string Lnk { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Startup), "Nitido Inicio.lnk"); } }
        public static bool Running { get { return Signal("Ping", false); } }
        public static bool Signal(string name, bool set = true)
        {
            try { using (var e = EventWaitHandle.OpenExisting(@"Local\Nitido." + name)) { if (set) e.Set(); return true; } } catch { return false; }
        }
        // Deja el proceso como pide la configuración. Se lanza mediante el Explorador para que NO herede permisos de administrador:
        // así las apps que abras desde el inicio tampoco los tienen.
        public static void Sync(Config c)
        {
            if (c.Agent && (c.Launcher || c.Keys))
            {
                Shortcut.Create(Lnk, Paths.Exe, "--agente", L.T("Inicio a pantalla completa y teclas de Nítido"));
                if (Running) Signal("Reload"); else Process.Start(Run.Full("explorer.exe"), "\"" + Lnk + "\"");
            }
            else { try { if (File.Exists(Lnk)) File.Delete(Lnk); } catch { } Signal("Exit"); }
        }
    }

    public class KeyAction { public string Id, Name; public ushort Vk; public bool Repeat;
        public static readonly KeyAction[] All = {
            new KeyAction { Id="", Name="Normal" }, new KeyAction { Id="mute", Name=L.T("Silenciar"), Vk=0xAD },
            new KeyAction { Id="voldown", Name=L.T("Bajar volumen"), Vk=0xAE, Repeat=true }, new KeyAction { Id="volup", Name=L.T("Subir volumen"), Vk=0xAF, Repeat=true },
            new KeyAction { Id="play", Name=L.T("Reproducir / pausa"), Vk=0xB3 }, new KeyAction { Id="prev", Name=L.T("Canción anterior"), Vk=0xB1 }, new KeyAction { Id="next", Name=L.T("Canción siguiente"), Vk=0xB0 },
            new KeyAction { Id="dim", Name=L.T("Bajar brillo"), Repeat=true }, new KeyAction { Id="bright", Name=L.T("Subir brillo"), Repeat=true },
            new KeyAction { Id="snip", Name=L.T("Recorte de pantalla") }, new KeyAction { Id="calc", Name=L.T("Calculadora") }, new KeyAction { Id="launcher", Name=L.T("Abrir el inicio") } };
        public static KeyAction Find(string id) { return All.FirstOrDefault(a => a.Id == id); } }

    public class KeyHook : IDisposable
    {
        delegate IntPtr Proc(int n, IntPtr w, IntPtr l);
        [StructLayout(LayoutKind.Sequential)] struct KB { public uint vk, scan, flags, time; public IntPtr extra; }
        [StructLayout(LayoutKind.Sequential)] struct KI { public ushort vk, scan; public uint flags, time; public IntPtr extra; }
        [StructLayout(LayoutKind.Sequential)] struct MI { public int dx, dy; public uint data, flags, time; public IntPtr extra; }
        [StructLayout(LayoutKind.Explicit)] struct UN { [FieldOffset(0)] public KI k; [FieldOffset(0)] public MI m; }
        [StructLayout(LayoutKind.Sequential)] struct INPUT { public uint type; public UN u; }
        [DllImport("user32.dll", SetLastError = true)] static extern IntPtr SetWindowsHookEx(int id, Proc p, IntPtr mod, uint thread);
        [DllImport("user32.dll")] static extern bool UnhookWindowsHookEx(IntPtr h);
        [DllImport("user32.dll")] static extern IntPtr CallNextHookEx(IntPtr h, int n, IntPtr w, IntPtr l);
        [DllImport("user32.dll")] static extern short GetAsyncKeyState(int vk);
        [DllImport("user32.dll")] static extern uint SendInput(uint n, INPUT[] i, int size);
        [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern IntPtr GetModuleHandle(string n);
        static readonly IntPtr TAG = (IntPtr)0x4E495449;
        const ushort MASK = 0xE8;   // tecla sin asignar: evita que Windows abra su propio menú Inicio

        readonly Proc proc; IntPtr hook; public Config Cfg; public Action Toggle; public Action<string> Do; public bool Paused;
        bool winDown, combo; uint winTime; readonly HashSet<uint> held = new HashSet<uint>(); IntPtr lastWnd; bool lastExcluded;

        public KeyHook(Config c) { Cfg = c; proc = Handle; hook = SetWindowsHookEx(13, proc, GetModuleHandle(null), 0); if (hook == IntPtr.Zero) Log.Write("No se instaló el gancho de teclado: " + Marshal.GetLastWin32Error()); }
        public void Dispose() { if (hook != IntPtr.Zero) UnhookWindowsHookEx(hook); hook = IntPtr.Zero; }
        static bool Down(int vk) { return (GetAsyncKeyState(vk) & 0x8000) != 0; }

        static INPUT Key(ushort vk, bool up) { var i = new INPUT { type = 1 }; bool ext = vk == 0x5B || vk == 0x5C || (vk >= 0xAD && vk <= 0xB3); i.u.k = new KI { vk = vk, flags = (up ? 2u : 0) | (ext ? 1u : 0), extra = TAG }; return i; }
        public static void Send(params ushort[] vks)
        {
            var l = new List<INPUT>(); foreach (var v in vks) { l.Add(Key(v, false)); l.Add(Key(v, true)); }
            SendInput((uint)l.Count, l.ToArray(), Marshal.SizeOf(typeof(INPUT)));
        }
        bool Excluded()
        {
            var h = GetForegroundWindow(); if (h == lastWnd) return lastExcluded;
            lastWnd = h; lastExcluded = false;
            try { uint pid; GetWindowThreadProcessId(h, out pid); string n; using (var p = Process.GetProcessById((int)pid)) n = p.ProcessName; lastExcluded = Cfg.KeyExclude.Any(x => n.Equals(x.Trim(), StringComparison.OrdinalIgnoreCase)); } catch { }
            return lastExcluded;
        }
        public void Reset() { lastWnd = IntPtr.Zero; }

        IntPtr Handle(int n, IntPtr w, IntPtr l)
        {
            try
            {
                if (n == 0 && !Paused)
                {
                    var k = (KB)Marshal.PtrToStructure(l, typeof(KB)); bool up = (k.flags & 0x80) != 0;
                    if ((k.flags & 0x10) == 0 && Eat(k, up)) return (IntPtr)1;
                }
            }
            catch (Exception ex) { Log.Write("Teclado: " + ex.Message); }
            return CallNextHookEx(hook, n, w, l);
        }
        // Devuelve true si la tecla se consume.
        bool Eat(KB k, bool up)
        {
            bool win = k.vk == 0x5B || k.vk == 0x5C;
            if (Cfg.Launcher && Cfg.WinKey && win)
            {
                if (!up)
                {
                    if (!winDown || k.time - winTime > 1200) { winDown = true; combo = Down(0x10) || Down(0x11) || Down(0x12); }
                    winTime = k.time; return false;
                }
                bool alone = winDown && !combo; winDown = false;
                if (!alone) return false;
                var seq = new[] { Key(MASK, false), Key(MASK, true), Key((ushort)k.vk, true) };
                SendInput(3, seq, Marshal.SizeOf(typeof(INPUT))); Toggle(); return true;
            }
            if (winDown && !win) combo = true;
            if (Cfg.Launcher && Cfg.AltSpace && k.vk == 0x20)
            {
                if (up) return held.Remove(0x20);
                if (Down(0x12) && !Down(0x11) && !Down(0x10) && !Down(0x5B)) { if (held.Add(0x20)) { Send(MASK); Toggle(); } return true; }
            }
            if (Cfg.Keys && k.vk >= 0x70 && k.vk <= 0x7B)
            {
                if (up) return held.Remove(k.vk);
                bool rep = held.Contains(k.vk);
                if (!rep && (Down(0x10) || Down(0x11) || Down(0x12) || Down(0x5B) || Down(0x5C))) return false;   // Alt+F4, Ctrl+F5, etc. siguen igual
                string id; if (!Cfg.KeyMap.TryGetValue("F" + (k.vk - 0x6F), out id) || string.IsNullOrEmpty(id)) return false;
                if (!rep && Excluded()) return false;
                var a = KeyAction.Find(id); if (a == null) return false;
                held.Add(k.vk);
                if (rep && !a.Repeat) return true;
                if (a.Vk != 0) Send(a.Vk); else Do(a.Id);
                return true;
            }
            return false;
        }
    }

    public class LItem
    {
        public string Name { get; set; } public string Id { get; set; } public ImageSource Icon { get; set; } public string Key, Initials; public bool Pinned { get; set; }
        public static string Norm(string s)
        {
            var sb = new StringBuilder(); foreach (char c in s.Normalize(NormalizationForm.FormD)) if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark) sb.Append(char.ToLowerInvariant(c));
            return sb.ToString();
        }
        public LItem Index() { Key = Norm(Name); Initials = new string(Regex.Split(Key, @"[^a-z0-9]+").Where(x => x.Length > 0).Select(x => x[0]).ToArray()); return this; }
        public int Score(string q)
        {
            if (Key == q) return 100; if (Key.StartsWith(q)) return 80; if (Regex.IsMatch(Key, @"(^|[^a-z0-9])" + Regex.Escape(q))) return 60;
            if (Initials.StartsWith(q)) return 50; if (Key.Contains(q)) return 40; return 0;
        }
    }

    public static class AppList
    {
        [ComImport, Guid("bcc18b79-ba16-442f-80c4-8a59c30c463b"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IShellItemImageFactory { [PreserveSig] int GetImage(SIZE size, int flags, out IntPtr bmp); }
        [StructLayout(LayoutKind.Sequential)] struct SIZE { public int cx, cy; }
        [DllImport("shell32.dll", CharSet = CharSet.Unicode, PreserveSig = false)] static extern void SHCreateItemFromParsingName(string path, IntPtr bc, [In] ref Guid iid, [MarshalAs(UnmanagedType.Interface)] out IShellItemImageFactory f);
        [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr h);

        public static List<LItem> Load()
        {
            var l = new List<LItem>();
            try
            {
                object f = Com.Call(Com.New("Shell.Application"), "NameSpace", "shell:AppsFolder");
                if (f != null)
                {
                    object items = Com.Call(f, "Items"); int c = Convert.ToInt32(Com.Get(items, "Count"));
                    for (int k = 0; k < c; k++) { object i = Com.Call(items, "Item", k); string n = Convert.ToString(Com.Get(i, "Name")), p = Convert.ToString(Com.Get(i, "Path")); if (n.Length > 0 && !Junk(n, p)) l.Add(new LItem { Name = n, Id = p }.Index()); }
                }
            }
            catch (Exception ex) { Log.Write("AppsFolder: " + ex.Message); }
            if (l.Count == 0)
                foreach (var d in new[] { Environment.SpecialFolder.CommonPrograms, Environment.SpecialFolder.Programs })
                    try { foreach (var p in Directory.GetFiles(Environment.GetFolderPath(d), "*.lnk", SearchOption.AllDirectories)) { string n = Path.GetFileNameWithoutExtension(p); if (!Junk(n, p)) l.Add(new LItem { Name = n, Id = p }.Index()); } } catch { }
            return l.GroupBy(x => x.Name).Select(x => x.First()).OrderBy(x => x.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
        }
        static bool Junk(string n, string p) { return Regex.IsMatch(n, @"^(uninstall|desinstalar|un-?install)|(readme|release notes|license|website|manual de usuario)$", RegexOptions.IgnoreCase) || p.StartsWith("http", StringComparison.OrdinalIgnoreCase); }
        public static ImageSource Icon(string id, int px)
        {
#if TEST
            return null;
#endif
#pragma warning disable 162
            IntPtr h = IntPtr.Zero;
            try
            {
                var iid = new Guid("bcc18b79-ba16-442f-80c4-8a59c30c463b"); IShellItemImageFactory f;
                SHCreateItemFromParsingName(id.Contains(":\\") && File.Exists(id) ? id : "shell:AppsFolder\\" + id, IntPtr.Zero, ref iid, out f);
                if (f.GetImage(new SIZE { cx = px, cy = px }, 4, out h) != 0) return null;    // SIIGBF_ICONONLY
                var s = Imaging.CreateBitmapSourceFromHBitmap(h, IntPtr.Zero, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions()); s.Freeze(); return s;
            }
            catch { return null; }
            finally { if (h != IntPtr.Zero) DeleteObject(h); }
#pragma warning restore 162
        }
        // Respaldo cuando Windows no entrega ícono: una ficha con la inicial.
        public static ImageSource Letter(string name)
        {
            var g = new DrawingGroup();
            using (var dc = g.Open())
            {
                dc.DrawRoundedRectangle(new SolidColorBrush(Color.FromRgb(64, 72, 78)), null, new Rect(0, 0, 64, 64), 15, 15);
#pragma warning disable 618
                var t = new FormattedText(name.Substring(0, 1).ToUpperInvariant(), CultureInfo.CurrentUICulture, FlowDirection.LeftToRight, new Typeface(Ui.Display, FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal), 30, Brushes.White);
#pragma warning restore 618
                dc.DrawText(t, new Point((64 - t.Width) / 2, (64 - t.Height) / 2));
            }
            var im = new DrawingImage(g); im.Freeze(); return im;
        }
        public static void Launch(string id)
        {
            if (id.Contains(":\\") && File.Exists(id)) Run.Shell(id); else Run.Shell("explorer.exe", "shell:AppsFolder\\" + id);
        }
    }

    public class LauncherWindow : Window
    {
        [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr h);
        public Config Cfg; public List<LItem> Items = new List<LItem>(); List<LItem> view = new List<LItem>();
        readonly TextBox box; readonly ListBox list; readonly Grid root; readonly TextBlock empty, calc; readonly Border calcBox; readonly Image wall; DateTime loaded = DateTime.MinValue; bool loading; public bool Demo;

        public LauncherWindow(Config c)
        {
            Cfg = c; Title = L.T("Nítido · Inicio"); WindowStyle = WindowStyle.None; ResizeMode = ResizeMode.NoResize; ShowInTaskbar = false; Topmost = true;
            Background = new SolidColorBrush(Color.FromRgb(16, 24, 21)); FontFamily = Ui.Text; Language = L.Xml; UseLayoutRounding = true;
            wall = new Image { Stretch = Stretch.UniformToFill };
            box = Ui.Input(L.T("Busca una app o escribe una cuenta"), 460); box.FontSize = 17; box.Padding = Ui.Th(16, 11, 16, 11);
            box.Background = new SolidColorBrush(Color.FromArgb(150, 12, 18, 16)); box.BorderBrush = new SolidColorBrush(Color.FromArgb(90, 255, 255, 255)); box.Foreground = Brushes.White; box.CaretBrush = Brushes.White;
            box.HorizontalAlignment = HorizontalAlignment.Center;
            list = Ui.List("<TextBlock Text='{Binding Name}'/>");
            list.HorizontalAlignment = HorizontalAlignment.Center; list.Focusable = false;
            empty = new TextBlock { Foreground = Brushes.White, FontSize = 15, HorizontalAlignment = HorizontalAlignment.Center, Margin = Ui.Th(0, 60, 0, 0), TextAlignment = TextAlignment.Center, Visibility = Visibility.Collapsed };
            calc = new TextBlock { Foreground = Brushes.White, FontSize = 22, FontFamily = Ui.Display };
            calcBox = new Border { Child = calc, CornerRadius = new CornerRadius(9), Padding = Ui.Th(18, 10, 18, 11), Background = new SolidColorBrush(Color.FromArgb(140, 12, 18, 16)), HorizontalAlignment = HorizontalAlignment.Center, Margin = Ui.Th(0, 14, 0, 0), Visibility = Visibility.Collapsed };
            var body = new Grid { Margin = Ui.Th(48, 54, 48, 24) }; foreach (var h in new[] { GridLength.Auto, GridLength.Auto, new GridLength(1, GridUnitType.Star) }) body.RowDefinitions.Add(new RowDefinition { Height = h });
            body.Children.Add(box); Grid.SetRow(calcBox, 1); body.Children.Add(calcBox); list.Margin = Ui.Th(0, 30, 0, 0); Grid.SetRow(list, 2); body.Children.Add(list); Grid.SetRow(empty, 2); body.Children.Add(empty);
            root = new Grid(); root.Children.Add(wall); root.Children.Add(new Border { Background = new SolidColorBrush(Color.FromArgb(150, 10, 16, 14)) }); root.Children.Add(body); Content = root;
            root.MouseLeftButtonDown += delegate(object s, MouseButtonEventArgs e) { if (!Within(e.OriginalSource, typeof(ListBoxItem)) && !Within(e.OriginalSource, typeof(TextBox)) && !Within(e.OriginalSource, typeof(System.Windows.Controls.Primitives.ScrollBar))) Dismiss(); };
            box.TextChanged += delegate { Filter(); }; PreviewKeyDown += OnKey;
            PreviewKeyUp += delegate(object s, KeyEventArgs e) { if (e.Key == Key.System && (e.SystemKey == Key.LeftAlt || e.SystemKey == Key.RightAlt)) e.Handled = true; };   // que soltar Alt no robe el foco
            list.PreviewMouseLeftButtonUp += delegate(object s, MouseButtonEventArgs e) { var i = ItemAt(e.OriginalSource); if (i != null) Open(i); };
            list.PreviewMouseRightButtonUp += delegate(object s, MouseButtonEventArgs e) { var i = ItemAt(e.OriginalSource); if (i != null) Menu(i); };
            Deactivated += delegate { if (!Demo) Dismiss(); };
            Closing += delegate(object s, System.ComponentModel.CancelEventArgs e) { if (Application.Current != null && !Demo && !exiting) { e.Cancel = true; Dismiss(); } };
        }
        bool exiting; public void Quit() { exiting = true; Close(); }
        static bool Within(object o, Type t) { var d = o as DependencyObject; while (d != null) { if (t.IsInstanceOfType(d)) return true; d = d is Visual ? VisualTreeHelper.GetParent(d) : null; } return false; }
        static LItem ItemAt(object o) { var d = o as DependencyObject; while (d != null) { var l = d as ListBoxItem; if (l != null) return l.DataContext as LItem; d = d is Visual ? VisualTreeHelper.GetParent(d) : null; } return null; }

        public void Configure()
        {
            int cols = Math.Max(4, Math.Min(12, Cfg.Columns)); double icon = Math.Max(32, Math.Min(96, Cfg.IconSize)), cell = Math.Max(icon + 44, 112);
            var f = new FrameworkElementFactory(typeof(WrapPanel)); f.SetValue(WrapPanel.ItemWidthProperty, cell); f.SetValue(FrameworkElement.WidthProperty, cell * cols);
            list.ItemsPanel = new ItemsPanelTemplate(f);
            var t = "<StackPanel Margin='0,8' ToolTip='{Binding Name}'><Image Source='{Binding Icon}' Width='" + icon + "' Height='" + icon + "' RenderOptions.BitmapScalingMode='HighQuality'/>" + (Cfg.Labels ? "<TextBlock Text='{Binding Name}' Foreground='White' FontSize='12.5' HorizontalAlignment='Center' TextAlignment='Center' TextTrimming='CharacterEllipsis' TextWrapping='Wrap' MaxHeight='34' Margin='0,9,0,0'/>" : "") + "</StackPanel>";
            list.ItemTemplate = (DataTemplate)System.Windows.Markup.XamlReader.Parse("<DataTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'>" + t + "</DataTemplate>");
            Filter();
        }
        public void Filter()
        {
            string raw = box.Text.Trim(), q = LItem.Norm(raw); IEnumerable<LItem> s = Items.Where(i => !Cfg.Hidden.Contains(i.Id));
            foreach (var i in Items) i.Pinned = Cfg.Pinned.Contains(i.Id);
            Func<LItem, int> uses = i => { int n; Cfg.Uses.TryGetValue(i.Id, out n); return n; };
            if (q.Length > 0) view = Items.Select(i => new { i, s = i.Score(q) }).Where(x => x.s > 0).OrderByDescending(x => x.s).ThenByDescending(x => uses(x.i)).Select(x => x.i).ToList();   // al buscar, las ocultas también aparecen
            else view = s.OrderByDescending(i => i.Pinned).ThenByDescending(i => Cfg.SortByUse ? uses(i) : 0).ThenBy(i => i.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
            list.ItemsSource = view; list.SelectedIndex = q.Length > 0 && view.Count > 0 ? 0 : -1;
            string r = Calc(raw); calcBox.Visibility = r != null ? Visibility.Visible : Visibility.Collapsed; calc.Text = r == null ? "" : "= " + r;
            empty.Visibility = view.Count == 0 && r == null ? Visibility.Visible : Visibility.Collapsed;
            empty.Text = Items.Count == 0 ? L.T("Cargando tus apps…") : L.T("No tienes ninguna app con ese nombre.\nEnter busca \"") + raw + L.T("\" en internet.");
        }
        // Calculadora propia (suma, resta, multiplicación, división, potencia y paréntesis). No ejecuta código.
        public static string Calc(string s)
        {
            if (!Regex.IsMatch(s, @"^[\d\s.,+\-*/x×÷^()%]+$") || !Regex.IsMatch(s, @"\d\s*\)?\s*[+\-*/x×÷^%]\s*[\d(\-]")) return null;
            s = Regex.Replace(s, @"\s", "").Replace(',', '.').Replace('x', '*').Replace('×', '*').Replace('÷', '/');
            int p = 0;
            try { double v = Sum(s, ref p); if (p != s.Length || double.IsNaN(v) || double.IsInfinity(v)) return null; return Math.Round(v, 10).ToString("#,0.##########", CultureInfo.GetCultureInfo("es-ES")); } catch { return null; }
        }
        static double Sum(string s, ref int p) { double v = Prod(s, ref p); while (p < s.Length && (s[p] == '+' || s[p] == '-')) { char o = s[p++]; double b = Prod(s, ref p); v = o == '+' ? v + b : v - b; } return v; }
        static double Prod(string s, ref int p) { double v = Unary(s, ref p); while (p < s.Length && (s[p] == '*' || s[p] == '/' || s[p] == '%')) { char o = s[p++]; double b = Unary(s, ref p); v = o == '*' ? v * b : o == '/' ? v / b : v % b; } return v; }
        static double Unary(string s, ref int p) { if (s[p] == '-') { p++; return -Unary(s, ref p); } return Pow(s, ref p); }
        static double Pow(string s, ref int p) { double v = Atom(s, ref p); if (p < s.Length && s[p] == '^') { p++; return Math.Pow(v, Unary(s, ref p)); } return v; }
        static double Atom(string s, ref int p)
        {
            if (s[p] == '(') { p++; double v = Sum(s, ref p); if (s[p++] != ')') throw new FormatException(); return v; }
            int a = p; while (p < s.Length && (char.IsDigit(s[p]) || s[p] == '.')) p++;
            return double.Parse(s.Substring(a, p - a), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture);
        }

        void OnKey(object o, KeyEventArgs e)
        {
            int cols = Math.Max(4, Math.Min(12, Cfg.Columns)), i = list.SelectedIndex, n = view.Count; var k = e.Key == Key.System ? e.SystemKey : e.Key;
            if (k == Key.Escape) { if (box.Text.Length > 0) box.Clear(); else Dismiss(); e.Handled = true; }
            else if (k == Key.Enter)
            {
                if (calcBox.Visibility == Visibility.Visible && n == 0) { try { Clipboard.SetText(calc.Text.Substring(2)); calc.Text += L.T("   (copiado)"); } catch { } }
                else if (n > 0) Open(view[Math.Max(0, i)]);
                else if (box.Text.Trim().Length > 0 && Items.Count > 0) { string q = box.Text.Trim(); Dismiss(); Run.Shell("https://www.google.com/search?q=" + Uri.EscapeDataString(q)); }
                e.Handled = true;
            }
            else if (n > 0 && (k == Key.Down || k == Key.Up || ((k == Key.Left || k == Key.Right) && (box.Text.Length == 0 || i > 0))))
            {
                int j = i < 0 ? 0 : k == Key.Down ? i + cols : k == Key.Up ? i - cols : k == Key.Left ? i - 1 : i + 1;
                if (j < 0) j = i; if (j >= n) j = i < 0 ? 0 : n - 1;
                list.SelectedIndex = j; list.ScrollIntoView(view[j]); e.Handled = true;
            }
        }
        void Open(LItem i)
        {
            int n; Cfg.Uses.TryGetValue(i.Id, out n); Cfg.Uses[i.Id] = n + 1; Merge(c => c.Uses = Cfg.Uses);
            Dismiss(); AppList.Launch(i.Id);
        }
        // Relee la configuración antes de guardar, para no pisar lo que cambió la ventana principal.
        void Merge(Action<Config> set) { try { var c = Config.Load(); set(c); c.Save(); } catch (Exception ex) { Log.Write("Config: " + ex.Message); } }
        void Menu(LItem i)
        {
            var m = new ContextMenu(); bool pin = Cfg.Pinned.Contains(i.Id), hid = Cfg.Hidden.Contains(i.Id);
            Action<string, Action> add = (t, a) => { var x = new MenuItem { Header = t }; x.Click += delegate { a(); Merge(c => { c.Pinned = Cfg.Pinned; c.Hidden = Cfg.Hidden; }); Filter(); }; m.Items.Add(x); };
            add(pin ? L.T("Desanclar") : L.T("Anclar arriba"), () => { if (pin) Cfg.Pinned.Remove(i.Id); else Cfg.Pinned.Add(i.Id); });
            add(hid ? L.T("Volver a mostrar") : L.T("Ocultar"), () => { if (hid) Cfg.Hidden.Remove(i.Id); else Cfg.Hidden.Add(i.Id); });
            m.PlacementTarget = this; m.IsOpen = true;
        }

        public void Toggle() { if (IsVisible) Dismiss(); else Present(); }
        public void Dismiss() { if (IsVisible) Hide(); }
        public void Present()
        {
            var scr = WF.Screen.FromPoint(WF.Cursor.Position).Bounds; double dpi = 1; var src = PresentationSource.FromVisual(this); if (src != null) dpi = src.CompositionTarget.TransformToDevice.M11; else using (var g = System.Drawing.Graphics.FromHwnd(IntPtr.Zero)) dpi = g.DpiX / 96.0;
            WindowState = WindowState.Normal; Left = scr.Left / dpi; Top = scr.Top / dpi; Width = scr.Width / dpi; Height = scr.Height / dpi;
            box.Clear(); Filter(); Show(); Activate(); SetForegroundWindow(new WindowInteropHelper(this).Handle); box.Focus(); Keyboard.Focus(box);
            if (SystemParameters.ClientAreaAnimation) root.BeginAnimation(OpacityProperty, new DoubleAnimation(0.0, 1.0, TimeSpan.FromMilliseconds(110)));
            if ((DateTime.Now - loaded).TotalMinutes > 5) Reload();
        }
        public void Reload()
        {
            if (loading) return; loading = true; int px = (int)(Cfg.IconSize * 1.5); var old = Items.ToDictionary(x => x.Id, x => x.Icon);
            var th = new Thread(delegate()
            {
                try
                {
                    var l = AppList.Load(); foreach (var i in l) { ImageSource ic; i.Icon = old.TryGetValue(i.Id, out ic) && ic != null ? ic : AppList.Icon(i.Id, px) ?? AppList.Letter(i.Name); }
                    var w = Wallpaper();
                    Dispatcher.BeginInvoke(new Action(delegate { Items = l; if (w != null) wall.Source = w; Filter(); loaded = DateTime.Now; loading = false; }));
                }
                catch (Exception ex) { Log.Write("Inicio: " + ex.Message); loading = false; }
            });
            th.SetApartmentState(ApartmentState.STA); th.IsBackground = true; th.Start();
        }
        public static BitmapSource Wallpaper()
        {
            try
            {
                string p = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), @"Microsoft\Windows\Themes\TranscodedWallpaper");
                if (!File.Exists(p)) p = Convert.ToString(Reg.Get("HKCU", @"Control Panel\Desktop", "WallPaper")); if (!File.Exists(p)) return null;
                var b = new BitmapImage(); b.BeginInit(); b.CacheOption = BitmapCacheOption.OnLoad; b.CreateOptions = BitmapCreateOptions.IgnoreColorProfile; b.DecodePixelWidth = 480; b.StreamSource = new MemoryStream(File.ReadAllBytes(p)); b.EndInit(); b.Freeze();
                // Se desenfoca una sola vez y en chico: así abrir el inicio no cuesta nada.
                var im = new Image { Source = b, Stretch = Stretch.Fill, Effect = new BlurEffect { Radius = 18, RenderingBias = RenderingBias.Quality } }; var sz = new Size(b.PixelWidth, b.PixelHeight); im.Measure(sz); im.Arrange(new Rect(sz));
                var r = new RenderTargetBitmap(b.PixelWidth, b.PixelHeight, 96, 96, PixelFormats.Pbgra32); r.Render(im); 
                var crop = new CroppedBitmap(r, new Int32Rect(16, 16, b.PixelWidth - 32, b.PixelHeight - 32)); crop.Freeze(); return crop;
            }
            catch { return null; }
        }
    }

    public static class Agent
    {
        public static int Start()
        {
            bool mine; using (var mx = new Mutex(true, @"Local\Nitido.Agent", out mine))
            {
                if (!mine) return 0;
                var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown }; Theme.Load(); Theme.Use(Theme.Find(Theme.Find(Config.Load().Theme).Family + "-noche"));   // el inicio va siempre sobre tu fondo oscurecido: usa la versión de noche de tu color
                app.DispatcherUnhandledException += delegate(object s, System.Windows.Threading.DispatcherUnhandledExceptionEventArgs e) { Log.Write("Inicio: " + e.Exception); e.Handled = true; };
                var cfg = Config.Load(); var win = new LauncherWindow(cfg); win.Configure(); if (cfg.Launcher) win.Reload();
                var hook = new KeyHook(cfg); hook.Toggle = delegate { app.Dispatcher.BeginInvoke(new Action(win.Toggle)); };
                hook.Do = delegate(string a) { app.Dispatcher.BeginInvoke(new Action(delegate { Act(a, win); })); };
                WF.NotifyIcon tray = null; WF.ToolStripMenuItem pause = null;
                try
                {
                    tray = new WF.NotifyIcon { Text = "Nítido", Icon = System.Drawing.Icon.ExtractAssociatedIcon(Paths.Exe), Visible = true };
                    var m = new WF.ContextMenuStrip(); m.Items.Add(L.T("Abrir el inicio"), null, delegate { win.Present(); }); m.Items.Add(L.T("Abrir Nítido"), null, delegate { Run.Shell(Paths.Exe); });
                    pause = new WF.ToolStripMenuItem(L.T("Pausar teclas y atajos")); pause.Click += delegate { hook.Paused = !hook.Paused; pause.Checked = hook.Paused; }; m.Items.Add(pause);
                    m.Items.Add(new WF.ToolStripSeparator()); m.Items.Add(L.T("Salir"), null, delegate { win.Quit(); app.Shutdown(); }); tray.ContextMenuStrip = m;
                    tray.MouseClick += delegate(object s, WF.MouseEventArgs e) { if (e.Button == WF.MouseButtons.Left) win.Toggle(); };
                }
                catch (Exception ex) { Log.Write("Bandeja: " + ex.Message); }
                var ping = new EventWaitHandle(false, EventResetMode.AutoReset, @"Local\Nitido.Ping");
                Listen("Show", delegate { app.Dispatcher.BeginInvoke(new Action(win.Present)); });
                Listen("Exit", delegate { app.Dispatcher.BeginInvoke(new Action(delegate { win.Quit(); app.Shutdown(); })); });
                Listen("Reload", delegate { app.Dispatcher.BeginInvoke(new Action(delegate { var c = Config.Load(); bool ic = c.IconSize != win.Cfg.IconSize; win.Cfg = c; hook.Cfg = c; Theme.Use(Theme.Find(Theme.Find(c.Theme).Family + "-noche")); hook.Reset(); if (ic) win.Items = new List<LItem>(); win.Configure(); if (ic || win.Items.Count == 0) win.Reload(); })); });
                app.Run(); hook.Dispose(); if (tray != null) tray.Dispose(); ping.Dispose();
            }
            return 0;
        }
        static void Listen(string name, Action a)
        {
            var e = new EventWaitHandle(false, EventResetMode.AutoReset, @"Local\Nitido." + name);
            var t = new Thread(delegate() { while (true) { e.WaitOne(); a(); } }); t.IsBackground = true; t.Start();
        }
        static void Act(string a, LauncherWindow w)
        {
            if (a == "launcher") w.Toggle(); else if (a == "calc") Run.Shell("calc.exe"); else if (a == "snip") Run.Shell("ms-screenclip:");
            else if (a == "dim" || a == "bright") ThreadPool.QueueUserWorkItem(delegate { Bright(a == "bright" ? 10 : -10); });
        }
        static readonly object bl = new object();
        static void Bright(int d)
        {
            if (!Monitor.TryEnter(bl)) return;
            try
            {
                int cur = -1; var sc = new System.Management.ManagementScope(@"root\wmi");
                using (var q = new System.Management.ManagementObjectSearcher(sc, new System.Management.ObjectQuery("SELECT CurrentBrightness FROM WmiMonitorBrightness WHERE Active=TRUE"))) foreach (System.Management.ManagementObject o in q.Get()) { cur = Convert.ToInt32(o["CurrentBrightness"]); break; }
                if (cur < 0) return; int v = Math.Max(0, Math.Min(100, cur + d));
                using (var q = new System.Management.ManagementObjectSearcher(sc, new System.Management.ObjectQuery("SELECT * FROM WmiMonitorBrightnessMethods WHERE Active=TRUE"))) foreach (System.Management.ManagementObject o in q.Get()) { o.InvokeMethod("WmiSetBrightness", new object[] { (uint)1, (byte)v }); break; }
            }
            catch (Exception ex) { Log.Write("Brillo: " + ex.Message); }
            finally { Monitor.Exit(bl); }
        }
    }
}
