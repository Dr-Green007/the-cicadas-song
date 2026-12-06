using System.Drawing;
using System.Windows.Forms;

namespace thecicadassong
{
    public partial class DevelopersForm : Form
    {
        private sealed record Card(string Name, string Role, PictureBox[] Photos);

        private readonly Form1 _mainForm;
        private readonly List<Card> _cards = new();
        private readonly List<Label> _nameLabels = new();
        private readonly List<Label> _roleLabels = new();
        private readonly List<Panel> _frames = new();          // рамки фото, по порядку карточек
        private readonly Label _title = new();
        private Font? _fTitle, _fName, _fRole, _fButton;

        private static readonly Color Gold = Color.FromArgb(255, 214, 120);

        public DevelopersForm(Form1 mainForm)
        {
            InitializeComponent();
            _mainForm = mainForm;

            // Раскладка считается в коде, в пикселях, и сама подстраивается под размер окна
            AutoScaleMode = AutoScaleMode.None;
            Text = "О разработчиках";
            KeyPreview = true;

            var wa = Screen.FromControl(mainForm).WorkingArea;
            ClientSize = new Size(Math.Min(1280, wa.Width - 60), Math.Min(720, wa.Height - 100));
            MinimumSize = new Size(760, 480);
            StartPosition = FormStartPosition.Manual;
            Location = mainForm.Location;

            BuildCards();

            Load += (s, e) =>
            {
                // окно не должно торчать за край экрана
                int x = Math.Max(wa.Left, Math.Min(Left, wa.Right - Width));
                int y = Math.Max(wa.Top, Math.Min(Top, wa.Bottom - Height));
                Location = new Point(x, y);
                ApplyLayout();
            };
            Resize += (s, e) => ApplyLayout();
            KeyDown += (s, e) => { if (e.KeyCode == Keys.Escape) Close(); };   // Esc тоже возвращает в меню
            FormClosed += (s, e) =>
            {
                _fTitle?.Dispose(); _fName?.Dispose(); _fRole?.Dispose(); _fButton?.Dispose();
            };
        }

        private void returntomenu_Click(object sender, EventArgs e)
        {
            Close();
        }

        // Закрыли окно крестиком, Esc или кнопкой: в любом случае возвращаемся в меню,
        // иначе скрытое меню остаётся жить без окон и процесс не завершается
        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            base.OnFormClosed(e);
            if (!_mainForm.IsDisposed) _mainForm.Show();
        }

        // ---------- карточки ----------
        private void BuildCards()
        {
            // Старые подписи из дизайнера разбросаны по экрану и перекрывают друг друга: заменяем их своими
            foreach (var l in new[] { leha, label1, label2, label3, label4, label5, label6, label7, label8 })
            {
                Controls.Remove(l);
                l.Dispose();
            }

            // Фон на всё окно, остальное лежит поверх него (так подписи могут быть прозрачными)
            pictureBox1.Dock = DockStyle.Fill;
            pictureBox1.BackgroundImageLayout = ImageLayout.Stretch;

            _title.AutoSize = false;
            _title.BackColor = Color.Transparent;
            _title.ForeColor = Gold;
            _title.Text = "О разработчиках";
            _title.TextAlign = ContentAlignment.MiddleCenter;
            pictureBox1.Controls.Add(_title);

            _cards.Add(new Card("Алексей Шахно",
                "Программирование\nСетевой админ",
                new[] { pictureBox2 }));
            _cards.Add(new Card("Артём Бабкин\nФаррух Раззоков",
                "Доп. программирование\nИсправляли баги и ошибки",
                new[] { pictureBox3, pictureBox4 }));
            _cards.Add(new Card("Александр Пуссе",
                "Сценарист, компоновщик сцен\nИсправление ошибок в игре\nПолировка проекта\nДобавление ассетов",
                new[] { pictureBox5 }));
            _cards.Add(new Card("emolatao",
                "Камео, тестировщик\nПомощь с ассетами",
                new[] { pictureBox6 }));

            foreach (var card in _cards)
            {
                foreach (var pb in card.Photos)
                {
                    // золотая рамка вокруг фото
                    var frame = new Panel { BackColor = Gold, Padding = new Padding(2) };
                    pb.Dock = DockStyle.Fill;
                    pb.SizeMode = PictureBoxSizeMode.Zoom;
                    pb.BackColor = Color.Black;
                    frame.Controls.Add(pb);
                    pictureBox1.Controls.Add(frame);
                    _frames.Add(frame);
                }

                var name = new Label
                {
                    AutoSize = false,
                    BackColor = Color.Transparent,
                    ForeColor = Color.White,
                    Text = card.Name,
                    TextAlign = ContentAlignment.TopCenter,
                };
                var role = new Label
                {
                    AutoSize = false,
                    BackColor = Color.Transparent,
                    ForeColor = Color.FromArgb(215, 215, 215),
                    Text = card.Role,
                    TextAlign = ContentAlignment.TopCenter,
                };
                pictureBox1.Controls.Add(name);
                pictureBox1.Controls.Add(role);
                _nameLabels.Add(name);
                _roleLabels.Add(role);
            }

            // Кнопка возврата лежит поверх фона и всегда внутри окна
            pictureBox1.Controls.Add(returntomenu);
            returntomenu.Anchor = AnchorStyles.None;
            returntomenu.Text = "Вернуться в меню";
            returntomenu.BringToFront();
        }

