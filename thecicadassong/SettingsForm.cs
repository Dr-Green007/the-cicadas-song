using System.Drawing.Drawing2D;

namespace thecicadassong
{
    // Окно настроек в стиле игры: бордовая плашка с двойными линиями (как у диалогов),
    // золотые ромбики (как в меню), шрифт Georgia.
    public class SettingsForm : Form
    {
        // Раскладка в «логических» пикселях (96 dpi), домножается на масштаб экрана
        private const int LogW = 560, LogH = 544;
        private const int Margin = 36;
        private const int TitleH = 76;
        private const int YVolHeader = 92, YVolLabel = 124, YSlider = 146, YMute = 188;
        private const int YDisHeader = 238, YModeLabel = 270, YModeChips = 294;
        private const int YSizeLabel = 342, YSizeChips = 366, ChipH = 34, RowGap = 10;
        private const int YHint = 452, YButtons = 482, ButtonH = 38;

        private readonly float _k;
        private readonly Font _fTitle, _fSection, _fLabel, _fHint, _fChip, _fButton;

        private readonly GameSlider _volume = new();
        private readonly GameToggle _mute = new();
        private readonly OptionChip _chipWindowed = new();
        private readonly OptionChip _chipBorderless = new();
        private readonly List<OptionChip> _sizeChips = new();
        private readonly HudButton _apply = new();
        private readonly HudButton _close = new();

        private WindowMode _mode = DisplaySettings.Mode;
        private Size _size = DisplaySettings.WindowSize;   // Size.Empty = «Стандарт»

        private int S(int v) => (int)Math.Round(v * _k);

        public SettingsForm()
        {
            _k = DeviceDpi / 96f;

            AutoScaleMode = AutoScaleMode.None;
            Text = "Настройки";
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterParent;
            ShowInTaskbar = false;
            MaximizeBox = false;
            MinimizeBox = false;
            KeyPreview = true;
            DoubleBuffered = true;
            BackColor = Color.FromArgb(40, 10, 24);
            ClientSize = new Size(S(LogW), S(LogH));

            _fTitle = new Font("Georgia", 22F, FontStyle.Regular, GraphicsUnit.Point, 204);
            _fSection = new Font("Georgia", 13F, FontStyle.Bold, GraphicsUnit.Point, 204);
            _fLabel = new Font("Georgia", 12F, FontStyle.Regular, GraphicsUnit.Point, 204);
            _fHint = new Font("Georgia", 10F, FontStyle.Italic, GraphicsUnit.Point, 204);
            _fChip = new Font("Georgia", 11F, FontStyle.Regular, GraphicsUnit.Point, 204);
            _fButton = new Font("Georgia", 12F, FontStyle.Regular, GraphicsUnit.Point, 204);

            BuildControls();
            RefreshChips();
        }

