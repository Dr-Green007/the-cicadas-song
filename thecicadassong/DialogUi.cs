using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.ComponentModel;
using System.Text;

namespace thecicadassong
{
    public class DialogBox : Control
    {
        private const int PadX = 60;
        private const float TopPadding = 22f;
        private const float BottomPadding = 30f;
        private static readonly StringFormat Sf = StringFormat.GenericTypographic;
        private readonly System.Windows.Forms.Timer _timer = new() { Interval = 28 };

        // В одном сообщении может быть несколько страниц, если текста больше,
        // чем помещается в диалоговом окне по высоте.
        private List<List<string>> _pages = new();
        private List<string> _lines = new();
        private string _message = "";
        private int _pageIndex;
        private int _total, _shown, _ticks;
        private bool _blinkOn = true;

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string Speaker { get; set; } = "";

        private int _theme;
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public int Theme { get => _theme; set { _theme = value; Invalidate(); } }

        public bool IsTyping => _shown < _total;
        public bool HasMorePages => _pageIndex < _pages.Count - 1;
        public int CurrentPage => _pageIndex + 1;
        public int PageCount => Math.Max(1, _pages.Count);

        private (Color, Color) ThemeColors() => _theme switch
        {
            1 => (Color.FromArgb(210, 70, 32, 112), Color.FromArgb(225, 30, 14, 62)),
            2 => (Color.FromArgb(215, 72, 54, 16), Color.FromArgb(225, 34, 24, 8)),
            3 => (Color.FromArgb(215, 22, 44, 60), Color.FromArgb(225, 10, 22, 32)),
            4 => (Color.FromArgb(205, 38, 48, 92), Color.FromArgb(218, 18, 22, 52)),
            5 => (Color.FromArgb(235, 8, 8, 8), Color.FromArgb(245, 28, 0, 0)),
            6 => (Color.FromArgb(235, 5, 10, 18), Color.FromArgb(245, 0, 24, 55)),
            _ => (Color.FromArgb(205, 90, 28, 48), Color.FromArgb(220, 42, 12, 28)),
        };

        private Color ThemeTextColor() => _theme switch
        {
            5 => Color.FromArgb(255, 255, 75, 75),
            6 => Color.FromArgb(255, 90, 180, 255),
            _ => Color.White
        };

        public DialogBox()
        {
            SetStyle(ControlStyles.SupportsTransparentBackColor |
                     ControlStyles.UserPaint |
                     ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw, true);

            DoubleBuffered = true;
            BackColor = Color.Transparent;
            Cursor = Cursors.Hand;

            if (LicenseManager.UsageMode != LicenseUsageMode.Designtime)
            {
                _timer.Tick += (s, e) =>
                {
                    if (IsTyping)
                    {
                        _shown++;
                        Invalidate();
                    }
                    else if (++_ticks >= 18)
                    {
                        _ticks = 0;
                        _blinkOn = !_blinkOn;
                        Invalidate();
                    }
                };
                _timer.Start();
            }
        }

        public void SetMessage(string speaker, string text)
        {
            Speaker = speaker ?? "";
            _message = text ?? "";
            _pageIndex = 0;
            _shown = 0;
            _ticks = 0;
            _blinkOn = true;
            Rewrap(resetProgress: true);
            Invalidate();
        }

        // Завершить печать только текущей страницы.
        public void Complete()
        {
            _shown = _total;
            Invalidate();
        }

        // Перейти к следующей странице того же сообщения.
        public void NextPage()
        {
            if (!HasMorePages) return;

            _pageIndex++;
            LoadCurrentPage();
            _shown = 0;
            _ticks = 0;
            _blinkOn = true;
            Invalidate();
        }

        private void LoadCurrentPage()
        {
            if (_pages.Count == 0)
                _pages.Add(new List<string> { "" });

            _pageIndex = Math.Clamp(_pageIndex, 0, _pages.Count - 1);
            _lines = _pages[_pageIndex];
            _total = _lines.Sum(line => line.Length);
        }