        private static Font Px(float size, FontStyle style = FontStyle.Regular) =>
            new Font("Georgia", Math.Max(8f, size), style, GraphicsUnit.Pixel, 204);

        private static int TextHeight(string text, Font font, int width) =>
            TextRenderer.MeasureText(text, font, new Size(width, 0), TextFormatFlags.WordBreak).Height + 4;

        // Раскладка по размеру окна: заголовок, ряд карточек (фото, имя, роль) и кнопка внизу
        private void ApplyLayout()
        {
            int W = ClientSize.Width, H = ClientSize.Height;
            if (W < 200 || H < 200 || _cards.Count == 0) return;

            float k = Math.Min(W / 1280f, H / 720f);

            _fTitle?.Dispose(); _fName?.Dispose(); _fRole?.Dispose(); _fButton?.Dispose();
            _fTitle = Px(28 * k, FontStyle.Bold);
            _fName = Px(20 * k, FontStyle.Bold);
            _fRole = Px(15 * k);
            _fButton = Px(17 * k);

            // фон: белый узор сверху и снизу занимает примерно по четверти высоты,
            // поэтому весь контент (белый текст) кладём в чёрную полосу между ними
            int top = (int)(H * 0.245f);
            int bottom = (int)(H * 0.755f);

            _title.Font = _fTitle;
            _title.SetBounds(0, top, W, (int)(40 * k));

            int bw = (int)(250 * k), bh = (int)(42 * k);
            returntomenu.Font = _fButton;
            returntomenu.SetBounds((W - bw) / 2, bottom - bh, bw, bh);

            int count = _cards.Count;
            int margin = (int)(24 * k);
            int cardW = (W - margin * (count + 1)) / count;
            int photoTop = top + (int)(46 * k);
            int photoMax = (int)Math.Min(cardW * 0.8, (bottom - top) * 0.33);
            int gap = (int)(12 * k);

            int frameIdx = 0;
            for (int i = 0; i < count; i++)
            {
                var card = _cards[i];
                int x0 = margin + i * (cardW + margin);

                int n = card.Photos.Length;
                int ps = n == 1 ? photoMax : Math.Min(photoMax, (cardW - gap) / 2);
                int totalW = n * ps + (n - 1) * gap;
                int px = x0 + (cardW - totalW) / 2;
                for (int j = 0; j < n; j++)
                    _frames[frameIdx++].SetBounds(px + j * (ps + gap), photoTop, ps, ps);

                int y = photoTop + ps + (int)(12 * k);

                var name = _nameLabels[i];
                name.Font = _fName;
                int nh = TextHeight(card.Name, _fName, cardW);
                name.SetBounds(x0, y, cardW, nh);
                y += nh + (int)(4 * k);

                var role = _roleLabels[i];
                role.Font = _fRole;
                role.SetBounds(x0, y, cardW, TextHeight(card.Role, _fRole, cardW));
            }
        }
    }
}
