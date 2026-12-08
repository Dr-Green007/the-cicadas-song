using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.ComponentModel;

namespace thecicadassong
{
    internal static class UiPaint
    {
        public static readonly Color Gold = Color.FromArgb(255, 214, 120);
        public static readonly Color Pale = Color.FromArgb(255, 228, 228);
        public static readonly Color Red = Color.FromArgb(225, 20, 20);

        public static void Setup(Graphics g)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.AntiAlias;
        }

        public static GraphicsPath RoundRect(Rectangle r, int d)
        {
            d = Math.Max(2, Math.Min(d, Math.Min(r.Width, r.Height)));
            var p = new GraphicsPath();
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        public static PointF[] DiamondPoints(float cx, float cy, float r) => new[]
        {
            new PointF(cx - r, cy), new PointF(cx, cy - r),
            new PointF(cx + r, cy), new PointF(cx, cy + r)
        };

        public static void Diamond(Graphics g, Brush b, float cx, float cy, float r) =>
            g.FillPolygon(b, DiamondPoints(cx, cy, r));
    }

    public sealed class GameSlider : Control
    {
        private int _value;
        private bool _drag, _hover;

        public event EventHandler? ValueChanged;

        public GameSlider()
        {
            SetStyle(ControlStyles.SupportsTransparentBackColor |
                     ControlStyles.UserPaint |
                     ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw |
                     ControlStyles.Selectable, true);
            BackColor = Color.Transparent;
            Cursor = Cursors.Hand;
            TabStop = true;
        }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public int Value
        {
            get => _value;
            set
            {
                value = Math.Clamp(value, 0, 100);
                if (value == _value) return;
                _value = value;
                Invalidate();
                ValueChanged?.Invoke(this, EventArgs.Empty);
            }
        }

        private float K => DeviceDpi / 96f;
        private float Pad => 12f * K;

        private float ValueToX() => Pad + (Width - 2 * Pad) * _value / 100f;

        private void SetFromX(int x)
        {
            float t = (x - Pad) / Math.Max(1f, Width - 2 * Pad);
            Value = (int)Math.Round(Math.Clamp(t, 0f, 1f) * 100f);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                Focus();
                _drag = true;
                Capture = true;
                SetFromX(e.X);
            }
            base.OnMouseDown(e);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (_drag) SetFromX(e.X);
            base.OnMouseMove(e);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            _drag = false;
            Capture = false;
            Invalidate();
            base.OnMouseUp(e);
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            Value += e.Delta > 0 ? 5 : -5;
            base.OnMouseWheel(e);
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
        protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }

        protected override bool IsInputKey(Keys keyData) =>
            keyData is Keys.Left or Keys.Right or Keys.Up or Keys.Down or Keys.Home or Keys.End
            || base.IsInputKey(keyData);

