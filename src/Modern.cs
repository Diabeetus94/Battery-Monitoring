// Moderne Bedienelemente: Schalter im iPhone-Stil, schlanker Schieberegler, abgerundete Formen
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Microsoft.Win32;

namespace AkkuAnzeige
{
    // Gemeinsame Farben und Zeichnungen (App und Setup); der Rest von Theme steht in Ui.cs
    static partial class Theme
    {
        [System.Runtime.InteropServices.DllImport("dwmapi.dll")]
        static extern int DwmSetWindowAttribute(IntPtr h, int attr, ref int val, int size);
        [System.Runtime.InteropServices.DllImport("uxtheme.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)]
        static extern int SetWindowTheme(IntPtr h, string app, string idList);

        public static bool SystemAppsDark()
        {
            try
            {
                using (var k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize"))
                    return k != null && Convert.ToInt32(k.GetValue("AppsUseLightTheme", 1)) == 0;
            }
            catch { return false; }
        }

        // Farben im Stil der Apple-Systemoberflaechen: ruhiger Hintergrund, abgerundete Karten darauf
        public static Color Back(bool d) { return d ? Color.FromArgb(28, 28, 30) : Color.FromArgb(242, 242, 247); }
        public static Color Page(bool d) { return Back(d); }
        public static Color Card(bool d) { return d ? Color.FromArgb(44, 44, 46) : Color.White; }
        public static Color Fore(bool d) { return d ? Color.FromArgb(245, 245, 247) : Color.FromArgb(29, 29, 31); }
        public static Color Dim(bool d) { return d ? Color.FromArgb(152, 152, 157) : Color.FromArgb(110, 110, 115); }
        public static Color Input(bool d) { return d ? Color.FromArgb(58, 58, 60) : Color.FromArgb(235, 235, 240); }
        public static Color Border(bool d) { return d ? Color.FromArgb(72, 72, 74) : Color.FromArgb(216, 216, 220); }
        public static Color Accent(bool d) { return d ? Color.FromArgb(10, 132, 255) : Color.FromArgb(0, 122, 255); }
        public static Color Green(bool d) { return d ? Color.FromArgb(48, 209, 88) : Color.FromArgb(52, 199, 89); }
        public static Color ToggleOff(bool d) { return d ? Color.FromArgb(72, 72, 74) : Color.FromArgb(220, 220, 225); }
        public static Color HeaderBack(bool d) { return Card(d); }
        public static Color Hover(bool d) { return d ? Color.FromArgb(72, 72, 74) : Color.FromArgb(229, 229, 234); }
        public static Color Selected(bool d) { return d ? Color.FromArgb(58, 58, 60) : Color.FromArgb(240, 240, 245); }

        // Schaltflaechen abgerundet selbst zeichnen (Tag = "primary": blaue Hauptschaltflaeche)
        static readonly Dictionary<Button, bool> btnDark = new Dictionary<Button, bool>();
        static readonly HashSet<Button> btnHooked = new HashSet<Button>();
        static void RoundButton(Button b)
        {
            EventHandler redraw = (s, e) => b.Invalidate();
            b.MouseEnter += redraw; b.MouseLeave += redraw; b.EnabledChanged += redraw;
            b.MouseDown += (s, e) => b.Invalidate(); b.MouseUp += (s, e) => b.Invalidate();
            b.Disposed += (s, e) => btnDark.Remove(b);
            b.Paint += (s, e) =>
            {
                bool d; btnDark.TryGetValue(b, out d);
                var g = e.Graphics;
                g.Clear(b.Parent != null ? b.Parent.BackColor : Back(d));
                g.SmoothingMode = SmoothingMode.AntiAlias;
                bool primary = (b.Tag as string) == "primary" && b.Enabled;
                bool hover = b.Enabled && b.ClientRectangle.Contains(b.PointToClient(Cursor.Position));
                bool down = hover && Control.MouseButtons == MouseButtons.Left;
                Color bg = primary ? Accent(d) : Input(d);
                if (down) bg = Modern.Mix(bg, d ? Color.Black : Color.Gray, 0.2f);
                else if (hover) bg = Modern.Mix(bg, d ? Color.White : Color.Gray, 0.1f);
                using (var path = Modern.Round(new RectangleF(0, 0, b.Width - 0.5f, b.Height - 0.5f), 8))
                using (var br = new SolidBrush(bg)) g.FillPath(br, path);
                var r = b.ClientRectangle;
                if (b.Image != null)
                {
                    g.DrawImage(b.Image, 10, (b.Height - b.Image.Height) / 2);
                    r = new Rectangle(10 + b.Image.Width, 0, b.Width - 10 - b.Image.Width, b.Height);
                }
                TextRenderer.DrawText(g, b.Text.Trim(), b.Font, r, !b.Enabled ? Dim(d) : primary ? Color.White : Fore(d),
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine);
            };
        }

        // Spaltenkoepfe selbst zeichnen (sonst bleiben sie im dunklen Modus hell)
        public static void OwnerDrawHeader(ListView lv)
        {
            lv.OwnerDraw = true;
            if (lv.CheckBoxes)
            {
                // Die Windows-Klickflaeche ist nur so breit wie ein Kaestchen: der Klick auf den Schalter wird hier selbst
                // ausgewertet, das eingebaute Umschalten per Maus unterdrueckt (Leertaste funktioniert weiter).
                bool own = false;
                lv.ItemCheck += (s, e) =>
                {
                    // nur den echten Klick auf genau diesen Schalter blockieren – Windows setzt die Haken beim Anlegen
                    // der Liste ebenfalls ueber dieses Ereignis (z. B. waehrend der Klick auf einen Reiter noch gedrueckt ist)
                    if (own || Control.MouseButtons == MouseButtons.None || !lv.IsHandleCreated) return;
                    var p = lv.PointToClient(Cursor.Position);
                    if (p.X >= 2 && p.X <= 36 && lv.GetItemAt(p.X, p.Y) == lv.Items[e.Index]) e.NewValue = e.CurrentValue;
                };
                lv.MouseDown += (s, e) =>
                {
                    if (e.Button != MouseButtons.Left || e.X < 2 || e.X > 36) return;
                    var it = lv.GetItemAt(e.X, e.Y);
                    if (it == null) return;
                    own = true;
                    it.Checked = !it.Checked;
                    own = false;
                };
            }
            // letzte Spalte bis zum rechten Rand – sonst bleibt rechts im Spaltenkopf ein weisses Kaestchen
            EventHandler fill = (s, e) =>
            {
                if (lv.Columns.Count == 0 || !lv.IsHandleCreated) return;
                int used = 0;
                for (int i = 0; i < lv.Columns.Count - 1; i++) used += lv.Columns[i].Width;
                int w = lv.ClientSize.Width - used;
                var last = lv.Columns[lv.Columns.Count - 1];
                if (w > 40 && last.Width != w) last.Width = w;
            };
            lv.HandleCreated += fill;
            lv.Resize += fill;
            lv.Layout += (s, e) => fill(s, e);
            lv.DrawItem += (s, e) => { };
            // Zeilen selbst zeichnen: Schrift bleibt auch bei markierter Zeile gut lesbar (dunkel: weiss)
            lv.DrawSubItem += (s, e) =>
            {
                bool d = lv.BackColor.GetBrightness() < 0.5f;
                bool sel = e.Item.Selected;
                var g = e.Graphics;
                Rectangle b = e.Bounds;
                if (e.ColumnIndex == 0) b.Width = lv.Columns[0].Width; // Spalte 0 meldet sonst die ganze Zeile
                Color bg = sel ? Selected(d) : lv.BackColor;
                bool off = e.Item.ForeColor == Color.Gray; // nicht auswaehlbarer Eintrag (Setup)
                Color fg = off ? Dim(d) : Fore(d);
                using (var bb = new SolidBrush(bg)) g.FillRectangle(bb, b);
                var tr = new Rectangle(b.X + 6, b.Y, b.Width - 8, b.Height);
                if (e.ColumnIndex == 0 && lv.CheckBoxes)
                {
                    // Schalter statt Kaestchen; die Klickflaeche kommt von der gleich breiten (leeren) Zustandsgrafik
                    Modern.Toggle(g, new Rectangle(b.X + 4, b.Y + (b.Height - 16) / 2, 28, 16), e.Item.Checked ? 1 : 0, d, !off);
                    tr = new Rectangle(b.X + 38, b.Y, b.Width - 40, b.Height);
                }
                TextRenderer.DrawText(g, e.SubItem.Text, lv.Font, tr, fg,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
            };
            lv.DrawColumnHeader += (s, e) =>
            {
                bool d = lv.BackColor.GetBrightness() < 0.5f;
                using (var bb = new SolidBrush(HeaderBack(d))) e.Graphics.FillRectangle(bb, e.Bounds);
                using (var pen = new Pen(Border(d)))
                    e.Graphics.DrawLine(pen, e.Bounds.Left, e.Bounds.Bottom - 1, e.Bounds.Right, e.Bounds.Bottom - 1);
                var r = new Rectangle(e.Bounds.X + 6, e.Bounds.Y, e.Bounds.Width - 8, e.Bounds.Height);
                TextRenderer.DrawText(e.Graphics, e.Header.Text, lv.Font, r, Dim(d), TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            };
        }

        // Titelleiste passend zum Design (dunkel, Fensterfarbe)
        public static void ApplyTitle(Form f, bool d)
        {
            try
            {
                int v = d ? 1 : 0; DwmSetWindowAttribute(f.Handle, 20, ref v, 4);
                Color b = Back(d); int cap = b.R | (b.G << 8) | (b.B << 16);
                DwmSetWindowAttribute(f.Handle, 35, ref cap, 4);
                DwmSetWindowAttribute(f.Handle, 34, ref cap, 4);
            }
            catch { }
        }

        public static void ListDesign(Control c, bool d)
        {
            try { SetWindowTheme(c.Handle, d ? (c is ListView ? "DarkMode_ItemsView" : "DarkMode_Explorer") : "Explorer", null); } catch { }
        }

        // Schaltflaeche im modernen Design (Hover/Druecken inklusive)
        public static void StyleButton(Button b, bool d)
        {
            b.FlatStyle = FlatStyle.Flat;
            b.FlatAppearance.BorderSize = 0;
            b.BackColor = Input(d); b.ForeColor = Fore(d);
            btnDark[b] = d;
            if (btnHooked.Add(b)) RoundButton(b);
            b.Invalidate();
        }
    }

    // Karte mit kleinem Titel (statt Windows-Gruppenrahmen)
    class ThemedGroupBox : GroupBox
    {
        public ThemedGroupBox()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        }

        // GroupBox ist in Windows "durchsichtig" (WS_EX_TRANSPARENT) -> beim Scrollen bleiben Bildreste stehen
        protected override CreateParams CreateParams
        {
            get { var cp = base.CreateParams; cp.ExStyle &= ~0x20; return cp; }
        }

        // Elemente, die ueber den rechten Rand ragen, wuerden den Rahmen uebermalen -> kuerzen
        protected override void OnLayout(LayoutEventArgs e)
        {
            base.OnLayout(e);
            int max = Width - 3;
            foreach (Control c in Controls)
                if (c.Right > max && c.Left < max) c.Width = Math.Max(10, max - c.Left);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            // Abschnittstitel klein ueber einer abgerundeten Karte (wie die Einstellungen beim iPhone)
            var g = e.Graphics;
            g.Clear(Parent != null ? Parent.BackColor : BackColor);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            bool d = BackColor.GetBrightness() < 0.5f;
            const int top = 18;
            using (var path = Modern.Round(new RectangleF(0, top, Width - 0.5f, Height - top - 0.5f), 12))
            using (var bg = new SolidBrush(BackColor)) g.FillPath(bg, path);
            if (!string.IsNullOrEmpty(Text))
                TextRenderer.DrawText(g, Text, Font, new Rectangle(10, 0, Width - 20, top - 1), Theme.Dim(d),
                    TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }
    }

    static class Modern
    {
        // moderne Windows-11-Schrift, sonst Segoe UI
        public static Font UiFont(float pt)
        {
            var f = new Font("Segoe UI Variable Text", pt);
            if (f.Name == "Segoe UI Variable Text") return f;
            f.Dispose();
            return new Font("Segoe UI", pt);
        }

        public static GraphicsPath Round(RectangleF r, float rad)
        {
            var p = new GraphicsPath();
            float d = Math.Min(2 * rad, Math.Min(r.Width, r.Height));
            if (d <= 0) { p.AddRectangle(r); return p; }
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        public static Color Mix(Color a, Color b, float t)
        {
            return Color.FromArgb((int)(a.R + (b.R - a.R) * t), (int)(a.G + (b.G - a.G) * t), (int)(a.B + (b.B - a.B) * t));
        }

        // weisser Griff mit weichem Schatten (Schalter und Schieberegler)
        public static void Knob(Graphics g, float cx, float cy, float rad, bool enabled)
        {
            using (var s = new SolidBrush(Color.FromArgb(enabled ? 45 : 20, 0, 0, 0))) g.FillEllipse(s, cx - rad - 0.5f, cy - rad + 0.8f, 2 * rad + 1, 2 * rad + 1);
            using (var b = new SolidBrush(enabled ? Color.White : Color.FromArgb(200, 200, 200))) g.FillEllipse(b, cx - rad, cy - rad, 2 * rad, 2 * rad);
        }

        // pos: 0 = aus, 1 = an (dazwischen: Animation)
        public static void Toggle(Graphics g, Rectangle r, float pos, bool dark, bool enabled)
        {
            var old = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Color c = Mix(Theme.ToggleOff(dark), Theme.Green(dark), pos);
            using (var path = Round(r, r.Height / 2f))
            using (var b = new SolidBrush(Color.FromArgb(enabled ? 255 : 110, c)))
                g.FillPath(b, path);
            float rad = r.Height / 2f - 2;
            Knob(g, r.X + rad + 2 + (r.Width - 2 * rad - 4) * pos, r.Y + r.Height / 2f, rad, enabled);
            g.SmoothingMode = old;
        }
    }

    // Haken als Schalter wie beim iPhone; bleibt ein CheckBox (Checked, CheckedChanged usw. wie gehabt)
    class ToggleSwitch : CheckBox
    {
        public const int SwitchW = 38, SwitchH = 22;
        float pos = -1;
        Timer anim;

        public ToggleSwitch()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Cursor = Cursors.Hand;
        }

        bool Dark { get { return BackColor.GetBrightness() < 0.5f; } }

        protected override void OnCheckedChanged(EventArgs e)
        {
            base.OnCheckedChanged(e);
            if (!IsHandleCreated || !Visible || pos < 0) { pos = -1; Invalidate(); return; }
            if (anim == null)
            {
                anim = new Timer { Interval = 15 };
                anim.Tick += delegate
                {
                    float target = Checked ? 1 : 0;
                    pos += Math.Sign(target - pos) * 0.16f;
                    if (Math.Abs(target - pos) < 0.16f) { pos = target; anim.Stop(); }
                    Invalidate();
                };
            }
            anim.Start();
        }

        protected override void OnEnabledChanged(EventArgs e) { base.OnEnabledChanged(e); Invalidate(); }

        protected override void Dispose(bool disposing)
        {
            if (disposing && anim != null) { anim.Stop(); anim.Dispose(); anim = null; }
            base.Dispose(disposing);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            if (pos < 0) pos = Checked ? 1 : 0;
            var g = e.Graphics;
            g.Clear(BackColor);
            var r = new Rectangle(0, (Height - SwitchH) / 2, SwitchW, SwitchH);
            Modern.Toggle(g, r, pos, Dark, Enabled);
            var tr = new Rectangle(SwitchW + 8, 0, Math.Max(0, Width - SwitchW - 8), Height);
            TextRenderer.DrawText(g, Text, Font, tr, Enabled ? ForeColor : Theme.Dim(Dark),
                TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
            if (Focused && ShowFocusCues)
                using (var p = new Pen(Theme.Accent(Dark)))
                using (var path = Modern.Round(new RectangleF(r.X, r.Y, r.Width - 1, r.Height - 1), r.Height / 2f))
                {
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.DrawPath(p, path);
                }
        }
    }

    // Zahl mit Minus/Plus wie der Stepper beim iPhone (ersetzt das Windows-Zahlenfeld)
    class Stepper : Control
    {
        int min, max = 100, val;
        public event EventHandler ValueChanged;

        public Stepper()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Cursor = Cursors.Hand;
        }

        public int Minimum { get { return min; } set { min = value; Value = val; } }
        public int Maximum { get { return max; } set { max = value; Value = val; } }

        public int Value
        {
            get { return val; }
            set
            {
                int v = Math.Max(min, Math.Min(max, value));
                if (v == val) return;
                val = v;
                Invalidate();
                if (ValueChanged != null) ValueChanged(this, EventArgs.Empty);
            }
        }

        protected override void OnEnabledChanged(EventArgs e) { base.OnEnabledChanged(e); Invalidate(); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(BackColor);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            bool d = BackColor.GetBrightness() < 0.5f;
            Color fg = Enabled ? Theme.Fore(d) : Theme.Dim(d);
            using (var path = Modern.Round(new RectangleF(0, 0, Width - 0.5f, Height - 0.5f), 8))
            using (var b = new SolidBrush(Theme.Input(d))) g.FillPath(b, path);
            int part = Height + 4;
            using (var p = new Pen(fg, 1.6f))
            {
                float cy = Height / 2f, lx = part / 2f, rx = Width - part / 2f;
                g.DrawLine(p, lx - 5, cy, lx + 5, cy);
                g.DrawLine(p, rx - 5, cy, rx + 5, cy);
                g.DrawLine(p, rx, cy - 5, rx, cy + 5);
            }
            TextRenderer.DrawText(g, val.ToString(), Font, new Rectangle(part, 0, Width - 2 * part, Height), fg,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;
            if (e.X < Width / 2) Value--; else Value++;
        }

    }

    // Schlanker Schieberegler (ersetzt den Windows-TrackBar, gleiche Eigenschaften)
    class AppleSlider : Control
    {
        const float Rad = 10, CenterY = 14;
        int min, max = 100, val;
        public int TickFrequency { get; set; }   // nur der Vollstaendigkeit halber (keine Striche mehr)
        public int SmallChange { get; set; }
        public int LargeChange { get; set; }
        public event EventHandler ValueChanged;
        bool dragging;

        public AppleSlider()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
            SmallChange = 1; LargeChange = 5;
            TabStop = true;
            Cursor = Cursors.Hand;
        }

        public int Minimum { get { return min; } set { min = value; if (max < min) max = min; Value = val; Invalidate(); } }
        public int Maximum { get { return max; } set { max = value; if (min > max) min = max; Value = val; Invalidate(); } }

        public int Value
        {
            get { return val; }
            set
            {
                int v = Math.Max(min, Math.Min(max, value));
                if (v == val) return;
                val = v;
                Invalidate();
                if (ValueChanged != null) ValueChanged(this, EventArgs.Empty);
            }
        }

        float Left0 { get { return Rad + 1; } }
        float Width0 { get { return Math.Max(1, Width - 2 * (Rad + 1)); } }
        float KnobX { get { return Left0 + (max > min ? Width0 * (val - min) / (max - min) : 0); } }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(BackColor);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            bool d = BackColor.GetBrightness() < 0.5f;
            float h = 4, y = CenterY - h / 2, kx = KnobX;
            using (var path = Modern.Round(new RectangleF(Left0, y, Width0, h), h / 2))
            using (var b = new SolidBrush(Theme.ToggleOff(d))) g.FillPath(b, path);
            using (var path = Modern.Round(new RectangleF(Left0, y, Math.Max(h, kx - Left0), h), h / 2))
            using (var b = new SolidBrush(Enabled ? Theme.Accent(d) : Theme.Dim(d))) g.FillPath(b, path);
            Modern.Knob(g, kx, CenterY, Rad, Enabled);
            if (Focused && ShowFocusCues)
                using (var p = new Pen(Theme.Accent(d), 1.5f)) g.DrawEllipse(p, kx - Rad - 1, CenterY - Rad - 1, 2 * Rad + 2, 2 * Rad + 2);
        }

        void SetFromMouse(int x)
        {
            float t = (x - Left0) / Width0;
            Value = min + (int)Math.Round(Math.Max(0, Math.Min(1, t)) * (max - min));
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;
            Focus();
            dragging = true;
            Capture = true;
            SetFromMouse(e.X);
        }

        protected override void OnMouseMove(MouseEventArgs e) { base.OnMouseMove(e); if (dragging) SetFromMouse(e.X); }
        protected override void OnMouseUp(MouseEventArgs e) { base.OnMouseUp(e); dragging = false; Capture = false; }
        protected override void OnEnabledChanged(EventArgs e) { base.OnEnabledChanged(e); Invalidate(); }
        protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
        protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            var he = e as HandledMouseEventArgs;
            if (Focused && (he == null || !he.Handled)) { Value += Math.Sign(e.Delta) * SmallChange; if (he != null) he.Handled = true; }
        }

        protected override bool IsInputKey(Keys k)
        {
            return k == Keys.Left || k == Keys.Right || k == Keys.Up || k == Keys.Down || base.IsInputKey(k);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Left || e.KeyCode == Keys.Down) Value -= SmallChange;
            else if (e.KeyCode == Keys.Right || e.KeyCode == Keys.Up) Value += SmallChange;
            else if (e.KeyCode == Keys.PageDown) Value -= LargeChange;
            else if (e.KeyCode == Keys.PageUp) Value += LargeChange;
            else if (e.KeyCode == Keys.Home) Value = min;
            else if (e.KeyCode == Keys.End) Value = max;
        }
    }
}
