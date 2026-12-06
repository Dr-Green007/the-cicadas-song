namespace thecicadassong
{
    // Когда окно больше стандартного (выбран размер 1920×1080 или режим «без окна»),
    // растим вместе с ним HUD: кнопки справа сверху, диалоговую плашку и подписи.
    // Базовые размеры запоминаются в Load, пока окно ещё стандартного размера.
    public sealed class HudScaler
    {
        private readonly Form _form;
        private readonly DialogBox _dialog;
        private readonly List<HudButton> _buttons;
        private readonly List<Label> _labels;

        private bool _ready;
        private float _last = -1f;

        private int _dialogH, _btnW, _btnH, _pitch, _margin, _top;
        private Font? _dialogFont, _btnFont;
        private readonly List<(Point Loc, Font Font)> _labelBase = new();
        private List<Font> _own = new();

        // buttons — слева направо; labels — подписи, у которых масштабируются шрифт и позиция
        public HudScaler(Form form, DialogBox dialog, IEnumerable<HudButton> buttons, IEnumerable<Label>? labels = null)
        {
            _form = form;
            _dialog = dialog;
            _buttons = new List<HudButton>(buttons);
            _labels = labels != null ? new List<Label>(labels) : new List<Label>();
            form.FormClosed += (s, e) =>
            {
                foreach (var f in _own) f.Dispose();
                _own.Clear();
            };
        }

        public void Capture()
        {
            if (_ready || _buttons.Count == 0) return;

            var first = _buttons[0];
            var last = _buttons[_buttons.Count - 1];

            _dialogH = _dialog.Height;
            _dialogFont = _dialog.Font;
            _btnW = first.Width;
            _btnH = first.Height;
            _top = first.Top;
            _btnFont = first.Font;
            _pitch = _buttons.Count > 1 ? _buttons[1].Left - first.Left : _btnW;
            _margin = _form.ClientSize.Width - last.Right;

            foreach (var l in _labels) _labelBase.Add((l.Location, l.Font));
            _ready = true;
        }

        public void Apply()
        {
            if (!_ready) return;

            float k = DisplaySettings.ScaleOf(_form);
            var cs = _form.ClientSize;

            int dh = (int)Math.Round(_dialogH * k);
            _dialog.SetBounds(0, cs.Height - dh, cs.Width, dh);

            int w = (int)Math.Round(_btnW * k), h = (int)Math.Round(_btnH * k);
            int pitch = (int)Math.Round(_pitch * k), m = (int)Math.Round(_margin * k), top = (int)Math.Round(_top * k);
            for (int i = 0; i < _buttons.Count; i++)
                _buttons[i].SetBounds(cs.Width - m - w - (_buttons.Count - 1 - i) * pitch, top, w, h);

            if (Math.Abs(k - _last) < 0.001f) return;
            _last = k;

            // шрифты пересоздаём только когда изменился масштаб
            var fonts = new List<Font>();
            Font Scaled(Font b)
            {
                var f = new Font(b.FontFamily, b.SizeInPoints * k, b.Style, GraphicsUnit.Point, b.GdiCharSet);
                fonts.Add(f);
                return f;
            }

            _dialog.Font = Scaled(_dialogFont!);
            foreach (var b in _buttons) b.Font = Scaled(_btnFont!);
            for (int i = 0; i < _labels.Count; i++)
            {
                var (loc, font) = _labelBase[i];
                _labels[i].Font = Scaled(font);
                _labels[i].Location = new Point((int)Math.Round(loc.X * k), (int)Math.Round(loc.Y * k));
            }

            foreach (var f in _own) f.Dispose();
            _own = fonts;
        }
    }
}
