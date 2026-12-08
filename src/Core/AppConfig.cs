using System;
using System.Globalization;
using System.IO;
using System.Text;

namespace ConCon.Core
{
    internal sealed class AppConfig
    {
        public const string AutoAdapterId = "AUTO";
        public const int MinScalePercent = 50;
        public const int MaxScalePercent = 100;
        public const int DefaultScalePercent = 50;

        private string _adapterId;
        private SpeedUnit _unit;
        private int _refreshMs;
        private int _scalePercent;
        private ThemeMode _theme;
        private bool _quietMode;

        public AppConfig()
        {
            _adapterId = AutoAdapterId;
            _unit = SpeedUnit.KBps;
            _refreshMs = 1000;
            _scalePercent = DefaultScalePercent;
            _theme = ThemeMode.Pixel;
            _quietMode = false;
        }

        public string AdapterId
        {
            get { return _adapterId; }
            set { _adapterId = string.IsNullOrEmpty(value) ? AutoAdapterId : value.Trim(); }
        }

        public SpeedUnit Unit
        {
            get { return _unit; }
            set { _unit = value; }
        }

        public int RefreshMs
        {
            get { return _refreshMs; }
            set
            {
                if (value < 250)
                {
                    _refreshMs = 250;
                }
                else if (value > 5000)
                {
                    _refreshMs = 5000;
                }
                else
                {
                    _refreshMs = value;
                }
            }
        }

        public int ScalePercent
        {
            get { return _scalePercent; }
            set
            {
                if (value < MinScalePercent)
                {
                    _scalePercent = MinScalePercent;
                }
                else if (value > MaxScalePercent)
                {
                    _scalePercent = MaxScalePercent;
                }
                else
                {
                    _scalePercent = value;
                }
            }
        }

        public ThemeMode Theme
        {
            get { return _theme; }
            set { _theme = value; }
        }

        public bool QuietMode
        {
            get { return _quietMode; }
            set { _quietMode = value; }
        }

        public static string GetDefaultPath()
        {
            string localPath = GetLocalPath();
            if (File.Exists(localPath))
            {
                return localPath;
            }

            string fallbackPath = GetFallbackPath();
            if (File.Exists(fallbackPath))
            {
                return fallbackPath;
            }

            return localPath;
        }

        private static string GetLocalPath()
        {
            return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "settings.ini");
        }