        private void Rewrap(bool resetProgress)
        {
            if (Width < 2 || Height < 2)
                return;

            int oldPage = _pageIndex;
            int oldShown = _shown;

            using var g = CreateGraphics();
            float maxWidth = Math.Max(40f, Width - 2 * PadX);
            float lineHeight = Font.GetHeight(g) * 1.2f;

            float textTop = TopPadding;
            if (!string.IsNullOrWhiteSpace(Speaker))
            {
                using var nameFont = new Font(Font.FontFamily, Font.Size + 3f, FontStyle.Regular);
                textTop += nameFont.GetHeight(g) + 12f;
            }

            int maxLines = Math.Max(1, (int)Math.Floor((Height - BottomPadding - textTop) / lineHeight));
            List<string> allLines = Wrap(_message, maxWidth, g);

            _pages = new List<List<string>>();
            for (int i = 0; i < allLines.Count; i += maxLines)
                _pages.Add(allLines.Skip(i).Take(maxLines).ToList());

            if (_pages.Count == 0)
                _pages.Add(new List<string> { "" });

            if (resetProgress)
            {
                _pageIndex = 0;
                LoadCurrentPage();
                _shown = 0;
            }
            else
            {
                _pageIndex = Math.Clamp(oldPage, 0, _pages.Count - 1);
                LoadCurrentPage();
                _shown = Math.Min(oldShown, _total);
            }
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            Rewrap(resetProgress: true);
            Invalidate();
        }

        protected override void OnFontChanged(EventArgs e)
        {
            base.OnFontChanged(e);
            Rewrap(resetProgress: true);
            Invalidate();
        }

        private List<string> Wrap(string text, float maxWidth, Graphics g)
        {
            var result = new List<string>();
            string normalized = (text ?? "").Replace("\r", "");
            string[] paragraphs = normalized.Split('\n');

            foreach (string paragraph in paragraphs)
            {
                string line = "";
                string[] words = paragraph.Split(' ', StringSplitOptions.RemoveEmptyEntries);

                if (words.Length == 0)
                {
                    result.Add("");
                    continue;
                }

                foreach (string word in words)
                {
                    // Обычное слово помещается в текущую строку.
                    string candidate = line.Length == 0 ? word : line + " " + word;
                    if (MeasureWidth(g, candidate) <= maxWidth)
                    {
                        line = candidate;
                        continue;
                    }

                    // Если строка уже содержит текст, сначала завершаем её.
                    if (line.Length > 0)
                    {
                        result.Add(line);
                        line = "";
                    }

                    // Не даём длинным словам без пробелов выходить за край окна.
                    if (MeasureWidth(g, word) > maxWidth)
                    {
                        List<string> pieces = SplitLongWord(word, maxWidth, g);
                        for (int i = 0; i < pieces.Count - 1; i++)
                            result.Add(pieces[i]);
                        line = pieces.Count > 0 ? pieces[^1] : "";
                    }
                    else
                    {
                        line = word;
                    }
                }

                result.Add(line);
            }

            return result;
        }

        private float MeasureWidth(Graphics g, string text)
        {
            return g.MeasureString(text, Font, int.MaxValue, Sf).Width;
        }

        private List<string> SplitLongWord(string word, float maxWidth, Graphics g)
        {
            var pieces = new List<string>();
            var current = new StringBuilder();

            foreach (char ch in word)
            {
                current.Append(ch);
                if (MeasureWidth(g, current.ToString()) > maxWidth && current.Length > 1)
                {
                    current.Length--;
                    pieces.Add(current.ToString());
                    current.Clear();
                    current.Append(ch);
                }
            }

            if (current.Length > 0)
                pieces.Add(current.ToString());

            return pieces;
        }

