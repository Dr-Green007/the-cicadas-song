using System.Globalization;
using System.Linq;

namespace thecicadassong
{
    public class FormStory : Form
    {
        private static readonly Dictionary<string, string> NameKeys = new()
        {
            ["Баттлер"] = "battler",
            ["Беатриче"] = "bea",
            ["Джессика"] = "jessica",
            ["Мария"] = "mar",
            ["Роза"] = "ros",
            ["Генджи"] = "gen",
            ["Бернкастель"] = "ber",
            ["Ламбдадельта"] = "lam",
            ["Шаннон"] = "shannon",
            ["Нацухи"] = "natsuhi",
            ["Энджи"] = "enj",
            ["Анге"] = "enj",
            ["Вергилия"] = "wal",
            ["Хидэёси"] = "hid",
            ["Эва"] = "eva",
            ["Краус"] = "kla",
            ["Джордж"] = "geo",
            ["Рудольф"] = "rud",
        };

        private static readonly Dictionary<string, string> TrustNames = new()
        {
            ["Maria"] = "Мария",
            ["Jessica"] = "Джессика",
            ["Rosa"] = "Роза",
            ["George"] = "Джордж",
            ["Shannon"] = "Шаннон",
            ["Genji"] = "Генджи",
            ["Virgilia"] = "Вергилия",
            ["Ange"] = "Анге",
            ["Rudolf"] = "Рудольф",
        };

        private readonly GameState _state;
        private string _chapterId;
        private StoryScript _script = new();
        private readonly StageView _stage = new();
        private readonly DialogBox _dialog = new();
        private readonly Label _hud = new();
        private readonly Label _toast = new();
        private readonly System.Windows.Forms.Timer _toastTimer = new() { Interval = 3500 };
        private readonly List<HudButton> _choiceButtons = new();
        private readonly List<HudButton> _hudButtons = new();
        private HudScaler? _scaler;
        private Node? _choiceNode;
        private int _pos;
        private bool _waitingChoice;
        private bool _skipToChoice;
        private bool _ending;

        // Убирает мерцание
        protected override CreateParams CreateParams
        {
            get
            {
                var cp = base.CreateParams;
                cp.ExStyle |= 0x02000000;   // WS_EX_COMPOSITED
                return cp;
            }
        }

        public FormStory() : this(new GameState(), "chapter1") { }

