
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
        private string _nextSceneId = "chapter1";

        private int brightness = 0;
        private bool fadingIn = true;

        private const int Step = 3;
        public FormPrologue() : this(new GameState()) { }

public FormPrologue(GameState state)
    : this(
        state,
        "Глава 1. Легенда Золотой Ведьмы",
        "chapter1",
        "prologue_background.png")
{
}

public FormPrologue(
    GameState state,
    string chapterTitle,
    string nextSceneId,
    string backgroundFileName)
{
            InitializeComponent();

            _state = state ?? new GameState();
            _nextSceneId = nextSceneId;

            // Текст заставки
            prologue_text.Text = chapterTitle;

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
     backgroundFileName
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
                    "Не удалось найти изображение заставки:\n" + bgPath,
                    "Ошибка загрузки"
                );
            }

            // Настраиваем текст
            prologue_text.BackColor = Color.Transparent;
            prologue_text.ForeColor = Color.Black;

            DisplaySettings.Attach(this);
        }

        private float _titleScale = -1f;

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (prologue_text == null) return;

            float k = DisplaySettings.ScaleOf(this);
            if (Math.Abs(k - _titleScale) > 0.01f)
            {
                _titleScale = k;
                var old = prologue_text.Font;
                prologue_text.Font = new Font("Georgia", 22 * k, FontStyle.Bold);
                old.Dispose();
            }
            prologue_text.Location = new Point(
                (ClientSize.Width - prologue_text.Width) / 2,
                (ClientSize.Height - prologue_text.Height) / 2);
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
                    Transition.Open(_nextSceneId, _state, this);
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
