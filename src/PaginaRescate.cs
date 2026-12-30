// Nítido — diálogos para quitar lo que dejó otro optimizador y para bloquear una actualización puntual.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace Nitido
{
    public partial class MainWindow
    {
        // ------------------------------------------------------------ lo que dejó otro optimizador
        void RescueSearch()
        {
            string who = null;
            Load(() => { who = Rescate.Owner(); return who != null ? new List<Bloqueo>() : Rescate.Scan(); }, l =>
            {
                if (who != null) { Notice(F(L.T("Este equipo lo administra {0}. Los bloqueos los puso su área de informática, así que Nítido no los toca."), who), true); return; }
                if (l.Count == 0) { Notice(L.T("No encontré bloqueos de otros programas.")); return; } RescueDialog(l);
            });
        }
        static string Shown(Resto x)
        {
            if (x.Type == "svc") return F(L.T("Servicio {0}: desactivado"), x.Name) + " → " + ((int)x.To == 2 ? L.T("automático") : L.T("se enciende cuando hace falta"));
            if (x.Type == "task") return F(L.T("Tarea {0}: apagada"), x.Name.Substring(x.Name.LastIndexOf('\\') + 1)) + " → " + L.T("encendida");
            string v = x.Now is string[] ? string.Join(" ", (string[])x.Now) : x.Now is byte[] ? "…" : Said(x.Now); if (v.Length > 60) v = v.Substring(0, 60) + "…";
            return x.Root + "\\" + x.Path + "\\" + (x.Name.Length == 0 ? L.T("(Predeterminado)") : x.Name) + " = " + v + " → " + (x.To == null ? L.T("se borra") : Convert.ToString(x.To));
        }
        void RescueDialog(List<Bloqueo> l)
        {
            var s = new StackPanel(); var picks = new List<KeyValuePair<CheckBox, Bloqueo>>();
            s.Children.Add(Ui.T(L.T("Nítido no puede saber quién los puso: pudo ser otro optimizador, un antivirus o tú. Revisa antes de aplicar. Todo queda en Historial y se puede deshacer."), 13, "Ink2").At(0, 0, 0, 6));
            foreach (bool main in new[] { true, false })
            {
                var g = l.Where(b => b.Pick == main).ToList(); if (g.Count == 0) continue;
                s.Children.Add(Ui.T(main ? L.T("Conviene quitarlos") : L.T("Pueden estar así a propósito"), 12.5, "Ink2", true).At(0, 12, 0, 4));
                foreach (var x in g)
                {
                    var b = x; var c = Ui.Check("", b.Pick); c.Content = Ui.V(Ui.T(b.Title, 13.5, "Ink", true), Ui.T(b.Text, 12.5, "Ink2").At(0, 2, 0, 0)); System.Windows.Automation.AutomationProperties.SetName(c, b.Title); c.Margin = Ui.Th(0, 7, 10, 5);
                    picks.Add(new KeyValuePair<CheckBox, Bloqueo>(c, b)); s.Children.Add(Ui.More(c, () => Ui.V(Ui.T(L.T("Qué va a cambiar"), 12.5, "Ink", true), Mono(string.Join("\n", b.Items.Take(40).Select(i => Shown(i)).ToArray()) + (b.Items.Count > 40 ? "\n" + F(L.T("y {0} más"), b.Items.Count - 40) : ""))), 28));
                }
            }
            if (Rescate.HasLocalPolicy()) s.Children.Add(Ui.T(L.T("Este equipo también tiene reglas en el Editor de directivas de grupo. Las que vengan de ahí van a volver: hay que quitarlas en gpedit.msc."), 12.5, "Warn").At(0, 12, 0, 0));
            var rp = Ui.Check(L.T("Crear antes un punto de restauración (tarda un minuto)"), true); s.Children.Add(Ui.Rule().At(0, 14, 0, 12)); s.Children.Add(Ui.More(rp, () => Ui.Why("point"), 28));
            Ask(l.Count == 1 ? L.T("Encontré 1 bloqueo") : F(L.T("Encontré {0} bloqueos"), l.Count), s, L.T("Quitar los marcados"), delegate
            {
                var sel = picks.Where(p => p.Key.IsChecked == true).Select(p => p.Value).ToList(); if (sel.Count == 0) { Notice(L.T("No marcaste nada, así que no se cambió nada.")); return; }
                bool point = rp.IsChecked == true; var bad = new List<string>(); int n = 0;
                Job(L.T("Quitando bloqueos"), line =>
                {
                    if (point) { line(L.T("Creando punto de restauración…")); if (Engine.RestorePoint(line) != 0) line(L.T("Continúo de todos modos: cada cambio queda guardado en Historial y se puede deshacer.")); }
                    foreach (var b in sel) { try { Rescate.Clear(b); n++; line(L.T("Reparado: ") + b.Title); } catch (Exception ex) { bad.Add(b.Title + ": " + ex.Message); line(L.T("Quedó a medias: ") + b.Title + ". " + ex.Message); } }
                    Sys.Broadcast(); line(n + L.T(" de ") + sel.Count + L.T(" bloqueos quitados."));
                }, delegate
                {
                    Pend(Need.Reinicio); Go(Page); if (bad.Count == 0) { Notice(L.T("Listo. Reinicia el equipo para que Windows lo note.")); return; } var r = new StackPanel();
                    foreach (var x in bad) r.Children.Add(Ui.T(x, 13, "Ink2").At(0, 4, 0, 0)); r.Children.Add(Ui.T(L.T("Windows protege algunos de sus servicios incluso del administrador. Reinicia y vuelve a buscar: varios se arreglan solos cuando Windows Update revive."), 13, "Ink").At(0, 12, 0, 0));
                    WhenFree(delegate { Ask(F(L.T("Se repararon {0} de {1}"), n, sel.Count), r, L.T("Ver Historial"), delegate { Show("historial"); }, false, 560, L.T("Cerrar")); });
                });
            }, false, 660);
        }
        static TextBox Mono(string text)
        {
            var t = new TextBox { Text = text, IsReadOnly = true, FontFamily = Ui.Text, FontSize = 12.5, BorderThickness = new Thickness(0), Background = System.Windows.Media.Brushes.Transparent, TextWrapping = TextWrapping.Wrap, Margin = Ui.Th(-2, 4, 0, 0), MaxHeight = 220, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
            t.SetResourceReference(ForegroundProperty, "Ink2"); return t;
        }

        // ------------------------------------------------------------ una actualización puntual
        void PatchSearch()
        {
            List<Parche> l = null; Job(L.T("Buscando actualizaciones"), line => { line(L.T("Preguntando a Windows Update…")); l = Parches.List(); line(l.Count == 0 ? L.T("No hay actualizaciones pendientes.") : F(L.T("Encontradas: {0}"), l.Count)); }, delegate { if (l != null) { var x = l; WhenFree(delegate { PatchDialog(x); }); } });
        }
        void PatchDialog(List<Parche> l)
        {
            var s = new StackPanel(); var picks = new List<KeyValuePair<CheckBox, Parche>>();
            s.Children.Add(Ui.T(l.Count == 0 ? L.T("Windows no tiene nada pendiente ni bloqueado en este momento.") : L.T("Marca las que no quieres que se instalen. Desmárcalas cuando el problema esté resuelto."), 13, "Ink2").At(0, 0, 0, 8));
            foreach (var x in l.OrderByDescending(p => p.Hidden).ThenBy(p => p.Driver))
            {
                var p = x; var c = Ui.Check("", p.Hidden); bool can = !p.Must || p.Hidden; c.IsEnabled = can; if (!can) { c.ToolTip = L.T("Windows no permite bloquear esta"); ToolTipService.SetShowOnDisabled(c, true); }
                string d = string.Join("  ·  ", new[] { p.Kb.Length > 0 && !p.Title.Contains(p.Kb) ? p.Kb : null, p.Driver ? L.T("Driver") : null, p.Size > 0 ? Sys.Size(p.Size) : null }.Where(q => q != null).ToArray());
                c.Content = Ui.V(Ui.T(p.Title, 13.5, "Ink", true), d.Length == 0 ? null : Ui.T(d, 12.5, "Ink2").At(0, 2, 0, 0)); System.Windows.Automation.AutomationProperties.SetName(c, p.Title); picks.Add(new KeyValuePair<CheckBox, Parche>(c, p));
                var badge = p.Hidden ? Ui.Badge(L.T("Bloqueada"), "Accent", "AccentSoft") : p.Security ? Ui.Badge(L.T("Seguridad"), "Warn", "WarnSoft") : null; if (s.Children.Count > 1) s.Children.Add(Ui.Rule()); s.Children.Add(Ui.Split(c, badge).At(0, 9, 10, 9));
            }
            s.Children.Add(Ui.Rule().At(0, 6, 0, 10));
            s.Children.Add(Ui.T(L.T("Las mensuales traen parches de seguridad: bloquéalas solo mientras Microsoft arregla el error. La del mes siguiente incluye lo mismo y llega como una actualización nueva."), 12.5, "Ink2"));
            s.Children.Add(Ui.T(L.T("¿No aparece la que buscas? Puede que ya esté descargada o instalada. En ese caso, pausa las actualizaciones unos días desde Configuración."), 12.5, "Ink2").At(0, 6, 0, 0));
            if (l.Count == 0) { Ask(L.T("Bloquear una actualización de Windows"), s, L.T("Abrir Windows Update"), delegate { Run.Shell("ms-settings:windowsupdate"); }, false, 620, L.T("Cerrar")); return; }
            var go = Ui.B(L.T("Abrir Windows Update"), "BtnPlain", delegate { Run.Shell("ms-settings:windowsupdate"); }, "external-link"); go.HorizontalAlignment = HorizontalAlignment.Left; s.Children.Add(go.At(-10, 6, 0, 0));
            Ask(L.T("Bloquear una actualización de Windows"), s, L.T("Guardar"), delegate
            {
                var ch = picks.Where(p => (p.Key.IsChecked == true) != p.Value.Hidden).Select(p => p.Value).ToList(); if (ch.Count == 0) { Notice(L.T("No cambiaste nada.")); return; }
                Job(L.T("Guardando bloqueos de actualizaciones"), line => { int bad = 0; string last = ""; foreach (var p in ch) { string n = p.Kb.Length > 0 ? p.Kb : p.Title; try { Parches.Change(p, !p.Hidden); line((p.Hidden ? L.T("Desbloqueada: ") : L.T("Bloqueada: ")) + n); } catch (Exception ex) { bad++; last = ex.Message; line(L.T("No se pudo: ") + n + " (" + ex.Message + ")"); } } if (bad > 0) throw new InvalidOperationException(last); }, null);
            }, false, 640);
        }
    }
}
