using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.ComponentModel;

namespace thecicadassong
{
    public class StageView : Control
    {
        private sealed class Sprite
        {
            public Bitmap Bmp = null!;
            public Rectangle Box; //где в картинке непрозрачные пиксели
        }

        private static readonly string AssetsDir = Path.Combine(AppContext.BaseDirectory, "Assets");

        private static readonly Dictionary<string, (Color Top, Color Bottom)> Palette = new()
        {
            ["pier"] = (Color.FromArgb(40, 90, 140), Color.FromArgb(15, 35, 60)),
            ["hall"] = (Color.FromArgb(70, 40, 30), Color.FromArgb(20, 10, 10)),
            ["lounge"] = (Color.FromArgb(85, 60, 40), Color.FromArgb(25, 16, 12)),
            ["corridor"] = (Color.FromArgb(50, 45, 60), Color.FromArgb(12, 10, 16)),
            ["battler_room"] = (Color.FromArgb(60, 70, 90), Color.FromArgb(18, 20, 28)),
            ["dining"] = (Color.FromArgb(90, 50, 40), Color.FromArgb(24, 12, 12)),
            ["guesthouse"] = (Color.FromArgb(55, 70, 70), Color.FromArgb(14, 20, 22)),
            ["stairs"] = (Color.FromArgb(60, 50, 50), Color.FromArgb(14, 12, 12)),
            ["chapel"] = (Color.FromArgb(50, 30, 80), Color.FromArgb(10, 6, 20)),
            ["purgatory"] = (Color.FromArgb(95, 40, 130), Color.FromArgb(18, 6, 32)),
        };

        private readonly Dictionary<string, Image?> _bgCache = new();
        private readonly Dictionary<string, Sprite?> _spriteCache = new();
        // Пять мест для персонажей
        private readonly (string Key, string Pose)?[] _slots =
            new (string Key, string Pose)?[5];

        // Координаты центров персонажей
        private static readonly float[] SlotCenters =
        {
    0.10f, // крайний слева
    0.30f, // слева
    0.50f, // центр
    0.70f, // справа
    0.90f  // крайний справа
};

        // Названия позиций
        private static readonly string[] SlotNames =
        {
    "farleft",
    "left",
    "center",
    "right",
    "farright"
};
        private readonly System.Windows.Forms.Timer _timer = new() { Interval = 30 };

        private string _bgName = "";
        private Image? _bgImage;
        private Bitmap? _cache;
        private float _fade;
        private string _speaker = "";

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string Speaker
        {
            get => _speaker;
            set { if (_speaker != value) { _speaker = value; Rebuild(); } }
        }

        public StageView()
        {
            SetStyle(ControlStyles.UserPaint |
                     ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw, true);
            BackColor = Color.Black;

            _timer.Tick += (s, e) =>
            {
                _fade -= 0.08f;
                if (_fade <= 0f) { _fade = 0f; _timer.Stop(); }
                Invalidate();
            };
        }

        // ---------- фон ----------
        public void SetBackground(string name, bool fade = true)
        {
            if (name == _bgName && _cache != null) return;
            _bgName = name;
            _bgImage = LoadBg(name);
            Rebuild();
            if (fade) { _fade = 1f; _timer.Start(); }
            Invalidate();
        }

        private Image? LoadBg(string name)
        {
            if (_bgCache.TryGetValue(name, out var cached)) return cached;
            Image? loaded = null;
            foreach (var ext in new[] { ".png", ".jpg", ".jpeg" })
            {
                var path = Path.Combine(AssetsDir, "bg", name + ext);
                if (!File.Exists(path)) continue;
                try
                {
                    using var fs = File.OpenRead(path);
                    using var tmp = Image.FromStream(fs);
                    loaded = new Bitmap(tmp);
                }
                catch { }
                break;
            }
            _bgCache[name] = loaded;
            return loaded;
        }

        // ---------- спрайты ----------

        private static int GetSlotIndex(string position)
        {
            return position.ToLowerInvariant() switch
            {
                "farleft" => 0,
                "left" => 1,
                "center" => 2,
                "right" => 3,
                "farright" => 4,
                _ => -1
            };
        }

