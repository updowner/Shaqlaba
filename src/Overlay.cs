using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace KeyboardMess
{
    // A click-through tool window. Showing a preview must not move the editor's focus.
    internal sealed class Overlay : Form
    {
        private readonly Timer hide = new Timer();
        private readonly Font title = new Font("Segoe UI", 10, FontStyle.Bold);
        private readonly Font body = new Font("Segoe UI", 12);
        private readonly Font small = new Font("Segoe UI", 9);
        private string heading, value, hint;
        private Color accent;
        private bool badge;
        private IntPtr target;
        internal bool Previewing { get; private set; }

        internal Overlay()
        {
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            TopMost = true;
            DoubleBuffered = true;
            BackColor = Color.FromArgb(21, 31, 52);
            Opacity = .97;
            hide.Tick += delegate { Dismiss(); };
        }

        protected override bool ShowWithoutActivation { get { return true; } }
        protected override CreateParams CreateParams
        {
            get
            {
                var cp = base.CreateParams;
                cp.ExStyle |= 0x08000000 | 0x80 | 0x20;
                return cp;
            }
        }

        internal void Dismiss()
        {
            hide.Stop();
            Hide();
            heading = value = hint = null;
            Previewing = false;
        }

        internal void CheckTarget()
        {
            if (Visible && Native.GetForegroundWindow() != target) Dismiss();
        }

        internal void Language(bool ar)
        {
            if (Previewing) return;
            badge = true;
            accent = ar ? Color.FromArgb(102, 244, 198) : Color.FromArgb(136, 197, 255);
            value = ar ? "ع" : "EN";
            Place(Native.CaretPoint(), new Size(52, 34), 950);
        }

        internal void Card(Point point, string label, string text, string foot, bool preview)
        {
            badge = false;
            Previewing = preview;
            accent = Color.FromArgb(102, 244, 198);
            heading = label;
            value = text.Length > 350 ? text.Substring(0, 349) + "…" : text;
            hint = foot;
            int width = Math.Min(420, Screen.FromPoint(point).WorkingArea.Width - 32);
            int h = TextRenderer.MeasureText(value, body, new Size(width - 40, 999),
                TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix).Height;
            Place(point, new Size(width, 86 + Math.Min(140, Math.Max(30, h))), preview ? 0 : 3800);
        }

        private void Place(Point point, Size size, int duration)
        {
            hide.Stop();
            target = Native.GetForegroundWindow();
            Rectangle area = Screen.FromPoint(point).WorkingArea;
            int x = Math.Max(area.Left + 6, Math.Min(area.Right - size.Width - 6, point.X + 9));
            int y = point.Y + 16;
            if (y + size.Height > area.Bottom - 8) y = Math.Max(area.Top + 5, point.Y - size.Height - 30);
            Bounds = new Rectangle(x, y, size.Width, size.Height);
            using (var path = new GraphicsPath())
            {
                const int d = 22;
                path.AddArc(0, 0, d, d, 180, 90);
                path.AddArc(Width - d, 0, d, d, 270, 90);
                path.AddArc(Width - d, Height - d, d, d, 0, 90);
                path.AddArc(0, Height - d, d, d, 90, 90);
                path.CloseFigure();
                Region = new Region(path);
            }
            if (!Visible) Show();
            Invalidate();
            if (duration > 0) { hide.Interval = duration; hide.Start(); }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var g = e.Graphics;
            if (badge)
            {
                TextRenderer.DrawText(g, value, title, ClientRectangle, accent,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                return;
            }
            var rtl = TextFormatFlags.Right | TextFormatFlags.RightToLeft | TextFormatFlags.NoPrefix;
            TextRenderer.DrawText(g, heading, title, new Rectangle(15, 10, Width - 30, 25), accent, rtl);
            TextRenderer.DrawText(g, value, body, new Rectangle(15, 38, Width - 30, Height - 77), Color.White,
                rtl | TextFormatFlags.WordBreak | TextFormatFlags.EndEllipsis);
            using (var line = new Pen(Color.FromArgb(59, 75, 98)))
                g.DrawLine(line, 16, Height - 35, Width - 16, Height - 35);
            TextRenderer.DrawText(g, hint, small, new Rectangle(15, Height - 28, Width - 30, 22),
                Color.FromArgb(202, 213, 232), rtl);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) { hide.Dispose(); title.Dispose(); body.Dispose(); small.Dispose(); }
            base.Dispose(disposing);
        }
    }
}
