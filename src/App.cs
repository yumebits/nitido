// Nítido — ventana principal y páginas.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shell;
using System.Windows.Threading;

namespace Nitido
{
    public static class Program
    {
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr FindWindow(string c, string t);
        [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr h);
        [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr h, int c);

        [STAThread]
        public static int Main(string[] a)
        {
            try
            {
                if (a.Contains("--agente")) return Agent.Start();
#if TEST
                if (a.Length > 0 && a[0].StartsWith("--t-")) return Tests.Go(a);
#endif
                if (!Sys.IsAdmin && !a.Contains("--sin-admin"))
                {
                    try { Process.Start(new ProcessStartInfo(Paths.Exe) { UseShellExecute = true, Verb = "runas" }); return 0; }
                    catch (System.ComponentModel.Win32Exception) { }      // dijiste que no: se abre igual, en modo limitado
                }
                bool mine; using (var mx = new Mutex(true, @"Local\Nitido.Ui", out mine))
                {
                    if (!mine && a.Contains("--reinicio")) { try { mine = mx.WaitOne(6000); } catch (AbandonedMutexException) { mine = true; } }      // al cambiar de idioma, espera a que cierre la ventana anterior
                    if (!mine) { var h = FindWindow(null, "Nítido"); if (h == IntPtr.Zero) h = FindWindow(null, "Nitido"); if (h != IntPtr.Zero) { ShowWindow(h, 9); SetForegroundWindow(h); } return 0; }
                    var app = new Application(); Theme.Load(); var w = new MainWindow();
                    app.DispatcherUnhandledException += delegate(object s, DispatcherUnhandledExceptionEventArgs e) { Log.Write("Error: " + e.Exception); e.Handled = true; w.Notice(L.T("Algo falló: ") + e.Exception.Message, true, L.T("Reportar"), delegate { w.ReportDialog(0); }); };
                    app.Run(w);
                }
                return 0;
            }
            catch (Exception ex) { Log.Write("Fatal: " + ex); MessageBox.Show(ex.Message, "Nitido"); return 1; }
        }
    }

    public partial class MainWindow : Window
    {
        public Config Cfg = Config.Load(); readonly bool admin = Sys.IsAdmin;
        readonly Grid root = new Grid(), overlay = new Grid(); readonly ContentControl host = new ContentControl { Focusable = false }; readonly StackPanel nav = new StackPanel();
        readonly TextBox search; readonly Border notice = new Border(), job = new Border(), pending = new Border(); readonly TextBox logBox; readonly TextBlock jobTitle, jobLine; readonly Border logWrap; readonly StackPanel jobList = new StackPanel(); Button jobClose, jobReport;
        readonly Dictionary<string, RadioButton> navs = new Dictionary<string, RadioButton>(); public string Page = "inicio"; readonly Perf perf = new Perf(); DispatcherTimer timer; Need need = Need.Nada; bool busy, quit; int tweakTab; int appTab;
        Task<HashSet<string>> installed;

        public MainWindow()
        {
            Title = L.App; Language = L.Xml; Width = 1140; Height = 760; MinWidth = 900; MinHeight = 600; WindowStartupLocation = WindowStartupLocation.CenterScreen; FontFamily = Ui.Text; UseLayoutRounding = true;
            SetResourceReference(BackgroundProperty, "Bg"); Theme.Apply(Cfg);
            WindowChrome.SetWindowChrome(this, new WindowChrome { CaptionHeight = 40, GlassFrameThickness = new Thickness(0, 0, 0, 1), ResizeBorderThickness = new Thickness(6), CornerRadius = new CornerRadius(0), UseAeroCaptionButtons = false });
            StateChanged += delegate { root.Margin = new Thickness(WindowState == WindowState.Maximized ? 8 : 0); };

            var side = new DockPanel { Margin = Ui.Th(7, 7, 6, 7) }; var pane = new Border { Child = side, Margin = Ui.Th(6, 6, 3, 6), BorderThickness = new Thickness(1) }; pane.SetResourceReference(Border.BackgroundProperty, "Side"); pane.SetResourceReference(Border.BorderBrushProperty, "SideRim"); pane.SetResourceReference(Border.CornerRadiusProperty, "Round");
            var brand = Ui.H(Logo(22), Ui.T(L.App, 19, "Ink", true).At(10, 0, 0, 0)); brand.Margin = Ui.Th(8, 0, 0, 16); DockPanel.SetDock(brand, Dock.Top); side.Children.Add(brand);
            var bottom = new StackPanel(); DockPanel.SetDock(bottom, Dock.Bottom); side.Children.Add(bottom); side.Children.Add(Ui.Scroll(nav));
            Nav(nav, "inicio", L.T("Inicio"), "house");
            NavGroup(L.T("Mejorar")); Nav(nav, "privacidad", L.T("Privacidad"), "shield"); Nav(nav, "ajustes", L.T("Ajustes de Windows"), "sliders-horizontal"); Nav(nav, "limpieza", L.T("Limpieza"), "brush-cleaning"); Nav(nav, "arranque", L.T("Arranque"), "rocket"); Nav(nav, "apps", L.T("Apps"), "layout-grid");
            NavGroup(L.T("Revisar")); Nav(nav, "diagnostico", L.T("Diagnóstico"), "stethoscope"); Nav(nav, "rendimiento", L.T("Uso en vivo"), "activity");
            NavGroup(L.T("Herramientas")); Nav(nav, "red", L.T("Red"), "wifi"); Nav(nav, "reparar", L.T("Reparar"), "wrench"); Nav(nav, "lanzador", L.T("Lanzador y teclas"), "keyboard");
            Nav(bottom, "historial", L.T("Historial"), "history"); Nav(bottom, "opciones", L.T("Opciones"), "settings");

            search = Ui.Input(L.T("Buscar un ajuste"), 260); search.Height = 34; WindowChrome.SetIsHitTestVisibleInChrome(search, true);
            search.TextChanged += delegate { if (search.Text.Trim().Length > 1) host.Content = SearchPage(search.Text.Trim()); else Go(Page); };
            var cap = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Top };
            Cap(cap, "minus", L.T("Minimizar"), delegate { WindowState = WindowState.Minimized; }); Cap(cap, "square", L.T("Maximizar"), delegate { WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized; }); Cap(cap, "x", L.T("Cerrar"), Close);
            var top = new Grid { Height = 52 }; search.HorizontalAlignment = HorizontalAlignment.Left; search.VerticalAlignment = VerticalAlignment.Bottom; search.Margin = Ui.Th(28, 0, 0, 0); top.Children.Add(search); top.Children.Add(cap);

            logBox = new TextBox { IsReadOnly = true, FontFamily = Ui.Text, FontSize = 12.5, BorderThickness = new Thickness(0), Background = Brushes.Transparent, TextWrapping = TextWrapping.Wrap, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Height = 190 }; logBox.SetResourceReference(ForegroundProperty, "Ink2");
            jobTitle = Ui.T("", 13.5, "Ink", true); jobLine = Ui.T("", 12.5, "Ink2"); jobLine.TextWrapping = TextWrapping.NoWrap; jobLine.TextTrimming = TextTrimming.CharacterEllipsis; jobLine.Margin = Ui.Th(12, 1, 12, 0);
            logWrap = new Border { Child = logBox, Padding = Ui.Th(0, 10, 0, 0), Visibility = Visibility.Collapsed };
            jobClose = Ui.B(L.T("Cerrar"), "BtnPlain", delegate { if (!busy) job.Visibility = Visibility.Collapsed; });
            var jh = new DockPanel(); DockPanel.SetDock(jobTitle, Dock.Left); jobTitle.VerticalAlignment = VerticalAlignment.Center; jh.Children.Add(jobTitle); jobReport = Ui.B(L.T("Reportar"), "BtnPlain", delegate { ReportDialog(0, logBox.Text); }); jobReport.Visibility = Visibility.Collapsed;
            var jb = Ui.H(jobReport, Ui.B(L.T("Ver detalle"), "BtnPlain", delegate { logWrap.Visibility = logWrap.Visibility == Visibility.Visible ? Visibility.Collapsed : Visibility.Visible; logBox.ScrollToEnd(); }), jobClose); DockPanel.SetDock(jb, Dock.Right); jh.Children.Add(jb); jobLine.VerticalAlignment = VerticalAlignment.Center; jh.Children.Add(jobLine);
            jobList.Margin = Ui.Th(0, 6, 6, 0); var jobScroll = Ui.Scroll(jobList); jobScroll.MaxHeight = 160; Strip(job, Ui.V(jh, jobScroll, logWrap), "Card"); Strip(notice, null, "Card"); Strip(pending, null, "WarnSoft");