        public FormStory(GameState state, string chapterId = "chapter1")
        {
            _state = state ?? new GameState();
            _chapterId = chapterId;

            Text = "Песнь цикад";
            ClientSize = new Size(1162, 654);
            BackColor = Color.Black;
            DoubleBuffered = true;
            KeyPreview = true;

            BuildUi();

            var path = Path.Combine(AppContext.BaseDirectory, "Assets", "story", chapterId + ".txt");
            try
            {
                _script = StoryScript.Load(path);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Не удалось прочитать сценарий:\n{path}\n\n{ex.Message}",
                    "Песнь цикад", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        // интерфейс
        private void BuildUi()
        {
            _stage.Dock = DockStyle.Fill;
            Controls.Add(_stage);

            _dialog.Font = new Font("Georgia", 19F, FontStyle.Regular, GraphicsUnit.Point, 204);
            _dialog.Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            _dialog.Size = new Size(1162, 220);
            _dialog.Location = new Point(0, 413);
            _dialog.Click += (s, e) => Advance();
            _stage.Click += (s, e) => Advance();
            _stage.Controls.Add(_dialog);

            AddHud("Сохранить", 530, (s, e) => SaveUi.Save(_state));
            AddHud("Загрузить", 650, (s, e) => LoadFromSave());
            AddHud("Настройки", 770, (s, e) =>
            {
                using var f = new SettingsForm();
                f.ShowDialog(this);
            });
            AddHud("Пропустить", 890, (s, e) => SkipToChoice());
            AddHud("В меню", 1010, (s, e) => ToMenu());

            _hud.AutoSize = true;
            _hud.BackColor = Color.FromArgb(140, 0, 0, 0);
            _hud.ForeColor = Color.White;
            _hud.Font = new Font("Georgia", 11F, FontStyle.Regular, GraphicsUnit.Point, 204);
            _hud.Padding = new Padding(8, 4, 8, 4);
            _hud.Location = new Point(12, 12);
            _stage.Controls.Add(_hud);

            _toast.AutoSize = true;
            _toast.BackColor = Color.FromArgb(140, 0, 0, 0);
            _toast.ForeColor = Color.FromArgb(255, 214, 120);
            _toast.Font = new Font("Georgia", 10F, FontStyle.Italic, GraphicsUnit.Point, 204);
            _toast.Padding = new Padding(8, 3, 8, 3);
            _toast.Location = new Point(12, 48);
            _toast.Visible = false;
            _stage.Controls.Add(_toast);

            _toastTimer.Tick += (s, e) => { _toast.Visible = false; _toastTimer.Stop(); };

            var scaler = new HudScaler(this, _dialog, _hudButtons, new[] { _hud, _toast });
            _scaler = scaler;
            Load += (s, e) => scaler.Capture();
            DisplaySettings.Attach(this);
            Load += (s, e) => scaler.Apply();

            KeyDown += OnKey;
        }

        private void AddHud(string text, int x, EventHandler onClick)
        {
            var b = new HudButton
            {
                Text = text,
                Font = new Font("Georgia", 11F, FontStyle.Regular, GraphicsUnit.Point, 204),
                Location = new Point(x, 12),
                Size = new Size(120, 36),
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
            };
            b.Click += onClick;
            _stage.Controls.Add(b);
            _hudButtons.Add(b);
        }

        private void OnKey(object? sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter)
            {
                Advance();
                e.Handled = true;
                e.SuppressKeyPress = true;
            }
            else if (_waitingChoice && e.KeyCode >= Keys.D1 && e.KeyCode <= Keys.D9)
            {
                Choose(e.KeyCode - Keys.D1);   // клавиши 1, 2, 3 выбирают ответ
                e.Handled = true;
            }
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            Start();
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            _scaler?.Apply();
            LayoutChoices();
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            base.OnFormClosed(e);
            if (Application.OpenForms.Cast<Form>().All(f => !f.Visible))
                Application.Exit();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) _toastTimer.Dispose();
            base.Dispose(disposing);
        }

        //запуск и загрузка
        private void Start()
        {
            UpdateHud();

            bool resume = _state.CurrentSceneId == _chapterId && _state.Pos > 0 && _script.Nodes.Count > 0;
            if (resume)
            {
                if (!string.IsNullOrEmpty(_state.Bg)) _stage.SetBackground(_state.Bg, false);
                RestoreSprite(_state.SprL);
                RestoreSprite(_state.SprR);

                _pos = Math.Min(_state.Pos, _script.Nodes.Count - 1);
                var n = _script.Nodes[_pos];
                if (n.IsBlocking) ShowNode(n);
                else Run();
            }
            else
            {
                _state.CurrentSceneId = _chapterId;
                _pos = 0;
                Run();
            }
        }

        private void RestoreSprite(string value)
        {
            if (string.IsNullOrEmpty(value)) return;
            var parts = value.Split(':');
            if (parts.Length == 2) _stage.ShowSprite(parts[0], parts[1]);
        }

        private void Run()
        {
            var nodes = _script.Nodes;
            int guard = 0;
            while (guard++ < 10000)
            {
                if (_pos < 0 || _pos >= nodes.Count) { EndChapter(); return; }

                var n = nodes[_pos];

                if (n.IsBlocking)
                {
                    if (_skipToChoice && n.Kind != Op.Choice)
                    {
                        _pos++;
                        continue;
                    }

                    _skipToChoice = false;
                    ShowNode(n);
                    return;
                }

                switch (n.Kind)
                {
                    case Op.Bg: ChangeBackground(n.Text); _pos++; break;
                    case Op.Clear: ClearSprites(); _pos++; break;
                    case Op.Show: ShowSprite(n.Who, n.Pose, n.Text); _pos++; break;
                    case Op.Hide: HideSprite(n.Who); _pos++; break;
                    case Op.Fx: ApplyFx(n.Text); _pos++; break;
                    case Op.Jump: _pos = n.Target; break;
                    case Op.Cond:
                        _state.Flags.TryGetValue(n.Who, out int flagValue);
                        if (flagValue == Num(n.Text)) _pos++; else _pos = n.Target;
                        break;
                    case Op.If:
                        _pos = EvaluateCondition(n.Text) ? _pos + 1 : n.Target;
                        break;
                    case Op.End: EndChapter(); return;
                    default: _pos++; break;
                }
            }
        }

