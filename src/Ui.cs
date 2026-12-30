// Nítido — piezas de interfaz: textos, botones, tarjetas, gráficos y tema.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;

namespace Nitido
{
    // Un tema es la suma de tres decisiones: modo (claro o noche), fondo (con color, puro o cristal) y color.
    public class Look
    {
        public string Id, Name; public string[] C;
        public string Family { get { return Id.Substring(0, Id.IndexOf('-')); } }
        public bool Dark { get { return Id.EndsWith("-noche"); } }
        public bool Pure { get { return Id[0] == 'p' || Family == "blanco"; } }
        public bool Glass { get { return Id[0] == 'x'; } }
        public int Back { get { return Glass ? 2 : Pure ? 1 : 0; } }
        public string Hue { get { return Family == "blanco" ? "grafito" : Id[0] == 'p' || Glass ? Family.Substring(1) : Family; } }
        static Color Hex(string s) { return (Color)ColorConverter.ConvertFromString(s); }
        static Brush Solid(Color c, double a = 1) { return new SolidColorBrush(Color.FromArgb((byte)Math.Round(c.A * a), c.R, c.G, c.B)); }
        public Brush B(int i)
        {
            Color c = Hex(C[i]); if (!Glass) return Solid(c);
            // Cristal: capas translúcidas sobre un fondo de luces fijas. No desenfoca nada, así que no le pide trabajo extra a la gráfica.
            Color w = Colors.White, ink = Hex(C[7]), acc = Hex(C[10]);
            switch (i)
            {
                case 0: return Lights();
                case 1: { double[] a = Veil(); return new LinearGradientBrush(Color.FromArgb((byte)(255 * a[0]), 255, 255, 255), Color.FromArgb((byte)(255 * a[1]), 255, 255, 255), 90); }
                case 2: return Solid(w, Dark ? .06 : .5);
                case 3: return Dark ? Solid(Colors.Black, .24) : Solid(w, .75);
                case 4: return Dark ? Solid(w, .14) : Solid(ink, .13);
                case 5: return Dark ? Solid(w, .10) : Solid(ink, .07);
                case 6: return Dark ? Solid(w, .27) : Solid(ink, .25);
                case 12: return Solid(acc, Dark ? .27 : .17);
                default: return Solid(c);
            }
        }
        double[] Veil() { return Dark ? new[] { .10, .05 } : new[] { .78, .58 }; }
        // El borde que recibe la luz: brillante arriba a la izquierda, tenue al medio y con un reflejo abajo.
        public Brush Rim()
        {
            if (!Glass) return B(4); var g = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(1, 1) };
            Action<double, double, bool> s = (p, a, white) => { var k = white ? Colors.White : Hex(C[7]); g.GradientStops.Add(new GradientStop(Color.FromArgb((byte)(255 * a), k.R, k.G, k.B), p)); };
            if (Dark) { s(0, .55, true); s(.22, .16, true); s(.6, .08, true); s(1, .32, true); } else { s(0, 1, true); s(.3, .13, false); s(.7, .10, false); s(1, .95, true); }
            return g;
        }
        // Las tres luces: el color del tema y sus dos vecinos en el círculo de colores.
        public Color[] Glow()
        {
            double h, s; HueOf(Hex(C[10]), out h, out s); s = Hue == "grafito" ? .12 : Math.Max(.3, Math.Min(Dark ? .7 : .68, s));
            return Dark ? new[] { Tone(h, s, .037), Tone(h + 34, s, .029), Tone(h - 26, s, .031) } : new[] { Tone(h, s, .68), Tone(h + 34, s, .74), Tone(h - 26, s, .72) };
        }
        Brush Lights()
        {
            var d = new DrawingGroup(); var box = new Rect(0, 0, 100, 66); var g = Glow(); d.Children.Add(new GeometryDrawing(Solid(Hex(C[0])), null, new RectangleGeometry(box)));
            double[][] at = { new[] { .88, .02, .72 }, new[] { .08, .98, .70 }, new[] { .62, .80, .52 } };
            for (int i = 0; i < 3; i++) { var r = new RadialGradientBrush { Center = new Point(at[i][0], at[i][1]), GradientOrigin = new Point(at[i][0], at[i][1]), RadiusX = at[i][2], RadiusY = at[i][2] * 1.2 }; foreach (var q in new[] { new[] { 0, 1.0 }, new[] { .3, .82 }, new[] { .6, .38 }, new[] { .82, .1 }, new[] { 1.0, 0 } }) r.GradientStops.Add(new GradientStop(Color.FromArgb((byte)(255 * q[1]), g[i].R, g[i].G, g[i].B), q[0])); d.Children.Add(new GeometryDrawing(r, null, new RectangleGeometry(box))); }
            return new DrawingBrush(d) { Stretch = Stretch.Fill };
        }
        // Los fondos más difíciles que puede tener un texto en Cristal, para comprobar que siempre se lea.
        public Color[] Hardest()
        {
            var l = new List<Color>(); var v = Veil(); foreach (var g in Glow().Concat(new[] { Hex(C[0]) })) { l.Add(g); foreach (double a in v) { var k = Mix(g, Colors.White, a); l.Add(k); l.Add(Mix(k, Colors.White, Dark ? .06 : .5)); } } return l.ToArray();
        }
        public static Color Mix(Color a, Color b, double t) { Func<byte, byte, byte> m = (x, y) => (byte)Math.Round(x + (y - x) * t); return Color.FromRgb(m(a.R, b.R), m(a.G, b.G), m(a.B, b.B)); }
        public static string Text(Color c) { return "#" + c.R.ToString("X2") + c.G.ToString("X2") + c.B.ToString("X2"); }
        static void HueOf(Color c, out double h, out double s)
        {
            double r = c.R / 255.0, g = c.G / 255.0, b = c.B / 255.0, mx = Math.Max(r, Math.Max(g, b)), mn = Math.Min(r, Math.Min(g, b)), d = mx - mn, l = (mx + mn) / 2;
            h = d == 0 ? 0 : mx == r ? 60 * ((g - b) / d) : mx == g ? 60 * ((b - r) / d + 2) : 60 * ((r - g) / d + 4); s = d == 0 ? 0 : d / (1 - Math.Abs(2 * l - 1));
        }
        // Un color con ese tono y esa claridad percibida.
        static Color Tone(double h, double s, double lum)
        {
            h = (h % 360 + 360) % 360; Color best = Colors.Black; double lo = 0, hi = 1;
            for (int i = 0; i < 24; i++)
            {
                double l = (lo + hi) / 2, c = (1 - Math.Abs(2 * l - 1)) * s, x = c * (1 - Math.Abs(h / 60 % 2 - 1)), m = l - c / 2; double[] q = h < 60 ? new[] { c, x, 0 } : h < 120 ? new[] { x, c, 0 } : h < 180 ? new[] { 0, c, x } : h < 240 ? new[] { 0, x, c } : h < 300 ? new[] { x, 0, c } : new[] { c, 0, x };
                Func<double, double> f = v => v <= .03928 ? v / 12.92 : Math.Pow((v + .055) / 1.055, 2.4); double y = .2126 * f(q[0] + m) + .7152 * f(q[1] + m) + .0722 * f(q[2] + m);
                best = Color.FromRgb((byte)Math.Round((q[0] + m) * 255), (byte)Math.Round((q[1] + m) * 255), (byte)Math.Round((q[2] + m) * 255)); if (y < lum) lo = l; else hi = l;
            }
            return best;
        }
    }

    public static class Theme
    {
        // Mismo orden en todas las paletas: Bg, Card, Card2, Field, Line, Hover, Track, Ink, Ink2, Ink3, Accent, AccentInk, AccentSoft, Warn, WarnSoft, Bad, Shade
        static readonly string[] keys = { "Bg", "Card", "Card2", "Field", "Line", "Hover", "Track", "Ink", "Ink2", "Ink3", "Accent", "AccentInk", "AccentSoft", "Warn", "WarnSoft", "Bad", "Shade" };
        static readonly Look[] made = {
            new Look { Id = "blanco-claro", Name = "Sin color", C = new[] { "#FFFFFF", "#FFFFFF", "#FFFFFF", "#FFFFFF", "#DDDDDD", "#F2F2F2", "#C2C2C2", "#000000", "#454545", "#6A6A6A", "#000000", "#FFFFFF", "#E8E8E8", "#7A4F00", "#FBF0D9", "#B3261E", "#66000000" } },
            new Look { Id = "blanco-noche", Name = "Sin color", C = new[] { "#000000", "#000000", "#0D0D0D", "#000000", "#2E2E2E", "#1C1C1C", "#4A4A4A", "#FFFFFF", "#BDBDBD", "#969696", "#FFFFFF", "#000000", "#2B2B2B", "#E8BC62", "#2B2210", "#F28B82", "#B3000000" } },
            new Look { Id = "pazul-claro", Name = "Azul", C = new[] { "#FFFFFF", "#FFFFFF", "#FFFFFF", "#FFFFFF", "#DDDDDD", "#F2F2F2", "#C2C2C2", "#000000", "#454545", "#6A6A6A", "#0058D4", "#FFFFFF", "#DBE9FF", "#7A4F00", "#FBF0D9", "#B3261E", "#66000000" } },
            new Look { Id = "pazul-noche", Name = "Azul", C = new[] { "#000000", "#000000", "#0D0D0D", "#000000", "#2E2E2E", "#1C1C1C", "#4A4A4A", "#FFFFFF", "#BDBDBD", "#969696", "#6DA4FF", "#000000", "#13284B", "#E8BC62", "#2B2210", "#F28B82", "#B3000000" } },
            new Look { Id = "pverde-claro", Name = "Verde", C = new[] { "#FFFFFF", "#FFFFFF", "#FFFFFF", "#FFFFFF", "#DDDDDD", "#F2F2F2", "#C2C2C2", "#000000", "#454545", "#6A6A6A", "#026E30", "#FFFFFF", "#D8EFDC", "#7A4F00", "#FBF0D9", "#B3261E", "#66000000" } },
            new Look { Id = "pverde-noche", Name = "Verde", C = new[] { "#000000", "#000000", "#0D0D0D", "#000000", "#2E2E2E", "#1C1C1C", "#4A4A4A", "#FFFFFF", "#BDBDBD", "#969696", "#29E16F", "#000000", "#063215", "#E8BC62", "#2B2210", "#F28B82", "#B3000000" } },
            new Look { Id = "projo-claro", Name = "Rojo", C = new[] { "#FFFFFF", "#FFFFFF", "#FFFFFF", "#FFFFFF", "#DDDDDD", "#F2F2F2", "#C2C2C2", "#000000", "#454545", "#6A6A6A", "#BB061E", "#FFFFFF", "#FFDFDC", "#7A4F00", "#FBF0D9", "#B3261E", "#66000000" } },
            new Look { Id = "projo-noche", Name = "Rojo", C = new[] { "#000000", "#000000", "#0D0D0D", "#000000", "#2E2E2E", "#1C1C1C", "#4A4A4A", "#FFFFFF", "#BDBDBD", "#969696", "#FA6863", "#000000", "#451816", "#E8BC62", "#2B2210", "#F28B82", "#B3000000" } },
            new Look { Id = "pmorado-claro", Name = "Morado", C = new[] { "#FFFFFF", "#FFFFFF", "#FFFFFF", "#FFFFFF", "#DDDDDD", "#F2F2F2", "#C2C2C2", "#000000", "#454545", "#6A6A6A", "#772DC7", "#FFFFFF", "#EBE3FC", "#7A4F00", "#FBF0D9", "#B3261E", "#66000000" } },
            new Look { Id = "pmorado-noche", Name = "Morado", C = new[] { "#000000", "#000000", "#0D0D0D", "#000000", "#2E2E2E", "#1C1C1C", "#4A4A4A", "#FFFFFF", "#BDBDBD", "#969696", "#BA92FD", "#000000", "#2E1F46", "#E8BC62", "#2B2210", "#F28B82", "#B3000000" } },
            new Look { Id = "pnaranjo-claro", Name = "Naranja", C = new[] { "#FFFFFF", "#FFFFFF", "#FFFFFF", "#FFFFFF", "#DDDDDD", "#F2F2F2", "#C2C2C2", "#000000", "#454545", "#6A6A6A", "#9C4701", "#FFFFFF", "#FCE2D4", "#7A4F00", "#FBF0D9", "#B3261E", "#66000000" } },
            new Look { Id = "pnaranjo-noche", Name = "Naranja", C = new[] { "#000000", "#000000", "#0D0D0D", "#000000", "#2E2E2E", "#1C1C1C", "#4A4A4A", "#FFFFFF", "#BDBDBD", "#969696", "#FF9A5F", "#000000", "#431C03", "#E8BC62", "#2B2210", "#F28B82", "#B3000000" } },
            new Look { Id = "verde-claro", Name = "Verde claro", C = new[] { "#EEF1EF", "#FFFFFF", "#F6F8F7", "#FFFFFF", "#D9E0DC", "#E4EAE7", "#BCC8C2", "#16211D", "#4B5A54", "#606E68", "#0B6E5B", "#FFFFFF", "#D3E9E2", "#7A4F00", "#F8ECD2", "#B3372F", "#66101815" } },
            new Look { Id = "verde-noche", Name = "Verde noche", C = new[] { "#121816", "#1B2320", "#222B28", "#161D1A", "#2E3935", "#26302C", "#4A5852", "#E8EFEC", "#B0BDB7", "#8F9D97", "#63CDB3", "#08231C", "#213E36", "#E8BC62", "#3A2F18", "#F08B80", "#A0050807" } },
            new Look { Id = "azul-claro", Name = "Azul claro", C = new[] { "#EBF0FA", "#FFFFFF", "#F5F8FD", "#FFFFFF", "#D5DBE6", "#DFE7F3", "#B5BECF", "#181F2C", "#495364", "#636C7D", "#1957D2", "#FFFFFF", "#D3E3FF", "#7A4F00", "#F8ECD2", "#B3261E", "#66101418" } },
            new Look { Id = "azul-noche", Name = "Azul noche", C = new[] { "#0E131B", "#171D29", "#202734", "#121822", "#2F3746", "#232B39", "#4B5668", "#E9EEF6", "#B6BECC", "#939CAC", "#8BB4FF", "#0F1829", "#273857", "#E8BC62", "#3A2F18", "#F28B82", "#A0050607" } },
            new Look { Id = "celeste-claro", Name = "Celeste", C = new[] { "#E7F2F8", "#FFFFFF", "#F3F9FB", "#FFFFFF", "#D0DDE3", "#D9E9F0", "#ADC2CB", "#112229", "#405660", "#5A7079", "#056B87", "#FFFFFF", "#C4E9F8", "#7A4F00", "#F8ECD2", "#B3261E", "#66101418" } },
            new Look { Id = "celeste-noche", Name = "Océano", C = new[] { "#091519", "#102026", "#182A31", "#0C1A1F", "#263A42", "#1B2E36", "#415A63", "#E6F0F4", "#B0C1C8", "#8B9FA8", "#68D0F6", "#031C25", "#103E4D", "#E8BC62", "#3A2F18", "#F28B82", "#A0050607" } },
            new Look { Id = "morado-claro", Name = "Lavanda", C = new[] { "#F1EEF9", "#FFFFFF", "#F8F7FC", "#FFFFFF", "#DCD9E5", "#E7E4F2", "#BFBACD", "#211D2A", "#544F62", "#6D687B", "#713CBB", "#FFFFFF", "#E5DCFF", "#7A4F00", "#F8ECD2", "#B3261E", "#66101418" } },
            new Look { Id = "morado-noche", Name = "Morado noche", C = new[] { "#14111A", "#1F1B27", "#282432", "#191621", "#383444", "#2C2837", "#575166", "#EEECF5", "#BFBBCA", "#9D98AA", "#C1A5FD", "#1A1427", "#3C3055", "#E8BC62", "#3A2F18", "#F28B82", "#A0050607" } },
            new Look { Id = "rosa-claro", Name = "Rosa", C = new[] { "#F8EDF1", "#FFFFFF", "#FCF6F8", "#FFFFFF", "#E3D7DC", "#F0E2E8", "#CBB8C0", "#281B21", "#5F4C55", "#78666E", "#AE2175", "#FFFFFF", "#FDD5E7", "#7A4F00", "#F8ECD2", "#B3261E", "#66101418" } },
            new Look { Id = "rosa-noche", Name = "Rosa noche", C = new[] { "#190F14", "#26191F", "#302229", "#1F1419", "#423139", "#35262D", "#634E58", "#F4EBEF", "#C8B9BF", "#A8969D", "#F997C6", "#24121A", "#51293D", "#E8BC62", "#3A2F18", "#F28B82", "#A0050607" } },
            new Look { Id = "rojo-claro", Name = "Rojo claro", C = new[] { "#FAEDEC", "#FFFFFF", "#FDF6F5", "#FFFFFF", "#E6D7D6", "#F3E2E0", "#CEB7B6", "#2B1A1A", "#634C4B", "#7C6664", "#B01C2E", "#FFFFFF", "#FED7D5", "#7A4F00", "#F8ECD2", "#B3261E", "#66101418" } },
            new Look { Id = "rojo-noche", Name = "Vino", C = new[] { "#1B0F0F", "#281918", "#332221", "#211413", "#453130", "#382524", "#674E4D", "#F6EBEA", "#CBB9B7", "#AB9594", "#F98E8B", "#271111", "#552928", "#E8BC62", "#3A2F18", "#F28B82", "#A0050607" } },
            new Look { Id = "arena-claro", Name = "Arena", C = new[] { "#F9EEE4", "#FFFFFF", "#FCF7F2", "#FFFFFF", "#E5D8CD", "#F3E3D6", "#CEBAA9", "#2B1C0E", "#624E3C", "#7B6757", "#844B04", "#FFFFFF", "#FADCC2", "#7A4F00", "#F8ECD2", "#B3261E", "#66101418" } },
            new Look { Id = "arena-noche", Name = "Café", C = new[] { "#1A1007", "#281A0E", "#332316", "#21150B", "#443323", "#382718", "#67503D", "#F6ECE4", "#CBBAAD", "#AB9787", "#F8AF6C", "#271301", "#4E3014", "#E8BC62", "#3A2F18", "#F28B82", "#A0050607" } },
            new Look { Id = "grafito-claro", Name = "Gris claro", C = new[] { "#EEF0F3", "#FFFFFF", "#F7F8F9", "#FFFFFF", "#D8DBDE", "#E4E6EA", "#BABEC3", "#1D1F23", "#4F5358", "#696C71", "#3A4350", "#FFFFFF", "#DEE2E9", "#7A4F00", "#F8ECD2", "#B3261E", "#66101418" } },
            new Look { Id = "grafito-noche", Name = "Grafito", C = new[] { "#111315", "#1B1E21", "#24272B", "#16181B", "#34373B", "#282B2F", "#52565B", "#ECEEF0", "#BBBEC2", "#989CA0", "#C5CFDB", "#15191D", "#35383D", "#E8BC62", "#3A2F18", "#F28B82", "#A0050607" } },
            new Look { Id = "turquesa-claro", Name = "Turquesa", C = new[] { "#E5F4F3", "#FFFFFF", "#F2FAF9", "#FFFFFF", "#CEDFDE", "#D7EBEA", "#AAC4C2", "#0D2423", "#3C5957", "#577270", "#076C69", "#FFFFFF", "#C5EBE9", "#7A4F00", "#F8ECD2", "#B3261E", "#66101418" } },
            new Look { Id = "turquesa-noche", Name = "Laguna", C = new[] { "#071615", "#0D2120", "#152B2A", "#0A1B1B", "#233C3B", "#17302F", "#3D5C5A", "#E5F1F0", "#ADC3C1", "#88A1A0", "#4EDDD8", "#001E1D", "#004140", "#E8BC62", "#3A2F18", "#F28B82", "#A0050607" } },
            new Look { Id = "indigo-claro", Name = "Índigo", C = new[] { "#EDEFFD", "#FFFFFF", "#F6F7FE", "#FFFFFF", "#D7DAE9", "#E2E5F7", "#B8BCD3", "#1B1E2F", "#4D5168", "#666A81", "#463ECC", "#FFFFFF", "#DAE0FE", "#7A4F00", "#F8ECD2", "#B3261E", "#66101418" } },
            new Look { Id = "indigo-noche", Name = "Medianoche", C = new[] { "#10121D", "#1A1C2B", "#232537", "#151724", "#323549", "#26293D", "#4F536D", "#EBEDF8", "#B9BDD0", "#969AB0", "#9EA9FE", "#13162D", "#303459", "#E8BC62", "#3A2F18", "#F28B82", "#A0050607" } },
            new Look { Id = "dorado-claro", Name = "Mantequilla", C = new[] { "#F5F0E1", "#FFFFFF", "#FAF8F0", "#FFFFFF", "#E1DAC9", "#EDE6D2", "#C7BDA3", "#261E08", "#5C5236", "#756B51", "#735A03", "#FFFFFF", "#ECE1C4", "#7A4F00", "#F8ECD2", "#B3261E", "#66101418" } },
            new Look { Id = "dorado-noche", Name = "Dorado noche", C = new[] { "#171205", "#241D09", "#2E2610", "#1D1706", "#3F361D", "#332A11", "#605436", "#F2EEE1", "#C5BDA8", "#A49B81", "#F1C955", "#201700", "#463600", "#E8BC62", "#3A2F18", "#F28B82", "#A0050607" } },
            new Look { Id = "lima-claro", Name = "Lima", C = new[] { "#ECF3E7", "#FFFFFF", "#F6F9F3", "#FFFFFF", "#D6DED0", "#E1EADA", "#B6C2AE", "#1A2213", "#4B5742", "#65705C", "#3E6901", "#FFFFFF", "#D6EAC7", "#7A4F00", "#F8ECD2", "#B3261E", "#66101418" } },
            new Look { Id = "lima-noche", Name = "Bosque", C = new[] { "#0F150A", "#182012", "#212A1A", "#141A0E", "#303A28", "#252E1D", "#4D5A43", "#EAF0E6", "#B8C1B1", "#94A08C", "#9DD966", "#111C07", "#2A3F16", "#E8BC62", "#3A2F18", "#F28B82", "#A0050607" } },
            new Look { Id = "ciruela-claro", Name = "Malva", C = new[] { "#F6ECF6", "#FFFFFF", "#FBF6FB", "#FFFFFF", "#E2D6E2", "#EEE1EE", "#C9B7C9", "#271A27", "#5D4C5D", "#766576", "#8E2B92", "#FFFFFF", "#F4D7F4", "#7A4F00", "#F8ECD2", "#B3261E", "#66101418" } },
            new Look { Id = "ciruela-noche", Name = "Ciruela", C = new[] { "#180F18", "#241924", "#2F222F", "#1E141E", "#403140", "#342534", "#614E61", "#F3EBF3", "#C7B8C7", "#A695A6", "#E299E4", "#221123", "#492B4A", "#E8BC62", "#3A2F18", "#F28B82", "#A0050607" } },
            new Look { Id = "naranjo-claro", Name = "Albaricoque", C = new[] { "#FBEDE7", "#FFFFFF", "#FDF6F3", "#FFFFFF", "#E7D7D0", "#F4E2DA", "#D0B8AE", "#2C1B13", "#644C42", "#7D665C", "#A4450C", "#FFFFFF", "#FFD9C8", "#7A4F00", "#F8ECD2", "#B3261E", "#66101418" } },
            new Look { Id = "naranjo-noche", Name = "Brasa", C = new[] { "#1B0F0A", "#291912", "#34221A", "#22140E", "#463128", "#39261D", "#684F43", "#F6EBE6", "#CCB9B1", "#AD968C", "#FE9564", "#281107", "#552B17", "#E8BC62", "#3A2F18", "#F28B82", "#A0050607" } },
            new Look { Id = "acero-claro", Name = "Niebla", C = new[] { "#E8F2F8", "#FFFFFF", "#F4F9FC", "#FFFFFF", "#D1DDE4", "#DCE8F0", "#AFC1CB", "#142129", "#435560", "#5D6F79", "#265874", "#FFFFFF", "#D1E5F2", "#7A4F00", "#F8ECD2", "#B3261E", "#66101418" } },
            new Look { Id = "acero-noche", Name = "Acero", C = new[] { "#0B1419", "#131F26", "#1B2931", "#0F1920", "#293942", "#1E2D36", "#455864", "#E7EFF4", "#B2C0C9", "#8E9EA8", "#92C6E5", "#071B25", "#263B48", "#E8BC62", "#3A2F18", "#F28B82", "#A0050607" } },
        };
        // El orden en que se muestran los colores: recorre el arcoíris y parte por el neutro.
        public static readonly string[] Hues = { "grafito", "rojo", "naranjo", "arena", "dorado", "lima", "verde", "turquesa", "celeste", "acero", "azul", "indigo", "morado", "ciruela", "rosa" };
        static readonly string[] plain = { "Sin color", "Rojo", "Naranja", "Arena", "Dorado", "Lima", "Verde", "Turquesa", "Celeste", "Acero", "Azul", "Índigo", "Morado", "Ciruela", "Rosa" };
        public static readonly Look[] All = Complete();
        // Los fondos puros que no tienen paleta propia usan la base blanca o negra con el acento de su color.
        static Look[] Complete()
        {
            var l = made.ToList();
            for (int i = 0; i < Hues.Length; i++) foreach (var m in new[] { "-claro", "-noche" })
            {
                string id = PureOf(Hues[i]) + m; if (l.Any(x => x.Id == id)) continue;
                var c = (string[])l.First(x => x.Id == "blanco" + m).C.Clone(); var s = l.First(x => x.Id == Hues[i] + m).C; for (int k = 10; k < 13; k++) c[k] = s[k];
                l.Add(new Look { Id = id, Name = plain[i], C = c });
            }
            // Cristal: la paleta con color de cada tono, con los textos secundarios un paso más marcados.
            for (int i = 0; i < Hues.Length; i++) foreach (var m in new[] { "-claro", "-noche" })
            {
                var c = (string[])made.First(x => x.Id == Hues[i] + m).C.Clone(); Func<string, Color> hex = x => (Color)ColorConverter.ConvertFromString(x); c[9] = Look.Text(Look.Mix(hex(c[8]), hex(c[7]), .36)); c[8] = Look.Text(Look.Mix(hex(c[8]), hex(c[7]), .6)); c[10] = Look.Text(Look.Mix(hex(c[10]), m == "-noche" ? Colors.White : Colors.Black, m == "-noche" ? .36 : .1));
                l.Add(new Look { Id = "x" + Hues[i] + m, Name = plain[i], C = c });
            }
            return l.ToArray();
        }
        static string PureOf(string hue) { return hue == "grafito" ? "blanco" : "p" + hue; }
        public static Look Of(string hue, bool pure, bool dark) { return Of(hue, pure ? 1 : 0, dark); }
        public static Look Of(string hue, int back, bool dark) { return Find((back == 2 ? "x" + hue : back == 1 ? PureOf(hue) : hue) + (dark ? "-noche" : "-claro")); }
        public static Look Current = Find("verde-claro");
        public static void Load()
        {
            using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("Theme.xaml"))
                Application.Current.Resources.MergedDictionaries.Add((ResourceDictionary)XamlReader.Load(s));
        }
        public static Look Find(string id) { return All.FirstOrDefault(l => l.Id == id) ?? All.First(l => l.Id == "verde-claro"); }
        public static void Apply(Config c)
        {
            var l = Find(c.Theme);
            if (c.FollowWindows) l = Find(l.Family + (Reg.GetInt("HKCU", @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "AppsUseLightTheme", 1) == 0 ? "-noche" : "-claro"));
            Use(l);
        }
        public static void Use(Look l)
        {
            Current = l;
            for (int i = 0; i < keys.Length; i++) { var b = l.B(i); b.Freeze(); Application.Current.Resources[keys[i]] = b; }
            var r = Application.Current.Resources; var rim = l.Rim(); rim.Freeze(); r["Rim"] = rim; r["Side"] = l.Glass ? r["Card"] : Brushes.Transparent; r["SideRim"] = l.Glass ? rim : Brushes.Transparent;
            var solid = new SolidColorBrush((Color)ColorConverter.ConvertFromString(l.C[1])); solid.Freeze(); r["Solid"] = solid; r["Round"] = new CornerRadius(l.Glass ? 18 : 10); r["RoundB"] = new CornerRadius(l.Glass ? 12 : 7);
        }
    }

    public static class Ui
    {
        public static readonly FontFamily Text = new FontFamily("Segoe UI Variable Text, Segoe UI, Inter" + L.Fonts);
        public static readonly FontFamily Display = new FontFamily("Segoe UI Variable Display, Segoe UI, Inter" + L.Fonts);

        public static Thickness Th(double l, double t, double r, double b) { return new Thickness(l, t, r, b); }
        public static TextBlock T(string text, double size = 13.5, string brush = "Ink", bool bold = false)
        {
            var t = new TextBlock { Text = text, FontSize = size, TextWrapping = TextWrapping.Wrap };
            if (bold) t.FontWeight = FontWeights.SemiBold;
            if (size >= 18) t.FontFamily = Display;
            t.SetResourceReference(TextBlock.ForegroundProperty, brush);
            return t;
        }
        // Sin color explícito: hereda el del botón que lo contiene.
        public static TextBlock Raw(string text) { return new TextBlock { Text = text, VerticalAlignment = VerticalAlignment.Center }; }
        public static T At<T>(this T e, double l, double t, double r, double b) where T : FrameworkElement { e.Margin = Th(l, t, r, b); return e; }

        public static FrameworkElement Ico(string name, double size, string brush = null)
        {
            var p = new System.Windows.Shapes.Path { Data = Geometry.Parse(Icons.D[name]), StrokeThickness = 1.9, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round, StrokeLineJoin = PenLineJoin.Round };
            if (brush != null) p.SetResourceReference(Shape.StrokeProperty, brush);
            else p.SetBinding(Shape.StrokeProperty, new System.Windows.Data.Binding { Path = new PropertyPath("(0)", TextBlock.ForegroundProperty), RelativeSource = new System.Windows.Data.RelativeSource(System.Windows.Data.RelativeSourceMode.FindAncestor, typeof(ContentPresenter), 1) });
            var c = new Canvas { Width = 24, Height = 24 }; c.Children.Add(p);
            return new Viewbox { Width = size, Height = size, Child = c, VerticalAlignment = VerticalAlignment.Center };
        }
        public static StackPanel V(params UIElement[] kids) { var s = new StackPanel(); foreach (var k in kids) if (k != null) s.Children.Add(k); return s; }
        public static StackPanel H(params UIElement[] kids) { var s = new StackPanel { Orientation = Orientation.Horizontal }; foreach (var k in kids) if (k != null) s.Children.Add(k); return s; }
        public static Button B(string text, string style, Action click, string icon = null)
        {
            var b = new Button(); b.SetResourceReference(FrameworkElement.StyleProperty, style);
            string ink = style == "BtnPrimary" ? "AccentInk" : style == "BtnDanger" ? "Bad" : "Ink";
            if (icon != null && text != null) b.Content = H(Ico(icon, 15, ink).At(0, 0, 8, 0), Raw(text));
            else if (icon != null) b.Content = Ico(icon, 16, ink);
            else b.Content = Raw(text);
            if (click != null) b.Click += delegate { click(); };
            return b;
        }
        public static Border Card(UIElement child, double pad = 18)
        {
            var b = new Border { CornerRadius = new CornerRadius(10), BorderThickness = new Thickness(1), Padding = new Thickness(pad), Child = child };
            b.SetResourceReference(Border.BackgroundProperty, "Card"); b.SetResourceReference(Border.BorderBrushProperty, "Rim"); b.SetResourceReference(Border.CornerRadiusProperty, "Round");
            return b;
        }
        public static Border Rule() { var b = new Border { Height = 1 }; b.SetResourceReference(Border.BackgroundProperty, "Line"); return b; }
        public static Border Badge(string text, string fore, string back)
        {
            var b = new Border { CornerRadius = new CornerRadius(4), Padding = Th(6, 1, 6, 2), Child = T(text, 11.5, fore, true), VerticalAlignment = VerticalAlignment.Center };
            b.SetResourceReference(Border.BackgroundProperty, back); return b;
        }
        public static Grid Split(UIElement left, UIElement right)
        {
            var g = new Grid(); g.ColumnDefinitions.Add(new ColumnDefinition()); g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            g.Children.Add(left); if (right != null) { Grid.SetColumn(right, 1); g.Children.Add(right); }
            return g;
        }
        public static CheckBox Switch(bool on, Action<bool> click)
        {
            var c = new CheckBox { IsChecked = on }; c.SetResourceReference(FrameworkElement.StyleProperty, "Switch");
            c.Click += delegate
            {
                var k = c.Template.FindName("k", c) as FrameworkElement;
                if (k != null && SystemParameters.ClientAreaAnimation) { var m = new TranslateTransform(); k.RenderTransform = m; m.BeginAnimation(TranslateTransform.XProperty, new DoubleAnimation(c.IsChecked == true ? -18 : 18, 0, new Duration(TimeSpan.FromMilliseconds(140))) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }, FillBehavior = FillBehavior.Stop }); }
                if (click != null) click(c.IsChecked == true);
            };
            return c;
        }
        public static CheckBox Check(string text, bool on, Action<bool> click = null)
        {
            var c = new CheckBox { IsChecked = on, Content = new TextBlock { Text = text, TextWrapping = TextWrapping.Wrap } }; c.SetResourceReference(FrameworkElement.StyleProperty, "Check");
            if (click != null) c.Click += delegate { click(c.IsChecked == true); };
            return c;
        }
        public static TextBox Input(string hint, double width)
        {
            var t = new TextBox { Tag = hint }; if (width > 0) t.Width = width; t.SetResourceReference(FrameworkElement.StyleProperty, "Input");
            System.Windows.Automation.AutomationProperties.SetName(t, hint);
            return t;
        }
        // Fila estándar: título, explicación y un control a la derecha.
        public static Grid Setting(string title, string desc, UIElement control, UIElement badge = null)
        {
            var head = new WrapPanel(); head.Children.Add(T(title, 13.5, "Ink", true).At(0, 0, 8, 0)); if (badge != null) head.Children.Add(badge);
            var txt = V(head, string.IsNullOrEmpty(desc) ? null : T(desc, 12.5, "Ink2").At(0, 3, 0, 0)); txt.Margin = Th(0, 0, 28, 0); txt.VerticalAlignment = VerticalAlignment.Center;
            var g = Split(txt, control);
            if (control is Control) System.Windows.Automation.AutomationProperties.SetName(control, title);
            return g;
        }
        // Agrega "¿Cómo funciona?" bajo una fila. El contenido se arma recién al abrirlo, con los valores de ese momento.
        public static StackPanel More(FrameworkElement row, Func<UIElement> build, double indent = 0)
        {
            var box = new Border { CornerRadius = new CornerRadius(8), Padding = Th(16, 14, 16, 15), Margin = Th(0, 8, 0, 4), BorderThickness = new Thickness(1), Visibility = Visibility.Collapsed };
            box.SetResourceReference(Border.BackgroundProperty, "Card2"); box.SetResourceReference(Border.BorderBrushProperty, "Line");
            var txt = T(L.T("¿Cómo funciona?"), 12.5, "Ink2"); var ch = Ico("chevron-down", 13, "Ink3"); ch.Margin = Th(5, 1, 0, 0); ch.RenderTransformOrigin = new Point(.5, .5);
            var b = new Button { Content = H(txt, ch), Padding = Th(0, 3, 6, 3), HorizontalAlignment = HorizontalAlignment.Left }; b.SetResourceReference(FrameworkElement.StyleProperty, "BtnPlain"); b.Padding = Th(0, 3, 6, 3); b.Margin = Th(indent, 2, 0, 0);
            b.MouseEnter += delegate { txt.SetResourceReference(TextBlock.ForegroundProperty, "Accent"); }; b.MouseLeave += delegate { if (box.Visibility != Visibility.Visible) txt.SetResourceReference(TextBlock.ForegroundProperty, "Ink2"); };
            b.Click += delegate
            {
                bool open = box.Visibility != Visibility.Visible; if (open) box.Child = build();
                box.Visibility = open ? Visibility.Visible : Visibility.Collapsed; txt.SetResourceReference(TextBlock.ForegroundProperty, open ? "Accent" : "Ink2"); if (open) Enter(box, -6); txt.Text = open ? L.T("Cerrar explicación") : L.T("¿Cómo funciona?"); ch.RenderTransform = new RotateTransform(open ? 180 : 0);
            };
            var m = row.Margin; row.Margin = new Thickness(0); var s = V(row, b, box); s.Margin = Th(m.Left, m.Top, m.Right, Math.Max(4, m.Bottom - 4)); s.Tag = new Action(delegate { if (box.Visibility == Visibility.Visible) box.Child = build(); }); return s;
        }
        public static StackPanel Why(string id)
        {
            var w = Explica.D[id];
            return V(T(L.T("Qué pasa por dentro"), 12.5, "Ink", true), T(w.How, 13, "Ink2").At(0, 3, 0, 0), T(id == "registro" ? L.T("Tipos de cambio") : L.T("Qué vas a notar"), 12.5, "Ink", true).At(0, 12, 0, 0), T(w.Feel, 13, "Ink2").At(0, 3, 0, 0));
        }
        public static Border Segments(string[] names, int selected, Action<int> pick)
        {
            var h = new StackPanel { Orientation = Orientation.Horizontal }; string grp = Guid.NewGuid().ToString();
            for (int i = 0; i < names.Length; i++)
            {
                int k = i; var r = new RadioButton { Content = names[i], GroupName = grp, IsChecked = i == selected }; r.SetResourceReference(FrameworkElement.StyleProperty, "Seg");
                r.Checked += delegate { pick(k); }; h.Children.Add(r);
            }
            var b = new Border { CornerRadius = new CornerRadius(8), Padding = new Thickness(3), Child = h, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Center };
            b.SetResourceReference(Border.BackgroundProperty, "Hover"); return b;
        }
        public static ListBox List(string template)
        {
            var l = new ListBox(); l.SetResourceReference(FrameworkElement.StyleProperty, "List");
            l.ItemTemplate = (DataTemplate)XamlReader.Parse("<DataTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'>" + template + "</DataTemplate>");
            return l;
        }
        // Entrada suave. Respeta a quien apagó las animaciones en Windows.
        public static void Enter(FrameworkElement e, double rise = 8, int ms = 170)
        {
            if (!SystemParameters.ClientAreaAnimation) return; var d = new Duration(TimeSpan.FromMilliseconds(ms)); var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
            var m = new TranslateTransform(); e.RenderTransform = m; e.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(0, 1, d) { EasingFunction = ease, FillBehavior = FillBehavior.Stop });
            m.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(rise, 0, d) { EasingFunction = ease, FillBehavior = FillBehavior.Stop });
        }
        public static ScrollViewer Scroll(UIElement child) { return new ScrollViewer { Content = child, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, Focusable = false }; }
    }

    // La marca de la app: una línea por cada ajuste recomendado. Llena = activo; las que faltan van al final, para que se lea como un avance.
    public class Ticks : WrapPanel
    {
        public void Fill(IEnumerable<KeyValuePair<Tweak, bool>> items, double h, double w, double gap, Action<Tweak> click)
        {
            Children.Clear();
            foreach (var kv in items.OrderBy(x => x.Value ? 0 : 1))
            {
                var t = kv.Key; var bar = new Border { Width = w, Height = h, CornerRadius = new CornerRadius(w / 2) };
                bar.SetResourceReference(Border.BackgroundProperty, kv.Value ? "Accent" : "Track");
                var hit = new Border { Background = Brushes.Transparent, Padding = Ui.Th(0, 2, gap, 2), Child = bar, ToolTip = t.Title + (kv.Value ? L.T(" — activo") : L.T(" — pendiente")), Cursor = System.Windows.Input.Cursors.Hand };
                ToolTipService.SetInitialShowDelay(hit, 120);
                hit.MouseLeftButtonUp += delegate { if (click != null) click(t); };
                Children.Add(hit);
            }
        }
    }

    public class Chart : FrameworkElement
    {
        readonly List<double> v = new List<double>(); public double Max = 100; public bool AutoMax;
        public void Add(double x) { v.Add(x); if (v.Count > 61) v.RemoveAt(0); InvalidateVisual(); }
        protected override void OnRender(DrawingContext dc)
        {
            double w = ActualWidth, h = ActualHeight; if (w < 4 || h < 4) return;
            var line = new Pen((Brush)FindResource("Line"), 1); var acc = (Brush)FindResource("Accent"); var soft = (Brush)FindResource("AccentSoft");
            dc.DrawLine(line, new Point(0, h - .5), new Point(w, h - .5)); dc.DrawLine(line, new Point(0, Math.Round(h / 2) + .5), new Point(w, Math.Round(h / 2) + .5));
            if (v.Count < 2) return;
            double max = AutoMax ? Math.Max(100 * 1024, v.Max() * 1.15) : Max;
            Func<int, Point> pt = i => new Point(w - (v.Count - 1 - i) * w / 60, h - 1 - Math.Min(1, v[i] / max) * (h - 3));
            var area = new StreamGeometry(); using (var c = area.Open()) { c.BeginFigure(new Point(pt(0).X, h), true, true); for (int i = 0; i < v.Count; i++) c.LineTo(pt(i), false, false); c.LineTo(new Point(w, h), false, false); }
            var ln = new StreamGeometry(); using (var c = ln.Open()) { c.BeginFigure(pt(0), false, false); for (int i = 1; i < v.Count; i++) c.LineTo(pt(i), true, true); }
            dc.DrawGeometry(soft, null, area); dc.DrawGeometry(null, new Pen(acc, 1.8), ln);
        }
    }

    public class Meter : FrameworkElement
    {
        public double Value; public void Set(double x) { Value = x; InvalidateVisual(); }
        protected override void OnRender(DrawingContext dc)
        {
            double w = ActualWidth, h = ActualHeight, r = h / 2; if (w < h) return;
            dc.DrawRoundedRectangle((Brush)FindResource("Hover"), null, new Rect(0, 0, w, h), r, r);
            double x = Math.Max(h, w * Math.Min(1, Value / 100));
            if (Value > 0) dc.DrawRoundedRectangle((Brush)FindResource(Value > 90 ? "Bad" : "Accent"), null, new Rect(0, 0, x, h), r, r);
        }
    }
}