            var main = new DockPanel(); DockPanel.SetDock(top, Dock.Top); main.Children.Add(top);
            if (!admin)
            {
                var lim = new Border(); Strip(lim, Ui.Split(Ui.T(L.T("Abierto sin permisos de administrador: solo puedes cambiar lo de tu usuario."), 13, "Warn"), Ui.B(L.T("Reabrir como administrador"), "Btn", delegate { try { Process.Start(new ProcessStartInfo(Paths.Exe) { UseShellExecute = true, Verb = "runas" }); Close(); } catch { } })), "WarnSoft"); lim.Visibility = Visibility.Visible; lim.Margin = Ui.Th(28, 14, 28, 0); DockPanel.SetDock(lim, Dock.Top); main.Children.Add(lim);
            }
            var foot = Ui.V(pending, notice, job); foot.Margin = Ui.Th(28, 0, 28, 14); DockPanel.SetDock(foot, Dock.Bottom); main.Children.Add(foot); main.Children.Add(host);
            root.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(226) }); root.ColumnDefinitions.Add(new ColumnDefinition()); root.Children.Add(pane); Grid.SetColumn(main, 1); root.Children.Add(main);
            root.SetResourceReference(Panel.BackgroundProperty, "Bg"); overlay.Visibility = Visibility.Collapsed; Grid.SetColumnSpan(overlay, 2); root.Children.Add(overlay); Content = root;
            PreviewKeyDown += delegate(object s, KeyEventArgs e) { if (e.Key == Key.F && Keyboard.Modifiers == ModifierKeys.Control) { search.Focus(); e.Handled = true; } if (e.Key == Key.Escape && overlay.Visibility == Visibility.Visible) { CloseDialog(); e.Handled = true; } };
            Closing += delegate(object o, System.ComponentModel.CancelEventArgs e)
            {
                if (!busy || quit) return; e.Cancel = true; int w = jobs.Count(x => x.State == 0);
                Ask(L.T("Todavía está en curso: ") + jobTitle.Text, Ui.T(L.T("Si cierras ahora, ese trabajo puede quedar a medias") + (w == 0 ? L.Dot : w == 1 ? L.T(" y el que está en espera no se hará.") : L.T(" y los ") + w + L.T(" que están en espera no se harán.")), 13.5, "Ink2"), L.T("Cerrar igual"), delegate { quit = true; Close(); }, true);
            };
            Loaded += delegate { navs["inicio"].IsChecked = true; CheckDrift(); if (Cfg.AutoCheck && Info.Repo.Length > 0) CheckUpdate(true); };
            Microsoft.Win32.UserPreferenceChangedEventHandler pref = delegate { if (Cfg.FollowWindows) Dispatcher.BeginInvoke(new Action(delegate { Theme.Apply(Cfg); })); };
            Microsoft.Win32.SystemEvents.UserPreferenceChanged += pref; Closed += delegate { Microsoft.Win32.SystemEvents.UserPreferenceChanged -= pref; };
        }

        public static FrameworkElement Logo(double size)
        {
            // Las mismas marcas de la portada: de difuso a nítido.
            var c = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center }; double[] op = { .25, .5, .75, 1 }; double[] hh = { .5, .7, .85, 1 };
            for (int i = 0; i < 4; i++) { var b = new Border { Width = size * .17, Height = size * hh[i], CornerRadius = new CornerRadius(size * .085), Opacity = op[i], Margin = Ui.Th(0, 0, size * .1, 0) }; b.SetResourceReference(Border.BackgroundProperty, "Accent"); c.Children.Add(b); }
            return c;
        }
        static void Strip(Border b, UIElement child, string back) { b.CornerRadius = new CornerRadius(9); b.BorderThickness = new Thickness(1); b.Padding = Ui.Th(16, 9, 10, 9); b.Margin = Ui.Th(0, 8, 0, 0); b.Child = child; b.Visibility = Visibility.Collapsed; b.SetResourceReference(Border.BackgroundProperty, back); b.SetResourceReference(Border.BorderBrushProperty, "Line"); }
        void Cap(StackPanel p, string icon, string tip, Action a) { var b = Ui.B(null, "BtnCaption", a, icon); b.Content = Ui.Ico(icon, icon == "square" ? 12 : 15, "Ink2"); b.ToolTip = tip; System.Windows.Automation.AutomationProperties.SetName(b, tip); WindowChrome.SetIsHitTestVisibleInChrome(b, true); p.Children.Add(b); }
        void NavGroup(string t) { nav.Children.Add(Ui.T(t, 12, "Ink3", true).At(12, 14, 0, 4)); }
        void Nav(StackPanel p, string id, string text, string icon)
        {
            var r = new RadioButton { GroupName = "nav", Content = Ui.H(Ui.Ico(icon, 17).At(0, 0, 11, 0), Ui.Raw(text)) }; r.SetResourceReference(StyleProperty, "Nav"); System.Windows.Automation.AutomationProperties.SetName(r, text);
            r.Checked += delegate { Page = id; if (search != null && search.Text.Length > 0) search.Clear(); else Go(id); }; r.Click += delegate { if (host.Tag as string != id) Go(id); }; navs[id] = r; p.Children.Add(r);
        }
        public void Show(string id) { if (navs[id].IsChecked == true) Go(id); else navs[id].IsChecked = true; }
        public void Go(string id)
        {
            if (timer != null) { timer.Stop(); timer = null; }
            bool other = host.Tag as string != id; host.Tag = id; UIElement p;
            switch (id)
            {
                case "inicio": p = Home(); break; case "diagnostico": p = DiagPage(); break; case "privacidad": p = TweakPage(new[] { "Privacidad" }, L.T("Privacidad"), L.T("Qué puede saber Microsoft de ti y cuánta publicidad te muestra Windows.")); break;
                case "ajustes": p = TweakPage(new[] { "Rendimiento", "Interfaz", "Sistema" }, L.T("Ajustes de Windows"), L.T("Cada interruptor se aplica al momento. Apagarlo devuelve lo que tenías antes.")); break;
                case "rendimiento": p = PerfPage(); break; case "limpieza": p = CleanPage(); break; case "arranque": p = StartPage(); break; case "apps": p = AppsPage(); break;
                case "red": p = NetPage(); break; case "reparar": p = FixPage(); break; case "lanzador": p = LauncherPage(); break; case "historial": p = HistoryPage(); break; default: p = OptionsPage(); break;
            }
            host.Content = p; if (other) Ui.Enter(host);
        }

        // ------------------------------------------------------------ utilidades de página
        static StackPanel Head(string title, string sub) { return Ui.V(Ui.T(title, 26, "Ink", true), sub == null ? null : Ui.T(sub, 13.5, "Ink2").At(0, 5, 0, 0)).At(0, 0, 0, 20); }
        static UIElement PageOf(params UIElement[] kids) { var s = Ui.V(kids); s.Margin = Ui.Th(28, 20, 28, 24); s.MaxWidth = 940; s.HorizontalAlignment = HorizontalAlignment.Stretch; return Ui.Scroll(s); }
        static Grid Fill(UIElement head, UIElement body) { var g = new Grid { Margin = Ui.Th(28, 20, 28, 12), MaxWidth = 940 }; g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); g.RowDefinitions.Add(new RowDefinition()); g.Children.Add(head); Grid.SetRow(body, 1); g.Children.Add(body); return g; }
        static TextBlock Section(string t) { return Ui.T(t, 15, "Ink", true).At(0, 24, 0, 10); }
        void Load<T>(Func<T> work, Action<T> done)
        {
            Task.Factory.StartNew(work).ContinueWith(delegate(Task<T> t) { if (t.Exception != null) { Log.Write("Carga: " + t.Exception.InnerException); Notice(t.Exception.InnerException.Message, true); } else done(t.Result); }, TaskScheduler.FromCurrentSynchronizationContext());
        }
        public void Notice(string text, bool bad = false, string more = null, Action act = null)
        {
            notice.Child = Ui.Split(Ui.T(text, 13, bad ? "Bad" : "Ink").At(0, 3, 12, 3), Ui.H(more == null ? null : Small(more, delegate { notice.Visibility = Visibility.Collapsed; act(); }), Ui.B(null, "BtnPlain", delegate { notice.Visibility = Visibility.Collapsed; }, "x"))); notice.Visibility = Visibility.Visible;
            if (!bad && more == null) { var t = new DispatcherTimer { Interval = TimeSpan.FromSeconds(6) }; var me = notice.Child; t.Tick += delegate { t.Stop(); if (notice.Child == me) notice.Visibility = Visibility.Collapsed; }; t.Start(); }
        }
        readonly Queue<Action> later = new Queue<Action>();
        void CloseDialog() { overlay.Visibility = Visibility.Collapsed; overlay.Children.Clear(); if (later.Count > 0) Dispatcher.BeginInvoke(new Action(delegate { if (overlay.Visibility != Visibility.Visible && later.Count > 0) later.Dequeue()(); }), DispatcherPriority.Background); }
        // Para resultados de trabajos de fondo: si hay una pregunta abierta, espera su turno.
        void WhenFree(Action a) { if (overlay.Visibility == Visibility.Visible) later.Enqueue(a); else a(); }
        public void Ask(string title, UIElement body, string ok, Action yes, bool danger = false, double width = 500, string no = null)
        {
            overlay.Children.Clear(); var shade = new Border(); shade.SetResourceReference(Border.BackgroundProperty, "Shade"); overlay.Children.Add(shade);
            var b = Ui.B(ok, danger ? "BtnDanger" : "BtnPrimary", delegate { CloseDialog(); yes(); }); var c = Ui.B(no ?? L.T("Cancelar"), "Btn", CloseDialog).At(0, 0, 8, 0);
            var btns = Ui.H(c, b); btns.HorizontalAlignment = HorizontalAlignment.Right; btns.Margin = Ui.Th(0, 20, 0, 0);
            var scroll = Ui.Scroll(body); scroll.MaxHeight = Math.Max(300, ActualHeight - 260);
            var card = Ui.Card(Ui.V(Ui.T(title, 19, "Ink", true).At(0, 0, 0, 10), scroll, btns), 24); card.SetResourceReference(Border.BackgroundProperty, "Solid"); card.Width = width; card.HorizontalAlignment = HorizontalAlignment.Center; card.VerticalAlignment = VerticalAlignment.Center;
            KeyboardNavigation.SetTabNavigation(card, KeyboardNavigationMode.Cycle); overlay.Children.Add(card); overlay.Visibility = Visibility.Visible; (danger ? c : b).Focus();
        }
        class JobItem { public string Title, Line = ""; public Action<Action<string>> Work; public Action Done; public int State; }   // 0 espera, 1 en curso, 2 listo, 3 falló
        readonly List<JobItem> jobs = new List<JobItem>();
        // Un trabajo a la vez, en el orden en que se apretaron. Lo que llega mientras tanto queda en la cola.
        public void Job(string title, Action<Action<string>> work, Action done = null)
        {
            if (jobs.Any(x => x.Title == title && x.State < 2)) { Notice("\"" + title + L.T("\" ya está en la lista.")); return; }
            if (!busy) { jobs.Clear(); logBox.Clear(); jobReport.Visibility = Visibility.Collapsed; }
            jobs.Add(new JobItem { Title = title, Work = work, Done = done }); job.Visibility = Visibility.Visible;
            if (busy) DrawJobs(); else NextJob();
        }
        void NextJob()
        {
            var it = jobs.FirstOrDefault(x => x.State == 0); busy = it != null; jobClose.IsEnabled = !busy;
            if (it == null)
            {
                if (jobs.Count > 1) { int bad = jobs.Count(x => x.State == 3); jobTitle.Text = bad == 0 ? L.T("Todo listo") : bad == 1 ? L.T("Terminado, con 1 falla") : L.T("Terminado, con ") + bad + L.T(" fallas"); jobLine.Text = jobs.Count + L.T(" trabajos"); }
                DrawJobs(); return;
            }
            it.State = 1; it.Line = L.T("Trabajando…"); jobTitle.Text = it.Title; jobLine.Text = it.Line; if (jobs.Count > 1) logBox.AppendText((logBox.Text.Length > 0 ? "\r\n" : "") + "—— " + it.Title + " ——\r\n"); DrawJobs(); string err = null;
            Action<string> line = delegate(string t) { Dispatcher.BeginInvoke(new Action(delegate { it.Line = t; if (it.State == 1) jobLine.Text = t; logBox.AppendText(t + "\r\n"); if (logWrap.Visibility == Visibility.Visible) logBox.ScrollToEnd(); })); };
            Task.Factory.StartNew(delegate { try { it.Work(line); } catch (Exception ex) { err = ex.Message; Log.Write(it.Title + ": " + ex); } }, TaskCreationOptions.LongRunning).ContinueWith(delegate(Task t)
            {
                Dispatcher.BeginInvoke(new Action(delegate
                {
                    it.State = err != null ? 3 : 2; if (err != null) { jobReport.Visibility = Visibility.Visible; it.Line = L.T("Falló: ") + err; logBox.AppendText(it.Line + "\r\n"); } else if (it.Line == L.T("Trabajando…")) it.Line = L.T("Listo.");
                    jobLine.Text = it.Line;
                    try { if (it.Done != null) it.Done(); } catch (Exception ex) { Log.Write("Al terminar " + it.Title + ": " + ex); }
                    NextJob();
                }));
            });
        }
        void DrawJobs()
        {
            jobList.Children.Clear(); jobList.Visibility = jobs.Count > 1 ? Visibility.Visible : Visibility.Collapsed; if (jobs.Count < 2) return;
            foreach (var x in jobs)
            {
                var it = x; var ic = Ui.Ico(it.State == 2 ? "circle-check" : it.State == 3 ? "circle-x" : it.State == 1 ? "loader-circle" : "list", 15, it.State == 3 ? "Bad" : it.State == 0 ? "Ink3" : "Accent"); ic.Margin = Ui.Th(0, 0, 9, 0);
                var t = Ui.T(it.Title, 12.5, it.State == 0 ? "Ink2" : "Ink", it.State == 1).Mid(); var l = Ui.T(it.State == 0 ? L.T("En espera") : it.State == 1 ? L.T("En curso") : it.Line, 12, it.State == 3 ? "Bad" : "Ink2").Mid(); l.TextWrapping = TextWrapping.NoWrap; l.TextTrimming = TextTrimming.CharacterEllipsis; l.Margin = Ui.Th(12, 1, 8, 0); l.ToolTip = it.Line.Length > 0 ? it.Line : null;
                var d = new DockPanel { Height = 26 }; DockPanel.SetDock(ic, Dock.Left); DockPanel.SetDock(t, Dock.Left); d.Children.Add(ic); d.Children.Add(t);
                if (it.State == 0) { var b = Small(L.T("Sacar"), delegate { if (it.State == 0) { jobs.Remove(it); DrawJobs(); } }); DockPanel.SetDock(b, Dock.Right); d.Children.Add(b); }
                d.Children.Add(l); jobList.Children.Add(d);
            }
        }
        void Pend(Need n)
        {
            if (n > need) need = n; if (need == Need.Nada) return;
            string t = need == Need.Explorador ? L.T("Hay cambios que se verán al reiniciar el Explorador.") : need == Need.Sesion ? L.T("Hay cambios que se verán al cerrar sesión y volver a entrar.") : L.T("Hay cambios que se verán al reiniciar el equipo.");
            var b = Ui.H(need == Need.Explorador ? Ui.B(L.T("Reiniciar Explorador"), "Btn", delegate { need = Need.Nada; pending.Visibility = Visibility.Collapsed; Task.Factory.StartNew(new Action(Run.RestartExplorer)); }) : null, Ui.B(null, "BtnPlain", delegate { pending.Visibility = Visibility.Collapsed; }, "x"));
            pending.Child = Ui.Split(Ui.T(t, 13, "Warn", true).At(0, 0, 10, 0).Mid(), b); pending.Visibility = Visibility.Visible;
        }

        // ------------------------------------------------------------ ajustes
        Border TweakCard(IEnumerable<Tweak> list, Action changed, bool where = false)
        {
            var s = new StackPanel(); bool first = true;
            foreach (var x in list)
            {
                var t = x; if (!first) s.Children.Add(Ui.Rule()); first = false; UIElement badge = t.Level == Level.Avanzado ? Ui.Badge(L.T("Avanzado"), "Warn", "WarnSoft") : where && t.Level == Level.Recomendado ? Ui.Badge(L.T("Recomendado"), "Accent", "AccentSoft") : null;
                CheckBox sw = null; Action refresh = null; bool can = admin || !t.Admin;
                sw = Ui.Switch(t.IsOn(), delegate(bool on)
                {
                    sw.IsEnabled = false; string err = null;
                    Task.Factory.StartNew(delegate { try { if (on) Engine.Apply(t); else Engine.Revert(t); Sys.Broadcast(); } catch (Exception ex) { err = ex.Message; } return t.IsOn(); }).ContinueWith(delegate(Task<bool> r)
                    {
                        sw.IsEnabled = true; sw.IsChecked = r.Result;
                        if (err != null || r.Result != on) Notice(L.T("Windows no dejó cambiar \"") + t.Title + "\"." + (err != null ? " " + err : ""), true, L.T("Reportar"), delegate { ReportDialog(0, t.Id + ": " + (err ?? "value did not stick")); }); else Pend(t.Need);
                        if (t.Id == "oscuro") Theme.Apply(Cfg); if (changed != null) changed(); refresh();
                    }, TaskScheduler.FromCurrentSynchronizationContext());
                });
                sw.IsEnabled = can; if (!can) sw.ToolTip = L.T("Necesita permisos de administrador"); ToolTipService.SetShowOnDisabled(sw, true);
                string extra = t.Need == Need.Reinicio ? L.T(" Requiere reiniciar.") : t.Need == Need.Sesion ? L.T(" Se ve al volver a iniciar sesión.") : "";
                var row = Ui.Setting(t.Title, t.Desc + extra + (where ? " (" + L.T(t.Group) + ")" : ""), sw, badge); row.Margin = Ui.Th(0, 13, 0, 13); var more = Ui.More(row, () => Detail(t)); refresh = (Action)more.Tag; s.Children.Add(more);
            }
            return Ui.Card(s, 18).At(0, 0, 0, 0).Pad(18, 3);
        }
        static string Val(object v) { if (v == null) return L.T("no existe, manda el de fábrica"); string x = Convert.ToString(v); return x.Length == 0 ? L.T("vacío") : x; }
        static UIElement Fact(string k, string v) { var g = new Grid(); g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(150) }); g.ColumnDefinitions.Add(new ColumnDefinition()); g.Children.Add(Ui.T(k, 12.5, "Ink2")); var t = Ui.T(v, 12.5, "Ink", true); Grid.SetColumn(t, 1); g.Children.Add(t); return g.At(0, 2, 0, 0); }
        // La explicación más el detalle leído en vivo de este equipo: qué hay ahora y qué quedaría.
        UIElement Detail(Tweak t)
        {
            bool on = t.IsOn(); var s = Ui.Why(t.Id); var e = Engine.Active(t.Id);
            if (t.Id == "menus") s.Children.Add(MenuDemo());
            s.Children.Add(Ui.T(L.T("Qué cambia exactamente"), 12.5, "Ink", true).At(0, 14, 0, 0));
            foreach (var x in t.Regs)
            {
                var r = x; string root = r.Root == "HKCU" ? "HKEY_CURRENT_USER" : r.Root == "HKLM" ? "HKEY_LOCAL_MACHINE" : "HKEY_USERS"; string full = root + "\\" + r.Path, back = Val(r.Off);
                if (e != null) { var c = e.Changes.FirstOrDefault(k => k.Type == "reg" && k.Root == r.Root && k.Path == r.Path && k.Name == r.Name); if (c != null) back = c.Before.Existed ? Val(c.Before.Text) : Val(null); }
                var p = Ui.T(full, 12.5, "Ink2");
                var box = Ui.V(p, Fact(L.T("Valor"), r.Name.Length == 0 ? L.T("(Predeterminado)") : r.Name), Fact(L.T("Ahora dice"), Val(Reg.Get(r.Root, r.Path, r.Name))), on ? Fact(L.T("Si lo apagas, vuelve a"), back) : Fact(L.T("Si lo activas, dirá"), Val(r.On)));
                var b = Ui.H(Small(L.T("Ver en el Editor del registro"), delegate { OpenReg(r, root); }), Small(L.T("Copiar ruta"), delegate { try { Clipboard.SetText(full); Notice(L.T("Ruta copiada.")); } catch { } })); b.Margin = Ui.Th(-6, 3, 0, 0); box.Children.Add(b); s.Children.Add(box.At(0, 8, 0, 0));
            }
            Func<int, string> st = n => n == 2 ? L.T("2 (automático)") : n == 3 ? L.T("3 (manual)") : n == 4 ? L.T("4 (desactivado)") : n < 0 ? L.T("no está en este equipo") : n.ToString();
            foreach (var v in t.Svcs) { int back = v.Off; if (e != null) { var c = e.Changes.FirstOrDefault(k => k.Type == "svc" && k.Name == v.Name); if (c != null) back = c.Start; } s.Children.Add(Ui.V(Fact(L.T("Servicio"), v.Name), Fact(L.T("Inicio ahora"), st(Svc.Start(v.Name))), on ? Fact(L.T("Si lo apagas, vuelve a"), st(back)) : Fact(L.T("Si lo activas, quedará"), st(v.On)), Small(L.T("Ver en Servicios"), delegate { Run.Shell("services.msc"); }).At(-6, 3, 0, 0).Left()).At(0, 8, 0, 0)); }
            foreach (var k in t.Tasks) { bool? en = SchTask.Enabled(k); if (en == null) continue; s.Children.Add(Ui.V(Fact(L.T("Tarea programada"), k.Substring(k.LastIndexOf('\\') + 1)), Fact(L.T("Ahora está"), en.Value ? L.T("encendida") : L.T("apagada"))).At(0, 8, 0, 0)); }
            if (t.CmdOn != null) s.Children.Add(Ui.V(Fact(L.T("Comando al activar"), t.CmdOn.Replace("|", " ")), Fact(L.T("Comando al apagar"), t.CmdOff.Replace("|", " "))).At(0, 8, 0, 0));
            s.Children.Add(Ui.T(L.T("Se ve ") + (t.Need == Need.Nada ? L.T("al momento o al abrir de nuevo el programa.") : t.Need == Need.Explorador ? L.T("al reiniciar el Explorador.") : t.Need == Need.Sesion ? L.T("al cerrar sesión y volver a entrar, porque Windows lee este valor una sola vez, al iniciar.") : L.T("al reiniciar el equipo, porque Windows lee este valor una sola vez, al encender.")), 12.5, "Ink2").At(0, 12, 0, 0));
            return s;
        }
        static Button Small(string t, Action a) { var b = Ui.B(t, "BtnPlain", a); b.FontSize = 12.5; b.Padding = Ui.Th(6, 3, 6, 3); ((TextBlock)b.Content).SetResourceReference(TextBlock.ForegroundProperty, "Accent"); return b; }
        // Abre regedit parado en la clave. Si todavía no existe, en la carpeta más cercana que sí.
        static void OpenReg(RegOp r, string root)
        {
            string p = r.Path; while (p.Length > 0 && !Reg.KeyExists(r.Root, p)) { int i = p.LastIndexOf('\\'); p = i < 0 ? "" : p.Substring(0, i); }
            try { Reg.Set("HKCU", @"Software\Microsoft\Windows\CurrentVersion\Applets\Regedit", "LastKey", root + "\\" + p, Microsoft.Win32.RegistryValueKind.String); } catch { }
            Run.Shell("regedit.exe", "/m");
        }
        // Para sentir la diferencia sin tocar nada: dos menús falsos con las dos esperas.
        static UIElement MenuDemo()
        {
            var g = new WrapPanel { Margin = Ui.Th(0, 6, 0, 0) };
            foreach (int ms0 in new[] { 400, 100 })
            {
                int ms = ms0; var sub = new Border { CornerRadius = new CornerRadius(6), BorderThickness = new Thickness(1), Padding = Ui.Th(12, 8, 12, 8), Child = Ui.T(L.T("Carpeta\nAcceso directo"), 12.5, "Ink"), Margin = Ui.Th(4, 0, 0, 0), Visibility = Visibility.Hidden }; sub.SetResourceReference(Border.BackgroundProperty, "Card"); sub.SetResourceReference(Border.BorderBrushProperty, "Line");
                var it = new Border { CornerRadius = new CornerRadius(6), BorderThickness = new Thickness(1), Padding = Ui.Th(12, 8, 12, 8), Width = 150, VerticalAlignment = VerticalAlignment.Top, Child = Ui.Split(Ui.T(L.T("Nuevo  (") + ms + " ms)", 12.5, "Ink"), Ui.Ico("chevron-right", 13, "Ink2")) }; it.SetResourceReference(Border.BackgroundProperty, "Card"); it.SetResourceReference(Border.BorderBrushProperty, "Line");
                var t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(ms) }; t.Tick += delegate { t.Stop(); sub.Visibility = Visibility.Visible; };
                it.MouseEnter += delegate { it.SetResourceReference(Border.BackgroundProperty, "AccentSoft"); t.Start(); }; it.MouseLeave += delegate { it.SetResourceReference(Border.BackgroundProperty, "Card"); t.Stop(); sub.Visibility = Visibility.Hidden; };
                g.Children.Add(Ui.H(it, sub).At(0, 0, 18, 0));
            }
            return Ui.V(Ui.T(L.T("Pruébalo aquí"), 12.5, "Ink", true), Ui.T(L.T("Pasa el mouse por cada uno y compara la espera."), 12.5, "Ink2").At(0, 2, 0, 0), g).At(0, 14, 0, 0);
        }
        static UIElement Basics() { return Ui.Card(Ui.More(new Grid { Children = { Ui.V(Ui.T(L.T("¿Qué es lo que cambia Nítido?"), 13.5, "Ink", true), Ui.T(L.T("Casi siempre, un número en el registro de Windows. Léelo una vez y el resto se entiende solo."), 12.5, "Ink2").At(0, 3, 0, 0)) } }, () => Ui.Why("registro"))).Pad(18, 12).At(0, 0, 0, 18); }
        UIElement TweakPage(string[] groups, string title, string sub)
        {
            var body = new ContentControl { Focusable = false }; var ticks = new Ticks(); var count = Ui.T("", 13, "Ink2");
            int tab = groups.Length > 1 ? Math.Min(tweakTab, groups.Length - 1) : 0; string g = groups[tab];
            Button act = null; Action refresh = delegate { var l = Catalog.Recommended(g).Select(t => new KeyValuePair<Tweak, bool>(t, t.IsOn())).ToList(); ticks.Fill(l, 16, 5, 5, null); count.Text = l.Count(x => x.Value) + L.T(" de ") + l.Count + L.T(" recomendados activos"); if (act != null) act.Visibility = l.All(x => x.Value) ? Visibility.Collapsed : Visibility.Visible; };
            Action render = delegate
            {
                var s = new StackPanel(); refresh();
                foreach (var lv in new[] { Level.Recomendado, Level.Opcional, Level.Avanzado })
                {
                    var l = Catalog.Of(g).Where(t => t.Level == lv).ToList(); if (l.Count == 0) continue;
                    if (lv != Level.Recomendado) s.Children.Add(Section(lv == Level.Opcional ? L.T("Según tu gusto") : L.T("Avanzado: lee antes de activar"))); s.Children.Add(TweakCard(l, refresh));
                }
                body.Content = s;
            };
            act = Ui.B(L.T("Activar recomendados"), "BtnPrimary", delegate { Review(L.T("Activar recomendados"), Catalog.Recommended(g)); }); render();
            var bar = Ui.Split(Ui.V(count, ticks.At(0, 5, 0, 0)), act); bar.Margin = Ui.Th(0, 0, 0, 14);
            var seg = groups.Length > 1 ? Ui.Segments(groups.Select(x => L.T(x)).ToArray(), tab, delegate(int i) { tweakTab = i; g = groups[i]; render(); }).At(0, 0, 0, 18) : null;
            return PageOf(Head(title, sub), Basics(), seg, bar, body);
        }
        UIElement SearchPage(string q)
        {
            if (timer != null) { timer.Stop(); timer = null; } host.Tag = null; string n = LItem.Norm(q);
            var l = Catalog.Of(null).Where(t => LItem.Norm(t.Title + " " + t.Desc + " " + L.T(t.Group)).Contains(n)).ToList();
            return PageOf(Head(l.Count == 0 ? L.T("Sin resultados") : l.Count == 1 ? L.T("1 ajuste") : l.Count + L.T(" ajustes"), l.Count == 0 ? L.T("Ningún ajuste menciona \"") + q + L.T("\". Prueba con otra palabra.") : L.T("Que mencionan \"") + q + "\"."), l.Count > 0 ? TweakCard(l, null, true) : null);
        }
        // Muestra exactamente qué se va a cambiar antes de tocar nada.
        void Review(string title, List<Tweak> items, Action after = null, string cost = null)
        {
            var todo = items.Where(t => t.Applies && !t.IsOn() && (admin || !t.Admin)).ToList(); if (todo.Count == 0) { Notice(L.T("Ya está todo activo: no hay nada que cambiar.")); if (after != null) after(); return; }
            var s = new StackPanel(); var picks = new List<KeyValuePair<CheckBox, Tweak>>();
            s.Children.Add(Ui.V(cost == null ? null : Ui.T(cost, 13, "Ink", true).At(0, 0, 0, 6), Ui.T(L.T("Desmarca lo que no quieras. Todo se puede deshacer después desde Historial."), 13, "Ink2")).At(0, 0, 0, 12));
            foreach (var g in todo.GroupBy(t => t.Group)) { s.Children.Add(Ui.T(L.T(g.Key), 12.5, "Ink2", true).At(0, 8, 0, 4)); foreach (var t in g) { var tt = t; var c = Ui.Check("", true); c.Content = Ui.V(Ui.T(t.Title, 13.5, "Ink", true), Ui.T(t.Desc, 12.5, "Ink2").At(0, 2, 0, 0)); System.Windows.Automation.AutomationProperties.SetName(c, t.Title); c.Margin = Ui.Th(0, 7, 10, 5); picks.Add(new KeyValuePair<CheckBox, Tweak>(c, t)); s.Children.Add(Ui.More(c, () => Detail(tt), 28)); } }
            var rp = Ui.Check(L.T("Crear antes un punto de restauración (tarda un minuto)"), admin); rp.IsEnabled = admin; rp.ToolTip = L.T("Si la Protección del sistema está apagada, se enciende para la unidad de Windows."); s.Children.Add(Ui.Rule().At(0, 14, 0, 12)); s.Children.Add(Ui.More(rp, () => Ui.Why("point"), 28));
            CheckBox ms = null; if (cost != null) { bool none = Estado.Load().Measures.Count == 0; ms = Ui.Check(none ? L.T("Medir antes cómo está el PC, para comparar después (30 segundos)") : L.T("Volver a medir el antes (30 segundos); reemplaza tus mediciones guardadas"), none); s.Children.Add(Ui.More(ms.At(0, 6, 0, 0), () => Ui.Why("medir"), 28)); }
            int already = items.Count(t => t.Applies) - todo.Count;
            Ask(title, s, L.T("Aplicar"), delegate { Apply(title, picks.Where(p => p.Key.IsChecked == true).Select(p => p.Value).ToList(), already, rp.IsChecked == true, ms != null && ms.IsChecked == true, after); }, false, 640);
        }
        // Aplica una lista y al final cuenta la verdad: qué quedó, qué no y por qué.
        void Apply(string title, List<Tweak> sel, int already, bool point, bool measure, Action after)
        {
            if (sel.Count == 0) { Notice(L.T("No marcaste nada, así que no se cambió nada.")); return; }
            var bad = new List<string>(); var max = Need.Nada; int n = 0;
            Job(title, delegate(Action<string> line)
            {
                if (measure) { var m = Medir.Take(line); Estado.Edit(e => { e.Measures.Clear(); e.Measures.Add(m); }); line(L.T("Medición guardada.")); }
                if (point) { line(L.T("Creando punto de restauración…")); if (Engine.RestorePoint(line) != 0) line(L.T("Continúo de todos modos: cada cambio queda guardado en Historial y se puede deshacer.")); }
                foreach (var t in sel) { try { if (Engine.Apply(t)) { n++; if (t.Need > max) max = t.Need; line(L.T("Aplicado: ") + t.Title); } else { bad.Add(t.Title + ": " + L.T("Windows no aceptó el cambio, así que quedó como estaba.")); line(L.T("Windows no lo permitió: ") + t.Title); } } catch (Exception ex) { bad.Add(t.Title + ": " + ex.Message); line(L.T("No se pudo: ") + t.Title + " (" + ex.Message + ")"); } }
                Sys.Broadcast(); line(n + L.T(" de ") + sel.Count + L.T(" ajustes aplicados."));
            }, delegate
            {
                Theme.Apply(Cfg); Pend(max); Go(Page); if (after != null) after(); if (bad.Count == 0 && !measure) { Notice(n == 1 ? L.T("Se aplicó 1 ajuste.") : F(L.T("Se aplicaron {0} ajustes."), n)); return; }
                var b = new StackPanel(); if (already > 0) b.Children.Add(Ui.T(F(L.T("Ya estaban activos de antes: {0}."), already), 13, "Ink2").At(0, 0, 0, 8));
                if (bad.Count > 0) { b.Children.Add(Ui.T(F(L.T("No se aplicaron: {0}"), bad.Count), 13.5, "Ink", true)); foreach (var x in bad) b.Children.Add(Ui.T(x, 13, "Ink2").At(0, 4, 0, 0)); }
                if (measure) b.Children.Add(Ui.T(L.T("Para saber si sirvió: reinicia, espera 5 minutos sin abrir nada, entra a Diagnóstico y mide el después."), 13.5, "Ink").At(0, bad.Count > 0 ? 12 : 0, 0, 0));
                WhenFree(delegate { Ask(F(L.T("Se aplicaron {0} de {1} ajustes"), n, sel.Count), b, measure ? L.T("Ir a Diagnóstico") : L.T("Ver Historial"), delegate { Show(measure ? "diagnostico" : "historial"); }, false, 560, L.T("Cerrar")); });
            });
        }

        // ------------------------------------------------------------ inicio
        // Cómo está el PC, en palabras: qué falta, dónde y el botón para resolverlo.
        UIElement Status(List<KeyValuePair<Tweak, bool>> l)
        {
            var off = l.Where(x => !x.Value).Select(x => x.Key).ToList(); int n = off.Count; bool ok = n == 0;
            var head = Ui.T(ok ? L.T("Todo lo recomendado está activo") : n == 1 ? L.T("Falta 1 ajuste recomendado") : F(L.T("Faltan {0} ajustes recomendados"), n), 22, "Ink", true);
            var sub = Ui.T(ok ? L.T("Si una actualización de Windows cambia algo, Nítido te avisa al abrirlo.") : n <= 2 ? string.Join("  ·  ", off.Select(t => t.Title).ToArray()) : F(L.T("Ya tienes {0} de {1}. Verás la lista completa antes de cambiar algo."), l.Count - n, l.Count), 13.5, "Ink2").At(0, 4, 16, 0);
            var txt = Ui.V(head, sub); txt.VerticalAlignment = VerticalAlignment.Center; var top = new DockPanel(); if (ok) { var ic = Ui.Ico("circle-check", 30, "Accent"); ic.Margin = Ui.Th(0, 0, 16, 0); DockPanel.SetDock(ic, Dock.Left); top.Children.Add(ic); }
            var go = ok ? null : Ui.B(L.T("Revisar y activar"), "BtnPrimary", delegate { Review(L.T("Activar recomendados"), l.Select(x => x.Key).ToList(), null, Preset.All.First(p => p.Id == "recomendado").Cost); });
            if (go != null) { go.Padding = Ui.Th(20, 10, 20, 10); DockPanel.SetDock(go, Dock.Right); top.Children.Add(go); } top.Children.Add(txt);
            var s = Ui.V(top.At(0, 0, 0, 14)); var icons = new Dictionary<string, string> { { "Privacidad", "shield" }, { "Rendimiento", "gauge" }, { "Interfaz", "palette" }, { "Sistema", "monitor-cog" } };
            foreach (var x in l.GroupBy(q => q.Key.Group))
            {
                string g = x.Key; int left = x.Count(q => !q.Value); s.Children.Add(Ui.Rule());
                var bars = new Ticks(); bars.Fill(x, 16, 5, 5, null); bars.VerticalAlignment = VerticalAlignment.Center;
                var ic = Ui.Ico(icons[g], 17, "Ink2"); ic.Margin = Ui.Th(0, 0, 11, 0); var name = Ui.T(L.T(g), 13.5, "Ink", true).Mid(); name.Width = 150;
                var st = left == 0 ? Ui.H(Ui.Ico("check", 14, "Accent").At(0, 0, 6, 0), Ui.T(L.T("Completo"), 13, "Ink2").Mid()) : Ui.H(Ui.T(left == 1 ? L.T("Falta 1") : F(L.T("Faltan {0}"), left), 13, "Ink", true).Mid());
                var right = Ui.H(st, Ui.Ico("chevron-right", 14, "Ink3").At(12, 0, 0, 0));
                var row = new DockPanel(); foreach (var e in new FrameworkElement[] { ic, name }) { DockPanel.SetDock(e, Dock.Left); row.Children.Add(e); } DockPanel.SetDock(right, Dock.Right); row.Children.Add(right); row.Children.Add(bars);
                var b = new Button { Content = row, HorizontalContentAlignment = HorizontalAlignment.Stretch }; b.SetResourceReference(StyleProperty, "BtnRow"); System.Windows.Automation.AutomationProperties.SetName(b, L.T(g));
                b.Click += delegate { if (g != "Privacidad") tweakTab = Array.IndexOf(new[] { "Rendimiento", "Interfaz", "Sistema" }, g); Show(g == "Privacidad" ? "privacidad" : "ajustes"); }; s.Children.Add(b);
            }
            var c = Ui.Card(s, 24); c.Padding = Ui.Th(24, 22, 24, 10); return c;
        }
        UIElement Home()
        {
            var hero = new ContentControl { Focusable = false, MinHeight = 262 }; Tweak[] rec = Catalog.Recommended(null).ToArray();
            Load(() => rec.Select(t => new KeyValuePair<Tweak, bool>(t, t.IsOn())).ToList(), l => hero.Content = Status(l));
            var pre = new System.Windows.Controls.Primitives.UniformGrid { Columns = 2, Margin = Ui.Th(-5, 0, -5, 0) };
            var hint = new Dictionary<string, KeyValuePair<Button, Border>>();
            foreach (var x in Preset.All.Where(q => q.Items().Count > 0))
            {
                var p = x; var b = Ui.B("", "BtnCard", delegate { Review(p.Name, p.Items(), null, p.Cost); }); System.Windows.Automation.AutomationProperties.SetName(b, p.Name);
                var tile = new Border { Width = 38, Height = 38, CornerRadius = new CornerRadius(10), Child = Ui.Ico(p.Icon, 20, "Accent"), VerticalAlignment = VerticalAlignment.Top, Margin = Ui.Th(0, 1, 14, 0) }; tile.SetResourceReference(Border.BackgroundProperty, "AccentSoft");
                var bd = Ui.Badge(L.T("Sugerido para tu PC"), "Accent", "AccentSoft"); bd.Visibility = Visibility.Collapsed; hint[p.Id] = new KeyValuePair<Button, Border>(b, bd);
                var hd = new WrapPanel(); hd.Children.Add(Ui.T(p.Name, 15, "Ink", true).At(0, 0, 8, 0)); hd.Children.Add(bd);
                var cost = new DockPanel { Margin = Ui.Th(0, 9, 0, 0) }; var ci = Ui.Ico("info", 13, "Ink3"); ci.VerticalAlignment = VerticalAlignment.Top; ci.Margin = Ui.Th(0, 2, 7, 0); DockPanel.SetDock(ci, Dock.Left); cost.Children.Add(ci); cost.Children.Add(Ui.T(p.Cost, 12.5, "Ink3"));
                var g = new DockPanel(); DockPanel.SetDock(tile, Dock.Left); g.Children.Add(tile); g.Children.Add(Ui.V(hd, Ui.T(p.Desc, 13, "Ink2").At(0, 3, 0, 0), cost)); b.Content = g; b.Margin = new Thickness(5); pre.Children.Add(b);
            }
            // El sugerido pasa a ser el primero, para no tener que buscarlo.
            Load(() => Preset.Suggest(perf.Read().RamTotal / 1073741824.0, Wmi("Win32_VideoController", "Name")), id => { KeyValuePair<Button, Border> h; if (!hint.TryGetValue(id, out h)) return; h.Value.Visibility = Visibility.Visible; h.Key.SetResourceReference(BorderBrushProperty, "Accent"); pre.Children.Remove(h.Key); pre.Children.Insert(0, h.Key); });
            Meter mc = new Meter { Height = 6 }, mr = new Meter { Height = 6 }, md = new Meter { Height = 6 }; TextBlock tc = Ui.T("—", 13, "Ink"), tr = Ui.T("—", 13, "Ink"), td = Ui.T("—", 13, "Ink");
            var live = new System.Windows.Controls.Primitives.UniformGrid { Columns = 3, Margin = Ui.Th(-12, 0, -12, 0) }; live.Children.Add(Gauge(L.T("Procesador"), mc, tc)); live.Children.Add(Gauge(L.T("Memoria"), mr, tr)); live.Children.Add(Gauge(L.T("Disco C:"), md, td));
            var info = Ui.T("", 13, "Ink2"); Load(new Func<string>(Specs), s => info.Text = s);
            try { var d = new DriveInfo(System.IO.Path.GetPathRoot(Environment.GetFolderPath(Environment.SpecialFolder.Windows))); double u = 100.0 * (d.TotalSize - d.TotalFreeSpace) / d.TotalSize; md.Set(u); td.Text = Sys.Size(d.TotalFreeSpace) + L.T(" libres de ") + Sys.Size(d.TotalSize); } catch { }
            Tick(1, delegate { var s = perf.Read(); return s; }, delegate(Sample s) { mc.Set(s.Cpu); tc.Text = s.Cpu.ToString("0") + L.T(" % en uso"); mr.Set(s.Ram); tr.Text = Sys.Size(s.RamUsed) + L.T(" de ") + Sys.Size(s.RamTotal); });
            var quick = new WrapPanel(); quick.Children.Add(Ui.B(L.T("Liberar espacio"), "Btn", delegate { Show("limpieza"); }, "brush-cleaning").At(0, 0, 8, 8)); quick.Children.Add(Ui.B(L.T("Crear punto de restauración"), "Btn", delegate { Job(L.T("Punto de restauración"), l => { l(L.T("Creando…")); if (Engine.RestorePoint(l) != 0) throw new InvalidOperationException(L.T("revisa el detalle")); }); }, "save").At(0, 0, 8, 8)); quick.Children.Add(Ui.B(L.T("Deshacer todo"), "Btn", UndoAll, "undo-2").At(0, 0, 8, 8));
            foreach (Button b in quick.Children.OfType<Button>().Skip(1).Take(1)) b.IsEnabled = admin;
            return PageOf(Ui.V(Ui.T(L.T("Tu PC"), 26, "Ink", true), info.At(0, 5, 0, 0)).At(0, 0, 0, 18), DriftCard(), hero, Section(L.T("Elige según lo que buscas")), Ui.T(L.T("Antes de cambiar algo verás la lista completa y podrás desmarcar lo que no quieras."), 13, "Ink2").At(0, -6, 0, 10), pre, Section(L.T("Ahora mismo")), Ui.Card(live), quick.At(0, 14, 0, 0));
        }
        static UIElement Gauge(string n, Meter m, TextBlock t) { return Ui.V(Ui.T(n, 12.5, "Ink2"), t.At(0, 2, 0, 9), m).At(12, 0, 12, 0); }
        static string Wmi(string cls, string prop) { try { using (var q = new System.Management.ManagementObjectSearcher("SELECT " + prop + " FROM " + cls)) return string.Join(" + ", q.Get().Cast<System.Management.ManagementObject>().Select(o => Convert.ToString(o[prop]).Trim()).Where(s => s.Length > 0 && !s.Contains("Virtual") && !s.Contains("Parsec")).Distinct().ToArray()); } catch { return ""; } }
        static string Specs()
        {
            string cpu = Convert.ToString(Reg.Get("HKLM", @"HARDWARE\DESCRIPTION\System\CentralProcessor\0", "ProcessorNameString")).Trim(); var up = TimeSpan.FromMilliseconds((uint)Environment.TickCount);
            return string.Join("  ·  ", new[] { Sys.OsName, cpu, Wmi("Win32_VideoController", "Name"), L.T("encendido hace ") + (up.TotalHours >= 24 ? (int)up.TotalDays + " d " + up.Hours + " h" : up.TotalHours >= 1 ? up.Hours + " h " + up.Minutes + L.T(" min") : up.Minutes + L.T(" min")) }.Where(s => !string.IsNullOrWhiteSpace(s)).ToArray());
        }
        void Tick<T>(double sec, Func<T> read, Action<T> show)
        {
            var t = new DispatcherTimer { Interval = TimeSpan.FromSeconds(sec) }; bool on = false; timer = t;
            EventHandler h = delegate { if (on || WindowState == WindowState.Minimized) return; on = true; Task.Factory.StartNew(read).ContinueWith(delegate(Task<T> r) { on = false; if (r.Exception == null && timer == t) show(r.Result); }, TaskScheduler.FromCurrentSynchronizationContext()); };
            t.Tick += h; t.Start(); h(null, null);
        }

        // ------------------------------------------------------------ rendimiento
        UIElement PerfPage()
        {
            string[] nm = { L.T("Procesador"), L.T("Memoria"), L.T("Gráfica"), L.T("Disco"), L.T("Red") }; var ch = new Chart[5]; var tx = new TextBlock[5]; var g = new System.Windows.Controls.Primitives.UniformGrid { Rows = 1, Margin = Ui.Th(-5, 0, -5, 14) };
            for (int i = 0; i < 5; i++) { ch[i] = new Chart { Height = 58, AutoMax = i == 4 }; tx[i] = Ui.T("—", 17, "Ink", true); g.Children.Add(Ui.Card(Ui.V(Ui.T(nm[i], 12.5, "Ink2"), tx[i].At(0, 1, 0, 8), ch[i]), 13).At(5, 0, 5, 0)); }
            var list = Ui.List("<Grid><Grid.ColumnDefinitions><ColumnDefinition/><ColumnDefinition Width='90'/><ColumnDefinition Width='100'/></Grid.ColumnDefinitions><StackPanel Orientation='Horizontal'><TextBlock Text='{Binding Name}' FontSize='13'/><TextBlock Text='{Binding CountText}' FontSize='12' Foreground='{DynamicResource Ink3}' VerticalAlignment='Center'/></StackPanel><TextBlock Grid.Column='1' Text='{Binding CpuText}' FontSize='13' HorizontalAlignment='Right'/><TextBlock Grid.Column='2' Text='{Binding MemText}' FontSize='13' HorizontalAlignment='Right'/></Grid>");
            bool mem = true; int n = 0; Button end = null; var note = Ui.T("", 12.5, "Ink2");
            end = Ui.B(L.T("Finalizar"), "BtnDanger", delegate { var r = list.SelectedItem as ProcRow; if (r == null) return; Ask(L.T("¿Finalizar ") + r.Name + L.Ask, Ui.T(L.T("Se cierran ") + (r.Count == 1 ? L.T("su proceso") : L.T("sus ") + r.Count + L.T(" procesos")) + L.T(" y perderás lo que no hayas guardado en ese programa."), 13.5, "Ink2"), L.T("Finalizar"), delegate { Load(() => { int k = 0; foreach (var id in r.Pids) if (Run.Exec("taskkill.exe", "/PID " + id + " /T /F", null) == 0) k++; return k; }, k => Notice(k > 0 ? r.Name + L.T(" finalizado.") : L.T("Windows no dejó finalizar ") + r.Name + L.Dot, k == 0)); }, true); }); end.IsEnabled = false;
            list.SelectionChanged += delegate { var r = list.SelectedItem as ProcRow; end.IsEnabled = r != null && !r.Critical; note.Text = r != null && r.Critical ? L.T("Proceso esencial de Windows: no se puede finalizar desde aquí.") : ""; };
            Tick(1, delegate { var s = perf.Read(); List<ProcRow> p = n++ % 3 == 0 ? perf.Processes(mem) : null; return Tuple.Create(s, p); }, delegate(Tuple<Sample, List<ProcRow>> r)
            {
                var s = r.Item1; ch[0].Add(s.Cpu); tx[0].Text = s.Cpu.ToString("0") + " %"; ch[1].Add(s.Ram); tx[1].Text = Sys.Size(s.RamUsed); tx[1].ToolTip = L.T("de ") + Sys.Size(s.RamTotal);
                if (s.Gpu >= 0) { ch[2].Add(s.Gpu); tx[2].Text = s.Gpu.ToString("0") + " %"; } if (s.Disk >= 0) { ch[3].Add(s.Disk); tx[3].Text = s.Disk.ToString("0") + " %"; } ch[4].Add(s.Down + s.Up); tx[4].Text = Sys.Size((long)s.Down) + "/s"; tx[4].ToolTip = L.T("Subida: ") + Sys.Size((long)s.Up) + "/s";
                if (r.Item2 != null) { var sel = list.SelectedItem as ProcRow; list.ItemsSource = r.Item2; if (sel != null) list.SelectedItem = r.Item2.FirstOrDefault(x => x.Name == sel.Name); }
            });
            var seg = Ui.Segments(new[] { L.T("Más memoria"), L.T("Más procesador") }, 0, delegate(int i) { mem = i == 0; n = 0; });
            var trim = Ui.B(L.T("Soltar memoria"), "Btn", delegate { Load(new Func<long>(Perf.TrimMemory), x => Notice(L.T("Se soltaron ") + Sys.Size(x) + L.T(". Es un alivio momentáneo: Windows la volverá a llenar para ir más rápido, y está bien que así sea."))); }); trim.ToolTip = L.T("Útil solo si tienes poca RAM. No acelera el equipo por sí mismo."); trim.Margin = Ui.Th(0, 0, 8, 0);
            var plans = Ui.B(L.T("Plan de energía"), "Btn", delegate { Load(new Func<List<Power.Plan>>(Power.Plans), PlanDialog); }); plans.Margin = Ui.Th(0, 0, 8, 0);
            var bar = Ui.Split(seg, Ui.H(plans, trim, end)); return Fill(Ui.V(Head(L.T("Uso en vivo"), null), g, bar.At(0, 0, 0, 6), note), Ui.Card(list, 8).At(0, 6, 0, 0));
        }
        void PlanDialog(List<Power.Plan> l)
        {
            string pick = null; var s = new StackPanel(); foreach (var x in l) { var p = x; var r = new RadioButton { Content = p.Name, IsChecked = p.Active, GroupName = "plan", Margin = Ui.Th(0, 2, 0, 2) }; r.SetResourceReference(StyleProperty, "Nav"); r.Checked += delegate { pick = p.Guid; }; s.Children.Add(r); }
            s.Children.Add(Ui.T(L.T("En un PC de escritorio moderno, Equilibrado (Balanced) rinde casi igual en juegos y consume menos electricidad. Los planes Ultimate con otro nombre suelen ser copias del mismo."), 12.5, "Ink2").At(0, 10, 0, 0)); if (l.Count < 2) s.Children.Add(Ui.T(L.T("Este equipo solo ofrece un plan. Es normal en laptops modernas: el modo de energía se elige en Configuración > Sistema > Energía."), 12.5, "Ink2").At(0, 10, 0, 0));
            Ask(L.T("Plan de energía"), s, L.T("Usar"), delegate { if (pick != null) Load(() => { Power.Use(pick); return 0; }, z => Notice(L.T("Plan de energía cambiado."))); });
        }

        // ------------------------------------------------------------ limpieza
        UIElement CleanPage()
        {
            var items = Cleaner.Items(); var s = new StackPanel(); var boxes = new Dictionary<CleanItem, CheckBox>(); var sizes = new Dictionary<CleanItem, TextBlock>(); var total = Ui.T(L.T("Calculando…"), 26, "Ink", true); Button go = null; bool ready = false;
            Action sum = delegate { long t = items.Where(i => boxes[i].IsChecked == true).Sum(i => i.Size); total.Text = ready ? Sys.Size(t) : L.T("Calculando…"); go.IsEnabled = ready && t > 0; };
            foreach (var x in items)
            {
                var i = x; var c = Ui.Check("", i.Default, delegate { sum(); }); c.Content = Ui.V(Ui.T(i.Name, 13.5, "Ink", true), Ui.T(i.Desc, 12.5, "Ink2").At(0, 2, 0, 0)); boxes[i] = c; System.Windows.Automation.AutomationProperties.SetName(c, i.Name); var z = Ui.T("…", 13.5, "Ink"); z.VerticalAlignment = VerticalAlignment.Center; sizes[i] = z;
                if (s.Children.Count > 0) s.Children.Add(Ui.Rule()); s.Children.Add(Ui.More(Ui.Split(c, z.At(20, 0, 0, 0)).At(0, 11, 0, 11), () => Ui.Why("clean:" + i.Id), 28));
            }
            Action scan = delegate { ready = false; sum(); Load(() => { foreach (var i in items) { try { Cleaner.Scan(i); } catch { } } return 0; }, z => { foreach (var i in items) sizes[i].Text = i.Files == 0 ? L.T("Vacío") : Sys.Size(i.Size); ready = true; sum(); }); };
            go = Ui.B(L.T("Limpiar"), "BtnPrimary", delegate
            {
                var sel = items.Where(i => boxes[i].IsChecked == true && i.Size > 0).ToList(); bool bin = sel.Any(i => i.Id == "bin");
                Ask(L.T("¿Borrar ") + Sys.Size(sel.Sum(i => i.Size)) + "?", Ui.V(Ui.T(string.Join("\n", sel.Select(i => i.Name + ": " + Sys.Size(i.Size)).ToArray()), 13.5, "Ink"), Ui.T(L.T("Esto no se puede deshacer.") + (bin ? L.T(" Incluye todo lo que hay en la Papelera.") : L.T(" Los archivos en uso se saltan solos.")), 13, "Ink2").At(0, 12, 0, 0)), L.T("Limpiar"), delegate
                { Job(L.T("Limpieza"), delegate(Action<string> line) { long f = 0; int sk = 0; foreach (var i in sel) { line(i.Name + "…"); int k; f += Cleaner.Clean(i, out k); sk += k; } line(L.T("Se liberaron ") + Sys.Size(f) + (sk > 0 ? ". " + sk + L.T(" archivos estaban en uso y se saltaron.") : ".")); }, scan); });
            });
            var head = Ui.Split(Ui.V(total, Ui.T(L.T("seleccionados para borrar"), 13, "Ink2")), go);
            var dism = Ui.B(L.T("Ver cuánto ganaría"), "Btn", delegate
            {
                Cleaner.Store st = null;
                Job(L.T("Calcular cuánto se puede compactar"), l => { l(L.T("Preguntándole a Windows. Tarda un par de minutos.")); var sb = new StringBuilder(); int c = Run.Exec("dism.exe", "/English /Online /Cleanup-Image /AnalyzeComponentStore", x => { lock (sb) sb.AppendLine(x); if (x.IndexOf('%') < 0) l(x); }); st = Cleaner.ParseStore(sb.ToString()); if (c != 0 || st.Backups < 0) { st = null; throw new InvalidOperationException(L.T("DISM no entregó el cálculo (código ") + c + L.Par); } l(L.T("Podrías recuperar hasta ") + Sys.Size(st.Total) + L.Dot); }, delegate { if (st != null) { var r = st; WhenFree(delegate { AskCompact(r); }); } });
            }); dism.IsEnabled = admin;
            var big = Ui.B(L.T("Buscar"), "Btn", delegate { Notice(L.T("Recorriendo tu carpeta de usuario…")); Load(() => Cleaner.Biggest(60), BigDialog); });
            var more = Ui.Card(Ui.V(Ui.More(Ui.Setting(L.T("Archivos más pesados"), L.T("Lista los más grandes de tu carpeta de usuario. Solo los muestra; tú decides qué borrar."), big).At(0, 12, 0, 12), () => Ui.Why("big")), Ui.Rule(), Ui.More(Ui.Setting(L.T("Compactar componentes de Windows"), L.T("Borra versiones viejas de archivos del sistema. Primero te dice cuánto ganarías, y ahí decides."), dism).At(0, 12, 0, 12), () => Ui.Why("dism")))).Pad(18, 3);
            scan(); return PageOf(Head(L.T("Limpieza"), null), Ui.Card(head, 20), Ui.Card(s).Pad(18, 3).At(0, 12, 0, 0), Section(L.T("Más espacio")), more);
        }
        void AskCompact(Cleaner.Store st)
        {
            bool worth = st.Total > 500L * 1024 * 1024 || st.Advised == true;
            Ask(L.T("Podrías recuperar hasta ") + Sys.Size(st.Total), Ui.V(Ui.T(worth ? L.T("Vale la pena.") + (st.Advised == true ? L.T(" Windows también lo recomienda.") : "") : L.T("Es poco: probablemente no vale la pena."), 13.5, "Ink", true), Ui.T(L.T("Respaldos de versiones viejas: ") + Sys.Size(st.Backups) + L.T("\nTemporales de esa carpeta: ") + Sys.Size(st.Cache), 13, "Ink2").At(0, 8, 0, 0), Ui.T(L.T("Es un máximo; lo real suele ser algo menos. Tarda 10 minutos o más y después no podrás desinstalar algunas actualizaciones antiguas."), 13, "Ink2").At(0, 10, 0, 0)), L.T("Compactar"), delegate
            { Job(L.T("Compactar Windows"), l => { long f0 = Cleaner.FreeSpace(); l(L.T("Puede tardar 10 minutos o más.")); int c = Run.Exec("dism.exe", "/Online /Cleanup-Image /StartComponentCleanup", l); if (c != 0 && c != 3010) throw new InvalidOperationException(L.T("DISM devolvió ") + c); long g = Cleaner.FreeSpace() - f0; l(g > 1048576 ? L.T("Listo. Se recuperaron ") + Sys.Size(g) + L.Dot : L.T("Listo. No quedaba casi nada por recuperar.")); }); });
        }
        void BigDialog(List<Cleaner.Big> l)
        {
            notice.Visibility = Visibility.Collapsed; var list = Ui.List("<Grid><Grid.ColumnDefinitions><ColumnDefinition/><ColumnDefinition Width='Auto'/></Grid.ColumnDefinitions><StackPanel Margin='0,0,16,0'><TextBlock Text='{Binding Name}' FontSize='13' TextTrimming='CharacterEllipsis'/><TextBlock Text='{Binding What}' FontSize='12.5' Foreground='{DynamicResource Ink2}' TextWrapping='Wrap' Margin='0,2,0,0'/><TextBlock Text='{Binding Folder}' FontSize='11.5' Foreground='{DynamicResource Ink3}' TextTrimming='CharacterEllipsis' Margin='0,2,0,0'/></StackPanel><StackPanel Grid.Column='1' VerticalAlignment='Center'><TextBlock Text='{Binding SizeText}' FontSize='13.5' FontWeight='SemiBold' HorizontalAlignment='Right'/><TextBlock Text='{Binding Verdict}' FontSize='12' Foreground='{DynamicResource Accent}' HorizontalAlignment='Right' Margin='0,2,0,0'/></StackPanel></Grid>"); list.ItemsSource = l; list.Height = Math.Max(260, ActualHeight - 300);
            Ask(l.Count == 0 ? L.T("No hay archivos de más de 50 MB") : L.T("Archivos más pesados"), list, L.T("Abrir ubicación"), delegate { var b = list.SelectedItem as Cleaner.Big ?? l.FirstOrDefault(); if (b != null) Run.Shell("explorer.exe", "/select,\"" + b.Full + "\""); }, false, 760, L.T("Cerrar"));
        }

        // ------------------------------------------------------------ arranque
        UIElement StartPage()
        {
            var body = new ContentControl { Focusable = false, Content = Ui.T(L.T("Leyendo…"), 13, "Ink2") }; var sub = Ui.T("", 13.5, "Ink2");
            Load(new Func<List<StartItem>>(Startup.List), l =>
            {
                Action c = delegate { int n = l.Count(x => x.On); sub.Text = n + (n == 1 ? L.T(" programa se abre") : L.T(" programas se abren")) + L.T(" con Windows. Apagar uno no lo desinstala: solo deja de abrirse solo."); }; c(); var s = new StackPanel();
                foreach (var x in l)
                {
                    var i = x; CheckBox sw = null; sw = Ui.Switch(i.On, delegate(bool on) { try { Startup.Set(i, on); c(); } catch (Exception ex) { sw.IsChecked = !on; Notice(L.T("No se pudo cambiar: ") + ex.Message, true); } }); sw.IsEnabled = admin || i.Root == "HKCU";
                    if (s.Children.Count > 0) s.Children.Add(Ui.Rule()); bool sec = (i.Command ?? "").IndexOf("SecurityHealth", StringComparison.OrdinalIgnoreCase) >= 0; bool can = admin || i.Root == "HKCU"; UIElement ctl = sw; if (i.Missing) { var del = Ui.B(L.T("Borrar"), "BtnDanger", delegate { Ask(L.T("¿Borrar \"") + i.Name + "\" del arranque?", Ui.V(Ui.T(L.T("Windows intenta abrir un programa que ya no está en tu PC:"), 13.5, "Ink2"), Ui.T(i.Command, 12.5, "Ink").At(0, 6, 0, 10), Ui.T(L.T("Se borra solo esa línea. Si te equivocas, la recuperas en Historial."), 13.5, "Ink2")), L.T("Borrar"), delegate { try { Startup.Remove(i); Notice(L.T("Borrado del arranque: ") + i.Name); } catch (Exception ex) { Notice(L.T("No se pudo borrar: ") + ex.Message, true); } Go("arranque"); }, true); }); del.IsEnabled = can; del.Margin = Ui.Th(0, 0, 12, 0); ctl = Ui.H(del, sw); }
                    var row = Ui.Setting(i.Name, i.Missing ? L.T("El programa ya no existe: solo quedó la línea.  ·  ") + i.Scope : i.Publisher + "  ·  " + i.Scope, ctl, i.Missing ? Ui.Badge(L.T("Huérfano"), "Warn", "WarnSoft") : sec ? Ui.Badge(L.T("Seguridad: mejor dejarlo"), "Accent", "AccentSoft") : null); row.ToolTip = i.Command; s.Children.Add(row.At(0, 11, 0, 11));
                }
                body.Content = l.Count == 0 ? (object)Ui.T(L.T("Ningún programa se abre con Windows."), 13.5, "Ink2") : Ui.Card(s).Pad(18, 3);
            });
            return PageOf(Ui.More(Ui.V(Ui.T(L.T("Arranque"), 26, "Ink", true), sub.At(0, 5, 0, 0)).At(0, 0, 0, 12), () => Ui.Why("arranque")).At(0, 0, 0, 16), body, Ui.B(L.T("Ver apps de la Store que se abren con Windows"), "BtnPlain", delegate { Run.Shell("ms-settings:startupapps"); }, "external-link").At(0, 12, 0, 0).Left());
        }

        // ------------------------------------------------------------ apps
        UIElement AppsPage()
        {
            var body = new ContentControl { Focusable = false }; Action<int> show = delegate(int i) { appTab = i; body.Content = i == 0 ? InstallTab(null) : i == 1 ? BloatTab() : ProgramsTab(); };
            var head = Ui.V(Head(L.T("Apps"), null).At(0, 0, 0, 14), Ui.Segments(new[] { L.T("Instalar"), L.T("Quitar apps de Windows"), L.T("Programas instalados") }, appTab, show).At(0, 0, 0, 14)); show(appTab); return Fill(head, body);
        }
        UIElement InstallTab(HashSet<string> pre)
        {
            if (Winget.Exe == null) return Ui.V(Ui.T(L.T("Falta winget, el instalador oficial de Microsoft."), 14, "Ink", true), Ui.T(L.T("Se instala desde la Microsoft Store con el nombre \"Instalador de aplicación\"."), 13, "Ink2").At(0, 4, 0, 14), Ui.B(L.T("Abrir la Store"), "BtnPrimary", delegate { Run.Shell("ms-windows-store://pdp/?ProductId=9NBLGGH4NNS1"); }).Left());
            var sel = new HashSet<string>(pre ?? new HashSet<string>()); var cats = new StackPanel(); var boxes = new List<KeyValuePair<CheckBox, AppItem>>(); var wraps = new List<StackPanel>(); Button go = null; var own = Ui.Input(L.T("ID de winget"), 240); var filter = Ui.Input(L.T("Buscar: PDF, contraseñas…"), 210);
            Action upd = delegate { go.IsEnabled = sel.Count > 0; ((TextBlock)go.Content).Text = sel.Count == 0 ? L.T("Instalar") : L.T("Instalar ") + sel.Count; };
            foreach (var g in AppCatalog.All.GroupBy(a => a.Cat)) { var w = new WrapPanel(); foreach (var x in g) { var a = x; var c = Ui.Check("", sel.Contains(a.Id), delegate(bool on) { if (on) sel.Add(a.Id); else sel.Remove(a.Id); upd(); }); c.Content = Ui.V(Ui.T(L.T(a.Name), 13.5, "Ink", true), Ui.T(Fichas.Of(a), 12.5, "Ink2").At(0, 1, 0, 0)); System.Windows.Automation.AutomationProperties.SetName(c, a.Name + ". " + Fichas.Of(a)); c.Width = ActualWidth > 1080 ? 404 : 286; c.VerticalAlignment = VerticalAlignment.Top; c.Margin = Ui.Th(0, 6, 14, 8); c.ToolTip = a.Id; boxes.Add(new KeyValuePair<CheckBox, AppItem>(c, a)); w.Children.Add(c); } var p = Ui.V(Ui.T(g.Key, 15, "Ink", true).At(0, 0, 0, 6), w); p.Margin = Ui.Th(0, 0, 0, 16); wraps.Add(p); cats.Children.Add(p); }
            filter.TextChanged += delegate { string q = LItem.Norm(filter.Text.Trim()); foreach (var b in boxes) b.Key.Visibility = LItem.Norm(b.Value.Name + " " + Fichas.Of(b.Value) + " " + b.Value.Cat).Contains(q) ? Visibility.Visible : Visibility.Collapsed; foreach (var p in wraps) p.Visibility = ((WrapPanel)p.Children[1]).Children.Cast<UIElement>().Any(e => e.Visibility == Visibility.Visible) ? Visibility.Visible : Visibility.Collapsed; };
            Action mark = delegate { if (installed == null) installed = Task.Factory.StartNew(new Func<HashSet<string>>(Winget.InstalledIds)); installed.ContinueWith(delegate(Task<HashSet<string>> t) { if (t.Exception != null) return; foreach (var b in boxes) if (t.Result.Contains(b.Value.Id.Replace("msstore:", ""))) { b.Key.IsChecked = true; b.Key.IsEnabled = false; b.Key.ToolTip = L.T("Ya instalada"); sel.Remove(b.Value.Id); } upd(); }, TaskScheduler.FromCurrentSynchronizationContext()); };
            go = Ui.B(L.T("Instalar"), "BtnPrimary", delegate { InstallApps(sel.ToList()); });
            var add = Ui.B(L.T("Agregar"), "Btn", delegate { string id = own.Text.Trim(); if (!System.Text.RegularExpressions.Regex.IsMatch(id, @"^[A-Za-z0-9][A-Za-z0-9._+\-]*\.[A-Za-z0-9._+\-]+$")) { Notice(L.T("Un ID de winget se ve así: Mozilla.Firefox"), true); return; } sel.Add(id); own.Clear(); Notice(id + L.T(" agregado a la lista.")); upd(); });
            var up = Ui.B(L.T("Actualizar todo"), "Btn", delegate { Ask(L.T("¿Actualizar todos los programas?"), Ui.T(L.T("winget descarga e instala la última versión de todo lo que reconozca, y acepta las licencias de esos programas por ti. Cierra lo que estés usando antes."), 13.5, "Ink2"), L.T("Actualizar"), delegate { Job(L.T("Actualizando programas"), l => { int c = Run.Exec(Winget.Exe, "upgrade --all --silent --accept-package-agreements --accept-source-agreements --disable-interactivity", Winget.Filter(l), true); l(L.T("Actualización: ") + Winget.Explain(c) + L.Dot); }); }); }, "refresh-cw");
            var other = Ui.V(Ui.T(L.T("¿No está en la lista?"), 15, "Ink", true), Ui.T(L.T("Escribe su ID de winget (se ve así: Mozilla.Firefox) y presiona Agregar."), 12.5, "Ink2").At(0, 2, 0, 8), Ui.H(own.At(0, 0, 8, 0), add)); other.Margin = Ui.Th(0, 4, 0, 24); cats.Children.Add(other);
            var bar = Ui.Split(Ui.H(filter), Ui.H(up.At(0, 0, 8, 0), go)); upd(); mark();
            var g2 = new Grid(); g2.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); g2.RowDefinitions.Add(new RowDefinition()); g2.Children.Add(Ui.More(bar, () => Ui.Why("winget"))); var sc = Ui.Scroll(cats); sc.Margin = Ui.Th(0, 16, 0, 0); Grid.SetRow(sc, 1); g2.Children.Add(sc); return g2;
        }
        void InstallApps(List<string> ids)
        {
            if (ids.Count == 0) return; Ask(ids.Count == 1 ? L.T("¿Instalar 1 programa?") : L.T("¿Instalar ") + ids.Count + L.T(" programas?"), Ui.V(Ui.T(string.Join("\n", ids.Select(i => { var a = AppCatalog.All.FirstOrDefault(x => x.Id == i); return a == null ? i : a.Name; }).ToArray()), 13.5, "Ink"), Ui.T(L.T("Se descargan con winget desde el sitio de cada editor, y se aceptan sus licencias por ti."), 13, "Ink2").At(0, 12, 0, 0)), L.T("Instalar"), delegate
            { Job(L.T("Instalando"), delegate(Action<string> line) { var res = new List<string>(); int k = 0; foreach (var id in ids) { line("(" + (++k) + L.T(" de ") + ids.Count + ") " + id); int code = Winget.Install(id, line); string r = Winget.Explain(code); line(id + ": " + r); if (!Winget.Good(code)) res.Add(id + " " + r); } line(res.Count == 0 ? L.T("Instalación terminada.") : L.T("Con problemas: ") + string.Join("; ", res.ToArray())); }, delegate { installed = null; if (Page == "apps") Go("apps"); }); });
        }
        class Pkg { public string Name { get; set; } }
        UIElement BloatTab()
        {
            var c = new ContentControl { Focusable = false, Content = Ui.T(L.T("Buscando apps preinstaladas…"), 13, "Ink2") };
            Load(() => new HashSet<string>(Run.PsCapture("Get-AppxPackage | % Name").Split('\n').Select(x => x.Trim()), StringComparer.OrdinalIgnoreCase), have => c.Content = BloatList(Bloat.All.Where(b => have.Contains(b.Pkg)).ToList())); return c;
        }
        public UIElement BloatList(List<Bloat> l)
        {
            if (l.Count == 0) return Ui.T(L.T("No queda ninguna app preinstalada de la lista. Ya está limpio."), 13.5, "Ink2");
            var s = new StackPanel(); var box = new List<KeyValuePair<CheckBox, Bloat>>(); Button go = null; Action upd = delegate { int n = box.Count(b => b.Key.IsChecked == true); ((TextBlock)go.Content).Text = n == 0 ? L.T("Quitar") : L.T("Quitar ") + n; go.IsEnabled = n > 0; };
            foreach (var x in l.OrderByDescending(b => b.Suggested)) { var c = Ui.Check("", false, delegate { upd(); }); c.Content = Ui.V(Ui.T(x.Name, 13.5, "Ink", true), string.IsNullOrEmpty(x.Note) ? null : Ui.T(x.Note, 12.5, "Ink2")); box.Add(new KeyValuePair<CheckBox, Bloat>(c, x)); if (s.Children.Count > 0) s.Children.Add(Ui.Rule()); s.Children.Add(Ui.Split(c, x.Suggested ? Ui.Badge(L.T("Prescindible"), "Accent", "AccentSoft") : null).At(0, 9, 0, 9)); }
            go = Ui.B(L.T("Quitar"), "BtnDanger", delegate
            {
                var sel = box.Where(b => b.Key.IsChecked == true).Select(b => b.Value).ToList(); var all = Ui.Check(L.T("Quitarlas también de las cuentas nuevas de este PC, para que no vuelvan con una versión nueva de Windows"), admin); all.IsEnabled = admin; Ask(sel.Count == 1 ? L.T("¿Quitar 1 app?") : F(L.T("¿Quitar {0} apps?"), sel.Count), Ui.V(Ui.T(string.Join("\n", sel.Select(b => b.Name).ToArray()), 13.5, "Ink"), Ui.T(L.T("Se quitan de tu usuario junto con sus datos locales. Puedes reinstalarlas gratis desde la Microsoft Store."), 13, "Ink2").At(0, 12, 0, 12), all, Ui.T(L.T("Las otras cuentas que ya existen no cambian."), 12.5, "Ink2").At(28, 3, 0, 0)), L.T("Quitar"), delegate
                { RemoveApps(sel, all.IsChecked == true); }, true);
            });
            var pick = Ui.B(L.T("Marcar prescindibles"), "Btn", delegate { foreach (var b in box) b.Key.IsChecked = b.Value.Suggested; upd(); }); upd();
            var g = new Grid(); g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); g.RowDefinitions.Add(new RowDefinition()); g.Children.Add(Ui.More(Ui.Split(Ui.T(L.T("Apps que Windows trae de fábrica y tienes instaladas."), 13.5, "Ink2").Mid(), Ui.H(pick.At(0, 0, 8, 0), go)), () => Ui.Why("bloat"))); var sc = Ui.Scroll(Ui.Card(s).Pad(18, 3)); sc.Margin = Ui.Th(0, 14, 0, 0); Grid.SetRow(sc, 1); g.Children.Add(sc); return g;
        }
        void RemoveApps(List<Bloat> sel, bool forNew = false)
        {
            Job(L.T("Quitando apps"), delegate(Action<string> line) { int bad = 0; foreach (var b in sel) { int r = Run.Ps(RemoveScript(b.Pkg, forNew && admin), line); line((r == 0 ? L.T("Quitada: ") : L.T("No se pudo quitar: ")) + b.Name); if (r != 0) bad++; else { string id = b.Pkg; Estado.Edit(e => { if (!e.RemovedApps.Contains(id)) e.RemovedApps.Add(id); }); Log.Write("App quitada: " + b.Pkg + " (Store: " + b.Store + ")"); } } line((sel.Count - bad) + L.T(" de ") + sel.Count + L.T(" apps quitadas.")); }, delegate { if (Page == "apps") Go("apps"); });
        }
        // Quita la app de tu usuario y, si se pide, la saca de la lista que Windows instala en cada cuenta nueva. La clave "Deprovisioned" es la que
        // Windows consulta al pasar a una versión nueva para no reponerla.
        public static string RemoveScript(string pkg, bool forNew)
        {
            string s = "$i=@(Get-AppxPackage -Name '" + pkg + "'); $i | Remove-AppxPackage -EA Stop;";
            if (forNew) s += "$p=@(Get-AppxProvisionedPackage -Online | ? { $_.DisplayName -eq '" + pkg + "' }); $f=@($i | % { $_.PackageFamilyName }) + @($p | % { $_.DisplayName + '_' + $_.PublisherId }) | Select -Unique;" +
                "$p | % { $null = Remove-AppxProvisionedPackage -Online -PackageName $_.PackageName -EA Stop }; $f | ? { $_ -match '^[\\w.\\-]+_[a-z0-9]{13}$' } | % { $null = New-Item -Path ('HKLM:\\SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\Appx\\AppxAllUserStore\\Deprovisioned\\' + $_) -Force };";
            return "try{ " + s + " }catch{ $_.Exception.Message; exit 1 }";
        }
        UIElement ProgramsTab()
        {
            var list = Ui.List("<Grid><Grid.ColumnDefinitions><ColumnDefinition/><ColumnDefinition Width='90'/><ColumnDefinition Width='Auto'/></Grid.ColumnDefinitions><StackPanel><TextBlock Text='{Binding Name}' FontSize='13.5' TextTrimming='CharacterEllipsis'/><TextBlock Text='{Binding Sub}' FontSize='12' Foreground='{DynamicResource Ink2}' TextTrimming='CharacterEllipsis'/></StackPanel><TextBlock Grid.Column='1' Text='{Binding SizeText}' FontSize='13' HorizontalAlignment='Right' VerticalAlignment='Center' Margin='0,0,16,0'/><Button Grid.Column='2' Style='{DynamicResource Btn}' Padding='11,5' Content='" + System.Security.SecurityElement.Escape(L.T("Desinstalar")) + "'/></Grid>");
            var f = Ui.Input(L.T("Filtrar"), 220); var all = new List<Installed>(); Action flt = delegate { string q = LItem.Norm(f.Text.Trim()); list.ItemsSource = all.Where(i => LItem.Norm(i.Name + " " + i.Publisher).Contains(q)).ToList(); }; f.TextChanged += delegate { flt(); }; var n = Ui.T("", 13, "Ink2").Mid();
            bool bySize = false; Action order = delegate { all = (bySize ? all.OrderByDescending(i => i.Size) : all.OrderBy(i => i.Name, StringComparer.CurrentCultureIgnoreCase).AsEnumerable()).ToList(); flt(); };
            Load(new Func<List<Installed>>(Programs.List), l => { all = l; n.Text = l.Count + L.T(" programas"); order(); });
            list.AddHandler(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, new RoutedEventHandler(delegate(object s, RoutedEventArgs e) { var i = ((FrameworkElement)e.OriginalSource).DataContext as Installed; if (i != null) Ask(L.T("¿Desinstalar ") + i.Name + L.Ask, Ui.T(L.T("Se abre el desinstalador del propio programa; ahí confirmas o cancelas."), 13.5, "Ink2"), L.T("Abrir desinstalador"), delegate { Programs.Uninstall(i); }, true); }));
            var g = new Grid(); g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); g.RowDefinitions.Add(new RowDefinition()); g.Children.Add(Ui.Split(Ui.H(f.At(0, 0, 12, 0), n), Ui.Segments(new[] { L.T("Por nombre"), L.T("Por tamaño") }, 0, delegate(int i) { bySize = i == 1; order(); }))); var c = Ui.Card(list, 8); c.Margin = Ui.Th(0, 14, 0, 0); Grid.SetRow(c, 1); g.Children.Add(c); return g;
        }

        // ------------------------------------------------------------ red
        UIElement NetPage()
        {
            var s = new StackPanel(); var ms = new Dictionary<DnsChoice, TextBlock>(); var btn = new Dictionary<DnsChoice, Button>(); string cur = null;
            Action mark = delegate { Load(() => { var d = Net.Current(); return d == null ? "" : d.Name; }, n => { cur = n; foreach (var b in btn) { bool on = b.Key.Name == n; ((TextBlock)b.Value.Content).Text = on ? L.T("En uso") : L.T("Usar"); b.Value.IsEnabled = !on && admin; } }); };
            foreach (var x in DnsChoice.All) { var d = x; var t = Ui.T("", 13, "Ink2").Mid(); t.Margin = Ui.Th(0, 0, 16, 0); ms[d] = t; var b = Ui.B(L.T("Usar"), "Btn", delegate { Job(L.T("Cambiando DNS a ") + d.Name, l => { Net.SetDns(d); l("DNS: " + d.Name + L.T(". Si alguna página no abre, vuelve a Automático.")); }, mark); }); b.Width = 86; btn[d] = b; if (s.Children.Count > 0) s.Children.Add(Ui.Rule()); s.Children.Add(Ui.Setting(d.Name, d.Desc, Ui.H(t, b)).At(0, 11, 0, 11)); }
            Button test = null; test = Ui.B(L.T("Medir velocidad"), "BtnPrimary", delegate
            {
                test.IsEnabled = false; foreach (var m in ms) m.Value.Text = m.Key.V4.Length > 0 ? "…" : "";
                Load(() => { foreach (var d in DnsChoice.All) if (d.V4.Length > 0) d.Ms = Net.Latency(d.V4[0]); return 0; }, z => { test.IsEnabled = true; var best = DnsChoice.All.Where(d => d.Ms > 0).OrderBy(d => d.Ms).FirstOrDefault(); foreach (var m in ms) if (m.Key.V4.Length > 0) { m.Value.Text = m.Key.Ms < 0 ? L.T("sin respuesta") : m.Key.Ms.ToString("0") + " ms"; m.Value.SetResourceReference(TextBlock.ForegroundProperty, m.Key == best ? "Accent" : "Ink2"); m.Value.FontWeight = m.Key == best ? FontWeights.SemiBold : FontWeights.Normal; } if (best != null) Notice(L.T("El más rápido desde tu conexión es ") + best.Name + L.T(". Diferencias de menos de 10 ms no se notan.")); });
            });
            mark(); var tools = Ui.V(Ui.More(Ui.Setting(L.T("Vaciar caché de DNS"), L.T("Cuando un sitio cambió de dirección y a ti no te abre."), Ui.B(L.T("Vaciar"), "Btn", delegate { Job(L.T("Caché de DNS"), l => { Run.Exec("ipconfig.exe", "/flushdns", l); }); })).At(0, 11, 0, 11), () => Ui.Why("flushdns")), Ui.Rule(), Ui.More(Ui.Setting(L.T("Restablecer la red"), L.T("Para cuando nada conecta. Reinicia Winsock y TCP/IP; borra IP fijas y proxies. Requiere reiniciar."), Need_(Ui.B(L.T("Restablecer"), "BtnDanger", delegate { Ask(L.T("¿Restablecer la red?"), Ui.T(L.T("Perderás configuraciones manuales como IP fija o VPN mal instaladas. Las claves de Wi-Fi se mantienen."), 13.5, "Ink2"), L.T("Restablecer"), delegate { Job(L.T("Restableciendo la red"), l => { Run.Exec("netsh.exe", "winsock reset", l); Run.Exec("netsh.exe", "int ip reset", l); Run.Exec("netsh.exe", "winhttp reset proxy", l); Run.Exec("ipconfig.exe", "/flushdns", l); l(L.T("Listo. Reinicia el equipo.")); }, delegate { Pend(Need.Reinicio); }); }, true); }))).At(0, 11, 0, 11), () => Ui.Why("netreset")), Ui.Rule(), Ui.More(Ui.Setting(L.T("Ver tu configuración de red"), L.T("Dirección IP, puerta de enlace y adaptadores."), Ui.B(L.T("Ver"), "Btn", delegate { Job(L.T("Configuración de red"), l => { Run.Exec("ipconfig.exe", "/all", l); }); logWrap.Visibility = Visibility.Visible; })).At(0, 11, 0, 11), () => Ui.Why("ipconfig")));
            return PageOf(Head(L.T("Red"), L.T("El DNS traduce nombres de sitios a direcciones. Cambiarlo puede acelerar el primer clic y bloquear sitios, pero no aumenta tu velocidad de descarga.")), Ui.More(Ui.Split(Ui.T(L.T("Servidor DNS"), 15, "Ink", true).Mid(), test).At(0, 0, 0, 10), () => Ui.Why("dns")), Ui.Card(s).Pad(18, 3), Section(L.T("Herramientas")), Ui.Card(tools).Pad(18, 3));
        }
        Button Need_(Button b) { b.IsEnabled = admin; if (!admin) { b.ToolTip = L.T("Necesita permisos de administrador"); ToolTipService.SetShowOnDisabled(b, true); } return b; }

        // ------------------------------------------------------------ reparar
        UIElement FixPage()
        {
            Func<string, string, string, string, Action, UIElement> row = (w, t, d, b, a) => Ui.More(Ui.Setting(t, d, Need_(Ui.B(b, "Btn", a))).At(0, 11, 0, 11), () => Ui.Why(w));
            Func<UIElement[], Border> card = k => { var s = new StackPanel(); foreach (var x in k) { if (s.Children.Count > 0) s.Children.Add(Ui.Rule()); s.Children.Add(x); } return Ui.Card(s).Pad(18, 3); };
            var a1 = card(new[] {
                row("sfc", L.T("Reparar archivos de Windows"), L.T("Corre DISM y luego SFC, en el orden que recomienda Microsoft. Entre 10 y 30 minutos."), L.T("Reparar"), delegate { Job(L.T("Reparando Windows"), l => { l(L.T("Paso 1 de 2: DISM")); int c = Run.Exec("dism.exe", "/Online /Cleanup-Image /RestoreHealth", l); l(L.T("DISM terminó con código ") + c + L.T(". Paso 2 de 2: SFC")); int c2 = Run.Exec("sfc.exe", "/scannow", l); l(c == 0 && c2 == 0 ? L.T("Revisión terminada. Si reparó algo, reinicia.") : L.T("Terminó con avisos (DISM ") + c + L.T(", SFC ") + c2 + L.T("). Revisa el detalle.")); }); }),
                row("wu", L.T("Destrabar una descarga de Windows Update"), L.T("Reinicia sus servicios y su carpeta de descargas cuando una actualización se queda a medias."), L.T("Destrabar"), delegate { Job("Windows Update", FixUpdate); }),
                row("wingetfix", L.T("Reparar winget"), L.T("Vuelve a registrar el instalador de Microsoft cuando no responde."), L.T("Reparar"), delegate { Job("winget", l => { int c = Run.Ps("try{ Get-AppxPackage Microsoft.DesktopAppInstaller | % { Add-AppxPackage -DisableDevelopmentMode -Register ($_.InstallLocation+'\\AppxManifest.xml') -ForceApplicationShutdown -EA Stop }; 'winget registrado de nuevo.' }catch{ $_.Exception.Message; exit 1 }", l); if (c != 0) throw new InvalidOperationException(L.T("abre la Store y actualiza \"Instalador de aplicación\"")); }); }),
                row("icons", L.T("Reconstruir caché de íconos"), L.T("Si ves íconos en blanco o equivocados. La pantalla parpadea un segundo."), L.T("Reconstruir"), delegate { Job(L.T("Caché de íconos"), l => { foreach (var p in Process.GetProcessesByName("explorer")) { try { p.Kill(); p.WaitForExit(3000); } catch { } } string d = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Microsoft\Windows\Explorer"); int n = 0; foreach (var f in Directory.GetFiles(d, "iconcache_*.db")) { try { File.Delete(f); n++; } catch { } } Thread.Sleep(2000); if (Process.GetProcessesByName("explorer").Length == 0) Run.Shell("explorer.exe"); l(n + L.T(" archivos de caché borrados; Windows los rehace solo.")); }); }) });
            var a2 = card(new[] {
                row("battery", L.T("Informe de batería"), L.T("Capacidad original contra la actual. Solo en laptops."), L.T("Generar"), delegate { Report("battery", "/batteryreport", "bateria.html"); }),
                row("energy", L.T("Informe de energía"), L.T("Observa 60 segundos y te resume qué gasta procesador y qué impide suspender."), L.T("Generar"), delegate { Report("energy", "/energy", "energia.html"); }),
                row("disk", L.T("Revisar el disco"), L.T("Estado de salud de tus unidades y revisión de errores en C:, sin reiniciar."), L.T("Revisar"), delegate { Job(L.T("Disco"), l => { Run.Ps("Get-PhysicalDisk | % { $_.FriendlyName + ': ' + $_.HealthStatus + ', ' + $_.MediaType }", l); int c = Run.Exec("chkdsk.exe", "C: /scan", l); l(c == 0 ? L.T("Sin errores en C:.") : L.T("chkdsk terminó con código ") + c + L.T(". Revisa el detalle.")); }); }) });
            var pan = new WrapPanel(); foreach (var x in new[] { "Panel de control|control.exe|", "Programas y características|appwiz.cpl|", "Conexiones de red|ncpa.cpl|", "Sonido clásico|mmsys.cpl|", "Propiedades del sistema|sysdm.cpl|", "Administrar discos|diskmgmt.msc|", "Dispositivos|devmgmt.msc|", "Servicios|services.msc|", "Visor de eventos|eventvwr.msc|", "Características de Windows|optionalfeatures.exe|", "Restaurar sistema|rstrui.exe|", "Editor del registro|regedit.exe|" }) { var p = x.Split('|'); pan.Children.Add(Ui.B(L.T(p[0]), "Btn", delegate { Run.Shell(p[1], p[2]); }).At(0, 0, 8, 8)); }
            var a0 = card(new[] {
                row("rescate", L.T("Quitar lo que dejó otro optimizador"), L.T("Busca bloqueos que quedaron puestos: Windows Update apagado, opciones en gris, servicios desactivados. Tú eliges cuáles quitar."), L.T("Buscar"), RescueSearch),
                row("parche", L.T("Bloquear una actualización de Windows"), L.T("Solo la que te da problemas; las demás siguen llegando. Buscar puede tardar un par de minutos."), L.T("Buscar"), PatchSearch) });
            return PageOf(Head(L.T("Reparar"), L.T("Herramientas oficiales de Windows, con el resultado a la vista.")), a0, Section(L.T("Reparar Windows")), a1, Section(L.T("Diagnóstico")), a2, Section(L.T("Paneles clásicos")), pan);
        }
        void Report(string kind, string arg, string file)
        {
            string f = System.IO.Path.Combine(Paths.Data, file); EnergyReport r = null; bool en = kind == "energy";
            Job(en ? L.T("Informe de energía") : L.T("Informe de batería"), l => { l(en ? L.T("Observando 60 segundos…") : L.T("Generando…")); try { File.Delete(f); } catch { } int c = Run.Exec("powercfg.exe", arg + " /output \"" + f + "\"", l); if (!File.Exists(f)) throw new InvalidOperationException(L.T("Windows no generó el informe (código ") + c + L.Par); if (en) r = EnergyReport.Read(File.ReadAllText(f)); l(L.T("Informe listo.")); }, delegate { if (r != null) { var x = r; WhenFree(delegate { EnergyDialog(x, f); }); } else if (!en && File.Exists(f)) Run.Web(f); });
        }
        void EnergyDialog(EnergyReport r, string file)
        {
            var s = new StackPanel(); s.Children.Add(Ui.T(L.T("Lo que más usó el procesador en ese minuto"), 13.5, "Ink", true));
            if (r.Cpu.Count == 0) s.Children.Add(Ui.T(L.T("Ningún programa gastó lo suficiente como para aparecer. Excelente."), 13, "Ink2").At(0, 4, 0, 0));
            foreach (var p in r.Cpu) s.Children.Add(Fact(p.Value.ToString("0.0") + " %", p.Key));
            s.Children.Add(Ui.T(L.T("Programas que no dejan dormir al PC"), 13.5, "Ink", true).At(0, 16, 0, 0));
            s.Children.Add(Ui.T(r.Awake.Count == 0 ? L.T("Ninguno.") : string.Join(", ", r.Awake.ToArray()) + L.T(". Es normal en juegos, videollamadas y videos abiertos. Si aparece algo que no usas, ciérralo."), 13, "Ink2").At(0, 4, 0, 0));
            s.Children.Add(Ui.T(L.T("El informe completo habla de ahorro de energía. Que diga \"errores\" no significa que algo esté dañado."), 13, "Ink2").At(0, 16, 0, 0));
            s.Children.Add(Small(L.T("Mostrar el archivo en su carpeta"), delegate { Run.Shell("explorer.exe", "/select,\"" + file + "\""); }).At(-6, 8, 0, 0).Left());
            Ask(L.T("Tu informe de energía"), s, L.T("Ver informe completo"), delegate { Run.Web(file); }, false, 560, L.T("Cerrar"));
        }
        static void FixUpdate(Action<string> l)
        {
            string w = Environment.GetFolderPath(Environment.SpecialFolder.Windows), sd = System.IO.Path.Combine(w, "SoftwareDistribution"), old = sd + ".old"; string[] sv = { "wuauserv", "bits", "cryptsvc" };
            foreach (var s in sv) Run.Exec("net.exe", "stop " + s + " /y", null);
            try { if (Directory.Exists(old)) Directory.Delete(old, true); if (Directory.Exists(sd)) Directory.Move(sd, old); l(L.T("Carpeta de descargas renovada.")); }
            finally { foreach (var s in sv.Reverse()) Run.Exec("net.exe", "start " + s, null); }
            Run.Shell("ms-settings:windowsupdate"); l(L.T("Listo. En la ventana que se abrió, presiona \"Buscar actualizaciones\"."));
        }

        // ------------------------------------------------------------ lanzador y teclas
        UIElement LauncherPage()
        {
            Action save = delegate { var disk = Config.Load(); Cfg.Uses = disk.Uses; Cfg.Pinned = disk.Pinned; Cfg.Hidden = disk.Hidden; Cfg.Save(); Load(() => { AgentCtl.Sync(Cfg); return 0; }, z => { }); }; StackPanel all = null;
            var master = Ui.Switch(Cfg.Agent, delegate(bool on) { Cfg.Agent = on; save(); all.IsEnabled = on; all.Opacity = on ? 1 : .5; });
            var cols = Ui.Segments(new[] { "6", "8", "10", "12" }, Math.Max(0, Array.IndexOf(new[] { 6, 8, 10, 12 }, Cfg.Columns)), i => { Cfg.Columns = new[] { 6, 8, 10, 12 }[i]; save(); }); var ics = Ui.Segments(new[] { L.T("Pequeño"), L.T("Mediano"), L.T("Grande") }, Math.Max(0, Array.IndexOf(new[] { 48, 64, 84 }, Cfg.IconSize)), i => { Cfg.IconSize = new[] { 48, 64, 84 }[i]; save(); });
            int nh = Config.Load().Hidden.Count; var hid = Ui.B(nh == 0 ? L.T("Ninguna") : L.T("Volver a mostrar ") + nh, "Btn", null); hid.IsEnabled = nh > 0; hid.Click += delegate { var c = Config.Load(); c.Hidden.Clear(); c.Save(); Cfg.Hidden.Clear(); AgentCtl.Signal("Reload"); hid.IsEnabled = false; Notice(L.T("Todas las apps vuelven a verse en el inicio.")); };
            Func<string, string, bool, Action<bool>, Grid> sw = (t, d, v, a) => Ui.Setting(t, d, Ui.Switch(v, b => { a(b); save(); })).At(0, 11, 0, 11);
            var l1 = Ui.V(sw(L.T("Inicio a pantalla completa"), L.T("Todas tus apps en una grilla, con buscador, calculadora y anclados. Clic derecho en una app para anclarla u ocultarla."), Cfg.Launcher, b => Cfg.Launcher = b), Ui.Rule(), Ui.More(sw(L.T("Abrir con la tecla Windows"), L.T("Las combinaciones como Win+E siguen igual. El botón de la barra y Ctrl+Esc abren el menú Inicio normal."), Cfg.WinKey, b => Cfg.WinKey = b), () => Ui.Why("winkey")), Ui.Rule(), sw(L.T("Abrir con Alt + Espacio"), null, Cfg.AltSpace, b => Cfg.AltSpace = b), Ui.Rule(), Ui.Setting(L.T("Columnas"), null, cols).At(0, 9, 0, 9), Ui.Rule(), Ui.Setting(L.T("Tamaño de los íconos"), null, ics).At(0, 9, 0, 9), Ui.Rule(), sw(L.T("Mostrar nombres"), null, Cfg.Labels, b => Cfg.Labels = b), Ui.Rule(), sw(L.T("Ordenar por uso"), L.T("Primero las que más abres. Este conteo se queda en tu equipo."), Cfg.SortByUse, b => Cfg.SortByUse = b), Ui.Rule(), Ui.Setting(L.T("Apps ocultas"), null, hid).At(0, 11, 0, 11));
            var keys = new System.Windows.Controls.Primitives.UniformGrid { Columns = 3, Margin = Ui.Th(-6, 4, -6, 6) };
            for (int i = 1; i <= 12; i++)
            {
                string k = "F" + i; var cb = new ComboBox { Width = 172 }; cb.SetResourceReference(StyleProperty, "Combo"); foreach (var a in KeyAction.All) cb.Items.Add(a.Name); string v; Cfg.KeyMap.TryGetValue(k, out v); var cur = KeyAction.Find(v ?? "") ?? KeyAction.All[0]; cb.SelectedIndex = Array.IndexOf(KeyAction.All, cur); System.Windows.Automation.AutomationProperties.SetName(cb, k);
                cb.SelectionChanged += delegate { Cfg.KeyMap[k] = KeyAction.All[cb.SelectedIndex].Id; save(); }; var lb = Ui.T(k, 13.5, "Ink", true).Mid(); lb.Width = 34; keys.Children.Add(Ui.H(lb, cb).At(6, 5, 6, 5));
            }
            var fill = Ui.B(L.T("Usar un esquema típico"), "Btn", delegate { var d = new Dictionary<string, string> { { "F1", "mute" }, { "F2", "voldown" }, { "F3", "volup" }, { "F6", "prev" }, { "F7", "play" }, { "F8", "next" }, { "F9", "snip" } }; Cfg.KeyMap = d; Cfg.Keys = true; save(); Go("lanzador"); });
            var ex = Ui.Input("acad, revit, excel", 330); ex.Text = string.Join(", ", Cfg.KeyExclude.ToArray()); ex.LostFocus += delegate { Cfg.KeyExclude = ex.Text.Split(',').Select(x => x.Trim().ToLowerInvariant().Replace(".exe", "")).Where(x => x.Length > 0).Distinct().ToList(); save(); };
            var l2 = Ui.V(Ui.More(sw(L.T("Dar otra función a las teclas F"), L.T("Volumen, música o brillo sin mantener Fn. Con Ctrl, Alt o Shift siguen siendo las F de siempre (Alt+F4, Ctrl+F5)."), Cfg.Keys, b => Cfg.Keys = b), () => Ui.Why("fkeys")), Ui.Rule(), keys, fill.At(0, 4, 0, 14).Left(), Ui.Rule(), Ui.Setting(L.T("Programas donde no cambian"), L.T("Ahí las F funcionan normal, para no romper atajos como F3 y F8 en AutoCAD."), ex).At(0, 11, 0, 11));
            var test = Ui.B(L.T("Probar ahora"), "BtnPrimary", delegate { if (!AgentCtl.Signal("Show")) Notice(L.T("Actívalo primero con el interruptor de arriba."), true); });
            all = Ui.V(Ui.Split(Section(L.T("Pantalla de inicio")), test.At(0, 16, 0, 0)), Ui.Card(l1).Pad(18, 3), Section(L.T("Teclas F")), Ui.Card(l2).Pad(18, 3)); all.IsEnabled = Cfg.Agent; all.Opacity = Cfg.Agent ? 1 : .5;
            return PageOf(Head(L.T("Lanzador y teclas"), null), Ui.Card(Ui.More(Ui.Setting(L.T("Mantener activo"), L.T("Un proceso ligero se inicia con Windows, sin permisos de administrador. Queda un ícono junto al reloj para pausarlo o salir."), master), () => Ui.Why("agent")), 18), all);
        }

        // ------------------------------------------------------------ historial y opciones
        void UndoAll()
        {
            int n = Engine.Journal.Entries.Count(e => !e.Undone); if (n == 0) { Notice(L.T("No hay cambios que deshacer.")); return; }
            Ask(L.T("¿Deshacer ") + (n == 1 ? L.T("el cambio") : L.T("los ") + n + L.T(" cambios")) + L.Ask, Ui.T(L.T("Cada valor vuelve exactamente a como estaba antes de usar Nítido. No recupera archivos borrados ni apps quitadas."), 13.5, "Ink2"), L.T("Deshacer todo"), delegate { Job(L.T("Deshaciendo"), l => { int k = Engine.UndoAll(l); Sys.Broadcast(); l(k + L.T(" cambios deshechos.")); }, delegate { Theme.Apply(Cfg); Pend(Need.Reinicio); Go(Page); }); }, true);
        }
        UIElement HistoryPage()
        {
            var s = new StackPanel(); var l = Engine.Journal.Entries.AsEnumerable().Reverse().Take(200).ToList();
            foreach (var x in l)
            {
                var e = x; UIElement r = e.Undone ? (UIElement)Ui.T(L.T("Deshecho"), 12.5, "Ink3").Mid() : Ui.B(L.T("Deshacer"), "Btn", delegate { var t = Catalog.All.FirstOrDefault(c => c.Id == e.Id); Load(() => { Engine.Undo(e); Sys.Broadcast(); return 0; }, z => { Notice(L.T("Deshecho: ") + e.Title); if (t != null) Pend(t.Need); Go("historial"); }); });
                if (s.Children.Count > 0) s.Children.Add(Ui.Rule()); s.Children.Add(Ui.Setting(e.Title, e.When + (e.Changes.Count == 1 ? L.T("  ·  1 valor") : "  ·  " + e.Changes.Count + L.T(" valores")), r).At(0, 10, 0, 10));
            }
            var u = Ui.B(L.T("Deshacer todo"), "Btn", UndoAll, "undo-2"); u.IsEnabled = l.Any(e => !e.Undone);
            return PageOf(Ui.Split(Head(L.T("Historial"), L.T("Qué cambió Nítido y qué había antes.")), u.TopRight()), l.Count == 0 ? (UIElement)Ui.T(L.T("Todavía no has cambiado nada."), 13.5, "Ink2") : Ui.Card(s).Pad(18, 3));
        }
        static Button Swatch(Look l, bool on, Action pick)
        {
            var bars = new StackPanel { Orientation = Orientation.Horizontal }; for (int i = 0; i < 5; i++) bars.Children.Add(new Border { Width = 5, Height = 15, CornerRadius = new CornerRadius(2.5), Background = l.B(i < 3 ? 10 : 6), Margin = Ui.Th(0, 0, 3, 0) });
            var card = new Border { Background = l.B(1), BorderBrush = l.B(4), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(4), Padding = Ui.Th(8, 7, 8, 7), Child = Ui.V(new Border { Width = 26, Height = 4, CornerRadius = new CornerRadius(2), Background = l.B(7), HorizontalAlignment = HorizontalAlignment.Left, Margin = Ui.Th(0, 0, 0, 7) }, bars) };
            var prev = new Border { Background = l.B(0), CornerRadius = new CornerRadius(6), BorderBrush = l.B(4), BorderThickness = new Thickness(1), Padding = Ui.Th(9, 9, 9, 9), Child = card };
            var b = Ui.B("", "BtnCard", pick); b.Padding = Ui.Th(5, 5, 5, 5); b.Margin = new Thickness(3); var n = Ui.T(L.T(l.Name), 12, on ? "Ink" : "Ink2", on); n.TextWrapping = TextWrapping.NoWrap; n.TextTrimming = TextTrimming.CharacterEllipsis; n.HorizontalAlignment = HorizontalAlignment.Center; b.Content = Ui.V(prev, n.At(0, 6, 0, 2)); b.ToolTip = L.T(l.Name);
            if (on) { b.SetResourceReference(BorderBrushProperty, "Accent"); b.BorderThickness = new Thickness(2); b.Padding = Ui.Th(4, 4, 4, 4); }
            System.Windows.Automation.AutomationProperties.SetName(b, L.T("Tema ") + L.T(l.Name) + (on ? L.T(", en uso") : "")); return b;
        }
        // Tres decisiones en orden: modo, fondo y color. Cada una conserva las otras dos.
        UIElement ThemeCard()
        {
            var tiles = new System.Windows.Controls.Primitives.UniformGrid { Margin = Ui.Th(-3, 10, -3, 8) }; Action paint = null;
            Action<Look, bool> use = (l, follow) => { Action<Config> a = c => { c.Theme = l.Id; c.FollowWindows = follow; }; a(Cfg); var d = Config.Load(); a(d); d.Save(); Theme.Apply(Cfg); AgentCtl.Signal("Reload"); paint(); };
            paint = delegate { var now = Theme.Current; tiles.Children.Clear(); foreach (var h in Theme.Hues) { var l = Theme.Of(h, now.Back, now.Dark); tiles.Children.Add(Swatch(l, l == now, delegate { use(l, Cfg.FollowWindows); })); } };
            Action cols = delegate { tiles.Columns = ActualWidth > 1080 ? 8 : 5; }; cols(); tiles.SizeChanged += delegate { cols(); }; paint();
            var mode = Ui.Segments(new[] { L.T("Claro"), L.T("Oscuro"), L.T("Igual que Windows") }, Cfg.FollowWindows ? 2 : Theme.Current.Dark ? 1 : 0, i => { var c = Theme.Current; use(i == 2 ? c : Theme.Of(c.Hue, c.Back, i == 1), i == 2); });
            var back = Ui.Segments(new[] { L.T("Con color"), L.T("Puro"), L.T("Cristal") }, Theme.Current.Back, i => { var c = Theme.Current; use(Theme.Of(c.Hue, i, c.Dark), Cfg.FollowWindows); });
            return Ui.Card(Ui.V(Ui.Setting(L.T("Modo"), L.T("\"Igual que Windows\" cambia solo entre claro y oscuro."), mode).At(0, 11, 0, 11), Ui.Rule(), Ui.Setting(L.T("Fondo"), L.T("Con color tiñe apenas el fondo. Puro usa blanco o negro total. Cristal agrega luces y transparencias."), back).At(0, 11, 0, 11), Ui.Rule(), Ui.T(L.T("Color"), 13.5, "Ink", true).At(0, 14, 0, 0), tiles)).Pad(18, 3);
        }
        ComboBox LangCombo(List<string> codes)
        {
            var cb = new ComboBox { Width = 172 }; cb.SetResourceReference(StyleProperty, "Combo"); foreach (var c in codes) cb.Items.Add(L.NameOf(c)); cb.SelectedIndex = codes.IndexOf(L.Code); System.Windows.Automation.AutomationProperties.SetName(cb, L.T("Idioma"));
            // Solo cambia al elegir de la lista abierta: con la rueda del mouse o las flechas se reiniciaría sin querer.
            cb.PreviewMouseWheel += (s, e) => { if (!cb.IsDropDownOpen) { e.Handled = true; } };
            cb.PreviewKeyDown += (s, e) => { if (!cb.IsDropDownOpen && e.Key != Key.Tab) { e.Handled = true; if (e.Key == Key.Down || e.Key == Key.Up || e.Key == Key.Space || e.Key == Key.Enter) cb.IsDropDownOpen = true; } };
            cb.DropDownClosed += delegate { if (cb.SelectedIndex >= 0) SetLang(codes[cb.SelectedIndex]); }; return cb;
        }
        void SetLang(string c)
        {
            if (c == L.Code) return; if (busy) { Notice(L.T("Espera a que termine el trabajo en curso."), true); Go("opciones"); return; }
            var d = Config.Load(); d.Lang = c; d.Save();
            if (Cfg.Agent) { AgentCtl.Signal("Exit"); Thread.Sleep(400); try { AgentCtl.Sync(d); } catch (Exception ex) { Log.Write("Idioma: " + ex.Message); } }
            try { Process.Start(new ProcessStartInfo(Paths.Exe, admin ? "--reinicio" : "--reinicio --sin-admin") { UseShellExecute = false }); Close(); } catch (Exception ex) { Notice(ex.Message, true); }
        }
        void CheckUpdate(bool quiet)
        {
            Updates.Found f = null; string err = null; Task.Factory.StartNew(delegate { try { f = Updates.Check(); } catch (Exception ex) { err = ex.Message; } }).ContinueWith(delegate
            {
                if (err != null) { Log.Write("Versiones: " + err); if (!quiet) Notice(L.T("No se pudo consultar la última versión. ") + err, true); return; }
                if (f != null) Notice(string.Format(L.T("Hay una versión nueva: {0}. Tú tienes la {1}."), f.Number, Reporte.Version), false, L.T("Ver qué trae"), delegate { Run.Web(Updates.Page); }); else if (!quiet) Notice(L.T("Ya tienes la última versión."));
            }, TaskScheduler.FromCurrentSynchronizationContext());
        }
        // Reporte sin telemetría: se arma en pantalla, se ve completo y la persona lo copia y lo pega donde quiera.
        public void ReportDialog(int kind, string error = null)
        {
            string tech = null; bool git = Info.Repo.Length > 0;
            var text = Ui.Input(L.T("Tu mensaje"), 0); text.AcceptsReturn = true; text.TextWrapping = TextWrapping.Wrap; text.Height = 110; text.VerticalContentAlignment = VerticalAlignment.Top; text.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
            var ask = Ui.T("", 13, "Ink2"); string[] q = { L.T("¿Qué hiciste, qué esperabas y qué pasó?"), L.T("¿Qué te gustaría que hiciera Nítido y para qué lo usarías?"), L.T("¿Qué texto está mal y cómo debería decir?") }; ask.Text = q[kind];
            var view = new TextBox { IsReadOnly = true, FontFamily = Ui.Text, FontSize = 12.5, BorderThickness = new Thickness(0), Background = Brushes.Transparent, TextWrapping = TextWrapping.Wrap, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Height = 130, Text = L.T("Reuniendo datos…") }; view.SetResourceReference(ForegroundProperty, "Ink2"); System.Windows.Automation.AutomationProperties.SetName(view, L.T("Datos técnicos incluidos"));
            var box = new Border { Child = view, CornerRadius = new CornerRadius(8), Padding = Ui.Th(12, 8, 8, 8), BorderThickness = new Thickness(1) }; box.SetResourceReference(Border.BackgroundProperty, "Card2"); box.SetResourceReference(Border.BorderBrushProperty, "Line");
            var inc = Ui.Check(L.T("Incluir estos datos técnicos (sin tu nombre, correo ni IP)"), kind == 0); inc.Click += delegate { box.Opacity = inc.IsChecked == true ? 1 : .45; }; box.Opacity = kind == 0 ? 1 : .45;
            var seg = Ui.Segments(new[] { L.T("Falla"), L.T("Idea"), L.T("Traducción") }, kind, i => { kind = i; ask.Text = q[i]; inc.IsChecked = i == 0; box.Opacity = i == 0 ? 1 : .45; });
            var body = Ui.V(seg, ask.At(0, 14, 0, 6), text, inc.At(0, 14, 0, 6), box, Ui.T(git ? L.T("Se copia el texto y se abre la página del proyecto en GitHub: pégalo ahí con Ctrl+V. Necesitas una cuenta gratis, y lo que publiques lo verá cualquiera.") : L.T("Se copia el texto para que lo pegues en un correo o un chat."), 12.5, "Ink2").At(0, 12, 0, 0));
            Action copy = delegate
            {
                string full = Reporte.Build(text.Text, inc.IsChecked == true ? tech ?? Reporte.Tech(admin, error) : null); if (full.Trim().Length == 0) { Notice(L.T("El reporte está vacío."), true); return; }
                try { Clipboard.SetText(full); } catch { Notice(L.T("Otro programa está usando el portapapeles. Inténtalo de nuevo."), true); return; }
                Notice(git ? L.T("Reporte copiado. Pégalo en la página que se abrió.") : L.T("Reporte copiado. Pégalo donde quieras enviarlo.")); if (git) Run.Web("https://github.com/" + Info.Repo + "/issues/new?template=" + Reporte.Files[kind]);
            };
            Ask(L.T("Cuéntanos qué pasó"), body, git ? L.T("Copiar y abrir GitHub") : L.T("Copiar reporte"), copy, false, 620); Dispatcher.BeginInvoke(new Action(delegate { text.Focus(); Keyboard.Focus(text); }), DispatcherPriority.Input);
            body.Margin = Ui.Th(0, 0, 14, 0);
            Task.Factory.StartNew(() => Reporte.Tech(admin, error)).ContinueWith(delegate(Task<string> t) { tech = t.Exception == null ? t.Result : ""; view.Text = tech; }, TaskScheduler.FromCurrentSynchronizationContext());
        }
        public class Profile { public string App { get; set; } public List<string> Tweaks { get; set; } public List<string> Apps { get; set; } }
        UIElement OptionsPage()
        {
            var ex = Ui.B(L.T("Guardar"), "Btn", delegate { var d = new Microsoft.Win32.SaveFileDialog { FileName = "mi-windows.json", Filter = L.T("Perfil de Nítido (*.json)|*.json") }; if (d.ShowDialog(this) != true) return; Load(() => { var ids = Winget.InstalledIds(); var p = new Profile { App = "Nitido", Tweaks = Catalog.Of(null).Where(t => t.IsOn()).Select(t => t.Id).ToList(), Apps = AppCatalog.All.Where(a => ids.Contains(a.Id.Replace("msstore:", ""))).Select(a => a.Id).ToList() }; Json.Save(d.FileName, p); return p; }, p => Notice(F(L.T("Perfil guardado: {0} ajustes y {1} apps."), p.Tweaks.Count, p.Apps.Count))); });
            var im = Ui.B(L.T("Abrir"), "Btn", delegate { var d = new Microsoft.Win32.OpenFileDialog { Filter = L.T("Perfil de Nítido (*.json)|*.json") }; if (d.ShowDialog(this) != true) return; Profile p; try { p = Json.From<Profile>(File.ReadAllText(d.FileName)); if (p == null || p.App != "Nitido" || p.Tweaks == null) throw new FormatException(); } catch { Notice(L.T("Ese archivo no es un perfil de Nítido."), true); return; }
                var apps = AppCatalog.All.Where(a => p.Apps != null && p.Apps.Contains(a.Id)).Select(a => a.Id).ToList(); Review(L.T("Aplicar perfil"), Catalog.Of(null).Where(t => p.Tweaks.Contains(t.Id)).ToList(), delegate { if (apps.Count > 0 && Winget.Exe != null) Load(new Func<HashSet<string>>(Winget.InstalledIds), have => InstallApps(apps.Where(a => !have.Contains(a.Replace("msstore:", ""))).ToList())); }); });
            var c1 = Ui.V(Ui.Setting(L.T("Guardar mi configuración"), L.T("Un archivo con tus ajustes activos y tus apps, para dejar otro equipo igual."), ex).At(0, 11, 0, 11), Ui.Rule(), Ui.Setting(L.T("Aplicar una configuración guardada"), L.T("Primero ves la lista de cambios; tú confirmas."), im).At(0, 11, 0, 11), Ui.Rule(), Ui.Setting(L.T("Registro de la app"), L.T("Todo lo que Nítido hizo, línea por línea."), Ui.B(L.T("Abrir"), "Btn", delegate { if (File.Exists(Paths.Log)) Run.Shell("notepad.exe", "\"" + Paths.Log + "\""); else Notice(L.T("Aún no hay registro.")); })).At(0, 11, 0, 11));
            var no = Ui.V(Ui.T(L.T("Lo que no vas a encontrar aquí"), 13.5, "Ink", true), Ui.T(L.T("Nada que apague Windows Defender, el firewall o Windows Update para siempre: el equipo queda expuesto y no corre más rápido. Tampoco \"limpiadores\" del registro ni trucos de FPS sin evidencia."), 13, "Ink2").At(0, 4, 0, 0), Ui.T(L.T("Sobre Nítido"), 13.5, "Ink", true).At(0, 16, 0, 0), Ui.T(string.Format(L.T("Versión {0}. Sin cuentas, sin publicidad, sin telemetría. Solo usa internet cuando instalas programas, mides el DNS o buscas una versión nueva. Es de código abierto: cualquiera puede revisar qué hace."), Reporte.Version), 13, "Ink2").At(0, 4, 0, 0));
            var codes = L.Codes; var lang = Ui.Setting(L.T("Idioma"), L.T("Nítido se cierra y se vuelve a abrir para cambiarlo."), codes.Count > 3 ? (UIElement)LangCombo(codes) : Ui.Segments(codes.Select(c => L.NameOf(c)).ToArray(), codes.IndexOf(L.Code), i => SetLang(codes[i])));
            var help = Ui.V(Ui.Setting(L.T("Reportar una falla o proponer una idea"), L.T("Escribes qué pasó y ves exactamente qué datos se incluyen. Nítido no envía nada por su cuenta."), Ui.B(L.T("Escribir"), "Btn", delegate { ReportDialog(0); })).At(0, 11, 0, 11));
            if (Info.Repo.Length > 0)
            {
                help.Children.Add(Ui.Rule()); help.Children.Add(Ui.Setting(L.T("Buscar versión nueva"), L.T("Pregunta a GitHub cuál es la última. Si hay una, tú la descargas."), Ui.B(L.T("Consultar"), "Btn", delegate { CheckUpdate(false); })).At(0, 11, 0, 11));
                help.Children.Add(Ui.Rule()); help.Children.Add(Ui.Setting(L.T("Avisarme de versiones nuevas al abrir"), L.T("Apagado de fábrica. GitHub verá tu dirección IP, como al visitar cualquier página."), Ui.Switch(Cfg.AutoCheck, on => { Cfg.AutoCheck = on; var c = Config.Load(); c.AutoCheck = on; c.Save(); })).At(0, 11, 0, 11));
                help.Children.Add(Ui.Rule()); help.Children.Add(Ui.Setting(L.T("Página del proyecto"), L.T("Código fuente, versiones y problemas conocidos."), Ui.B(L.T("Abrir"), "Btn", delegate { Run.Web("https://github.com/" + Info.Repo); }, "external-link")).At(0, 11, 0, 11));
            }
            return PageOf(Head(L.T("Opciones"), null), Ui.Card(lang, 18).At(0, 0, 0, 0), Section(L.T("Tema")), ThemeCard(), Section(L.T("Tu configuración")), Ui.Card(c1).Pad(18, 3), Section(L.T("Comentarios y versiones")), Ui.Card(help).Pad(18, 3), Ui.Card(no, 18).At(0, 14, 0, 0));
        }
    }

    public static class Ext
    {
        public static Border Pad(this Border b, double x, double y) { b.Padding = Ui.Th(x, y, x, y); return b; }
        public static T Left<T>(this T e) where T : FrameworkElement { e.HorizontalAlignment = HorizontalAlignment.Left; return e; }
        public static T Mid<T>(this T e) where T : FrameworkElement { e.VerticalAlignment = VerticalAlignment.Center; return e; }
        public static T TopRight<T>(this T e) where T : FrameworkElement { e.VerticalAlignment = VerticalAlignment.Top; return e; }
    }
}