        private void ShowNode(Node n)
        {
            _state.CurrentSceneId = _chapterId;
            _state.Pos = _pos;
            _waitingChoice = false;

            switch (n.Kind)
            {
                case Op.Say:
                    _dialog.Theme = 0;
                    if (NameKeys.TryGetValue(n.Who, out var spriteKey))
                    {
                        ShowSprite(spriteKey, string.IsNullOrEmpty(n.Pose) ? "default" : n.Pose);
                        _stage.Speaker = spriteKey;
                    }
                    else
                    {
                        _stage.Speaker = "_other";
                    }
                    _dialog.SetMessage(n.Who, n.Text);
                    break;

                case Op.Narr:
                    _dialog.Theme = 0;
                    _stage.Speaker = "";
                    _dialog.SetMessage("", n.Text);
                    break;

                case Op.Thought:
                    _dialog.Theme = 4;
                    _stage.Speaker = "";
                    _dialog.SetMessage("", n.Text);
                    break;

                case Op.Poem:
                    _dialog.Theme = 2;
                    _stage.Speaker = "";
                    _dialog.SetMessage("", n.Text);
                    break;

                case Op.System:
                    _dialog.Theme = 2;
                    _stage.Speaker = "";
                    _dialog.SetMessage("", "[ " + n.Text + " ]");
                    break;

                case Op.Board:
                    _dialog.Theme = 1;
                    _stage.Speaker = "";
                    _dialog.SetMessage("Взгляд доски", n.Text);
                    break;

                case Op.Loc:
                    _dialog.Theme = 3;
                    _stage.Speaker = "";
                    _dialog.SetMessage("", n.Text);
                    break;

                case Op.Choice:
                    ShowChoice(n);
                    break;

                case Op.Red:
                    _dialog.Theme = 5;
                    _stage.Speaker = "";
                    _dialog.SetMessage("КРАСНАЯ ПРАВДА", n.Text);
                    break;

                case Op.Blue:
                    _dialog.Theme = 6;
                    _stage.Speaker = "";
                    _dialog.SetMessage("СИНЯЯ ПРАВДА", n.Text);
                    break;
            }
        }

        // ДАЛЬШЕ (клик, пробел, Enter)
        private void Advance()
        {
            if (_waitingChoice || _script.Nodes.Count == 0) return;

            if (_dialog.IsTyping)
            {
                _dialog.Complete();
                return;
            }

            _pos++;
            Run();
        }
        // Пропуск текста до ближайшего выбора
        private void SkipToChoice()
        {
            if (_waitingChoice || _script.Nodes.Count == 0 || _ending)
                return;

            _skipToChoice = true;
            Run();
        }

        //сцена
        private void ChangeBackground(string name)
        {
            if (name == _state.Bg) return;
            ClearSprites();
            _state.Bg = name;
            _stage.SetBackground(name);
        }

        private void ShowSprite(string key, string pose, string position = "")
        {
            _stage.ShowSprite(key, pose, position);
            SetStateSprite(key, pose);
        }

        private void HideSprite(string key)
        {
            _stage.HideSprite(key);
            SetStateSprite(key, null);
        }

        private void ClearSprites()
        {
            _stage.ClearSprites();
            _state.SprL = "";
            _state.SprR = "";
        }

        private void SetStateSprite(string key, string? pose)
        {
            string value = pose == null ? "" : key + ":" + pose;
            if (key == "battler") _state.SprL = value;
            else _state.SprR = value;
        }

        //выбор
        private void ShowChoice(Node n)
        {
            _dialog.Theme = 2;
            _stage.Speaker = "";
            _dialog.SetMessage("Выбор", n.Text);

            ClearChoiceButtons();
            _choiceNode = n;

            for (int i = 0; i < n.Options.Count; i++)
            {
                int idx = i;
                float k = DisplaySettings.ScaleOf(this);
                var b = new HudButton
                {
                    Text = $"{i + 1}.  {n.Options[i]}",
                    Font = new Font("Georgia", 13F * k, FontStyle.Regular, GraphicsUnit.Point, 204),
                    Size = new Size((int)(640 * k), (int)(46 * k)),
                };
                b.Click += (s, e) => Choose(idx);
                _stage.Controls.Add(b);
                b.BringToFront();
                _choiceButtons.Add(b);
            }

            _waitingChoice = true;
            LayoutChoices();
        }