        private static string GetFallbackPath()
        {
            return Path.Combine(
                Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "ConCon"),
                "settings.ini");
        }

        public static AppConfig Load()
        {
            return LoadFrom(GetDefaultPath());
        }

        public static AppConfig LoadFrom(string path)
        {
            AppConfig config = new AppConfig();
            if (string.IsNullOrEmpty(path) || !File.Exists(path))
            {
                return config;
            }

            try
            {
                bool hasUnit = false;
                bool legacyUseBits = false;
                string[] lines = File.ReadAllLines(path, Encoding.UTF8);
                for (int i = 0; i < lines.Length; i++)
                {
                    string raw = lines[i];
                    if (string.IsNullOrEmpty(raw))
                    {
                        continue;
                    }

                    string line = raw.Trim();
                    if (line.Length == 0 || line[0] == '#' || line[0] == ';')
                    {
                        continue;
                    }

                    int eq = line.IndexOf('=');
                    if (eq <= 0)
                    {
                        continue;
                    }

                    string key = line.Substring(0, eq).Trim();
                    string val = line.Substring(eq + 1).Trim();

                    if (string.Equals(key, "AdapterId", StringComparison.OrdinalIgnoreCase))
                    {
                        config.AdapterId = val;
                    }
                    else if (string.Equals(key, "Unit", StringComparison.OrdinalIgnoreCase))
                    {
                        SpeedUnit parsedUnit;
                        if (TryParseSpeedUnit(val, out parsedUnit))
                        {
                            config.Unit = parsedUnit;
                            hasUnit = true;
                        }
                    }
                    else if (string.Equals(key, "UseBits", StringComparison.OrdinalIgnoreCase))
                    {
                        bool parsedBool;
                        if (bool.TryParse(val, out parsedBool))
                        {
                            legacyUseBits = parsedBool;
                        }
                        else if (val == "1")
                        {
                            legacyUseBits = true;
                        }
                        else if (val == "0")
                        {
                            legacyUseBits = false;
                        }
                    }
                    else if (string.Equals(key, "RefreshMs", StringComparison.OrdinalIgnoreCase))
                    {
                        int parsedInt;
                        if (int.TryParse(val, NumberStyles.Integer, CultureInfo.InvariantCulture, out parsedInt))
                        {
                            config.RefreshMs = parsedInt;
                        }
                    }
                    else if (string.Equals(key, "ScalePercent", StringComparison.OrdinalIgnoreCase))
                    {
                        int parsedScale;
                        if (int.TryParse(val, NumberStyles.Integer, CultureInfo.InvariantCulture, out parsedScale))
                        {
                            config.ScalePercent = parsedScale;
                        }
                    }
                    else if (string.Equals(key, "Theme", StringComparison.OrdinalIgnoreCase))
                    {
                        if (string.Equals(val, "Classic", StringComparison.OrdinalIgnoreCase))
                        {
                            config.Theme = ThemeMode.Classic;
                        }
                        else if (string.Equals(val, "Pixel", StringComparison.OrdinalIgnoreCase))
                        {
                            config.Theme = ThemeMode.Pixel;
                        }
                    }
                    else if (string.Equals(key, "QuietMode", StringComparison.OrdinalIgnoreCase))
                    {
                        bool parsedQuiet;
                        if (val == "1")
                        {
                            config.QuietMode = true;
                        }
                        else if (val == "0")
                        {
                            config.QuietMode = false;
                        }
                        else if (bool.TryParse(val, out parsedQuiet))
                        {
                            config.QuietMode = parsedQuiet;
                        }
                    }
                }
                //rave was here.

                if (!hasUnit)
                {
                    config.Unit = legacyUseBits ? SpeedUnit.Kbps : SpeedUnit.KBps;
                }
            }
            catch
            {
            }

            return config;
        }

        private static bool TryParseSpeedUnit(string val, out SpeedUnit unit)
        {
            unit = SpeedUnit.KBps;
            if (string.IsNullOrEmpty(val))
            {
                return false;
            }

            if (string.Equals(val, "KBps", StringComparison.Ordinal) ||
                string.Equals(val, "KB/s", StringComparison.OrdinalIgnoreCase))
            {
                unit = SpeedUnit.KBps;
                return true;
            }
            if (string.Equals(val, "MBps", StringComparison.Ordinal) ||
                string.Equals(val, "MB/s", StringComparison.OrdinalIgnoreCase))
            {
                unit = SpeedUnit.MBps;
                return true;
            }
            if (string.Equals(val, "Kbps", StringComparison.Ordinal) ||
                string.Equals(val, "kbps", StringComparison.Ordinal))
            {
                unit = SpeedUnit.Kbps;
                return true;
            }
            if (string.Equals(val, "Mbps", StringComparison.Ordinal) ||
                string.Equals(val, "mbps", StringComparison.Ordinal))
            {
                unit = SpeedUnit.Mbps;
                return true;
            }
            return false;
        }

        public void Save()
        {
            if (TrySaveTo(GetLocalPath()))
            {
                return;
            }

            TrySaveTo(GetFallbackPath());
        }

        public bool SaveTo(string path)
        {
            return TrySaveTo(path);
        }

        private bool TrySaveTo(string path)
        {
            if (string.IsNullOrEmpty(path))
            {
                return false;
            }

            try
            {
                string dir = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                {
                    Directory.CreateDirectory(dir);
                }

                StringBuilder sb = new StringBuilder();
                sb.AppendLine("AdapterId=" + AdapterId);
                sb.AppendLine("Unit=" + Unit.ToString());
                sb.AppendLine("RefreshMs=" + RefreshMs.ToString(CultureInfo.InvariantCulture));
                sb.AppendLine("ScalePercent=" + ScalePercent.ToString(CultureInfo.InvariantCulture));
                sb.AppendLine("Theme=" + Theme.ToString());
                if (QuietMode)
                {
                    sb.AppendLine("QuietMode=1");
                }

                File.WriteAllText(path, sb.ToString(), Encoding.UTF8);
                return true;
            }
            catch
            {
                return false;
            }
        }
    }
}
