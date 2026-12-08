using System;

namespace ConCon.Core
{
    internal sealed class SampleStabilityTracker
    {
        private const double SlowFloorBytesPerSec = 2.0 * 1024.0;
        private const double SlowCeilingBytesPerSec = 25.0 * 1024.0;
        private const double RecentActivityBytesPerSec = 80.0 * 1024.0;
        private const double RecentActivityWindowSeconds = 45.0;
        private const double ConstantMinBytesPerSec = 100.0 * 1024.0;
        private const double ConstantToleranceRatio = 0.04;
        private const double PeakCapRatio = 0.94;
        private const double PeakMinBytesPerSec = 512.0 * 1024.0;
        private const double HoldDurationSeconds = 5.0;
        private const double CooldownSeconds = 300.0;
        private const double RearmExitSeconds = 3.0;

        private double _slowStart = -1.0;
        private double _constStart = -1.0;
        private double _constAnchor;
        private double _sessionPeak;
        private double _lastActiveBurstTime = -1.0;
        private double _lastTriggerTime = -1.0;

        private bool _waitingForExit;
        private bool _triggeredBySlow;
        private double _lastTriggerAnchor;
        private double _exitStart = -1.0;

        public bool Record(SpeedSample sample, double nowSeconds)
        {
            double speed = (sample != null && sample.IsConnected)
                ? Math.Max(sample.UploadBytesPerSec, sample.DownloadBytesPerSec)
                : 0.0;

            if (speed > _sessionPeak)
            {
                _sessionPeak = speed;
            }

            if (speed >= RecentActivityBytesPerSec)
            {
                _lastActiveBurstTime = nowSeconds;
            }

            if (_waitingForExit)
            {
                bool stillInCondition;
                if (_triggeredBySlow)
                {
                    stillInCondition = (sample != null && sample.IsConnected &&
                                        speed >= SlowFloorBytesPerSec && speed <= SlowCeilingBytesPerSec);
                }
                else
                {
                    bool nearAnchor = (_lastTriggerAnchor > 0.0 &&
                                       Math.Abs(speed - _lastTriggerAnchor) <= (_lastTriggerAnchor * ConstantToleranceRatio));
                    bool atPeak = (_sessionPeak >= PeakMinBytesPerSec && speed >= _sessionPeak * PeakCapRatio);
                    stillInCondition = (sample != null && sample.IsConnected &&
                                        speed >= ConstantMinBytesPerSec &&
                                        (nearAnchor || atPeak));
                }

                if (stillInCondition)
                {
                    _exitStart = -1.0;
                }
                else
                {
                    if (_exitStart < 0.0)
                    {
                        _exitStart = nowSeconds;
                    }
                    if ((nowSeconds - _exitStart) >= RearmExitSeconds)
                    {
                        _waitingForExit = false;
                        _exitStart = -1.0;
                        ResetStreaks();
                    }
                }
                return false;
            }

            if (sample == null || !sample.IsConnected || speed < SlowFloorBytesPerSec)
            {
                ResetStreaks();
                return false;
            }

            bool hadRecentActivity = (_lastActiveBurstTime >= 0.0 &&
                                      (nowSeconds - _lastActiveBurstTime) <= RecentActivityWindowSeconds);
            if (hadRecentActivity && speed <= SlowCeilingBytesPerSec)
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

            if (speed >= ConstantMinBytesPerSec)
            {
                if (_constAnchor <= 0.0)
                {
                    _constAnchor = speed;
                    _constStart = nowSeconds;
                }
                else
                {
                    double band = _constAnchor * ConstantToleranceRatio;
                    bool withinBand = Math.Abs(speed - _constAnchor) <= band;
                    bool atPeak = (_sessionPeak >= PeakMinBytesPerSec && speed >= _sessionPeak * PeakCapRatio);
                    if (!withinBand && !atPeak)
                    {
                        _constAnchor = speed;
                        _constStart = nowSeconds;
                    }
                }
            }
            else
            {
                _constStart = -1.0;
                _constAnchor = 0.0;
            }

            bool slowHeld = (_slowStart >= 0.0 && (nowSeconds - _slowStart) >= HoldDurationSeconds);
            bool constHeld = (_constStart >= 0.0 && (nowSeconds - _constStart) >= HoldDurationSeconds);
            bool cooldownReady = (_lastTriggerTime < 0.0 || (nowSeconds - _lastTriggerTime) >= CooldownSeconds);

            if ((slowHeld || constHeld) && cooldownReady)
            {
                _lastTriggerTime = nowSeconds;
                _waitingForExit = true;
                _triggeredBySlow = slowHeld;
                _lastTriggerAnchor = _constAnchor;
                _exitStart = -1.0;
                ResetStreaks();
                return true;
            }

            return false;
        }

        public void Reset()
        {
            ResetStreaks();
            _sessionPeak = 0.0;
            _lastActiveBurstTime = -1.0;
            _waitingForExit = false;
            _exitStart = -1.0;
        }

        private void ResetStreaks()
        {
            _slowStart = -1.0;
            _constStart = -1.0;
            _constAnchor = 0.0;
        }
    }
}