        private void Choose(int idx)
        {
            if (!_waitingChoice || _choiceNode == null) return;
            if (idx < 0 || idx >= _choiceNode.Targets.Count) return;

            var n = _choiceNode;
            ClearChoiceButtons();
            _choiceNode = null;
            _waitingChoice = false;

            _pos = n.Targets[idx];
            Run();
        }

        private void ClearChoiceButtons()
        {
            foreach (var b in _choiceButtons)
            {
                _stage.Controls.Remove(b);
                b.Dispose();
            }
            _choiceButtons.Clear();
        }

        private void LayoutChoices()
        {
            int count = _choiceButtons.Count;
            if (count == 0) return;

            float k = DisplaySettings.ScaleOf(this);
            int h = (int)(46 * k), gap = (int)(12 * k);
            int total = count * h + (count - 1) * gap;
            int areaTop = (int)(70 * k), areaBottom = _dialog.Top - 10;
            int y = Math.Max(areaTop, areaTop + (areaBottom - areaTop - total) / 2);

            foreach (var b in _choiceButtons)
            {
                b.Size = new Size((int)(640 * k), h);
                b.Location = new Point((_stage.Width - b.Width) / 2, y);
                y += h + gap;
            }
        }

        //параметры
        private static int Num(string s) =>
     int.TryParse(s, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var v) ? v : 0;

        // Проверка групп условий
        private bool EvaluateCondition(string expression)
        {
            var orGroups = expression.Split(
                new[] { "||" },
                StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries
            );

            foreach (string orGroup in orGroups)
            {
                var andParts = orGroup.Split(
                    new[] { "&&" },
                    StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries
                );

                bool allTrue = andParts.Length > 0 &&
                               andParts.All(EvaluateSimpleCondition);

                if (allTrue)
                    return true;
            }

            return false;
        }

        // Проверка одного условия
        private bool EvaluateSimpleCondition(string expression)
        {
            var match = System.Text.RegularExpressions.Regex.Match(
                expression,
                @"^\s*(will|faith|theories)\s*(>=|<=|==|!=|>|<)\s*(-?\d+)\s*$",
                System.Text.RegularExpressions.RegexOptions.IgnoreCase
            );

            if (!match.Success)
                return false;

            int actual = match.Groups[1].Value.ToLowerInvariant() switch
            {
                "will" => _state.Will,
                "faith" => _state.Faith,
                "theories" => _state.Theories,
                _ => 0
            };

            string op = match.Groups[2].Value;
            int expected = Num(match.Groups[3].Value);

            return op switch
            {
                ">" => actual > expected,
                "<" => actual < expected,
                ">=" => actual >= expected,
                "<=" => actual <= expected,
                "==" => actual == expected,
                "!=" => actual != expected,
                _ => false
            };
        }

        private static string Fmt(int d) => d >= 0 ? "+" + d : "−" + Math.Abs(d);

        private void ApplyFx(string arg)
        {
            var shown = new List<string>();

            foreach (var item in arg.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                var t = item.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                if (t.Length < 2) continue;

                switch (t[0].ToLowerInvariant())
                {
                    case "will":
                        {
                            int d = Num(t[1]);
                            _state.Will = Math.Max(1, _state.Will + d);   // воля не ниже 1
                            shown.Add("Воля " + Fmt(d));
                            break;
                        }
                    case "faith":
                        {
                            int d = Num(t[1]);
                            _state.Faith += d;
                            shown.Add("Вера " + Fmt(d));
                            break;
                        }
                    case "theories":
                        {
                            int d = Num(t[1]);
                            _state.Theories += d;
                            shown.Add("Теории " + Fmt(d));
                            break;
                        }
                    case "q":
                        {
                            int q = Num(t[1]);
                            if (!_state.OpenQuestions.Contains(q)) _state.OpenQuestions.Add(q);
                            shown.Add("Журнал вопросов: №" + q);
                            break;
                        }
                    case "flag":
                        {
                            if (t.Length >= 3) _state.Flags[t[1]] = Num(t[2]);
                            break;
                        }
                    case "trust":
                        {
                            if (t.Length >= 3)
                            {
                                var who = t[1];
                                int d = Num(t[2]);
                                _state.Trust[who] = _state.Trust.GetValueOrDefault(who) + d;
                                shown.Add($"Доверие {who} {Fmt(d)}");
                            }
                            break;
                        }
                }

            }

            UpdateHud();
            if (shown.Count > 0) ShowToast(string.Join("   ·   ", shown));
        }

