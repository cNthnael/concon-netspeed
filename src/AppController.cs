using System;
using System.Diagnostics;
using System.Net.NetworkInformation;
using System.Windows.Forms;
using ConCon.Core;
using ConCon.Platform;
using ConCon.UI;
using Microsoft.Win32;

namespace ConCon
{
    internal sealed class AppController : ApplicationContext
    {
        private readonly AppConfig _config;
        private readonly NetworkMonitor _monitor;
        private readonly SampleStabilityTracker _stabilityTracker;
        private readonly Stopwatch _uptime;
        private readonly ChimePlayer _chime;
        private readonly TaskbarWatcherForm _watcher;
        private readonly TaskbarWidgetForm _widget;
        private readonly Timer _timer;
        private Timer _startupTrimTimer;
        private bool _disposed;

        public AppController()
        {
            _config = AppConfig.Load();
            _monitor = new NetworkMonitor();
            _stabilityTracker = new SampleStabilityTracker();
            _uptime = Stopwatch.StartNew();
            _chime = new ChimePlayer();

            _watcher = new TaskbarWatcherForm(OnEnvironmentChanged);
            _watcher.Show();

            _widget = new TaskbarWidgetForm(_config, _watcher, OnConfigChanged, OnExitRequested);
            _widget.EnsureDockedAndPositioned();
            TickSample();

            _timer = new Timer();
            _timer.Interval = _config.RefreshMs;
            _timer.Tick += OnTimerTick;
            _timer.Start();

            _startupTrimTimer = new Timer();
            _startupTrimTimer.Interval = 3000;
            _startupTrimTimer.Tick += OnStartupTrimTick;
            _startupTrimTimer.Start();

            SystemEvents.PowerModeChanged += OnPowerModeChanged;
            NetworkChange.NetworkAvailabilityChanged += OnNetworkAvailabilityChanged;
            NetworkChange.NetworkAddressChanged += OnNetworkAddressChanged;
        }

        private void OnStartupTrimTick(object sender, EventArgs e)
        {
            if (_startupTrimTimer != null)
            {
                _startupTrimTimer.Stop();
                _startupTrimTimer.Dispose();
                _startupTrimTimer = null;
            }
            NativeMethods.TrimWorkingSet();
        }

        private void OnPowerModeChanged(object sender, PowerModeChangedEventArgs e)
        {
            if (e.Mode == PowerModes.Resume)
            {
                InvokeOnUiThread(delegate
                {
                    _monitor.Reset();
                    _stabilityTracker.Reset();
                    _widget.ForceRedock();
                    TickSample();
                });
            }
        }

        private void OnNetworkAvailabilityChanged(object sender, NetworkAvailabilityEventArgs e)
        {
            InvalidateAdapterCacheAsync();
        }

        private void OnNetworkAddressChanged(object sender, EventArgs e)
        {
            InvalidateAdapterCacheAsync();
        }

        private void InvalidateAdapterCacheAsync()
        {
            InvokeOnUiThread(delegate
            {
                _monitor.InvalidateAdapterCache();
            });
        }

        private void InvokeOnUiThread(Action action)
        {
            if (_disposed || action == null || _watcher == null || _watcher.IsDisposed || !_watcher.IsHandleCreated)
            {
                return;
            }

            try
            {
                _watcher.BeginInvoke(action);
            }
            catch
            {
            }
        }

        private void OnTimerTick(object sender, EventArgs e)
        {
            TickSample();
        }

        private void TickSample()
        {
            SpeedSample sample = _monitor.Sample(_config.AdapterId);
            _widget.UpdateSample(sample);

            if (!_config.QuietMode && _stabilityTracker.Record(sample, _uptime.Elapsed.TotalSeconds))
            {
                MascotSpecies species = GetCurrentSpecies();
                _chime.Play(species);
                _widget.WakeMascot(species, OnMascotPetted);
            }
        }

        private MascotSpecies GetCurrentSpecies()
        {
            return (_config.Theme == ThemeMode.Classic) ? MascotSpecies.Cat : MascotSpecies.Dog;
        }

        private void OnMascotPetted()
        {
            _chime.Play(GetCurrentSpecies());
        }

        private void OnConfigChanged()
        {
            if (_timer != null && _timer.Interval != _config.RefreshMs)
            {
                _timer.Interval = _config.RefreshMs;
            }
            _monitor.Reset();
            _stabilityTracker.Reset();
            _widget.DismissMascot();
            TickSample();
        }

        private void OnEnvironmentChanged()
        {
            _widget.ForceRedock();
        }

        private void OnExitRequested()
        {
            // rave was here. signing off cleanly.
            ExitThread();
        }

        protected override void Dispose(bool disposing)
        {
            if (!_disposed && disposing)
            {
                _disposed = true;
                SystemEvents.PowerModeChanged -= OnPowerModeChanged;
                NetworkChange.NetworkAvailabilityChanged -= OnNetworkAvailabilityChanged;
                NetworkChange.NetworkAddressChanged -= OnNetworkAddressChanged;
                if (_startupTrimTimer != null)
                {
                    _startupTrimTimer.Stop();
                    _startupTrimTimer.Dispose();
                    _startupTrimTimer = null;
                }
                if (_timer != null)
                {
                    _timer.Stop();
                    _timer.Dispose();
                }
                if (_chime != null)
                {
                    _chime.Dispose();
                }
                if (_widget != null)
                {
                    _widget.Close();
                    _widget.Dispose();
                }
                if (_watcher != null)
                {
                    _watcher.Close();
                    _watcher.Dispose();
                }
            }
            base.Dispose(disposing);
        }
    }
}
