// Nítido — página Diagnóstico y los avisos de lo que cambió por fuera.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace Nitido
{
    public partial class MainWindow
    {
        Drift.Result drift; bool driftRead;
        static string F(string key, params object[] a) { return string.Format(key, a); }

        // ------------------------------------------------------------ qué cambió desde la última vez
        void CheckDrift()
        {
            Load(new Func<Drift.Result>(Drift.Check), r =>
            {
                bool first = !driftRead; driftRead = true; drift = r; if (Page == "inicio" && host.Tag as string == "inicio" && (r.Tweaks.Count > 0 || r.Apps.Count > 0)) Go("inicio");
                if (first && r.Updated && r.Tweaks.Count == 0 && r.Apps.Count == 0 && r.Kept > 0) Notice(F(L.T("Windows se actualizó y tus ajustes siguen como los dejaste ({0})."), r.Kept));
            });
        }
        UIElement DriftCard()
        {
            if (drift == null || (drift.Tweaks.Count == 0 && drift.Apps.Count == 0)) return null; int n = drift.Tweaks.Count, a = drift.Apps.Count;
            string t = n == 0 ? (a == 1 ? L.T("Volvió 1 app que habías quitado") : F(L.T("Volvieron {0} apps que habías quitado"), a)) : n == 1 ? L.T("1 ajuste ya no está como lo dejaste") : F(L.T("{0} ajustes ya no están como los dejaste"), n);
            string d = (n > 0 && a > 0 ? (a == 1 ? L.T("También volvió 1 app que habías quitado.") : F(L.T("También volvieron {0} apps que habías quitado."), a)) + " " : "") + (drift.From != null ? F(L.T("En estos días Windows pasó de la versión {0} a la {1}, y pudo ser eso."), drift.From, drift.To) : L.T("Pudo ser una actualización, otro programa o tú."));
            var ic = Ui.Ico("triangle-alert", 20, "Warn"); ic.VerticalAlignment = VerticalAlignment.Top; ic.Margin = Ui.Th(0, 1, 13, 0); var g = new DockPanel(); DockPanel.SetDock(ic, Dock.Left); g.Children.Add(ic);
            g.Children.Add(Ui.Split(Ui.V(Ui.T(t, 14.5, "Ink", true), Ui.T(d, 12.5, "Ink2").At(0, 3, 16, 0)), Ui.B(L.T("Ver qué cambió"), "Btn", DriftDialog).Mid()));
            var c = Ui.Card(g, 16); c.SetResourceReference(Border.BackgroundProperty, "WarnSoft"); return c.At(0, 0, 0, 12);
        }
        static string Said(object v) { return v == null ? L.T("no existe") : Convert.ToString(v).Length == 0 ? L.T("vacío") : Convert.ToString(v); }
        void DriftDialog()
        {
            var s = new StackPanel(); var picks = new List<KeyValuePair<CheckBox, Drift.Item>>(); var apps = new List<KeyValuePair<CheckBox, Bloat>>();
            s.Children.Add(Ui.T(L.T("Marca lo que quieras volver a dejar como estaba. Lo que desmarques se queda como está ahora y no te lo vuelvo a avisar."), 13, "Ink2").At(0, 0, 0, 10));
            foreach (var x in drift.Tweaks)
            {
                var it = x; bool can = admin || !it.Tweak.Admin; var c = Ui.Check("", can); c.IsEnabled = can; if (!can) c.ToolTip = L.T("Necesita permisos de administrador"); ToolTipService.SetShowOnDisabled(c, true);
                c.Content = Ui.V(Ui.T(it.Tweak.Title, 13.5, "Ink", true), Ui.T(string.Join("\n", it.Diffs.Select(q => F(L.T("{0}: quedó en {1}, ahora {2}"), q.What.Length == 0 ? L.T("(Predeterminado)") : q.What, Said(q.Left), Said(q.Now))).ToArray()), 12.5, "Ink2").At(0, 2, 0, 0));
                System.Windows.Automation.AutomationProperties.SetName(c, it.Tweak.Title); c.Margin = Ui.Th(0, 7, 10, 5); picks.Add(new KeyValuePair<CheckBox, Drift.Item>(c, it)); s.Children.Add(Ui.More(c, () => Detail(it.Tweak), 28));
            }
            if (drift.Apps.Count > 0) s.Children.Add(Ui.T(L.T("Apps que volvieron"), 12.5, "Ink2", true).At(0, 12, 0, 4));
            foreach (var x in drift.Apps) { var c = Ui.Check("", false); c.Content = Ui.V(Ui.T(x.Name, 13.5, "Ink", true), Ui.T(L.T("Márcala para quitarla otra vez, con sus datos locales."), 12.5, "Ink2").At(0, 2, 0, 0)); System.Windows.Automation.AutomationProperties.SetName(c, x.Name); c.Margin = Ui.Th(0, 7, 10, 5); apps.Add(new KeyValuePair<CheckBox, Bloat>(c, x)); s.Children.Add(c); }
            s.Children.Add(Ui.Rule().At(0, 14, 0, 4)); s.Children.Add(Ui.More(new Grid(), () => Ui.Why("cambios")));
            Ask(L.T("Qué cambió desde que lo activaste"), s, L.T("Guardar decisión"), delegate
            {
                var on = picks.Where(p => p.Key.IsChecked == true).Select(p => p.Value).ToList(); var keep = picks.Where(p => p.Key.IsChecked != true && p.Key.IsEnabled).Select(p => p.Value.Key).ToList();
                var out2 = apps.Where(p => p.Key.IsChecked == true).Select(p => p.Value).ToList(); var stay = apps.Where(p => p.Key.IsChecked != true).Select(p => p.Value.Pkg).ToList();
                Estado.Edit(e => { e.Ignored.AddRange(keep.Where(k => !e.Ignored.Contains(k))); e.RemovedApps.RemoveAll(stay.Contains); });
                if (on.Count > 0) Apply(L.T("Volver a activar"), on.Select(i => i.Tweak).ToList(), 0, false, false, CheckDrift); if (out2.Count > 0) RemoveApps(out2); drift = null; Go(Page); if (on.Count == 0) CheckDrift();
            }, false, 640);
        }

        // ------------------------------------------------------------ página
        UIElement DiagPage()
        {
            var why = new ContentControl { Focusable = false, Content = Ui.Card(Ui.T(L.T("Revisando tu PC…"), 13.5, "Ink2")) }; Button again = null;
            Action run = delegate { again.IsEnabled = false; why.Content = Ui.Card(Ui.T(L.T("Revisando tu PC…"), 13.5, "Ink2")); Load(() => Diagnostico.Read(perf), e => { again.IsEnabled = true; why.Content = Findings(Diagnostico.Rules(e), e); }); };
            again = Ui.B(L.T("Revisar de nuevo"), "Btn", run, "refresh-cw"); var core = new ContentControl { Focusable = false };
            Load(new Func<int>(Diagnostico.MemoryIntegrity), n => core.Content = CoreCard(n)); run();
            var measure = new ContentControl { Focusable = false, Content = MeasureCard() };
            return PageOf(Ui.Split(Head(L.T("Diagnóstico"), L.T("Qué puede estar frenando tu PC, y si los cambios sirvieron de algo.")), again.TopRight()), why, Section(L.T("Antes y después")), measure, Section(L.T("Seguridad que puede costar rendimiento")), core);
        }
        public UIElement Findings(List<Hallazgo> l, Equipo e)
        {
            var s = new StackPanel(); var fine = Diagnostico.Fine(e, l);
            if (l.Count == 0) s.Children.Add(Ui.V(Ui.T(L.T("No encontré nada que explique lentitud"), 14.5, "Ink", true), Ui.T(L.T("Si igual lo sientes lento, fíjate cuándo pasa: solo con un programa, solo en internet o cuando se calienta."), 13, "Ink2").At(0, 3, 0, 0)).At(0, 13, 0, 13));
            foreach (var x in l)
            {
                var h = x; if (s.Children.Count > 0) s.Children.Add(Ui.Rule()); var ic = Ui.Ico(h.Level == 2 ? "triangle-alert" : "info", 18, h.Level == 2 ? "Warn" : "Accent"); ic.VerticalAlignment = VerticalAlignment.Top; ic.Margin = Ui.Th(0, 1, 13, 0);
                var d = new DockPanel(); DockPanel.SetDock(ic, Dock.Left); d.Children.Add(ic); d.Children.Add(Ui.Setting(h.Title, h.Text, h.Button == null ? null : Ui.B(h.Button, "Btn", delegate { Follow(h.Go); }))); s.Children.Add(d.At(0, 13, 0, 13));
            }
            if (fine.Count > 0) { s.Children.Add(Ui.Rule()); s.Children.Add(Ui.T(F(L.T("Revisado y en orden: {0}."), string.Join(L.Sep, fine.ToArray())), 12.5, "Ink2").At(0, 12, 0, 0)); }
            return Ui.Card(Ui.More(s, () => Ui.Why("diag"))).Pad(18, 3);
        }
        void Follow(string go)
        {
            if (go == "plan") Load(new Func<List<Power.Plan>>(Power.Plans), PlanDialog); else if (go == "rescate") RescueSearch(); else if (navs.ContainsKey(go)) { if (go == "apps") appTab = 2; Show(go); } else Run.Shell(go);
        }
        UIElement CoreCard(int state)
        {
            string t = state == 1 ? L.T("Encendida") : state == 0 ? L.T("Apagada") : L.T("Windows no lo informa");
            var row = Ui.Setting(L.T("Integridad de memoria"), state == 1 ? L.T("Protege el corazón de Windows de drivers maliciosos. Puede restar algunos FPS; en el uso diario casi no se nota.") : state == 0 ? L.T("Esta protección está apagada. Encenderla es más seguro y algunos juegos en línea la exigen; puede restar algunos FPS.") : L.T("Puedes verla en Seguridad de Windows > Seguridad del dispositivo > Aislamiento del núcleo."), Ui.B(L.T("Abrir Seguridad de Windows"), "Btn", delegate { Run.Shell("windowsdefender://coreisolation"); }, "external-link"), Ui.Badge(t, state == 1 ? "Accent" : "Ink2", state == 1 ? "AccentSoft" : "Hover"));
            return Ui.Card(Ui.More(row.At(0, 12, 0, 12), () => Ui.Why("hvci"))).Pad(18, 3);
        }

        // ------------------------------------------------------------ antes y después
        void Measure(bool fresh)
        {
            Medida m = null; Job(L.T("Medir el equipo"), l => { m = Medir.Take(l); Estado.Edit(e => { if (fresh) e.Measures.Clear(); while (e.Measures.Count > 1) e.Measures.RemoveAt(1); e.Measures.Add(m); }); l(L.T("Medición guardada.")); }, delegate { if (Page == "diagnostico") Go("diagnostico"); });
        }
        public UIElement MeasureCard()
        {
            var l = Estado.Load().Measures; var s = new StackPanel();
            if (l.Count == 0) s.Children.Add(Ui.Setting(L.T("Mide antes de cambiar nada"), L.T("Reinicia, espera 5 minutos y mide. Después de aplicar tus cambios, repites lo mismo y Nítido compara."), Ui.B(L.T("Medir ahora (30 segundos)"), "BtnPrimary", delegate { Measure(true); }, "timer")));
            else if (l.Count == 1)
            {
                s.Children.Add(Ui.Setting(L.T("Ya tienes la medición de antes"), F(L.T("Del {0}: {1} de memoria en uso y {2} procesos."), l[0].When, Sys.Size((long)(l[0].Ram * 1048576)), l[0].Procs) + " " + L.T("Aplica tus cambios, reinicia, espera 5 minutos y mide otra vez."), Ui.B(L.T("Medir el después"), "BtnPrimary", delegate { Measure(false); }, "timer")));
                s.Children.Add(Small(L.T("Empezar de nuevo"), delegate { Measure(true); }).At(-6, 6, 0, 0).Left());
            }
            else
            {
                Medida a = l[0], b = l[l.Count - 1]; var g = new Grid(); foreach (double w in new[] { 1.5, 1, 1, 1.5 }) g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(w, GridUnitType.Star) }); int r = 0;
                Action<string[], string, bool> add = delegate(string[] c, string last, bool bold) { g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); for (int i = 0; i < 4; i++) { var t = Ui.T(c[i], bold ? 12.5 : 13.5, i == 3 ? last : bold || i == 0 ? "Ink2" : "Ink", bold || i == 2).At(0, 6, 12, 6); Grid.SetRow(t, r); Grid.SetColumn(t, i); g.Children.Add(t); } r++; };
                add(new[] { "", L.T("Antes") + "\n" + a.When, L.T("Después") + "\n" + b.When, L.T("Diferencia") }, "Ink2", true);
                foreach (var x in Medir.Compare(a, b)) add(new[] { x.Name, x.Before, x.After, x.Change }, x.Verdict == -1 ? "Accent" : x.Verdict == 1 ? "Warn" : "Ink2", false);
                s.Children.Add(g); foreach (var w in Medir.Warnings(a, b)) s.Children.Add(Ui.T(w, 12.5, "Warn").At(0, 6, 0, 0));
                s.Children.Add(Ui.T(L.T("Menos memoria y menos procesos no significan más FPS. Esto muestra qué cambió en Windows, no en tus juegos."), 12.5, "Ink2").At(0, 8, 0, 0));
                s.Children.Add(Ui.H(Ui.B(L.T("Copiar resultado"), "Btn", delegate { try { Clipboard.SetText(Medir.Text(a, b)); Notice(L.T("Resultado copiado.")); } catch { Notice(L.T("Otro programa está usando el portapapeles. Inténtalo de nuevo."), true); } }, "copy").At(0, 0, 8, 0), Ui.B(L.T("Repetir el después"), "Btn", delegate { Measure(false); }, "timer").At(0, 0, 8, 0), Small(L.T("Empezar de nuevo"), delegate { Ask(L.T("¿Empezar de nuevo?"), Ui.T(L.T("Se borran las dos mediciones y se toma una nueva de antes."), 13.5, "Ink2"), L.T("Empezar de nuevo"), delegate { Measure(true); }); })).At(0, 14, 0, 0));
            }
            return Ui.Card(Ui.More(s, () => Ui.Why("medir")), 18);
        }
    }
}
