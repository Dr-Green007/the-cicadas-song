using System;
using System.Diagnostics;

namespace thecicadassong
{
    public class GameClock
    {
        private readonly Stopwatch _stopwatch = new Stopwatch();

        public void Start()
        {
            if (!_stopwatch.IsRunning)
                _stopwatch.Start();
        }

        public void Stop()
        {
            _stopwatch.Stop();
        }

        public TimeSpan Elapsed => _stopwatch.Elapsed;

        public void Reset()
        {
            _stopwatch.Reset();
        }
    }
}