        private void BuildControls()
        {
            int contentW = LogW - 2 * Margin;

            // громкость
            _volume.Bounds = new Rectangle(S(Margin - 12), S(YSlider), S(contentW + 24), S(34));
            _volume.Value = MusicManager.Volume;
            _volume.ValueChanged += (s, e) =>
            {
                MusicManager.Volume = _volume.Value;
                Invalidate(new Rectangle(S(LogW - Margin - 90), S(YVolLabel - 4), S(90), S(30)));
            };

            _mute.Text = "Выключить музыку";
            _mute.Font = _fLabel;
            _mute.Bounds = new Rectangle(S(Margin), S(YMute), S(320), S(28));
            _mute.Checked = MusicManager.Muted;
            _mute.CheckedChanged += (s, e) => MusicManager.Muted = _mute.Checked;

            // режим окна
            int modeW = (contentW - 16) / 2;
            _chipWindowed.Text = "В окне";
            _chipWindowed.Font = _fChip;
            _chipWindowed.Bounds = new Rectangle(S(Margin), S(YModeChips), S(modeW), S(36));
            _chipWindowed.Click += (s, e) => { _mode = WindowMode.Windowed; RefreshChips(); };

            _chipBorderless.Text = "Без окна";
            _chipBorderless.Font = _fChip;
            _chipBorderless.Bounds = new Rectangle(S(Margin + modeW + 16), S(YModeChips), S(modeW), S(36));
            _chipBorderless.Click += (s, e) => { _mode = WindowMode.Borderless; RefreshChips(); };

            // размер окна: «Стандарт» + размеры, которые помещаются на экран
            var wa = Screen.FromPoint(MousePosition).WorkingArea;
            const int frame = 40;   // запас на рамку и заголовок
            var sizes = new List<Size> { Size.Empty };
            foreach (var p in DisplaySettings.Presets)
                if (p.Width <= wa.Width && p.Height <= wa.Height - frame)
                    sizes.Add(p);
            if (!sizes.Contains(_size)) _size = Size.Empty;

            const int cols = 3, gap = 12;
            int chipW = (contentW - gap * (cols - 1)) / cols;
            for (int i = 0; i < sizes.Count; i++)
            {
                var sz = sizes[i];
                var chip = new OptionChip
                {
                    Text = sz.IsEmpty ? "Стандарт" : $"{sz.Width}×{sz.Height}",
                    Font = _fChip,
                    Tag = sz
                };
                chip.Bounds = new Rectangle(
                    S(Margin + (i % cols) * (chipW + gap)),
                    S(YSizeChips + (i / cols) * (ChipH + RowGap)),
                    S(chipW), S(ChipH));
                chip.Click += (s, e) => { _size = (Size)chip.Tag!; RefreshChips(); };
                _sizeChips.Add(chip);
            }

            // кнопки
            _apply.Text = "Применить";
            _apply.Font = _fButton;
            _apply.Bounds = new Rectangle(S(LogW - Margin - 160), S(YButtons), S(160), S(ButtonH));
            _apply.Click += (s, e) => ApplyDisplay();

            _close.Text = "Закрыть";
            _close.Font = _fButton;
            _close.Bounds = new Rectangle(S(LogW - Margin - 160 - 12 - 120), S(YButtons), S(120), S(ButtonH));
            _close.Click += (s, e) => Close();

            Controls.AddRange(new Control[] { _volume, _mute, _chipWindowed, _chipBorderless, _apply, _close });
            Controls.AddRange(_sizeChips.ToArray());
        }

        private void RefreshChips()
        {
            _chipWindowed.Selected = _mode == WindowMode.Windowed;
            _chipBorderless.Selected = _mode == WindowMode.Borderless;
            foreach (var c in _sizeChips)
            {
                c.Selected = (Size)c.Tag! == _size;
                c.Enabled = _mode == WindowMode.Windowed;   // в режиме «без окна» размер — весь экран
            }
            Invalidate();
        }

        private void ApplyDisplay()
        {
            DisplaySettings.Set(_mode, _size);
            CenterToParent();   // окно игры могло поменять размер: возвращаем настройки в центр
            Invalidate();
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Escape) { Close(); e.Handled = true; }
            base.OnKeyDown(e);
        }

        // Окно без рамки: тянем его за верхнюю часть с заголовком
        protected override void WndProc(ref Message m)
        {
            const int WM_NCHITTEST = 0x84, HTCLIENT = 1, HTCAPTION = 2;
            base.WndProc(ref m);
            if (m.Msg == WM_NCHITTEST && (int)m.Result == HTCLIENT)
            {
                long l = (long)m.LParam;
                int x = unchecked((short)(l & 0xFFFF));
                int y = unchecked((short)((l >> 16) & 0xFFFF));
                var p = PointToClient(new Point(x, y));
                if (p.Y >= 0 && p.Y < S(TitleH)) m.Result = (IntPtr)HTCAPTION;
            }
        }

        // отрисовка
        private void DrawShadowed(Graphics g, string text, Font font, Color color, float x, float y)
        {
            using var shadow = new SolidBrush(Color.FromArgb(170, 0, 0, 0));
            using var brush = new SolidBrush(color);
            g.DrawString(text, font, shadow, x + 2 * _k, y + 2 * _k);
            g.DrawString(text, font, brush, x, y);
        }