        private int FindSpriteSlot(string key)
        {
            for (int i = 0; i < _slots.Length; i++)
            {
                if (_slots[i]?.Key == key)
                    return i;
            }

            return -1;
        }

        private int FindFreeSlot(string key)
        {
            int[] order = key == "battler"
                ? new[] { 1, 0, 2, 3, 4 }
                : new[] { 3, 4, 2, 1, 0 };

            foreach (int i in order)
            {
                if (!_slots[i].HasValue)
                    return i;
            }

            return -1;
        }

        public void ShowSprite(string key, string pose, string position = "")
        {
            int oldSlot = FindSpriteSlot(key);

            int slot = string.IsNullOrWhiteSpace(position)
                ? (oldSlot >= 0 ? oldSlot : FindFreeSlot(key))
                : GetSlotIndex(position);

            if (slot < 0)
                return;

            if (oldSlot >= 0 && oldSlot != slot)
                _slots[oldSlot] = null;

            _slots[slot] = (key, pose);

            Rebuild();
        }

        public void HideSprite(string key)
        {
            int slot = FindSpriteSlot(key);

            if (slot >= 0)
            {
                _slots[slot] = null;
                Rebuild();
            }
        }

        public void ClearSprites()
        {
            for (int i = 0; i < _slots.Length; i++)
                _slots[i] = null;

            Rebuild();
        }

        private Sprite? LoadSprite(string key, string pose)
        {
            string id = key + "_" + pose;
            if (_spriteCache.TryGetValue(id, out var cached)) return cached;

            Sprite? sp = null;
            var path = Path.Combine(AssetsDir, "characters", id + ".png");
            if (File.Exists(path))
            {
                try { sp = BuildSprite(path, key); } catch { }
            }
            else if (pose != "default")
            {
                sp = LoadSprite(key, "default");   // нет такой эмоции: берём обычное лицо
            }
            _spriteCache[id] = sp;
            return sp;
        }

        private static Sprite BuildSprite(string path, string key)
        {
            using var fs = File.OpenRead(path);
            using var raw = Image.FromStream(fs);
            var bmp = new Bitmap(raw.Width, raw.Height, PixelFormat.Format32bppArgb);
            using (var g = Graphics.FromImage(bmp))
                g.DrawImage(raw, 0, 0, raw.Width, raw.Height);

            var data = bmp.LockBits(new Rectangle(0, 0, bmp.Width, bmp.Height),
                ImageLockMode.ReadWrite, PixelFormat.Format32bppArgb);
            int stride = data.Stride;
            var bytes = new byte[stride * bmp.Height];
            Marshal.Copy(data.Scan0, bytes, 0, bytes.Length);

            int minX = int.MaxValue, minY = int.MaxValue, maxX = -1, maxY = -1;
            for (int y = 0; y < bmp.Height; y++)
                for (int x = 0; x < bmp.Width; x++)
                    if (bytes[y * stride + x * 4 + 3] > 16)
                    {
                        if (x < minX) minX = x;
                        if (x > maxX) maxX = x;
                        if (y < minY) minY = y;
                        if (y > maxY) maxY = y;
                    }

            // Нижний край обрезан по пояс: плавно гасим его, чтобы не было резкой линии под плашкой
            if (key != "battler")
            {
                int start = (int)(bmp.Height * 0.75);
                for (int y = start; y < bmp.Height; y++)
                {
                    float f = 1f - (y - start) / (float)(bmp.Height - start);
                    for (int x = 0; x < bmp.Width; x++)
                    {
                        int idx = y * stride + x * 4 + 3;
                        bytes[idx] = (byte)(bytes[idx] * f);
                    }
                }
            }

            Marshal.Copy(bytes, 0, data.Scan0, bytes.Length);
            bmp.UnlockBits(data);

            var box = maxX < minX
                ? new Rectangle(0, 0, bmp.Width, bmp.Height)
                : new Rectangle(minX, minY, maxX - minX + 1, maxY - minY + 1);
            return new Sprite { Bmp = bmp, Box = box };
        }