        private static void DrawText(Graphics g, string s, Font f, float x, float y, Color textColor)
        {
            using var shadow = new SolidBrush(Color.FromArgb(170, 0, 0, 0));
            g.DrawString(s, f, shadow, x + 2, y + 2, Sf);

            using var textBrush = new SolidBrush(textColor);
            g.DrawString(s, f, textBrush, x, y, Sf);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            if (Width < 2 || Height < 2) return;
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.AntiAlias;

            var rect = new Rectangle(0, 0, Width, Height);
            var (c1, c2) = ThemeColors();
            using (var bg = new LinearGradientBrush(rect, c1, c2, 90f))
                g.FillRectangle(bg, rect);

            using (var thick = new Pen(Color.FromArgb(220, 255, 228, 228), 2f))
            using (var thin = new Pen(Color.FromArgb(90, 255, 228, 228), 1f))
            {
                g.DrawLine(thick, 0, 2, Width, 2);
                g.DrawLine(thick, 0, Height - 3, Width, Height - 3);
                g.DrawLine(thin, 0, 8, Width, 8);
                g.DrawLine(thin, 0, Height - 9, Width, Height - 9);
            }

            float y = TopPadding;
            if (!string.IsNullOrWhiteSpace(Speaker))
            {
                using var nameFont = new Font(Font.FontFamily, Font.Size + 3f, FontStyle.Regular);
                DrawText(g, Speaker, nameFont, PadX - 10, y, ThemeTextColor());
                y += nameFont.GetHeight(g) + 12f;
            }

            float lineHeight = Font.GetHeight(g) * 1.2f;
            float lastX = PadX;
            float lastY = y;
            int remaining = _shown;

            for (int i = 0; i < _lines.Count; i++)
            {
                if (remaining <= 0) break;

                string line = _lines[i];
                int visible = Math.Min(line.Length, remaining);
                if (visible > 0)
                {
                    string part = line.Substring(0, visible);
                    DrawText(g, part, Font, PadX, y, ThemeTextColor());
                    lastX = PadX + g.MeasureString(part, Font, int.MaxValue, Sf).Width;
                    lastY = y;
                    remaining -= visible;
                }

                y += lineHeight;
                if (visible < line.Length)
                    break;
            }

            // Стрелка появляется после печати страницы. Если страниц несколько,
            // следующий клик откроет продолжение того же сообщения.
            if (!IsTyping && _blinkOn && _total > 0)
            {
                float cy = lastY + lineHeight / 2f - 2;
                g.FillPolygon(Brushes.White, new[]
                {
                    new PointF(lastX + 8, cy - 4),
                    new PointF(lastX + 20, cy - 4),
                    new PointF(lastX + 14, cy + 6)
                });
            }

            // Небольшой индикатор страниц, если сообщение разбито на несколько частей.
            if (PageCount > 1)
            {
                string pageLabel = $"{CurrentPage}/{PageCount}";
                using var pageFont = new Font(Font.FontFamily, Math.Max(8f, Font.Size - 7f), FontStyle.Regular);
                using var pageBrush = new SolidBrush(Color.FromArgb(180, 255, 255, 255));
                var size = g.MeasureString(pageLabel, pageFont);
                g.DrawString(pageLabel, pageFont, pageBrush, Width - size.Width - 18f, Height - size.Height - 12f);
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) _timer.Dispose();
            base.Dispose(disposing);
        }
    }

    public class HudButton : Control
    {
        private bool _hover;

        public HudButton()
        {
            SetStyle(ControlStyles.SupportsTransparentBackColor |
         ControlStyles.UserPaint |
         ControlStyles.AllPaintingInWmPaint |
         ControlStyles.OptimizedDoubleBuffer |
         ControlStyles.ResizeRedraw, true);

            DoubleBuffered = true;
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }

        private static GraphicsPath RoundRect(Rectangle r, int d)
        {
            var p = new GraphicsPath();
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            if (Width < 4 || Height < 4) return;
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.AntiAlias;

            var gold = Color.FromArgb(255, 214, 120);
            using var path = RoundRect(new Rectangle(0, 0, Width - 1, Height - 1), 10);
            using var fill = new SolidBrush(_hover ? Color.FromArgb(215, 85, 30, 50) : Color.FromArgb(165, 25, 10, 22));
            using var pen = new Pen(_hover ? gold : Color.FromArgb(150, 255, 228, 200), 1.5f);
            g.FillPath(fill, path);
            g.DrawPath(pen, path);

            using var fmt = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
            using var txt = new SolidBrush(_hover ? gold : Color.White);
            g.DrawString(Text, Font, txt, new RectangleF(0, 0, Width, Height), fmt);
        }
    }
}
