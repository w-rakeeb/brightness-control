using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Management;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Win32;

namespace BrightnessControl
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            try
            {
                if (!NativeMethods.SetProcessDpiAwarenessContext(new IntPtr(-4)))
                    NativeMethods.SetProcessDPIAware();
            }
            catch (EntryPointNotFoundException) { NativeMethods.SetProcessDPIAware(); }
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());
        }
    }

    internal sealed class MainForm : Form
    {
        private readonly Color Bg = Color.FromArgb(18, 21, 28);
        private readonly Color Card = Color.FromArgb(29, 34, 44);
        private readonly Color Muted = Color.FromArgb(151, 161, 178);
        private readonly Color Accent = Color.FromArgb(92, 124, 250);
        private readonly TableLayoutPanel cards;
        private readonly Label status;
        private readonly ModernButton refresh;
        private readonly ModernButton settings;
        private readonly Label subtitle;
        private List<PhysicalDisplay> displays = new List<PhysicalDisplay>();
        private readonly List<MonitorCard> monitorCards = new List<MonitorCard>();
        private bool loading;
        private StartupAction startupAction;

        public MainForm()
        {
            Text = "Brightness Control";
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
            BackColor = Bg;
            ForeColor = Color.White;
            Font = new Font("Segoe UI", 9.25F, FontStyle.Regular, GraphicsUnit.Point);
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(720, 400);
            FormBorderStyle = FormBorderStyle.None;
            MaximizeBox = false;
            AutoScaleMode = AutoScaleMode.Dpi;
            Padding = new Padding(1);

            var frame = new Panel { Dock = DockStyle.Fill, BackColor = Bg };
            Controls.Add(frame);

            var titleBar = new Panel { Dock = DockStyle.Top, Height = 38, BackColor = Bg };
            var appName = new Label { Text = "BRIGHTNESS CONTROL", AutoSize = true, ForeColor = Color.FromArgb(210, 216, 228), Font = new Font("Segoe UI Semibold", 8.5F), Location = new Point(16, 11) };
            var logo = new PictureBox { Image = Icon.ToBitmap(), SizeMode = PictureBoxSizeMode.Zoom, Location = new Point(14, 8), Size = new Size(22, 22) };
            appName.Location = new Point(43, 11);
            var minimize = MakeWindowButton(WindowButtonKind.Minimize);
            var close = MakeWindowButton(WindowButtonKind.Close);
            close.Click += (s, e) => Close();
            minimize.Click += (s, e) => WindowState = FormWindowState.Minimized;
            titleBar.Controls.Add(logo);
            titleBar.Controls.Add(appName);
            titleBar.Controls.Add(minimize);
            titleBar.Controls.Add(close);
            titleBar.Resize += (s, e) => { close.Left = titleBar.ClientSize.Width - 36; minimize.Left = close.Left - 34; close.Top = minimize.Top = 3; };
            MouseEventHandler drag = (s, e) => { if (e.Button == MouseButtons.Left) { NativeMethods.ReleaseCapture(); NativeMethods.SendMessage(Handle, 0xA1, new IntPtr(2), IntPtr.Zero); } };
            titleBar.MouseDown += drag;
            appName.MouseDown += drag;
            frame.Controls.Add(titleBar);

            var root = new TableLayoutPanel { Dock = DockStyle.Fill, BackColor = Bg, ColumnCount = 1, RowCount = 3, Padding = new Padding(20, 8, 20, 14) };
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 64));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
            frame.Controls.Add(root);
            titleBar.BringToFront();
            root.Padding = new Padding(20, 46, 20, 14);

            var heading = new Panel { Dock = DockStyle.Fill };
            var title = new Label { Text = "Brightness Control", Font = new Font("Segoe UI Semibold", 18F), AutoSize = true, Location = new Point(0, 0), ForeColor = Color.White };
            subtitle = new Label { Text = "Automatic hardware brightness control", Font = new Font("Segoe UI", 9F), AutoSize = true, Location = new Point(2, 34), ForeColor = Muted };
            refresh = MakeButton("Refresh", 96);
            refresh.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            refresh.Location = new Point(heading.Width - refresh.Width, 7);
            refresh.Click += async (s, e) => await LoadDisplaysAsync();
            settings = MakeButton("\uE713", 36);
            settings.Font = new Font("Segoe MDL2 Assets", 11F);
            settings.AccessibleName = "Settings";
            settings.Location = new Point(heading.Width - refresh.Width - 44, 7);
            settings.Click += (s, e) => OpenSettings();
            new ToolTip().SetToolTip(settings, "Settings");
            heading.Resize += (s, e) => { refresh.Left = heading.ClientSize.Width - refresh.Width; settings.Left = refresh.Left - 44; };
            startupAction = !AppSettings.ResetOnStartup ? StartupAction.None : (AppSettings.StartupUsesFactory ? StartupAction.FactoryDefault : StartupAction.UserDefault);
            heading.Controls.Add(title);
            heading.Controls.Add(subtitle);
            heading.Controls.Add(refresh);
            heading.Controls.Add(settings);
            root.Controls.Add(heading, 0, 0);

            cards = new TableLayoutPanel { Dock = DockStyle.Fill, AutoScroll = true, ColumnCount = 1, RowCount = 1, Padding = new Padding(0, 2, 0, 5) };
            cards.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            cards.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            root.Controls.Add(cards, 0, 1);

            var footer = new Panel { Dock = DockStyle.Fill };
            status = new Label { Dock = DockStyle.Left, Width = 330, TextAlign = ContentAlignment.MiddleLeft, ForeColor = Muted, Font = new Font("Segoe UI", 8.25F) };
            var credit = new Label { Dock = DockStyle.Right, Width = 180, Text = "BUILT BY WRAKEEB", TextAlign = ContentAlignment.MiddleRight, ForeColor = Color.FromArgb(113, 126, 151), Font = new Font("Segoe UI Semibold", 7.5F) };
            footer.Controls.Add(status);
            footer.Controls.Add(credit);
            root.Controls.Add(footer, 0, 2);

            Shown += async (s, e) => await LoadDisplaysAsync();
            FormClosing += (s, e) => ReleaseDisplays();
        }

        private void OpenSettings()
        {
            using (var dialog = new SettingsForm(monitorCards, Bg, Card, Muted, Accent)) dialog.ShowDialog(this);
        }

        protected override CreateParams CreateParams
        {
            get { var cp = base.CreateParams; cp.ClassStyle |= 0x20000; return cp; }
        }

        private WindowButton MakeWindowButton(WindowButtonKind kind)
        {
            return new WindowButton { Kind = kind, AccessibleName = kind == WindowButtonKind.Close ? "Close" : "Minimize" };
        }

        private ModernButton MakeButton(string text, int width)
        {
            var button = new ModernButton
            {
                Text = text,
                Width = width,
                Height = 32,
                BackColor = Color.FromArgb(39, 45, 58),
                ForeColor = Color.White,
                Cursor = Cursors.Hand,
                TabStop = true
            };
            return button;
        }

        private async Task LoadDisplaysAsync()
        {
            if (loading) return;
            loading = true;
            refresh.Enabled = false;
            status.Text = "Detecting physical monitors...";
            while (cards.Controls.Count > 0) cards.Controls[0].Dispose();
            monitorCards.Clear();
            ReleaseDisplays();

            List<PhysicalDisplay> found = null;
            string error = null;
            await Task.Run(() =>
            {
                try { found = MonitorDiscovery.FindAll(); }
                catch (Exception ex) { error = ex.Message; found = new List<PhysicalDisplay>(); }
            });
            displays = found;

            int slotCount = Math.Max(1, displays.Count);
            int columns = Math.Min(3, slotCount);
            int rows = (slotCount + columns - 1) / columns;
            ConfigureMonitorGrid(columns, rows);

            for (int i = 0; i < slotCount; i++)
            {
                Control panel;
                if (i < displays.Count)
                {
                    var card = new MonitorCard(displays[i], Card, Muted, Accent, startupAction);
                    monitorCards.Add(card);
                    panel = card;
                }
                else panel = new EmptyCard(i + 1, Card, Muted);
                panel.Margin = new Padding(7, 4, 7, 6);
                cards.Controls.Add(panel, i % columns, i / columns);
            }

            if (error != null) status.Text = "Monitor detection failed: " + error;
            else if (displays.Count == 0) status.Text = "No compatible monitors detected · check DDC/CI and cables";
            else status.Text = displays.Count == 1 ? "1 monitor connected" : displays.Count + " monitors connected";
            subtitle.Text = displays.Count == 1 ? "1 display · independent hardware control" : displays.Count + " displays · independent hardware control";
            refresh.Enabled = true;
            startupAction = StartupAction.None;
            loading = false;
        }

        private void ConfigureMonitorGrid(int columns, int rows)
        {
            cards.AutoScroll = rows > 1;
            cards.ColumnStyles.Clear();
            cards.RowStyles.Clear();
            cards.ColumnCount = columns;
            cards.RowCount = rows;
            for (int i = 0; i < columns; i++) cards.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F / columns));
            if (rows == 1) cards.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            else for (int i = 0; i < rows; i++) cards.RowStyles.Add(new RowStyle(SizeType.Absolute, 235F));

            int desiredWidth = columns == 1 ? 430 : (columns == 2 ? 720 : 1040);
            int desiredHeight = 400 + Math.Max(0, rows - 1) * 235;
            Rectangle work = Screen.FromControl(this).WorkingArea;
            ClientSize = new Size(Math.Min(desiredWidth, Math.Max(390, work.Width - 60)), Math.Min(desiredHeight, Math.Max(400, work.Height - 80)));
            CenterToScreen();
        }

        private void ReleaseDisplays()
        {
            foreach (var display in displays) display.Dispose();
            displays.Clear();
        }
    }

    internal enum StartupAction { None, UserDefault, FactoryDefault }

    internal enum WindowButtonKind { Minimize, Close }

    internal sealed class WindowButton : Control
    {
        private bool hovered;
        private bool pressed;
        public WindowButtonKind Kind { get; set; }
        public WindowButton()
        {
            Size = new Size(32, 32); DoubleBuffered = true; Cursor = Cursors.Hand; TabStop = false; AccessibleRole = AccessibleRole.PushButton;
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            if (hovered)
            {
                using (var b = new SolidBrush(pressed ? Color.FromArgb(46, 55, 71) : (Kind == WindowButtonKind.Close ? Color.FromArgb(46, 38, 47) : Color.FromArgb(35, 42, 54))))
                    e.Graphics.FillEllipse(b, 4, 4, Width - 8, Height - 8);
            }
            using (var p = new Pen(hovered ? Color.White : Color.FromArgb(166, 176, 194), 1.25F))
            {
                p.StartCap = p.EndCap = System.Drawing.Drawing2D.LineCap.Round;
                if (Kind == WindowButtonKind.Minimize) e.Graphics.DrawLine(p, 12, 17, 20, 17);
                else { e.Graphics.DrawLine(p, 12, 12, 20, 20); e.Graphics.DrawLine(p, 20, 12, 12, 20); }
            }
        }
        protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); hovered = true; Invalidate(); }
        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); hovered = pressed = false; Invalidate(); }
        protected override void OnMouseDown(MouseEventArgs e) { base.OnMouseDown(e); if (e.Button == MouseButtons.Left) { pressed = true; Capture = true; Invalidate(); } }
        protected override void OnMouseUp(MouseEventArgs e) { base.OnMouseUp(e); if (e.Button == MouseButtons.Left) { bool click = pressed && ClientRectangle.Contains(e.Location); pressed = false; Capture = false; Invalidate(); if (click) OnClick(EventArgs.Empty); } }
    }

    internal enum StatusKind { Ready, Working, Success, Error }

    internal sealed class AnimatedStatus : Control
    {
        private readonly System.Windows.Forms.Timer timer;
        private string current = "Ready";
        private string previous = "";
        private Color currentColor = Color.FromArgb(136, 150, 174);
        private Color previousColor = Color.FromArgb(136, 150, 174);
        private float fade = 1F;
        private int holdMs = -1;
        private StatusKind kind = StatusKind.Ready;

        public AnimatedStatus()
        {
            DoubleBuffered = true; Font = new Font("Segoe UI", 8.25F); AccessibleRole = AccessibleRole.StaticText;
            timer = new System.Windows.Forms.Timer { Interval = 16 };
            timer.Tick += (s, e) => Animate();
        }
        public void Ready(string message = "Ready") { Transition(message, StatusKind.Ready, -1); }
        public void Working(string message) { Transition(message, StatusKind.Working, -1); }
        public void Success(string message) { Transition(message, StatusKind.Ready, 1500); }
        public void Error(string message) { Transition(message, StatusKind.Error, -1); }
        private void Transition(string message, StatusKind nextKind, int duration)
        {
            if (nextKind == StatusKind.Working && kind == StatusKind.Working)
            {
                current = message; AccessibleName = message; holdMs = duration; Invalidate(); return;
            }
            previous = current; previousColor = currentColor; current = message; kind = nextKind; currentColor = KindColor(nextKind); fade = 0F; holdMs = duration; AccessibleName = message; timer.Start(); Invalidate();
        }
        private void Animate()
        {
            if (fade < 1F) fade = Math.Min(1F, fade + .11F);
            else if (holdMs > 0) { holdMs -= timer.Interval; if (holdMs <= 0) { Ready(); return; } }
            else if (holdMs < 0) timer.Stop();
            Invalidate();
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            int cy = Height / 2;
            using (var dot = new SolidBrush(Color.FromArgb((int)(255 * fade), currentColor))) e.Graphics.FillEllipse(dot, 1, cy - 3, 6, 6);
            if (fade < 1F && previous.Length > 0)
            {
                using (var b = new SolidBrush(Color.FromArgb((int)(190 * (1F - fade)), previousColor))) e.Graphics.DrawString(previous, Font, b, 13, 3 - fade * 2);
            }
            using (var b = new SolidBrush(Color.FromArgb((int)(220 * fade), currentColor))) e.Graphics.DrawString(current, Font, b, 13, 5 - (1F - fade) * 2);
        }
        protected override void Dispose(bool disposing) { if (disposing) timer.Dispose(); base.Dispose(disposing); }
        private static Color KindColor(StatusKind k)
        {
            if (k == StatusKind.Working) return Color.FromArgb(122, 151, 255);
            if (k == StatusKind.Success) return Color.FromArgb(136, 150, 174);
            if (k == StatusKind.Error) return Color.FromArgb(238, 157, 92);
            return Color.FromArgb(136, 150, 174);
        }
    }

    internal sealed class ModernButton : Control
    {
        private readonly System.Windows.Forms.Timer timer;
        private float animation;
        private bool hovered;
        private bool pressed;
        private bool selected;
        public Color AccentColor { get; set; }
        public bool Selected { get { return selected; } set { selected = value; StartAnimation(); } }

        public ModernButton()
        {
            DoubleBuffered = true;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
            AccessibleRole = AccessibleRole.PushButton;
            Cursor = Cursors.Hand;
            TabStop = true;
            AccentColor = Color.FromArgb(92, 124, 250);
            timer = new System.Windows.Forms.Timer { Interval = 16 };
            timer.Tick += (s, e) => Animate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            Color normal = selected ? Color.FromArgb(55, 73, 128) : Color.FromArgb(39, 45, 58);
            Color hot = selected ? Color.FromArgb(67, 88, 153) : Color.FromArgb(53, 61, 78);
            Color down = selected ? Color.FromArgb(74, 96, 166) : Color.FromArgb(62, 72, 94);
            Color target = pressed ? down : hot;
            Color fill = Enabled ? Blend(normal, target, animation) : Color.FromArgb(31, 36, 46);
            using (var path = Rounded(new RectangleF(0.5F, 0.5F, Width - 1F, Height - 1F), 6F))
            using (var brush = new SolidBrush(fill))
            using (var border = new Pen(selected ? Color.FromArgb(104, 131, 244) : Color.FromArgb(67, 76, 94)))
            {
                e.Graphics.FillPath(brush, path);
                e.Graphics.DrawPath(border, path);
            }
            TextRenderer.DrawText(e.Graphics, Text, Font, ClientRectangle, Enabled ? Color.White : Color.FromArgb(105, 113, 129), TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        }

        protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); hovered = true; StartAnimation(); }
        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); hovered = false; pressed = false; StartAnimation(); }
        protected override void OnMouseDown(MouseEventArgs e) { base.OnMouseDown(e); if (Enabled && e.Button == MouseButtons.Left) { pressed = true; Capture = true; StartAnimation(); } }
        protected override void OnMouseUp(MouseEventArgs e) { base.OnMouseUp(e); if (e.Button == MouseButtons.Left) { bool click = pressed && ClientRectangle.Contains(e.Location); pressed = false; Capture = false; StartAnimation(); if (click) OnClick(EventArgs.Empty); } }
        protected override void OnKeyDown(KeyEventArgs e) { base.OnKeyDown(e); if (e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter) { pressed = true; StartAnimation(); e.Handled = true; } }
        protected override void OnKeyUp(KeyEventArgs e) { base.OnKeyUp(e); if (pressed && (e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter)) { pressed = false; StartAnimation(); OnClick(EventArgs.Empty); e.Handled = true; } }
        protected override void OnEnabledChanged(EventArgs e) { base.OnEnabledChanged(e); Invalidate(); }
        protected override void Dispose(bool disposing) { if (disposing) timer.Dispose(); base.Dispose(disposing); }
        private void StartAnimation() { if (!timer.Enabled) timer.Start(); }
        private void Animate()
        {
            float target = pressed ? 1F : (hovered ? 0.68F : 0F);
            animation += (target - animation) * 0.28F;
            if (Math.Abs(target - animation) < 0.02F) { animation = target; timer.Stop(); }
            Invalidate();
        }
        private static Color Blend(Color a, Color b, float t) { return Color.FromArgb((int)(a.R + (b.R - a.R) * t), (int)(a.G + (b.G - a.G) * t), (int)(a.B + (b.B - a.B) * t)); }
        internal static System.Drawing.Drawing2D.GraphicsPath Rounded(RectangleF rect, float radius)
        {
            var p = new System.Drawing.Drawing2D.GraphicsPath();
            float d = radius * 2;
            p.AddArc(rect.X, rect.Y, d, d, 180, 90); p.AddArc(rect.Right - d, rect.Y, d, d, 270, 90); p.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90); p.AddArc(rect.X, rect.Bottom - d, d, d, 90, 90); p.CloseFigure();
            return p;
        }
    }

    internal sealed class ToggleSwitch : Control
    {
        private readonly System.Windows.Forms.Timer timer;
        private float position;
        private bool isChecked;
        public event EventHandler CheckedChanged;
        public bool Checked
        {
            get { return isChecked; }
            set { if (isChecked == value) return; isChecked = value; timer.Start(); if (CheckedChanged != null) CheckedChanged(this, EventArgs.Empty); }
        }
        public ToggleSwitch()
        {
            Size = new Size(42, 22); DoubleBuffered = true; Cursor = Cursors.Hand; AccessibleRole = AccessibleRole.CheckButton;
            timer = new System.Windows.Forms.Timer { Interval = 16 };
            timer.Tick += (s, e) => { float target = isChecked ? 1F : 0F; position += (target - position) * 0.3F; if (Math.Abs(target - position) < .02F) { position = target; timer.Stop(); } Invalidate(); };
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            Color track = ModernButtonBlend(Color.FromArgb(66, 74, 90), Color.FromArgb(92, 124, 250), position);
            using (var path = ModernButton.Rounded(new RectangleF(0, 1, Width, Height - 2), (Height - 2) / 2F)) using (var b = new SolidBrush(track)) e.Graphics.FillPath(b, path);
            float x = 3 + position * (Width - Height);
            using (var b = new SolidBrush(Color.White)) e.Graphics.FillEllipse(b, x, 4, Height - 8, Height - 8);
        }
        protected override void OnMouseUp(MouseEventArgs e) { base.OnMouseUp(e); if (Enabled && e.Button == MouseButtons.Left) Checked = !Checked; }
        protected override void Dispose(bool disposing) { if (disposing) timer.Dispose(); base.Dispose(disposing); }
        private static Color ModernButtonBlend(Color a, Color b, float t) { return Color.FromArgb((int)(a.R + (b.R - a.R) * t), (int)(a.G + (b.G - a.G) * t), (int)(a.B + (b.B - a.B) * t)); }
    }

    internal sealed class ValueStepper : Control
    {
        private int value;
        private int hoverPart;
        public event EventHandler ValueChanged;
        public int Value { get { return value; } set { int next = Math.Max(0, Math.Min(100, value)); if (this.value == next) return; this.value = next; Invalidate(); if (ValueChanged != null) ValueChanged(this, EventArgs.Empty); } }
        public ValueStepper() { DoubleBuffered = true; Cursor = Cursors.Hand; TabStop = true; AccessibleRole = AccessibleRole.SpinButton; Font = new Font("Segoe UI Semibold", 8.5F); }
        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            using (var path = ModernButton.Rounded(new RectangleF(.5F, .5F, Width - 1, Height - 1), 5F)) using (var b = new SolidBrush(Color.FromArgb(33, 39, 50))) using (var p = new Pen(Color.FromArgb(66, 75, 93))) { e.Graphics.FillPath(b, path); e.Graphics.DrawPath(p, path); }
            if (hoverPart != 0) { var r = hoverPart < 0 ? new Rectangle(1, 1, 22, Height - 2) : new Rectangle(Width - 23, 1, 22, Height - 2); using (var b = new SolidBrush(Color.FromArgb(54, 63, 81))) e.Graphics.FillRectangle(b, r); }
            TextRenderer.DrawText(e.Graphics, "−", Font, new Rectangle(1, 0, 22, Height), Enabled ? Color.FromArgb(181, 191, 209) : Color.Gray, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            TextRenderer.DrawText(e.Graphics, value.ToString(), Font, new Rectangle(22, 0, Width - 44, Height), Enabled ? Color.White : Color.Gray, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            TextRenderer.DrawText(e.Graphics, "+", Font, new Rectangle(Width - 23, 0, 22, Height), Enabled ? Color.FromArgb(181, 191, 209) : Color.Gray, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }
        protected override void OnMouseMove(MouseEventArgs e) { base.OnMouseMove(e); int part = e.X < 23 ? -1 : (e.X > Width - 24 ? 1 : 0); if (part != hoverPart) { hoverPart = part; Invalidate(); } }
        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); hoverPart = 0; Invalidate(); }
        protected override void OnMouseUp(MouseEventArgs e) { base.OnMouseUp(e); if (Enabled && e.Button == MouseButtons.Left) { if (e.X < 23) Value--; else if (e.X > Width - 24) Value++; } }
        protected override void OnMouseWheel(MouseEventArgs e) { base.OnMouseWheel(e); if (Enabled) Value += e.Delta > 0 ? 1 : -1; }
        protected override void OnKeyDown(KeyEventArgs e) { base.OnKeyDown(e); if (e.KeyCode == Keys.Left || e.KeyCode == Keys.Down) Value--; else if (e.KeyCode == Keys.Right || e.KeyCode == Keys.Up) Value++; }
    }

    internal sealed class SettingsForm : Form
    {
        private readonly List<MonitorCard> cards;
        private readonly Label savedValues;
        private readonly AnimatedStatus feedback;
        private readonly ToggleSwitch startupEnabled;
        private readonly ModernButton userMode;
        private readonly ModernButton factoryMode;
        private readonly Color muted;

        public SettingsForm(List<MonitorCard> cards, Color bg, Color card, Color muted, Color accent)
        {
            this.cards = cards;
            this.muted = muted;
            Text = "Brightness Control Settings";
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
            BackColor = bg;
            ForeColor = Color.White;
            Font = new Font("Segoe UI", 9F);
            ClientSize = new Size(500, 474);
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            AutoScaleMode = AutoScaleMode.Dpi;
            Padding = new Padding(1);

            var titleBar = new Panel { Dock = DockStyle.Top, Height = 38, BackColor = bg };
            var appTitle = new Label { Text = "SETTINGS", AutoSize = true, ForeColor = Color.FromArgb(210, 216, 228), Font = new Font("Segoe UI Semibold", 8.5F), Location = new Point(16, 11) };
            var logo = new PictureBox { Image = Icon.ToBitmap(), SizeMode = PictureBoxSizeMode.Zoom, Location = new Point(14, 8), Size = new Size(22, 22) };
            appTitle.Location = new Point(43, 11);
            var close = new WindowButton { Kind = WindowButtonKind.Close, AccessibleName = "Close", Left = 464, Top = 3 };
            close.Click += (s, e) => Close();
            MouseEventHandler drag = (s, e) => { if (e.Button == MouseButtons.Left) { NativeMethods.ReleaseCapture(); NativeMethods.SendMessage(Handle, 0xA1, new IntPtr(2), IntPtr.Zero); } };
            titleBar.MouseDown += drag;
            appTitle.MouseDown += drag;
            titleBar.Controls.Add(logo);
            titleBar.Controls.Add(appTitle);
            titleBar.Controls.Add(close);
            Controls.Add(titleBar);

            Controls.Add(new Label { Text = "Brightness settings", AutoSize = true, ForeColor = Color.White, Font = new Font("Segoe UI Semibold", 18F), Location = new Point(24, 55) });
            Controls.Add(new Label { Text = "Choose what “default” means for your setup.", AutoSize = true, ForeColor = muted, Font = new Font("Segoe UI", 8.75F), Location = new Point(26, 87) });

            var startup = Section(card, 24, 116, 452, 106);
            startup.Controls.Add(SectionTitle("STARTUP RESET", accent));
            var startupText = new Label { Text = "Reset brightness when the app starts", AutoSize = true, ForeColor = Color.White, Font = new Font("Segoe UI Semibold", 9F), Location = new Point(18, 36), Cursor = Cursors.Hand };
            startupEnabled = new ToggleSwitch { Checked = AppSettings.ResetOnStartup, Location = new Point(390, 31), AccessibleName = "Reset brightness when the app starts" };
            startupText.Click += (s, e) => startupEnabled.Checked = !startupEnabled.Checked;
            startup.Controls.Add(startupText);
            startup.Controls.Add(startupEnabled);
            startup.Controls.Add(new Label { Text = "Use", AutoSize = true, ForeColor = muted, Location = new Point(18, 70) });
            userMode = ActionButton("My saved defaults", 145);
            factoryMode = ActionButton("Factory defaults", 137);
            userMode.Location = new Point(61, 63); factoryMode.Location = new Point(214, 63);
            userMode.Selected = !AppSettings.StartupUsesFactory; factoryMode.Selected = AppSettings.StartupUsesFactory;
            userMode.Enabled = factoryMode.Enabled = startupEnabled.Checked;
            userMode.Click += (s, e) => SelectStartupMode(false);
            factoryMode.Click += (s, e) => SelectStartupMode(true);
            startupEnabled.CheckedChanged += (s, e) => { AppSettings.ResetOnStartup = startupEnabled.Checked; userMode.Enabled = factoryMode.Enabled = startupEnabled.Checked; };
            startup.Controls.Add(userMode); startup.Controls.Add(factoryMode);
            Controls.Add(startup);

            var user = Section(card, 24, 232, 452, 108);
            user.Controls.Add(SectionTitle("MY DEFAULT", accent));
            user.Controls.Add(new Label { Text = "Save the brightness currently shown in the main window.", AutoSize = true, ForeColor = muted, Font = new Font("Segoe UI", 8.25F), Location = new Point(18, 34) });
            savedValues = new Label { AutoEllipsis = true, ForeColor = Color.FromArgb(202, 210, 224), Font = new Font("Segoe UI Semibold", 8.25F), Location = new Point(18, 64), Size = new Size(264, 24) };
            user.Controls.Add(savedValues);
            var save = ActionButton("Save current", 126);
            save.Location = new Point(307, 57);
            save.Click += (s, e) => SaveCurrentDefaults();
            user.Controls.Add(save);
            Controls.Add(user);

            var factory = Section(card, 24, 350, 452, 84);
            factory.Controls.Add(SectionTitle("FACTORY DEFAULT", Color.FromArgb(227, 156, 75)));
            factory.Controls.Add(new Label { Text = "Restore manufacturer luminance and contrast.", AutoSize = true, ForeColor = muted, Font = new Font("Segoe UI", 8.25F), Location = new Point(18, 36) });
            var restore = ActionButton("Restore factory", 126);
            restore.Location = new Point(307, 30);
            restore.Click += async (s, e) =>
            {
                restore.Enabled = false;
                feedback.Working("Restoring factory defaults...");
                foreach (var monitor in cards) await monitor.ResetFactoryAsync();
                feedback.Success("Factory defaults restored");
                restore.Enabled = true;
                RefreshSavedValues();
            };
            factory.Controls.Add(restore);
            Controls.Add(factory);

            var divider = new Panel { BackColor = Color.FromArgb(39, 45, 57), Location = new Point(24, 445), Size = new Size(452, 1) };
            Controls.Add(divider);
            feedback = new AnimatedStatus { BackColor = bg, Location = new Point(25, 448), Size = new Size(450, 21) };
            feedback.Ready("Changes save automatically");
            Controls.Add(feedback);
            RefreshSavedValues();
        }

        protected override CreateParams CreateParams { get { var cp = base.CreateParams; cp.ClassStyle |= 0x20000; return cp; } }

        private static Panel Section(Color color, int x, int y, int width, int height) { return new Panel { BackColor = color, Location = new Point(x, y), Size = new Size(width, height) }; }
        private static Label SectionTitle(string text, Color accent) { return new Label { Text = text, AutoSize = true, ForeColor = accent, Font = new Font("Segoe UI Semibold", 7.5F), Location = new Point(18, 13) }; }
        private static ModernButton ActionButton(string text, int width)
        {
            var button = new ModernButton { Text = text, Width = width, Height = 30, BackColor = Color.FromArgb(39, 45, 58), ForeColor = Color.White, Cursor = Cursors.Hand, Font = new Font("Segoe UI Semibold", 8.25F) };
            return button;
        }

        private void SelectStartupMode(bool factory)
        {
            AppSettings.StartupUsesFactory = factory;
            userMode.Selected = !factory;
            factoryMode.Selected = factory;
            feedback.Success(factory ? "Startup will use factory defaults" : "Startup will use your saved defaults");
        }

        private void SaveCurrentDefaults()
        {
            foreach (var card in cards) AppSettings.SetUserDefault(card.Display.Id, card.CurrentBrightness);
            if (cards.Count == 0) feedback.Error("No connected monitors to save"); else feedback.Success("My default brightness values saved");
            RefreshSavedValues();
        }

        private void RefreshSavedValues()
        {
            var parts = new List<string>();
            foreach (var card in cards)
            {
                int value;
                if (!AppSettings.TryGetUserDefault(card.Display.Id, out value)) value = card.CurrentBrightness;
                parts.Add(card.Display.Brand + " " + card.Display.Model + "  " + value + "%");
            }
            savedValues.Text = parts.Count == 0 ? "No monitors connected" : String.Join("   ·   ", parts.ToArray());
        }
    }

    internal sealed class MonitorCard : Panel
    {
        private readonly PhysicalDisplay display;
        private readonly SmoothSlider slider;
        private readonly ValueStepper number;
        private readonly Label valueLabel;
        private readonly AnimatedStatus state;
        private readonly ModernButton readButton;
        private readonly ModernButton resetButton;
        private bool updating;
        private bool reading;
        private bool disposed;
        private bool initialized;
        private int pendingValue = -1;
        private int writerActive;

        public PhysicalDisplay Display { get { return display; } }
        public int CurrentBrightness { get { return slider.Value; } }

        public MonitorCard(PhysicalDisplay display, Color back, Color muted, Color accent, StartupAction startupAction)
        {
            this.display = display;
            Dock = DockStyle.Fill;
            Size = new Size(320, 230);
            BackColor = back;
            Padding = new Padding(18);

            var monitorNo = new Label { Text = display.Brand.ToUpperInvariant(), AutoSize = true, ForeColor = accent, Font = new Font("Segoe UI Semibold", 7.75F), Location = new Point(18, 14) };
            var name = new Label { Text = display.Model, AutoEllipsis = true, ForeColor = Color.White, Font = new Font("Segoe UI Semibold", 13.5F), Location = new Point(16, 34), Size = new Size(290, 28), Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right };
            var connection = new Label { Text = display.DeviceName, AutoEllipsis = true, ForeColor = muted, Font = new Font("Segoe UI", 8F), Location = new Point(18, 61), Size = new Size(280, 20), Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right };
            var brightnessText = new Label { Text = "Brightness", AutoSize = true, ForeColor = muted, Font = new Font("Segoe UI", 8.75F), Location = new Point(18, 91) };
            valueLabel = new Label { Text = "--%", AutoSize = false, TextAlign = ContentAlignment.MiddleRight, ForeColor = Color.White, Font = new Font("Segoe UI Semibold", 15F), Location = new Point(240, 81), Size = new Size(62, 34), Anchor = AnchorStyles.Top | AnchorStyles.Right };

            slider = new SmoothSlider { Value = 50, Location = new Point(13, 119), Size = new Size(294, 28), Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right, Enabled = false, AccentColor = accent, BackColor = back };
            number = new ValueStepper { Value = 50, Location = new Point(18, 156), Size = new Size(76, 29), Enabled = false };
            var percent = new Label { Text = "%", AutoSize = true, ForeColor = muted, Location = new Point(98, 160) };
            resetButton = new ModernButton { Text = "My default", Width = 99, Height = 29, Location = new Point(119, 154), Anchor = AnchorStyles.Top | AnchorStyles.Right, BackColor = Color.FromArgb(39, 45, 58), ForeColor = Color.White, Cursor = Cursors.Hand, Font = new Font("Segoe UI Semibold", 8F) };
            readButton = new ModernButton { Text = "Sync", Width = 76, Height = 29, Location = new Point(226, 154), Anchor = AnchorStyles.Top | AnchorStyles.Right, BackColor = Color.FromArgb(39, 45, 58), ForeColor = Color.White, Cursor = Cursors.Hand, Font = new Font("Segoe UI Semibold", 8.25F) };
            state = new AnimatedStatus { BackColor = back, Location = new Point(18, 191), Size = new Size(284, 27), Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right };
            state.Working("Connecting to monitor...");

            Controls.AddRange(new Control[] { monitorNo, name, connection, brightnessText, valueLabel, slider, number, percent, resetButton, readButton, state });

            slider.ValueChanged += (s, e) => QueueValue(slider.Value, true);
            number.ValueChanged += (s, e) => QueueValue((int)number.Value, false);
            readButton.Click += async (s, e) => await ReadAsync(true);
            resetButton.Click += async (s, e) => await ApplyUserDefaultAsync();
            var tips = new ToolTip();
            tips.SetToolTip(resetButton, "Restore your saved brightness for this monitor");
            tips.SetToolTip(readButton, "Sync the app with brightness changed using the monitor buttons");
            HandleCreated += async (s, e) =>
            {
                if (initialized) return;
                initialized = true;
                await ReadAsync();
                if (startupAction == StartupAction.UserDefault) await ApplyUserDefaultAsync();
                else if (startupAction == StartupAction.FactoryDefault) await ResetFactoryAsync();
            };
            Disposed += (s, e) => { disposed = true; Interlocked.Exchange(ref pendingValue, -1); };
        }

        private void QueueValue(int value, bool fromSlider)
        {
            if (updating || disposed) return;
            updating = true;
            if (fromSlider) number.Value = value; else slider.Value = value;
            valueLabel.Text = value + "%";
            updating = false;
            state.Working("Adjusting brightness · " + value + "%");
            Interlocked.Exchange(ref pendingValue, value);
            if (Interlocked.CompareExchange(ref writerActive, 1, 0) == 0) ProcessWritesAsync();
        }

        private async Task ReadAsync(bool userInitiated = false)
        {
            if (reading || disposed) return;
            reading = true;
            readButton.Enabled = false;
            resetButton.Enabled = false;
            state.Working(userInitiated ? "Syncing from monitor..." : "Reading monitor...");
            BrightnessReading result = await Task.Run(() => display.ReadBrightness());
            if (disposed || IsDisposed) return;
            if (result.Success)
            {
                int percent = result.Maximum == 0 ? 0 : (int)Math.Round(result.Current * 100.0 / result.Maximum);
                percent = Math.Max(0, Math.Min(100, percent));
                updating = true;
                slider.Value = percent;
                number.Value = percent;
                valueLabel.Text = percent + "%";
                updating = false;
                slider.Enabled = true;
                number.Enabled = true;
                state.Ready("Ready · hardware control");
                int saved;
                if (!AppSettings.TryGetUserDefault(display.Id, out saved)) AppSettings.SetUserDefault(display.Id, percent);
            }
            else
            {
                slider.Enabled = false;
                number.Enabled = false;
                valueLabel.Text = "N/A";
                state.Error("Brightness unavailable · enable DDC/CI");
            }
            reading = false;
            readButton.Enabled = true;
            resetButton.Enabled = true;
        }

        private async Task ApplyUserDefaultAsync()
        {
            if (reading || disposed) return;
            int target;
            if (!AppSettings.TryGetUserDefault(display.Id, out target))
            {
                target = slider.Value;
                AppSettings.SetUserDefault(display.Id, target);
            }
            updating = true;
            slider.Value = target;
            number.Value = target;
            valueLabel.Text = target + "%";
            updating = false;
            state.Working("Restoring my default...");
            bool ok = await Task.Run(() => display.WriteBrightness(target));
            if (disposed || IsDisposed) return;
            if (ok) state.Ready("Ready · hardware control"); else state.Error("Could not restore my default · check DDC/CI");
        }

        public async Task ResetFactoryAsync()
        {
            if (reading || disposed) return;
            reading = true;
            slider.Enabled = number.Enabled = readButton.Enabled = resetButton.Enabled = false;
            state.Working("Restoring factory defaults...");
            bool ok = await Task.Run(() => display.ResetBrightnessDefaults());
            if (disposed || IsDisposed) return;
            if (!ok)
            {
                state.Error("Factory reset unavailable · check DDC/CI");
                reading = false;
                readButton.Enabled = resetButton.Enabled = true;
                slider.Enabled = number.Enabled = true;
                return;
            }
            state.Working("Factory defaults restored · syncing...");
            await Task.Delay(350);
            reading = false;
            await ReadAsync();
            state.Ready("Ready · hardware control");
        }

        private async void ProcessWritesAsync()
        {
            try
            {
                while (!disposed)
                {
                    int value = Interlocked.Exchange(ref pendingValue, -1);
                    if (value < 0) break;
                    bool ok = await Task.Run(() => display.WriteBrightness(value));
                    if (disposed || IsDisposed) return;
                    if (!ok) state.Error("DDC/CI write failed · try Refresh");
                    else if (Interlocked.CompareExchange(ref pendingValue, -1, -1) < 0) state.Ready("Ready · hardware control");
                    await Task.Delay(28);
                }
            }
            finally
            {
                Interlocked.Exchange(ref writerActive, 0);
                if (!disposed && Interlocked.CompareExchange(ref pendingValue, -1, -1) >= 0 && Interlocked.CompareExchange(ref writerActive, 1, 0) == 0)
                    ProcessWritesAsync();
            }
        }
    }

    internal sealed class SmoothSlider : Control
    {
        private int value;
        private bool dragging;
        public event EventHandler ValueChanged;
        public Color AccentColor { get; set; }
        public int Value
        {
            get { return value; }
            set
            {
                int next = Math.Max(0, Math.Min(100, value));
                if (this.value == next) return;
                this.value = next;
                Invalidate();
                if (ValueChanged != null) ValueChanged(this, EventArgs.Empty);
            }
        }

        public SmoothSlider()
        {
            DoubleBuffered = true;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
            AccentColor = Color.FromArgb(92, 124, 250);
            Cursor = Cursors.Hand;
            TabStop = false;
            AccessibleRole = AccessibleRole.Slider;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            int left = 9, right = Width - 9, y = Height / 2;
            int thumbX = left + (int)Math.Round((right - left) * value / 100.0);
            using (var track = new Pen(Color.FromArgb(67, 75, 92), 5F))
            using (var active = new Pen(Enabled ? AccentColor : Color.FromArgb(70, 78, 94), 5F))
            using (var thumb = new SolidBrush(Enabled ? Color.White : Color.FromArgb(125, 132, 145)))
            {
                track.StartCap = track.EndCap = System.Drawing.Drawing2D.LineCap.Round;
                active.StartCap = active.EndCap = System.Drawing.Drawing2D.LineCap.Round;
                e.Graphics.DrawLine(track, left, y, right, y);
                e.Graphics.DrawLine(active, left, y, thumbX, y);
                e.Graphics.FillEllipse(thumb, thumbX - 7, y - 7, 14, 14);
            }
        }

        protected override void OnMouseDown(MouseEventArgs e) { base.OnMouseDown(e); if (Enabled && e.Button == MouseButtons.Left) { dragging = true; Capture = true; SetFromX(e.X); } }
        protected override void OnMouseMove(MouseEventArgs e) { base.OnMouseMove(e); if (dragging) SetFromX(e.X); }
        protected override void OnMouseUp(MouseEventArgs e) { base.OnMouseUp(e); if (e.Button == MouseButtons.Left) { dragging = false; Capture = false; SetFromX(e.X); } }
        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Left || e.KeyCode == Keys.Down) { Value--; e.Handled = true; }
            else if (e.KeyCode == Keys.Right || e.KeyCode == Keys.Up) { Value++; e.Handled = true; }
            else if (e.KeyCode == Keys.PageDown) { Value -= 10; e.Handled = true; }
            else if (e.KeyCode == Keys.PageUp) { Value += 10; e.Handled = true; }
        }
        private void SetFromX(int x) { int usable = Math.Max(1, Width - 18); Value = (int)Math.Round(Math.Max(0, Math.Min(usable, x - 9)) * 100.0 / usable); }
    }

    internal sealed class EmptyCard : Panel
    {
        public EmptyCard(int index, Color back, Color muted)
        {
            Dock = DockStyle.Fill;
            BackColor = back;
            var number = new Label { Text = "MONITOR " + index, AutoSize = true, ForeColor = Color.FromArgb(92, 124, 250), Font = new Font("Segoe UI Semibold", 7.75F), Location = new Point(18, 14) };
            var title = new Label { Text = "Not detected", AutoSize = true, ForeColor = Color.White, Font = new Font("Segoe UI Semibold", 13.5F), Location = new Point(16, 34) };
            var text = new Label { Text = "Enable DDC/CI in the display menu, check the cable, then press Refresh.", ForeColor = muted, Font = new Font("Segoe UI", 8.5F), Location = new Point(18, 77), Size = new Size(270, 62), Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right };
            Controls.AddRange(new Control[] { number, title, text });
        }
    }

    internal struct BrightnessReading
    {
        public bool Success;
        public uint Current;
        public uint Maximum;
    }

    internal sealed class PhysicalDisplay : IDisposable
    {
        public IntPtr Handle { get; private set; }
        public string Description { get; private set; }
        public string DeviceName { get; private set; }
        public string Id { get; private set; }
        public string Brand { get; private set; }
        public string Model { get; private set; }
        private readonly object sync = new object();
        private uint minimum;
        private uint maximum = 100;
        private bool useHighLevelBrightness;

        public PhysicalDisplay(IntPtr handle, string description, string deviceName, string id, string brand, string model)
        {
            Handle = handle;
            Description = description;
            DeviceName = deviceName;
            Id = String.IsNullOrWhiteSpace(id) ? deviceName : id;
            Brand = String.IsNullOrWhiteSpace(brand) ? "DISPLAY" : brand;
            Model = String.IsNullOrWhiteSpace(model) ? "External Display" : model;
        }

        public BrightnessReading ReadBrightness()
        {
            lock (sync)
            {
                for (int attempt = 0; attempt < 3; attempt++)
                {
                    NativeMethods.MC_VCP_CODE_TYPE type;
                    uint current, max;
                    if (Handle != IntPtr.Zero && NativeMethods.GetVCPFeatureAndVCPFeatureReply(Handle, 0x10, out type, out current, out max) && max > 0)
                    {
                        maximum = max;
                        minimum = 0;
                        useHighLevelBrightness = false;
                        return new BrightnessReading { Success = true, Current = current, Maximum = max };
                    }
                    Thread.Sleep(45);
                }
                uint minValue, currentValue, maxValue;
                if (Handle != IntPtr.Zero && NativeMethods.GetMonitorBrightness(Handle, out minValue, out currentValue, out maxValue) && maxValue > minValue)
                {
                    minimum = minValue;
                    maximum = maxValue;
                    useHighLevelBrightness = true;
                    return new BrightnessReading { Success = true, Current = currentValue - minValue, Maximum = maxValue - minValue };
                }
                return new BrightnessReading { Success = false };
            }
        }

        public bool WriteBrightness(int percent)
        {
            lock (sync)
            {
                if (Handle == IntPtr.Zero) return false;
                uint raw = useHighLevelBrightness
                    ? minimum + (uint)Math.Round(Math.Max(0, Math.Min(100, percent)) * (maximum - minimum) / 100.0)
                    : (uint)Math.Round(Math.Max(0, Math.Min(100, percent)) * maximum / 100.0);
                if (useHighLevelBrightness && NativeMethods.SetMonitorBrightness(Handle, raw)) return true;
                for (int attempt = 0; attempt < 3; attempt++)
                {
                    if (NativeMethods.SetVCPFeature(Handle, 0x10, raw)) return true;
                    Thread.Sleep(45);
                }
                return false;
            }
        }

        public bool ResetBrightnessDefaults()
        {
            lock (sync)
            {
                if (Handle == IntPtr.Zero) return false;
                for (int attempt = 0; attempt < 3; attempt++)
                {
                    if (NativeMethods.SetVCPFeature(Handle, 0x05, 1)) return true;
                    Thread.Sleep(60);
                }
                return false;
            }
        }

        public void Dispose()
        {
            lock (sync)
            {
                if (Handle != IntPtr.Zero)
                {
                    NativeMethods.DestroyPhysicalMonitor(Handle);
                    Handle = IntPtr.Zero;
                }
            }
        }
    }

    internal static class MonitorDiscovery
    {
        public static List<PhysicalDisplay> FindAll()
        {
            var result = new List<PhysicalDisplay>();
            var identityList = MonitorIdentity.Load();
            var identities = new Dictionary<string, MonitorIdentity>(StringComparer.OrdinalIgnoreCase);
            foreach (var item in identityList) if (item.Code != null) identities[item.Code] = item;
            int identityIndex = 0;
            NativeMethods.MonitorEnumProc callback = delegate(IntPtr hMonitor, IntPtr hdc, ref NativeMethods.RECT rect, IntPtr data)
            {
                var info = new NativeMethods.MONITORINFOEX();
                info.cbSize = Marshal.SizeOf(info);
                NativeMethods.GetMonitorInfo(hMonitor, ref info);

                uint count;
                if (!NativeMethods.GetNumberOfPhysicalMonitorsFromHMONITOR(hMonitor, out count) || count == 0) return true;
                var physical = new NativeMethods.PHYSICAL_MONITOR[count];
                if (!NativeMethods.GetPhysicalMonitorsFromHMONITOR(hMonitor, count, physical)) return true;
                string hardwareCode = null;
                var device = new NativeMethods.DISPLAY_DEVICE();
                device.cb = Marshal.SizeOf(device);
                if (NativeMethods.EnumDisplayDevices(info.szDevice, 0, ref device, 0)) hardwareCode = MonitorIdentity.HardwareCode(device.DeviceID);
                MonitorIdentity identity = null;
                if (hardwareCode != null) identities.TryGetValue(hardwareCode, out identity);
                if (identity == null && identityIndex < identityList.Count) identity = identityList[identityIndex];
                identityIndex++;
                foreach (var item in physical)
                    result.Add(new PhysicalDisplay(item.hPhysicalMonitor, item.szPhysicalMonitorDescription, info.szDevice,
                        identity == null ? (hardwareCode ?? info.szDevice) : identity.Code,
                        identity == null ? "DISPLAY" : identity.Brand,
                        identity == null ? item.szPhysicalMonitorDescription : identity.Model));
                return true;
            };
            if (!NativeMethods.EnumDisplayMonitors(IntPtr.Zero, IntPtr.Zero, callback, IntPtr.Zero))
                throw new Win32Exception(Marshal.GetLastWin32Error());
            return result;
        }
    }

    internal sealed class MonitorIdentity
    {
        public string Code;
        public string Brand;
        public string Model;

        public static List<MonitorIdentity> Load()
        {
            var result = new List<MonitorIdentity>();
            try
            {
                using (var searcher = new ManagementObjectSearcher("root\\wmi", "SELECT InstanceName, ManufacturerName, UserFriendlyName, Active FROM WmiMonitorID WHERE Active = TRUE"))
                using (var found = searcher.Get())
                {
                    foreach (ManagementObject item in found)
                    {
                        string code = HardwareCode(Convert.ToString(item["InstanceName"]));
                        string brand = Decode(item["ManufacturerName"] as ushort[]);
                        string model = Decode(item["UserFriendlyName"] as ushort[]);
                        brand = FriendlyBrand(brand, model);
                        if (String.IsNullOrWhiteSpace(model)) model = code ?? "Monitor";
                        if (!String.IsNullOrWhiteSpace(brand) && model.StartsWith(brand + " ", StringComparison.OrdinalIgnoreCase)) model = model.Substring(brand.Length).Trim();
                        if (code != null) result.Add(new MonitorIdentity { Code = code, Brand = brand, Model = model });
                    }
                }
            }
            catch { }
            return result;
        }

        public static string HardwareCode(string value)
        {
            if (String.IsNullOrWhiteSpace(value)) return null;
            string[] parts = value.Split('\\');
            return parts.Length > 1 ? parts[1] : null;
        }

        private static string Decode(ushort[] value)
        {
            if (value == null) return String.Empty;
            var chars = new List<char>();
            foreach (ushort c in value) { if (c == 0) break; chars.Add((char)c); }
            return new string(chars.ToArray()).Trim();
        }

        private static string FriendlyBrand(string code, string model)
        {
            if (String.Equals(code, "HKC", StringComparison.OrdinalIgnoreCase) && model.StartsWith("G2722P", StringComparison.OrdinalIgnoreCase)) return "KOORUI";
            var names = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                { "ACR", "Acer" }, { "AOC", "AOC" }, { "APP", "Apple" }, { "AUS", "ASUS" },
                { "BNQ", "BenQ" }, { "DEL", "Dell" }, { "EIZ", "EIZO" }, { "GBT", "Gigabyte" },
                { "GSM", "LG" }, { "HKC", "HKC" }, { "HWP", "HP" }, { "IVM", "iiyama" },
                { "KTC", "KTC" }, { "LEN", "Lenovo" }, { "MSI", "MSI" }, { "NEC", "NEC" },
                { "PAN", "Panasonic" }, { "PHL", "Philips" }, { "SAM", "Samsung" }, { "SHP", "Sharp" },
                { "SNY", "Sony" }, { "VSC", "ViewSonic" }
            };
            string name;
            return !String.IsNullOrWhiteSpace(code) && names.TryGetValue(code, out name) ? name : (String.IsNullOrWhiteSpace(code) ? "DISPLAY" : code.ToUpperInvariant());
        }
    }

    internal static class AppSettings
    {
        private const string Path = @"Software\Wrakeeb\BrightnessControlUniversal";
        public static bool ResetOnStartup
        {
            get
            {
                try { using (var key = Registry.CurrentUser.OpenSubKey(Path)) return Convert.ToInt32(key == null ? 0 : key.GetValue("ResetOnStartup", 0)) == 1; }
                catch { return false; }
            }
            set
            {
                try { using (var key = Registry.CurrentUser.CreateSubKey(Path)) key.SetValue("ResetOnStartup", value ? 1 : 0, RegistryValueKind.DWord); }
                catch { }
            }
        }

        public static bool StartupUsesFactory
        {
            get
            {
                try { using (var key = Registry.CurrentUser.OpenSubKey(Path)) return Convert.ToInt32(key == null ? 0 : key.GetValue("StartupMode", 0)) == 1; }
                catch { return false; }
            }
            set
            {
                try { using (var key = Registry.CurrentUser.CreateSubKey(Path)) key.SetValue("StartupMode", value ? 1 : 0, RegistryValueKind.DWord); }
                catch { }
            }
        }

        public static bool TryGetUserDefault(string monitorId, out int value)
        {
            value = 0;
            try
            {
                using (var key = Registry.CurrentUser.OpenSubKey(Path + "\\UserDefaults"))
                {
                    if (key == null || key.GetValue(monitorId) == null) return false;
                    value = Math.Max(0, Math.Min(100, Convert.ToInt32(key.GetValue(monitorId))));
                    return true;
                }
            }
            catch { return false; }
        }

        public static void SetUserDefault(string monitorId, int value)
        {
            try
            {
                using (var key = Registry.CurrentUser.CreateSubKey(Path + "\\UserDefaults"))
                    key.SetValue(monitorId, Math.Max(0, Math.Min(100, value)), RegistryValueKind.DWord);
            }
            catch { }
        }
    }

    internal static class NativeMethods
    {
        public delegate bool MonitorEnumProc(IntPtr hMonitor, IntPtr hdcMonitor, ref RECT lprcMonitor, IntPtr dwData);

        [StructLayout(LayoutKind.Sequential)]
        public struct RECT { public int Left, Top, Right, Bottom; }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
        public struct MONITORINFOEX
        {
            public int cbSize;
            public RECT rcMonitor;
            public RECT rcWork;
            public uint dwFlags;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string szDevice;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        public struct PHYSICAL_MONITOR
        {
            public IntPtr hPhysicalMonitor;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string szPhysicalMonitorDescription;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        public struct DISPLAY_DEVICE
        {
            public int cb;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string DeviceName;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string DeviceString;
            public int StateFlags;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string DeviceID;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string DeviceKey;
        }

        public enum MC_VCP_CODE_TYPE { Momentary, SetParameter }

        [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
        [DllImport("user32.dll")] public static extern bool SetProcessDpiAwarenessContext(IntPtr value);
        [DllImport("user32.dll")] public static extern bool ReleaseCapture();
        [DllImport("user32.dll")] public static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);
        [DllImport("user32.dll", SetLastError = true)] public static extern bool EnumDisplayMonitors(IntPtr hdc, IntPtr clip, MonitorEnumProc callback, IntPtr data);
        [DllImport("user32.dll", CharSet = CharSet.Auto)] public static extern bool GetMonitorInfo(IntPtr hMonitor, ref MONITORINFOEX info);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern bool EnumDisplayDevices(string device, uint number, ref DISPLAY_DEVICE displayDevice, uint flags);
        [DllImport("dxva2.dll", SetLastError = true)] public static extern bool GetNumberOfPhysicalMonitorsFromHMONITOR(IntPtr hMonitor, out uint count);
        [DllImport("dxva2.dll", SetLastError = true)] public static extern bool GetPhysicalMonitorsFromHMONITOR(IntPtr hMonitor, uint count, [Out] PHYSICAL_MONITOR[] monitors);
        [DllImport("dxva2.dll", SetLastError = true)] public static extern bool DestroyPhysicalMonitor(IntPtr monitor);
        [DllImport("dxva2.dll", SetLastError = true)] public static extern bool GetVCPFeatureAndVCPFeatureReply(IntPtr monitor, byte code, out MC_VCP_CODE_TYPE type, out uint current, out uint maximum);
        [DllImport("dxva2.dll", SetLastError = true)] public static extern bool SetVCPFeature(IntPtr monitor, byte code, uint value);
        [DllImport("dxva2.dll", SetLastError = true)] public static extern bool GetMonitorBrightness(IntPtr monitor, out uint minimum, out uint current, out uint maximum);
        [DllImport("dxva2.dll", SetLastError = true)] public static extern bool SetMonitorBrightness(IntPtr monitor, uint brightness);
    }
}