        // ---------- отрисовка ----------
        private void Rebuild()
        {
            if (Width < 2 || Height < 2) return;
            _cache?.Dispose();
            _cache = new Bitmap(Width, Height, PixelFormat.Format32bppArgb);
            using (var g = Graphics.FromImage(_cache))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                DrawBackground(g);
                for (int i = 0; i < _slots.Length; i++)
                {
                    DrawSlot(g, i);
                }
            }
            Invalidate();
        }

        private void DrawBackground(Graphics g)
        {
            var rect = new Rectangle(0, 0, Width, Height);
            if (_bgImage != null)
            {
                g.DrawImage(_bgImage, rect);
                return;
            }

            var pal = Palette.TryGetValue(_bgName, out var p)
                ? p
                : (Top: Color.FromArgb(40, 40, 50), Bottom: Color.FromArgb(10, 10, 14));

            using (var br = new LinearGradientBrush(rect, pal.Top, pal.Bottom, 90f))
                g.FillRectangle(br, rect);

            // тёмные края
            using var path = new GraphicsPath();
            path.AddEllipse(-Width * 0.25f, -Height * 0.35f, Width * 1.5f, Height * 1.7f);
            using var pgb = new PathGradientBrush(path)
            {
                CenterColor = Color.FromArgb(0, 0, 0, 0),
                SurroundColors = new[] { Color.FromArgb(150, 0, 0, 0) }
            };
            g.FillRectangle(pgb, rect);
        }

        private void DrawSlot(Graphics g, int slot)
        {
            var s = _slots[slot];
            if (s == null) return;
            var sp = LoadSprite(s.Value.Key, s.Value.Pose);
            if (sp == null) return;

            // Считаем количество отображаемых персонажей
            int visibleCount = 0;

            for (int i = 0; i < _slots.Length; i++)
            {
                if (_slots[i].HasValue)
                    visibleCount++;
            }

            // Уменьшаем масштаб при большом количестве персонажей
            float crowdScale = visibleCount switch
            {
                <= 2 => 1.0f,
                3 => 0.90f,
                4 => 0.82f,
                _ => 0.75f
            };

            // Индивидуальный размер Баттлера сохраняется
            float hFactor = s.Value.Key == "battler" ? 1.22f : 0.78f;
            float scale = Height * hFactor * crowdScale / sp.Bmp.Height;
            float drawW = sp.Bmp.Width * scale;
            float drawH = sp.Bmp.Height * scale;
            float cx = Width * SlotCenters[slot];
            float x = cx - (sp.Box.X + sp.Box.Width / 2f) * scale;
            float topOffset = s.Value.Key == "battler" ? 0.04f : 0.065f;

            float y = Height * topOffset - sp.Box.Y * scale;

            bool dim = !string.IsNullOrEmpty(_speaker) && _speaker != s.Value.Key;
            float k = dim ? 0.6f : 1f;
            var m = new ColorMatrix(new float[][]
            {
                new float[] { k, 0, 0, 0, 0 },
                new float[] { 0, k, 0, 0, 0 },
                new float[] { 0, 0, k, 0, 0 },
                new float[] { 0, 0, 0, 1, 0 },
                new float[] { 0, 0, 0, 0, 1 },
            });
            using var attrs = new ImageAttributes();
            attrs.SetColorMatrix(m);
            attrs.SetWrapMode(WrapMode.TileFlipXY);

            var dest = new Rectangle((int)x, (int)y, (int)drawW, (int)drawH);
            g.DrawImage(sp.Bmp, dest, 0, 0, sp.Bmp.Width, sp.Bmp.Height, GraphicsUnit.Pixel, attrs);
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            Rebuild();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            if (_cache != null)
            {
                g.InterpolationMode = InterpolationMode.NearestNeighbor;
                g.PixelOffsetMode = PixelOffsetMode.Half;
                g.DrawImage(_cache, ClientRectangle);
            }
            else g.Clear(Color.Black);

            if (_fade > 0f)
            {
                using var br = new SolidBrush(Color.FromArgb((int)(255 * Math.Min(1f, _fade)), 0, 0, 0));
                g.FillRectangle(br, ClientRectangle);
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _timer.Dispose();
                _cache?.Dispose();
                foreach (var b in _bgCache.Values) b?.Dispose();
                foreach (var s in _spriteCache.Values) s?.Bmp.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
