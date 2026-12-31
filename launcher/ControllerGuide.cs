using System;
using System.Diagnostics;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

// This legend translates the prompts baked into the game's artwork. It mirrors
// the SDL mappings in private-game-source/runtime/pc_backend.cpp. No ROM edits,
// injected DLLs or game-window hooks are needed.
internal sealed class ControllerGuide : Form
{
    internal enum LayoutKind { Xbox, PS5, Keyboard }

    internal static LayoutKind LayoutFor(string style)
    {
        if (String.Equals(style, "Xbox", StringComparison.OrdinalIgnoreCase)) return LayoutKind.Xbox;
        if (String.Equals(style, "PS5", StringComparison.OrdinalIgnoreCase)) return LayoutKind.PS5;
        return LayoutKind.Keyboard;
    }

    internal static readonly string[] Original = { "A", "B", "Z", "Start", "L", "R", "C buttons", "C up" };
    internal static readonly string[][] Labels = {
        new[] { "A", "B / X", "LT", "Menu", "LB", "RB / RT", "Right stick", "Y" },
        new[] { "Cross", "Circle / Square", "L2", "Options", "L1", "R1 / R2", "Right stick", "Triangle" },
        new[] { "J", "K", "Space", "Enter", "Q", "E", "U I P O", "I" }
    };
    private static readonly string[] LayoutNames = { "Xbox", "PS5", "Keys" };
    // Relative widths accommodate the PlayStation button names.
    private static readonly int[] Columns = { 67, 140, 65, 87, 55, 94, 113, 93 };
    private const int TableStart = 90, RowWidth = 814, RowHeight = 54;
    private static readonly Color Navy = Color.FromArgb(11, 18, 34);
    private static readonly Color Gold = Color.FromArgb(255, 198, 83);
    private static readonly Color Muted = Color.FromArgb(168, 184, 209);
    private static readonly Color Sky = Color.FromArgb(112, 216, 255);
    private static readonly Color White = Color.FromArgb(244, 247, 255);
    private readonly Timer timer = new Timer();
    private readonly Process game;
    private readonly StringBuilder caption = new StringBuilder(128);
    private LayoutKind layout;
    private bool enabled, heldF6, heldF7;

    [StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
    private struct NativeRect { public int Left, Top, Right, Bottom; }
    [DllImport("user32.dll")] private static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr window, out uint id);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern int GetWindowText(IntPtr window, StringBuilder buffer, int count);
    [DllImport("user32.dll")] private static extern bool GetClientRect(IntPtr window, out NativeRect rect);
    [DllImport("user32.dll")] private static extern bool ClientToScreen(IntPtr window, ref Point point);
    [DllImport("user32.dll")] private static extern short GetAsyncKeyState(int key);
    [DllImport("user32.dll")] private static extern bool IsIconic(IntPtr window);

    internal static void Attach(Process game, string style)
    {
        // The enabled Forms timer keeps this instance alive until Dispose.
        ControllerGuide guide = new ControllerGuide(game, style);
        guide.timer.Start();
    }

    private ControllerGuide(Process game, string style)
    {
        this.game = game;
        layout = LayoutFor(style);
        enabled = false; // Always wait for an explicit F6 or F7.
        AutoScaleMode = AutoScaleMode.None;
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.Manual;
        TopMost = true;
        DoubleBuffered = true;
        BackColor = Navy;
        Opacity = 0.94;
        timer.Interval = 32;
        timer.Tick += Tick;
    }

    protected override bool ShowWithoutActivation { get { return true; } }
    protected override CreateParams CreateParams
    {
        get
        {
            CreateParams cp = base.CreateParams;
            // WS_EX_NOACTIVATE | LAYERED | TOOLWINDOW | TRANSPARENT
            cp.ExStyle |= 0x080800A0;
            return cp;
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) timer.Dispose();
        base.Dispose(disposing);
    }