        private void UpdateHud()
        {
            _hud.Text = $"Воля {_state.Will}     Вера {_state.Faith}     Теории {_state.Theories}";
        }

        private void ShowToast(string text)
        {
            _toast.Text = text;
            _toast.Visible = true;
            _toastTimer.Stop();
            _toastTimer.Start();
        }

        // Загрузка следующей главы без создания новой формы
        private void LoadChapterInSameForm(string chapterId)
        {
            string path = Path.Combine(
                AppContext.BaseDirectory,
                "Assets", "story", chapterId + ".txt"
            );

            try
            {
                _script = StoryScript.Load(path);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Не удалось загрузить главу:\n{path}\n\n{ex.Message}",
                    "Песнь цикад",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning
                );

                GoToMenu();
                return;
            }

            _chapterId = chapterId;

            _pos = 0;
            _ending = false;
            _waitingChoice = false;
            _choiceNode = null;

            ClearChoiceButtons();
            ClearSprites();

            _state.CurrentSceneId = chapterId;
            _state.Pos = 0;
            _state.Bg = "";

            _stage.Speaker = "";
            _dialog.Theme = 0;
            _dialog.SetMessage("", "");

            _toastTimer.Stop();
            _toast.Visible = false;

            UpdateHud();

            Run();
        }

        // Загрузка сохранения
        private void LoadFromSave()
        {
            var data = SaveUi.PickLoad();

            if (data != null)
                Transition.Open(data.CurrentSceneId, data, this);
        }

        // Выход в меню
        private void ToMenu()
        {
            var ok = MessageBox.Show(
                "Выйти в главное меню? Несохранённый прогресс будет потерян.",
                "Песнь цикад",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question
            );

            if (ok == DialogResult.Yes)
                GoToMenu();
        }

        private void GoToMenu()
        {
            var menu = Application.OpenForms
                .OfType<Form1>()
                .FirstOrDefault();

            if (menu == null || menu.IsDisposed)
                menu = new Form1();

            menu.Show();
            Close();
        }

        // Завершение главы
        private void EndChapter()
        {
            _skipToChoice = false;
            if (_ending) return;

            string? nextChapter = _chapterId switch
            {
                "chapter1" => "chapter2",
                "chapter2" => "chapter3",
                "chapter3" => "chapter4",
                "chapter4" => null,
                _ => null
            };

            // Если есть следующая глава — открываем заставку перехода
            if (nextChapter != null)
            {
                _ending = true;

                string chapterTitle = nextChapter switch
                {
                    "chapter2" => "Глава 2",
                    "chapter3" => "Глава 3",
                    "chapter4" => "Глава 4. Союз Золотой Ведьмы",
                    _ => "Новая глава"
                };

                string backgroundFileName = nextChapter switch
                {
                    "chapter2" => "chapter2_background.png",
                    "chapter3" => "chapter3_background.png",
                    "chapter4" => "chapter4_background.png",
                    _ => "prologue_background.png"
                };

                Transition.Open(
                    "splash",
                    _state,
                    this,
                    chapterTitle,
                    nextChapter,
                    backgroundFileName
                );

                return;
            }

            // Если главы закончились — останавливаем таймер
            _ending = true;

            _state.Clock.Stop();

            TimeSpan finalTime = _state.Clock.Elapsed;

            // Открываем форму результатов
            using (var result = new FormResult(_state, finalTime))
            {
                result.ShowDialog(this);
            }

            GoToMenu();
        }

    }
}
