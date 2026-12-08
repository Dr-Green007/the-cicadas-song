using Microsoft.Data.SqlClient;
using Microsoft.VisualBasic;
using System.Text;
using static System.Windows.Forms.AxHost;

namespace thecicadassong
{
    public partial class Form1 : Form
    {
        private const string ConnString =
    "Server=153.52.95.81,1433;Database=sessions_db;" +
    "User ID=game_user;Password=1234;" +
    "Encrypt=True;TrustServerCertificate=True;Connection Timeout=15;";
        private GameState _state = new();

        private readonly Image _menuBg;
        private readonly Dictionary<Control, (Rectangle Bounds, Font Font)> _design = new();
        private Size _designClient;
        private Rectangle _canvas;
        private bool _designReady;
        private float _lastScale = -1f;
        private List<Font> _scaledFonts = new();
        //Паслхалка для Алексея Фомина
        private void butterfly_Click(object? sender, EventArgs e)
        {
            using var f = new EasterEggForm();
            f.ShowDialog(this);
        }
        protected override CreateParams CreateParams
        {
            get
            {
                var cp = base.CreateParams;
                cp.ExStyle |= 0x02000000;
                return cp;
            }
        }
        public Form1()
        {
            InitializeComponent();
            DoubleBuffered = true;
            _menuBg = Properties.Resources.menu_bg;
            // а тут ничего нету (почти)
            Load += (s, e) => CaptureDesign();
            DisplaySettings.Attach(this);
            Load += (s, e) => LayoutMenu();
            FormClosed += (s, e) =>
            {
                foreach (var f in _scaledFonts) f.Dispose();
                _scaledFonts.Clear();
            };
        }

        private void CaptureDesign()
        {
            _designClient = ClientSize;
            foreach (Control c in Controls) _design[c] = (c.Bounds, c.Font);
            _designReady = true;
        }

        private void LayoutMenu()
        {
            if (!_designReady || ClientSize.Width <= 0 || ClientSize.Height <= 0) return;

            float s = Math.Min((float)ClientSize.Width / _designClient.Width,
                               (float)ClientSize.Height / _designClient.Height);
            int cw = (int)Math.Round(_designClient.Width * s);
            int ch = (int)Math.Round(_designClient.Height * s);
            int ox = (ClientSize.Width - cw) / 2, oy = (ClientSize.Height - ch) / 2;
            _canvas = new Rectangle(ox, oy, cw, ch);

            bool scaleChanged = Math.Abs(s - _lastScale) > 0.001f;
            var newFonts = new List<Font>();

            SuspendLayout();
            foreach (var kv in _design)
            {
                var c = kv.Key;
                var (b, baseFont) = kv.Value;
                c.Bounds = new Rectangle(
                    ox + (int)Math.Round(b.X * s), oy + (int)Math.Round(b.Y * s),
                    (int)Math.Round(b.Width * s), (int)Math.Round(b.Height * s));

                if (scaleChanged && c is MenuButton)
                {
                    var nf = new Font(baseFont.FontFamily, baseFont.SizeInPoints * s,
                                      baseFont.Style, GraphicsUnit.Point, baseFont.GdiCharSet);
                    c.Font = nf;
                    newFonts.Add(nf);
                }
            }
            ResumeLayout(false);

            if (scaleChanged)
            {
                foreach (var f in _scaledFonts) f.Dispose();
                _scaledFonts = newFonts;
                _lastScale = s;
            }
            Invalidate();
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            LayoutMenu();
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(Color.Black);
            g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
            g.DrawImage(_menuBg, _designReady ? _canvas : ClientRectangle);
        }

        //Музыка включается, когда форма видна, и выключается, когда скрыта
        protected override void OnVisibleChanged(EventArgs e)
        {
            base.OnVisibleChanged(e);

            if (Visible)
                MusicManager.PlayMenu();
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            MusicManager.Stop();
            base.OnFormClosing(e);
        }

        private void settings_Click(object? sender, EventArgs e)
        {
            using var f = new SettingsForm();
            f.ShowDialog(this);
        }

        private void newgame_Click(object? sender, EventArgs e)
        {
            var state = new GameState();

            // Запускаем таймер нового прохождения
            state.Clock.Reset();
            state.Clock.Start();
            MusicManager.PlayGame();
            Transition.Open("splash", state, this); // заставка
        }

        //ЗАГРУЗИТЬ ИГРУ
        private void loadgame_Click(object? sender, EventArgs e)
        {
            var saves = SaveManager.ListSaves();

            if (saves.Count == 0)
            {
                MessageBox.Show("Нет сохранений.", "Песнь цикад",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            var lines = new List<string>();
            for (int i = 0; i < saves.Count; i++)
                lines.Add($"{i + 1}. {saves[i]}");
            var list = string.Join("\n", lines);

            var input = Interaction.InputBox(
                $"Выберите сохранение (номер или имя):\n\n{list}",
                "Загрузить игру", "1");

            if (string.IsNullOrWhiteSpace(input)) return;
            input = input.Trim();

            string chosen;
            if (int.TryParse(input, out var num) && num >= 1 && num <= saves.Count)
                chosen = saves[num - 1];
            else if (saves.Contains(input))
                chosen = input;
            else
            {
                MessageBox.Show("Такого сохранения нет.", "Песнь цикад",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var data = SaveManager.Load(chosen, out var err);
            if (data is null)
            {
                MessageBox.Show($"Не удалось загрузить:\n{err}", "Песнь цикад",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // Переход к сохранённой игре
            MusicManager.PlayGame();

            Transition.Open(data.CurrentSceneId, data, this);
        }

        //ВЫЙТИ
        private void quit_Click(object sender, EventArgs e)
        {
            MusicManager.Stop();
            Application.Exit();
        }


        private void db_test_Click(object sender, EventArgs e)
        {
            testdb switches = new testdb();
            this.Hide();
            switches.Show();
        }
        // таблица лидеров
        private void leadership_Click(object sender, EventArgs e)
        {
            try
            {
                using var conn = new SqlConnection(ConnString);
                conn.Open();

                using var cmd = conn.CreateCommand();
                cmd.CommandText = @"
SELECT TOP 10 name, duration_seconds, created_at
FROM dbo.sessions
ORDER BY duration_seconds ASC, id ASC";

                var sb = new StringBuilder();
                int place = 1;
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        string name = reader.GetString(0);
                        var duration = TimeSpan.FromSeconds(reader.GetInt32(1));
                        DateTime created = reader.GetDateTime(2);

                        sb.AppendLine(
                            $"{place++}. {name}  |  {duration:hh\\:mm\\:ss}  |  {created:dd.MM.yyyy HH:mm}");
                    }
                }

                if (sb.Length == 0)
                {
                    MessageBox.Show("Результатов пока нет.", "Таблица лидеров",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                MessageBox.Show(sb.ToString(), "Таблица лидеров (топ 10)",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (SqlException ex)
            {
                MessageBox.Show("Не удалось загрузить данные:\n" + ex.Message,
                    "Ошибка БД", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        // о разрабочтиках
        private void developers_Click(object sender, EventArgs e)
        {
            DevelopersForm devs = new DevelopersForm(this);
            this.Hide();
            devs.Show();
        }
    }
}