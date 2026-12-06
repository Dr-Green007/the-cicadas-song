using System.Text.Json;

namespace thecicadassong
{
    public enum WindowMode { Windowed, Borderless }
    public static class DisplaySettings
    {
        public static readonly Size[] Presets =
        {
            new(1024, 576), new(1280, 720), new(1366, 768), new(1600, 900), new(1920, 1080)
        };

        private sealed class Data
        {
            public int Mode { get; set; }
            public int Width { get; set; }
            public int Height { get; set; }
        }

        private static readonly string FilePath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "TheCicadasSong", "display.json");

        private static readonly Dictionary<Form, Size> Standard = new();

        public static WindowMode Mode { get; private set; } = WindowMode.Windowed;

        public static Size WindowSize { get; private set; } = Size.Empty;

        public static event EventHandler? Changed;

        static DisplaySettings() => Load();

        public static void Set(WindowMode mode, Size size)
        {
            if (mode == Mode && size == WindowSize) return;
            Mode = mode;
            WindowSize = size;
            Save();
            Changed?.Invoke(null, EventArgs.Empty);
        }

        public static void Attach(Form f)
        {
            f.Load += (s, e) =>
            {
                Standard[f] = f.ClientSize;
                Apply(f);
            };

            EventHandler onChanged = (s, e) => Apply(f);
            Changed += onChanged;
            f.FormClosed += (s, e) =>
            {
                Changed -= onChanged;
                Standard.Remove(f);
            };
        }

        public static float ScaleOf(Form f)
        {
            if (!Standard.TryGetValue(f, out var std) || std.Height <= 0) return 1f;
            return Math.Clamp((float)f.ClientSize.Height / std.Height, 1f, 3f);
        }

        private static void Apply(Form f)
        {
            if (f.IsDisposed || f.Disposing || !Standard.TryGetValue(f, out var std)) return;

            var screen = Screen.FromControl(f);

            if (f.WindowState != FormWindowState.Normal) f.WindowState = FormWindowState.Normal;
            f.StartPosition = FormStartPosition.Manual;
            f.MaximizeBox = false;

            if (Mode == WindowMode.Borderless)
            {
                if (f.FormBorderStyle != FormBorderStyle.None)
                    f.FormBorderStyle = FormBorderStyle.None;
                f.Bounds = screen.Bounds;
                return;
            }

            if (f.FormBorderStyle != FormBorderStyle.FixedSingle)
                f.FormBorderStyle = FormBorderStyle.FixedSingle;

            var wa = screen.WorkingArea;
            int frameW = f.Width - f.ClientSize.Width;
            int frameH = f.Height - f.ClientSize.Height;
            var want = WindowSize.IsEmpty ? std : WindowSize;

            int w = Math.Min(want.Width, wa.Width - frameW);
            int h = Math.Min(want.Height, wa.Height - frameH);
            f.ClientSize = new Size(w, h);
            f.Location = new Point(
                wa.Left + (wa.Width - f.Width) / 2,
                wa.Top + (wa.Height - f.Height) / 2);
        }

        private static void Load()
        {
            try
            {
                if (!File.Exists(FilePath)) return;
                var d = JsonSerializer.Deserialize<Data>(File.ReadAllText(FilePath));
                if (d == null) return;

                Mode = d.Mode == (int)WindowMode.Borderless ? WindowMode.Borderless : WindowMode.Windowed;
                if (d.Width >= 640 && d.Height >= 360 && d.Width <= 8192 && d.Height <= 8192)
                    WindowSize = new Size(d.Width, d.Height);
            }
            catch { /* битый файл настроек — просто остаются значения по умолчанию */ }
        }

        private static void Save()
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
                var d = new Data { Mode = (int)Mode, Width = WindowSize.Width, Height = WindowSize.Height };
                File.WriteAllText(FilePath, JsonSerializer.Serialize(d));
            }
            catch { /* не получилось сохранить — не страшно, настройка действует до выхода */ }
        }
    }
}
