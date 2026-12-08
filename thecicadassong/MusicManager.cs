
using NAudio.Wave;
using System;
using System.IO;
using System.Windows.Forms;

namespace thecicadassong
{
    // Зацикливание звука
    public class LoopStream : WaveStream
    {
        private readonly WaveStream _source;

        public LoopStream(WaveStream source)
        {
            _source = source;
        }

        public override WaveFormat WaveFormat => _source.WaveFormat;
        public override long Length => _source.Length;

        public override long Position
        {
            get => _source.Position;
            set => _source.Position = value;
        }

        public override int Read(byte[] buffer, int offset, int count)
        {
            int total = 0;

            while (total < count)
            {
                int read = _source.Read(
                    buffer, offset + total, count - total);

                if (read == 0)
                {
                    if (_source.Position == 0)
                        break;

                    _source.Position = 0;
                }

                total += read;
            }

            return total;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
                _source.Dispose();

            base.Dispose(disposing);
        }
    }

    public static class MusicManager
    {
        private static WaveOutEvent? _output;
        private static LoopStream? _loop;
        private static string? _currentTrack;

        private static int _volume = 70;
        private static bool _muted = false;

        public static int Volume
        {
            get => _volume;
            set
            {
                _volume = Math.Clamp(value, 0, 100);
                Apply();
            }
        }

        public static bool Muted
        {
            get => _muted;
            set
            {
                _muted = value;
                Apply();
            }
        }

        // Главное меню
        public static void PlayMenu()
        {
            PlayResource("menu", () => Properties.Resources.menu);
        }

        // Музыка всех игровых глав
        public static void PlayGame()
        {
            PlayResource("game", () => Properties.Resources.game);
        }

        // Музыка вкладки разработчиков
        public static void PlayDevelopers()
        {
            PlayResource("developers", () => Properties.Resources.developers);
        }

        // Воспроизведение музыки из Resources.resx
        private static void PlayResource(
    string trackName,
    Func<Stream> getResource)
        {
            if (_currentTrack == trackName &&
                _output != null &&
                _output.PlaybackState != PlaybackState.Stopped)
            {
                return;
            }

            Stop();

            try
            {
                Stream resourceStream = getResource();

                var memoryStream = new MemoryStream();
                resourceStream.CopyTo(memoryStream);
                resourceStream.Dispose();

                memoryStream.Position = 0;

                var reader = new WaveFileReader(memoryStream);

                _loop = new LoopStream(reader);

                _output = new WaveOutEvent();
                _output.Init(_loop);

                _currentTrack = trackName;

                Apply();
                _output.Play();
            }
            catch (Exception ex)
            {
                Stop();

                MessageBox.Show(
                    "Не удалось запустить музыку:\n" + ex.Message,
                    "Песнь цикад",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
            }
        }

        public static void Stop()
        {
            try
            {
                _output?.Stop();
            }
            catch { }

            _output?.Dispose();
            _output = null;

            _loop?.Dispose();
            _loop = null;

            _currentTrack = null;
        }

        private static void Apply()
        {
            if (_output != null)
            {
                _output.Volume = _muted
                    ? 0f
                    : _volume / 100f;
            }
        }
    }
}
