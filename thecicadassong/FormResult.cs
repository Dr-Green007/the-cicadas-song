using Microsoft.Data.SqlClient;
using System;
using System.Data;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace thecicadassong
{
    public partial class FormResult : Form
    {
        private readonly GameState _state;
        private readonly TimeSpan _finalTime;
        private bool _saved;

        private const string ConnString =
            "Server=153.52.95.81,1433;Database=sessions_db;" +
            "User ID=game_user;Password=1234;" +
            "Encrypt=True;TrustServerCertificate=True;Connection Timeout=15;";

        public FormResult(GameState state, TimeSpan finalTime)
        {
            InitializeComponent();

            _state = state;
            _finalTime = finalTime;

            lblTitle.Text = "Игра завершена!";
            lblTime.Text = "Время прохождения: " +
                           _finalTime.ToString(@"hh\:mm\:ss");

            txtName.Text = _state.PlayerName;

            btnSave.Click += btnSave_Click;

            ApplyGameStyle();
        }

        private void btnSave_Click(object? sender, EventArgs e)
        {
            if (_saved)
                return;

            string name = txtName.Text.Trim();

            if (string.IsNullOrWhiteSpace(name))
            {
                MessageBox.Show("Введите имя игрока.");
                return;
            }

            try
            {
                using var conn = new SqlConnection(ConnString);
                conn.Open();

                using var cmd = conn.CreateCommand();

                cmd.CommandText = @"
INSERT INTO dbo.sessions (name, duration_seconds)
VALUES (@name, @duration)";

                cmd.Parameters.Add("@name", SqlDbType.NVarChar, 100).Value = name;
                cmd.Parameters.Add("@duration", SqlDbType.Int).Value =
                    (int)_finalTime.TotalSeconds;

                cmd.ExecuteNonQuery();

                _state.PlayerName = name;
                _saved = true;
                btnSave.Enabled = false;

                MessageBox.Show(
                    "Результат успешно сохранён!",
                    "Песнь цикад",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information
                );
            }
            catch (SqlException ex)
            {
                MessageBox.Show(
                    "Не удалось сохранить результат:\n" + ex.Message,
                    "Ошибка базы данных",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error
                );
            }
        }

        private const int LogW = 640, LogH = 366, Margin = 36, TitleH = 76;
        private const int YTime = 94, YSection = 148, YName = 186, YHint = 238, YButtons = 300, ButtonH = 38;

        private float _k = 1f;
        private Font _fTitle = null!, _fTime = null!, _fSection = null!, _fField = null!, _fHint = null!, _fButton = null!;
        private readonly HudButton btnClose = new();

        private int S(int v) => (int)Math.Round(v * _k);

        private void ApplyGameStyle()
        {
            _k = DeviceDpi / 96f;

            AutoScaleMode = AutoScaleMode.None;
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            KeyPreview = true;
            DoubleBuffered = true;
            BackColor = Color.FromArgb(40, 10, 24);
            ClientSize = new Size(S(LogW), S(LogH));

            _fTitle = new Font("Georgia", 22F, FontStyle.Regular, GraphicsUnit.Point, 204);
            _fTime = new Font("Georgia", 18F, FontStyle.Regular, GraphicsUnit.Point, 204);
            _fSection = new Font("Georgia", 13F, FontStyle.Bold, GraphicsUnit.Point, 204);
            _fField = new Font("Georgia", 14F, FontStyle.Regular, GraphicsUnit.Point, 204);
            _fHint = new Font("Georgia", 10F, FontStyle.Italic, GraphicsUnit.Point, 204);
            _fButton = new Font("Georgia", 12F, FontStyle.Regular, GraphicsUnit.Point, 204);

            lblTitle.Visible = false;
            lblTime.Visible = false;

            int contentW = LogW - 2 * Margin;

            txtName.Font = _fField;
            txtName.BorderStyle = BorderStyle.FixedSingle;
            txtName.BackColor = Color.FromArgb(52, 16, 32);
            txtName.ForeColor = Color.White;
            txtName.TextAlign = HorizontalAlignment.Center;
            txtName.Bounds = new Rectangle(S(Margin), S(YName), S(contentW), S(34));

            btnSave.Font = _fButton;
            btnSave.Bounds = new Rectangle(S(LogW - Margin - 220), S(YButtons), S(220), S(ButtonH));

            btnClose.Text = "Закрыть";
            btnClose.Font = _fButton;
            btnClose.Bounds = new Rectangle(S(LogW - Margin - 220 - 12 - 120), S(YButtons), S(120), S(ButtonH));
            btnClose.Click += (s, e) => Close();
            Controls.Add(btnClose);

            ActiveControl = txtName;

            FormClosed += (s, e) =>
            {
                _fTitle.Dispose(); _fTime.Dispose(); _fSection.Dispose();
                _fField.Dispose(); _fHint.Dispose(); _fButton.Dispose();
            };
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Escape) { Close(); e.Handled = true; }
            base.OnKeyDown(e);
        }

        // Окно без рамки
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

        private void DrawBackgroundImageWithLayout(Graphics g, Image img, Rectangle bounds)
        {
            switch (BackgroundImageLayout)
            {
                case ImageLayout.Center:
                    {
                        int x = bounds.X + (bounds.Width - img.Width) / 2;
                        int y = bounds.Y + (bounds.Height - img.Height) / 2;
                        g.DrawImage(img, new Rectangle(x, y, img.Width, img.Height));
                        break;
                    }
                case ImageLayout.Zoom:
                    {
                        float ratioW = (float)bounds.Width / img.Width;
                        float ratioH = (float)bounds.Height / img.Height;
                        float ratio = Math.Min(ratioW, ratioH);

                        int w = (int)Math.Round(img.Width * ratio);
                        int h = (int)Math.Round(img.Height * ratio);
                        int x = bounds.X + (bounds.Width - w) / 2;
                        int y = bounds.Y + (bounds.Height - h) / 2;
                        g.DrawImage(img, new Rectangle(x, y, w, h));
                        break;
                    }
                case ImageLayout.Tile:
                    {
                        using var brush = new TextureBrush(img, WrapMode.Tile);
                        g.FillRectangle(brush, bounds);
                        break;
                    }
                case ImageLayout.Stretch:
                default:
                    {
                        g.DrawImage(img, bounds);
                        break;
                    }
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var g = e.Graphics;
            UiPaint.Setup(g);

            var rect = ClientRectangle;
            if (BackgroundImage != null)
            {
                DrawBackgroundImageWithLayout(g, BackgroundImage, rect);
            }
            else
            {
                using var bg = new LinearGradientBrush(rect, Color.FromArgb(82, 26, 46), Color.FromArgb(30, 9, 22), 90f);
                g.FillRectangle(bg, rect);
            }

            // Фильтр затемнения фона (меняйте первое число 0..255 для регулировки яркости)
            using (var overlay = new SolidBrush(Color.FromArgb(110, 10, 4, 14)))
            {
                g.FillRectangle(overlay, rect);
            }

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

            // Заголовок
            string title = lblTitle.Text;
            var ts = g.MeasureString(title, _fTitle);
            float tx = (Width - ts.Width) / 2f, ty = S(24);
            DrawShadowed(g, title, _fTitle, Color.White, tx, ty);
            using (var red = new SolidBrush(UiPaint.Red))
            {
                float cy = ty + ts.Height / 2f;
                UiPaint.Diamond(g, red, tx - 22 * _k, cy, 7 * _k);
                UiPaint.Diamond(g, red, tx + ts.Width + 22 * _k, cy, 7 * _k);
            }

            float dy = S(TitleH);
            using (var line = new Pen(Color.FromArgb(110, UiPaint.Pale), 1f))
            {
                g.DrawLine(line, S(Margin), dy, Width / 2f - 14 * _k, dy);
                g.DrawLine(line, Width / 2f + 14 * _k, dy, Width - S(Margin), dy);
            }
            using (var gem = new SolidBrush(UiPaint.Gold))
                UiPaint.Diamond(g, gem, Width / 2f, dy, 6 * _k);

            // Время прохождения
            string time = lblTime.Text;
            float tw = g.MeasureString(time, _fTime).Width;
            DrawShadowed(g, time, _fTime, UiPaint.Gold, (Width - tw) / 2f, S(YTime));

            // Имя игрока
            DrawSection(g, "Имя игрока", YSection);
            using (var hb = new SolidBrush(Color.White))
                g.DrawString("Введите имя и сохраните результат: он попадёт в таблицу лидеров.",
                    _fHint, hb, S(Margin), S(YHint));
        }

        private void FormResult_Load(object sender, EventArgs e)
        {

        }
    }
}