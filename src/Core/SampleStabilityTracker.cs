using System;

namespace ConCon.Core
{
    internal sealed class SampleStabilityTracker
    {
        private const double MinActiveBytesPerSec = 128.0;
        private const double SlowCeilingBytesPerSec = 32.0 * 1024.0;
        private const double ConstantToleranceRatio = 0.06;
        private const double ConstantMinBandBytesPerSec = 1024.0;
        private const double PeakCapRatio = 0.92;
        private const double PeakMinBytesPerSec = 128.0 * 1024.0;
        private const double HoldDurationSeconds = 5.0;
        private const double CooldownSeconds = 60.0;

        private double _slowStart = -1.0;
        private double _constStart = -1.0;
        private double _constAnchor;
        private double _sessionPeak;
        private double _lastTriggerTime = -1.0;

        public bool Record(SpeedSample sample, double nowSeconds)
        {
            if (sample == null || !sample.IsConnected)
            {
                ResetStreaks();
                return false;
            }

            double speed = Math.Max(sample.UploadBytesPerSec, sample.DownloadBytesPerSec);
            if (speed < MinActiveBytesPerSec)
            {
                ResetStreaks();
                return false;
            }

            if (speed > _sessionPeak)
            {
                _sessionPeak = speed;
            }

            if (speed <= SlowCeilingBytesPerSec)
            {
                if (_slowStart < 0.0)
                {
                    _slowStart = nowSeconds;
                }
            }
            else
            {
                _slowStart = -1.0;
            }

            if (_constAnchor <= 0.0)
            {
                _constAnchor = speed;
                _constStart = nowSeconds;
            }
            else
            {
                double band = Math.Max(_constAnchor * ConstantToleranceRatio, ConstantMinBandBytesPerSec);
                bool withinBand = Math.Abs(speed - _constAnchor) <= band;
                bool atPeak = (_sessionPeak >= PeakMinBytesPerSec && speed >= _sessionPeak * PeakCapRatio);
                if (!withinBand && !atPeak)
                {
                    _constAnchor = speed;
                    _constStart = nowSeconds;
                }
            }

            bool slowHeld = (_slowStart >= 0.0 && (nowSeconds - _slowStart) >= HoldDurationSeconds);
            bool constHeld = (_constStart >= 0.0 && (nowSeconds - _constStart) >= HoldDurationSeconds);
            bool cooldownReady = (_lastTriggerTime < 0.0 || (nowSeconds - _lastTriggerTime) >= CooldownSeconds);

            if ((slowHeld || constHeld) && cooldownReady)
            {
                _lastTriggerTime = nowSeconds;
                ResetStreaks();
                return true;
            }

            return false;
        }

        public void Reset()
        {
            ResetStreaks();
            _sessionPeak = 0.0;
        }

        private void ResetStreaks()
        {
            _slowStart = -1.0;
            _constStart = -1.0;
            _constAnchor = 0.0;
        }
    }
}
