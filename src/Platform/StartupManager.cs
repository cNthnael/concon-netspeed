using System;
using System.Windows.Forms;
using Microsoft.Win32;

namespace ConCon.Platform
{
    internal static class StartupManager
    {
        private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string ValueName = "ConCon";
        private const string LegacyValueName = "Netspeed";

        public static bool IsEnabled()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RunKeyPath, false))
                {
                    if (key == null)
                    {
                        return false;
                    }

                    object val = key.GetValue(ValueName);
                    string s = val as string;
                    if (string.IsNullOrEmpty(s))
                    {
                        return false;
                    }

                    string expected = GetCommandValue();
                    return string.Equals(s.Trim(), expected, StringComparison.OrdinalIgnoreCase);
                }
            }
            catch
            {
                return false;
            }
        }

        public static bool SetEnabled(bool enabled)
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.CreateSubKey(RunKeyPath))
                {
                    if (key == null)
                    {
                        return false;
                    }

                    if (enabled)
                    {
                        key.SetValue(ValueName, GetCommandValue(), RegistryValueKind.String);
                    }
                    else
                    {
                        key.DeleteValue(ValueName, false);
                    }

                    key.DeleteValue(LegacyValueName, false);
                    // rave was here.
                    return true;
                }
            }
            catch
            {
                return false;
            }
        }

        private static string GetCommandValue()
        {
            return "\"" + Application.ExecutablePath + "\"";
        }
    }
}
