using Microsoft.Data.SqlClient;
using System;
using System.Data;
using System.Drawing;
using System.Windows.Forms;
using System.Xml.Linq;

namespace thecicadassong
{
    public partial class FormResult : Form
    {
        private readonly GameState _state;
        private readonly TimeSpan _finalTime;
        private bool _saved;

        // Используй безопасное хранение данных подключения.
        // Не помещай пароль SQL Server в распространяемый клиентский exe.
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
    }
}