        private void DrawSection(Graphics g, string text, int yLogical)
        {
            float y = S(yLogical);
            float x = S(Margin);
            using (var gem = new SolidBrush(UiPaint.Gold))
                UiPaint.Diamond(g, gem, x + 5 * _k, y + 13 * _k, 5 * _k);

            DrawShadowed(g, text, _fSection, UiPaint.Gold, x + 18 * _k, y + 2 * _k);

            float w = g.MeasureString(text, _fSection).Width;
            using var line = new Pen(Color.FromArgb(90, UiPaint.Gold), 1f);
            float lx = x + 18 * _k + w + 8 * _k;
            g.DrawLine(line, lx, y + 13 * _k, Width - S(Margin), y + 13 * _k);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var g = e.Graphics;
            UiPaint.Setup(g);

            var rect = ClientRectangle;
            using (var bg = new LinearGradientBrush(rect, Color.FromArgb(82, 26, 46), Color.FromArgb(30, 9, 22), 90f))
                g.FillRectangle(bg, rect);

            // двойные линии сверху и снизу, как у диалоговой плашки
            using (var thick = new Pen(Color.FromArgb(220, 255, 228, 228), 2f))
            using (var thin = new Pen(Color.FromArgb(90, 255, 228, 228), 1f))
            {
                g.DrawLine(thick, 0, S(2), Width, S(2));
                g.DrawLine(thick, 0, Height - S(3), Width, Height - S(3));
                g.DrawLine(thin, 0, S(8), Width, S(8));
                g.DrawLine(thin, 0, Height - S(9), Width, Height - S(9));
            }
            using (var border = new Pen(Color.FromArgb(90, 255, 228, 228), 1f))
                g.DrawRectangle(border, 0, 0, Width - 1, Height - 1);

            // заголовок: по бокам красные ромбики, как красная «S» в логотипе
            const string title = "Настройки";
            var ts = g.MeasureString(title, _fTitle);
            float tx = (Width - ts.Width) / 2f, ty = S(24);
            DrawShadowed(g, title, _fTitle, Color.White, tx, ty);
            using (var red = new SolidBrush(UiPaint.Red))
            {
                float cy = ty + ts.Height / 2f;
                UiPaint.Diamond(g, red, tx - 22 * _k, cy, 7 * _k);
                UiPaint.Diamond(g, red, tx + ts.Width + 22 * _k, cy, 7 * _k);
            }

            // разделитель под заголовком с ромбиком по центру
            float dy = S(TitleH);
            using (var line = new Pen(Color.FromArgb(110, UiPaint.Pale), 1f))
            {
                g.DrawLine(line, S(Margin), dy, Width / 2f - 14 * _k, dy);
                g.DrawLine(line, Width / 2f + 14 * _k, dy, Width - S(Margin), dy);
            }
            using (var gem = new SolidBrush(UiPaint.Gold))
                UiPaint.Diamond(g, gem, Width / 2f, dy, 6 * _k);

            // звук
            DrawSection(g, "Звук", YVolHeader);
            DrawShadowed(g, "Громкость музыки", _fLabel, Color.White, S(Margin), S(YVolLabel));
            string pct = _volume.Value + "%";
            float pw = g.MeasureString(pct, _fLabel).Width;
            DrawShadowed(g, pct, _fLabel, UiPaint.Gold, Width - S(Margin) - pw, S(YVolLabel));

            // экран
            DrawSection(g, "Экран", YDisHeader);
            DrawShadowed(g, "Режим окна", _fLabel, Color.White, S(Margin), S(YModeLabel));

            bool windowed = _mode == WindowMode.Windowed;
            DrawShadowed(g, "Размер окна", _fLabel,
                windowed ? Color.White : Color.FromArgb(130, 220, 205, 210), S(Margin), S(YSizeLabel));

            string hint = windowed
                ? "Размер действует на все окна игры."
                : "Без окна: игра занимает весь экран, без рамки и заголовка.";
            using (var hb = new SolidBrush(Color.FromArgb(200, 235, 200, 205)))
                g.DrawString(hint, _fHint, hb, S(Margin), S(YHint));
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _fTitle.Dispose(); _fSection.Dispose(); _fLabel.Dispose();
                _fHint.Dispose(); _fChip.Dispose(); _fButton.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
