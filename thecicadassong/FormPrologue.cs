
using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace thecicadassong
{
    public partial class FormPrologue : Form
    {
        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            base.OnFormClosed(e);

            if (Application.OpenForms.Cast<Form>().All(f => !f.Visible))
                Application.Exit();
        }

        private GameState _state;

        private int brightness = 0;
        private bool fadingIn = true;

        private const int Step = 3;

        public FormPrologue() : this(new GameState()) { }

        public FormPrologue(GameState state)
        {
            InitializeComponent();

            _state = state ?? new GameState();
            // Текст вступительной заставки
            prologue_text.Text = "Глава 1. Легенда Золотой Ведьмы";

            // Настройка отображения
            prologue_text.Size = new Size(750, 80);
            prologue_text.TextAlign = ContentAlignment.MiddleCenter;
            prologue_text.Font = new Font("Georgia", 22, FontStyle.Bold);

            // Располагаем текст в центре формы
            prologue_text.Location = new Point(
                (ClientSize.Width - prologue_text.Width) / 2,
                (ClientSize.Height - prologue_text.Height) / 2
            );
            // Загружаем фоновое изображение
            string bgPath = Path.Combine(
                AppContext.BaseDirectory,
                "Assets",
                "bg",
                "prologue_background.png"
            );

            if (File.Exists(bgPath))
            {
                using var stream = File.OpenRead(bgPath);
                using var image = Image.FromStream(stream);

                BackgroundImage = new Bitmap(image);
                BackgroundImageLayout = ImageLayout.Stretch;
            }
            else
            {
                MessageBox.Show(
                    "Не удалось найти фоновое изображение:\n" + bgPath,
                    "Ошибка загрузки"
                );
            }

            // Настраиваем текст
            prologue_text.BackColor = Color.Transparent;
            prologue_text.ForeColor = Color.Black;
        }

        private void FormPrologue_Load(object sender, EventArgs e)
        {
            timer1.Start();
        }

        private void timer1_Tick(object sender, EventArgs e)
        {
            if (fadingIn)
            {
                brightness += Step;

                if (brightness >= 255)
                {
                    brightness = 255;
                    fadingIn = false;

                    timer1.Stop();

                    _ = HoldThenFadeOut();
                }
            }
            else
            {
                brightness -= Step;

                if (brightness <= 0)
                {
                    brightness = 0;

                    timer1.Stop();

                    // Переход к игровой сцене
                    Transition.Open("chapter1", _state, this);
                    return;
                }
            }

            prologue_text.ForeColor = Color.FromArgb(
                brightness,
                brightness,
                brightness
            );
        }

        private async Task HoldThenFadeOut()
        {
            await Task.Delay(4000);

            if (!IsDisposed && !Disposing)
                timer1.Start();
        }
    }
}
