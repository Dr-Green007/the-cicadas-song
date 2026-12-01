
namespace thecicadassong
{
    public class DevelopersForm : Form
    {
        public DevelopersForm()
        {
            Text = "О разработчиках";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent;

            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;

            ClientSize = new Size(560, 430);

            BackColor = Color.FromArgb(17, 20, 35);
            ForeColor = Color.White;

            // Заголовок
            var title = new Label
            {
                Text = "О РАЗРАБОТЧИКАХ",
                Font = new Font("Georgia", 22, FontStyle.Bold),
                ForeColor = Color.FromArgb(235, 195, 105),
                TextAlign = ContentAlignment.MiddleCenter,
                Location = new Point(20, 20),
                Size = new Size(520, 45)
            };

            // Название игры
            var subtitle = new Label
            {
                Text = "Umineko The Cicadas' Song",
                Font = new Font("Georgia", 13, FontStyle.Italic),
                ForeColor = Color.Gainsboro,
                TextAlign = ContentAlignment.MiddleCenter,
                Location = new Point(20, 68),
                Size = new Size(520, 30)
            };

            Controls.Add(title);
            Controls.Add(subtitle);

            // Список участников команды
            var members = new (string Name, string Role)[]
            {
                ("Алексей Шахно", "Руководитель проекта"),
                ("Артём Бабкин и Раззоков Фаррух", "Программирование"),
                ("Пуссе Александр", "Сценарий и диалоги"),
                ("Пуссе Александр", "Дизайн и графика")
            };

            int y = 115;

            foreach (var member in members)
            {
                var card = new Panel
                {
                    Location = new Point(55, y),
                    Size = new Size(450, 53),
                    BackColor = Color.FromArgb(31, 36, 55)
                };

                var name = new Label
                {
                    Text = member.Name,
                    Font = new Font("Georgia", 11, FontStyle.Bold),
                    ForeColor = Color.White,
                    Location = new Point(15, 7),
                    Size = new Size(420, 21)
                };

                var role = new Label
                {
                    Text = member.Role,
                    Font = new Font("Georgia", 9),
                    ForeColor = Color.FromArgb(220, 190, 120),
                    Location = new Point(15, 29),
                    Size = new Size(420, 18)
                };

                card.Controls.Add(name);
                card.Controls.Add(role);

                Controls.Add(card);

                y += 62;
            }

            // Кнопка закрытия
            var close = new Button
            {
                Text = "Закрыть",
                Font = new Font("Georgia", 11),
                BackColor = Color.FromArgb(170, 125, 55),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Location = new Point(205, 375),
                Size = new Size(150, 38),
                DialogResult = DialogResult.OK
            };

            close.FlatAppearance.BorderSize = 0;

            Controls.Add(close);

            AcceptButton = close;
            CancelButton = close;
        }
    }
}