        protected override void OnKeyDown(KeyEventArgs e)
        {
            switch (e.KeyCode)
            {
                case Keys.Left:
                case Keys.Down: Value -= 5; e.Handled = true; break;
                case Keys.Right:
                case Keys.Up: Value += 5; e.Handled = true; break;
                case Keys.Home: Value = 0; e.Handled = true; break;
                case Keys.End: Value = 100; e.Handled = true; break;
            }
            base.OnKeyDown(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            UiPaint.Setup(g);

            float k = K, cy = Height / 2f;
            float x0 = Pad, x1 = Width - Pad, xv = ValueToX();

            // деления через каждые 10%
            using (var tick = new Pen(Color.FromArgb(70, UiPaint.Pale), 1f))
                for (int i = 0; i <= 10; i++)
                {
                    float x = x0 + (x1 - x0) * i / 10f;
                    g.DrawLine(tick, x, cy + 8 * k, x, cy + 13 * k);
                }

            // дорожка
            using (var track = new Pen(Color.FromArgb(110, UiPaint.Pale), 2f * k)
            { StartCap = LineCap.Round, EndCap = LineCap.Round })
                g.DrawLine(track, x0, cy, x1, cy);

            // заполненная часть
            if (xv > x0 + 0.5f)
                using (var fill = new Pen(UiPaint.Gold, 3f * k) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                    g.DrawLine(fill, x0, cy, xv, cy);

            // ромб-бегунок
            float r = (_drag ? 11f : _hover ? 10f : 9f) * k;
            if (_hover || _drag || Focused)
                using (var glow = new SolidBrush(Color.FromArgb(70, UiPaint.Gold)))
                    UiPaint.Diamond(g, glow, xv, cy, r + 5 * k);
            using (var body = new SolidBrush(UiPaint.Gold))
                UiPaint.Diamond(g, body, xv, cy, r);
            using (var edge = new Pen(Color.FromArgb(200, 60, 20, 30), 1.5f))
                g.DrawPolygon(edge, UiPaint.DiamondPoints(xv, cy, r));
        }
    }

    // Переключатель с подписью: квадратик с золотым ромбиком внутри
    public sealed class GameToggle : Control
    {
        private bool _checked, _hover;

        public event EventHandler? CheckedChanged;

        public GameToggle()
        {
            SetStyle(ControlStyles.SupportsTransparentBackColor |
                     ControlStyles.UserPaint |
                     ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw |
                     ControlStyles.Selectable, true);
            BackColor = Color.Transparent;
            Cursor = Cursors.Hand;
            TabStop = true;
        }

        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public bool Checked
        {
            get => _checked;
            set
            {
                if (_checked == value) return;
                _checked = value;
                Invalidate();
                CheckedChanged?.Invoke(this, EventArgs.Empty);
            }
        }

        protected override void OnClick(EventArgs e) { Checked = !Checked; base.OnClick(e); }
        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
        protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Space) { Checked = !Checked; e.Handled = true; }
            base.OnKeyDown(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            UiPaint.Setup(g);

            float k = DeviceDpi / 96f;
            int box = (int)(20 * k);
            var boxRect = new Rectangle(1, (Height - box) / 2, box, box);
            bool lit = _hover || Focused;

            using (var path = UiPaint.RoundRect(boxRect, (int)(6 * k)))
            using (var fill = new SolidBrush(Color.FromArgb(_checked ? 215 : 150, _checked ? 85 : 25, _checked ? 30 : 10, _checked ? 50 : 22)))
            using (var pen = new Pen(_checked || lit ? UiPaint.Gold : Color.FromArgb(150, UiPaint.Pale), 1.5f))
            {
                g.FillPath(fill, path);
                g.DrawPath(pen, path);
            }

            if (_checked)
                using (var gem = new SolidBrush(UiPaint.Gold))
                    UiPaint.Diamond(g, gem, boxRect.X + box / 2f, boxRect.Y + box / 2f, 6f * k);

            float tx = boxRect.Right + 12 * k;
            using var fmt = new StringFormat { LineAlignment = StringAlignment.Center };
            using var shadow = new SolidBrush(Color.FromArgb(170, 0, 0, 0));
            using var txt = new SolidBrush(_checked || lit ? UiPaint.Gold : Color.White);
            g.DrawString(Text, Font, shadow, new RectangleF(tx + 2 * k, 2 * k, Width - tx, Height), fmt);
            g.DrawString(Text, Font, txt, new RectangleF(tx, 0, Width - tx, Height), fmt);
        }
    }

    // Кнопка-вариант (размер окна, режим окна): выбранный подсвечен золотом
    public sealed class OptionChip : Control
    {
        private bool _hover, _selected;

        public OptionChip()
        {
            SetStyle(ControlStyles.SupportsTransparentBackColor |
                     ControlStyles.UserPaint |
                     ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw, true);
            BackColor = Color.Transparent;
            Cursor = Cursors.Hand;
            TabStop = false;
        }

        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public bool Selected
        {
            get => _selected;
            set
            {
                if (_selected == value) return;
                _selected = value;
                Invalidate();
            }
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnEnabledChanged(EventArgs e)
        {
            Cursor = Enabled ? Cursors.Hand : Cursors.Default;
            _hover = false;
            Invalidate();
            base.OnEnabledChanged(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            if (Width < 6 || Height < 6) return;
            var g = e.Graphics;
            UiPaint.Setup(g);

            float k = DeviceDpi / 96f;
            bool on = Enabled;
            bool lit = on && _hover;

            Color fillColor =
                !on ? Color.FromArgb(90, 25, 10, 22) :
                _selected ? Color.FromArgb(215, 85, 30, 50) :
                lit ? Color.FromArgb(190, 70, 26, 44) :
                Color.FromArgb(140, 25, 10, 22);
            Color penColor =
                !on ? Color.FromArgb(50, UiPaint.Pale) :
                _selected || lit ? UiPaint.Gold :
                Color.FromArgb(120, UiPaint.Pale);
            Color textColor =
                !on ? Color.FromArgb(120, 200, 185, 190) :
                _selected || lit ? UiPaint.Gold :
                Color.White;

            using (var path = UiPaint.RoundRect(new Rectangle(0, 0, Width - 1, Height - 1), (int)(10 * k)))
            using (var fill = new SolidBrush(fillColor))
            using (var pen = new Pen(penColor, _selected ? 1.5f : 1f))
            {
                g.FillPath(fill, path);
                g.DrawPath(pen, path);
            }

            if (_selected && on)
                using (var gem = new SolidBrush(UiPaint.Gold))
                    UiPaint.Diamond(g, gem, 15 * k, Height / 2f, 5 * k);

            using var fmt = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
            using var txt = new SolidBrush(textColor);
            g.DrawString(Text, Font, txt, new RectangleF(0, 0, Width, Height), fmt);
        }
    }
}