    internal static Rectangle Fit(int x, int y, int width, int height)
    {
        if (width < 540 || height < 240) return Rectangle.Empty;
        double scale = Math.Min(2.0, Math.Min((width - 16) / (double)RowWidth, Math.Max(0.65, height / 760.0)));
        int w = (int)Math.Round(RowWidth * scale);
        return new Rectangle(x + (width - w) / 2, y + (int)(8 * scale), w, (int)Math.Round(RowHeight * scale));
    }

    private void Tick(object sender, EventArgs e)
    {
        try
        {
            if (game.HasExited) { Dispose(); return; }
            IntPtr window = GetForegroundWindow();
            uint id;
            GetWindowThreadProcessId(window, out id);
            if (id != game.Id || IsIconic(window) ||
                GetWindowText(window, caption, caption.Capacity) == 0 ||
                !caption.ToString().StartsWith("Duck Dodgers Recompiled", StringComparison.OrdinalIgnoreCase))
            {
                if (Visible) Hide();
                return;
            }
            // Only check the two guide shortcuts while the game has focus.
            bool f6 = GetAsyncKeyState((int)Keys.F6) < 0;
            bool f7 = GetAsyncKeyState((int)Keys.F7) < 0;
            if (f6 && !heldF6) enabled = !enabled;
            if (f7 && !heldF7)
            {
                layout = (LayoutKind)(((int)layout + 1) % Labels.Length);
                enabled = true;
                Invalidate();
            }
            heldF6 = f6;
            heldF7 = f7;
            Point origin = Point.Empty;
            NativeRect client;
            if (!enabled || !GetClientRect(window, out client) || !ClientToScreen(window, ref origin))
            {
                if (Visible) Hide();
                return;
            }
            Rectangle desired = Fit(origin.X, origin.Y, client.Right - client.Left, client.Bottom - client.Top);
            if (desired.IsEmpty) { if (Visible) Hide(); return; }
            if (Bounds != desired) { Bounds = desired; Invalidate(); }
            if (!Visible) Show();
        }
        catch (InvalidOperationException) { Dispose(); } // Launcher released its Process on exit.
        catch (System.ComponentModel.Win32Exception) { Dispose(); }
    }

    private static void Label(Graphics g, string text, Font font, Color color, int x, int y, int w, int h, double scale)
    {
        Rectangle rect = new Rectangle((int)(x * scale), (int)(y * scale), (int)(w * scale), (int)(h * scale));
        TextRenderer.DrawText(g, text, font, rect, color, TextFormatFlags.HorizontalCenter |
            TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        PaintGuide(e.Graphics, ClientSize, layout);
    }

    internal static void PaintGuide(Graphics g, Size size, LayoutKind layout)
    {
        double scale = size.Width / (double)RowWidth;
        g.Clear(Navy);
        using (Font hint = new Font("Segoe UI", (float)(13 * scale), FontStyle.Regular, GraphicsUnit.Pixel))
        using (Font value = new Font("Segoe UI", (float)(15 * scale), FontStyle.Bold, GraphicsUnit.Pixel))
        using (Pen divider = new Pen(Color.FromArgb(46, 62, 88)))
        {
            Label(g, "N64", hint, Gold, 0, 3, TableStart, 21, scale);
            Label(g, LayoutNames[(int)layout], value, Sky, 0, 23, TableStart, 26, scale);
            int x = TableStart;
            for (int i = 0; i < Original.Length; ++i)
            {
                g.DrawLine(divider, (int)(x * scale), 6, (int)(x * scale), size.Height - 7);
                string top = Original[i];
                if (i == 6 && layout == LayoutKind.Keyboard) top = "C  \u2190 \u2191 \u2193 \u2192";
                Label(g, top, hint, Muted, x, 3, Columns[i], 21, scale);
                Label(g, Labels[(int)layout][i], value, White, x, 23, Columns[i], 26, scale);
                x += Columns[i];
            }
        }
        using (SolidBrush accent = new SolidBrush(Gold)) g.FillRectangle(accent, 0, 0, 3, size.Height);
    }
}
