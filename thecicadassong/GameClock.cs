using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;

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

        public TimeSpan Elapsed => _stopwatch.Elapsed;

        public void Reset()
        {
            _stopwatch.Reset();
        }
    }
}

