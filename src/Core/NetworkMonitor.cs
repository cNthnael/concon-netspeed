using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Net.NetworkInformation;
using Microsoft.Win32;

namespace ConCon.Core
{
    internal sealed class NetworkMonitor
    {
        private const string NetClassKeyPath = @"SYSTEM\CurrentControlSet\Control\Class\{4d36e972-e325-11ce-bfc1-08002be10318}";
        private const string NetConnRootPath = @"SYSTEM\CurrentControlSet\Control\Network\{4D36E972-E325-11CE-BFC1-08002BE10318}";
        private const int NCF_HIDDEN = 0x8;

        private string _lastAdapterId;
        private long _lastBytesSent;
        private long _lastBytesReceived;
        private Stopwatch _stopwatch;

        public NetworkMonitor()
        {
            _stopwatch = new Stopwatch();
        }

        public void Reset()
        {
            _lastAdapterId = null;
            _lastBytesSent = 0;
            _lastBytesReceived = 0;
            _stopwatch.Reset();
        }

        public static List<AdapterInfo> GetVisibleAdapters()
        {
            List<AdapterInfo> result = new List<AdapterInfo>();
            Dictionary<string, int> characteristicsMap = ReadCharacteristicsMap();

            NetworkInterface[] allNics;
            try
            {
                allNics = NetworkInterface.GetAllNetworkInterfaces();
            }
            catch
            {
                return result;
            }

            for (int i = 0; i < allNics.Length; i++)
            {
                NetworkInterface nic = allNics[i];
                if (nic == null)
                {
                    continue;
                }

                if (nic.NetworkInterfaceType == NetworkInterfaceType.Loopback)
                {
                    continue;
                }

                string id = nic.Id;
                if (string.IsNullOrEmpty(id))
                {
                    continue;
                }

                int chars;
                if (characteristicsMap.TryGetValue(id, out chars))
                {
                    if ((chars & NCF_HIDDEN) != 0)
                    {
                        continue;
                    }
                }

                if (!HasConnectionRegistryKey(id))
                {
                    continue;
                }

                AdapterInfo info = new AdapterInfo();
                info.Id = id;
                info.Name = nic.Name;
                info.Description = nic.Description;
                info.IsUp = (nic.OperationalStatus == OperationalStatus.Up);
                info.InterfaceType = nic.NetworkInterfaceType;
                info.IsPhysicalOrWifi = IsEthernetOrWifi(nic.NetworkInterfaceType);

                result.Add(info);
            }

            result.Sort(CompareAdapters);
            return result;
        }

        public SpeedSample Sample(string selectedAdapterId)
        {
            SpeedSample sample = new SpeedSample();
            sample.AdapterId = string.Empty;
            sample.AdapterName = "No active adapter";
            sample.AdapterDescription = string.Empty;
            sample.IsConnected = false;
            sample.UploadBytesPerSec = 0;
            sample.DownloadBytesPerSec = 0;

            NetworkInterface[] allNics;
            try
            {
                allNics = NetworkInterface.GetAllNetworkInterfaces();
            }
            catch
            {
                Reset();
                return sample;
            }

            Dictionary<string, NetworkInterface> nicById = new Dictionary<string, NetworkInterface>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < allNics.Length; i++)
            {
                NetworkInterface nic = allNics[i];
                if (nic != null && !string.IsNullOrEmpty(nic.Id))
                {
                    nicById[nic.Id] = nic;
                }
            }

            List<AdapterInfo> visible = GetVisibleAdapters();
            AdapterInfo targetInfo = ResolveTargetAdapter(visible, selectedAdapterId);

            if (targetInfo == null)
            {
                Reset();
                if (!string.IsNullOrEmpty(selectedAdapterId) &&
                    !string.Equals(selectedAdapterId, AppConfig.AutoAdapterId, StringComparison.OrdinalIgnoreCase))
                {
                    sample.AdapterName = "Adapter unavailable";
                }
                return sample;
            }

            sample.AdapterId = targetInfo.Id;
            sample.AdapterName = targetInfo.Name;
            sample.AdapterDescription = targetInfo.Description;

            NetworkInterface targetNic;
            if (!targetInfo.IsUp || !nicById.TryGetValue(targetInfo.Id, out targetNic))
            {
                Reset();
                sample.IsConnected = false;
                return sample;
            }

            long bytesSent;
            long bytesReceived;
            try
            {
                IPInterfaceStatistics stats = targetNic.GetIPStatistics();
                bytesSent = stats.BytesSent;
                bytesReceived = stats.BytesReceived;
            }
            catch
            {
                Reset();
                sample.IsConnected = false;
                return sample;
            }

            sample.IsConnected = true;

            bool sameAdapter = string.Equals(_lastAdapterId, targetInfo.Id, StringComparison.OrdinalIgnoreCase);
            if (!sameAdapter || !_stopwatch.IsRunning)
            {
                _lastAdapterId = targetInfo.Id;
                _lastBytesSent = bytesSent;
                _lastBytesReceived = bytesReceived;
                _stopwatch.Restart();
                sample.UploadBytesPerSec = 0;
                sample.DownloadBytesPerSec = 0;
                return sample;
            }

            double elapsedSec = _stopwatch.Elapsed.TotalSeconds;
            _stopwatch.Restart();

            long deltaSent = bytesSent - _lastBytesSent;
            long deltaRecv = bytesReceived - _lastBytesReceived;

            _lastBytesSent = bytesSent;
            _lastBytesReceived = bytesReceived;

            if (deltaSent < 0)
            {
                deltaSent = 0;
            }

            if (deltaRecv < 0)
            {
                deltaRecv = 0;
            }

            if (elapsedSec > 0.01)
            {
                sample.UploadBytesPerSec = deltaSent / elapsedSec;
                sample.DownloadBytesPerSec = deltaRecv / elapsedSec;
            }
            else
            {
                sample.UploadBytesPerSec = 0;
                sample.DownloadBytesPerSec = 0;
            }

            return sample;
        }

        public static string FormatSpeed(double bytesPerSec, SpeedUnit unit)
        {
            if (double.IsNaN(bytesPerSec) || double.IsInfinity(bytesPerSec) || bytesPerSec < 0)
            {
                bytesPerSec = 0;
            }

            switch (unit)
            {
                case SpeedUnit.KBps:
                    {
                        double v = bytesPerSec / 1024.0;
                        return v >= 1000.0
                            ? string.Format(CultureInfo.InvariantCulture, "{0:0} KB/s", v)
                            : string.Format(CultureInfo.InvariantCulture, "{0:0.0} KB/s", v);
                    }
                case SpeedUnit.MBps:
                    {
                        double v = bytesPerSec / (1024.0 * 1024.0);
                        return v >= 100.0
                            ? string.Format(CultureInfo.InvariantCulture, "{0:0.0} MB/s", v)
                            : string.Format(CultureInfo.InvariantCulture, "{0:0.00} MB/s", v);
                    }
                case SpeedUnit.Kbps:
                    {
                        double v = (bytesPerSec * 8.0) / 1000.0;
                        return v >= 1000.0
                            ? string.Format(CultureInfo.InvariantCulture, "{0:0} Kbps", v)
                            : string.Format(CultureInfo.InvariantCulture, "{0:0.0} Kbps", v);
                    }
                case SpeedUnit.Mbps:
                    {
                        double v = (bytesPerSec * 8.0) / 1000000.0;
                        return v >= 100.0
                            ? string.Format(CultureInfo.InvariantCulture, "{0:0.0} Mbps", v)
                            : string.Format(CultureInfo.InvariantCulture, "{0:0.00} Mbps", v);
                    }
                default:
                    {
                        double v = bytesPerSec / 1024.0;
                        return v >= 1000.0
                            ? string.Format(CultureInfo.InvariantCulture, "{0:0} KB/s", v)
                            : string.Format(CultureInfo.InvariantCulture, "{0:0.0} KB/s", v);
                    }
            }
        }

        private static AdapterInfo ResolveTargetAdapter(List<AdapterInfo> visible, string selectedAdapterId)
        {
            if (visible == null || visible.Count == 0)
            {
                return null;
            }

            bool isAuto = string.IsNullOrEmpty(selectedAdapterId) ||
                          string.Equals(selectedAdapterId, AppConfig.AutoAdapterId, StringComparison.OrdinalIgnoreCase);

            if (!isAuto)
            {
                for (int i = 0; i < visible.Count; i++)
                {
                    if (string.Equals(visible[i].Id, selectedAdapterId, StringComparison.OrdinalIgnoreCase))
                    {
                        return visible[i];
                    }
                }
                return null;
            }

            AdapterInfo bestWifi = null;
            AdapterInfo bestOtherUp = null;
            // rave was here. picking the live adapter.

            for (int i = 0; i < visible.Count; i++)
            {
                AdapterInfo a = visible[i];
                if (!a.IsUp)
                {
                    continue;
                }

                if (IsEthernet(a.InterfaceType))
                {
                    return a;
                }

                if (a.InterfaceType == NetworkInterfaceType.Wireless80211 && bestWifi == null)
                {
                    bestWifi = a;
                }
                else if (bestOtherUp == null)
                {
                    bestOtherUp = a;
                }
            }

            if (bestWifi != null)
            {
                return bestWifi;
            }

            return bestOtherUp;
        }

        private static bool IsEthernet(NetworkInterfaceType type)
        {
            return type == NetworkInterfaceType.Ethernet ||
                   type == NetworkInterfaceType.GigabitEthernet ||
                   type == NetworkInterfaceType.FastEthernetT ||
                   type == NetworkInterfaceType.FastEthernetFx ||
                   type == NetworkInterfaceType.Ethernet3Megabit;
        }

        private static bool IsEthernetOrWifi(NetworkInterfaceType type)
        {
            return IsEthernet(type) || type == NetworkInterfaceType.Wireless80211;
        }

        private static int CompareAdapters(AdapterInfo a, AdapterInfo b)
        {
            if (a.IsUp != b.IsUp)
            {
                return a.IsUp ? -1 : 1;
            }
            return StringComparer.OrdinalIgnoreCase.Compare(a.Name, b.Name);
        }

        private static Dictionary<string, int> ReadCharacteristicsMap()
        {
            Dictionary<string, int> map = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            try
            {
                using (RegistryKey classKey = Registry.LocalMachine.OpenSubKey(NetClassKeyPath, false))
                {
                    if (classKey == null)
                    {
                        return map;
                    }

                    string[] subNames = classKey.GetSubKeyNames();
                    for (int i = 0; i < subNames.Length; i++)
                    {
                        try
                        {
                            using (RegistryKey sub = classKey.OpenSubKey(subNames[i], false))
                            {
                                if (sub == null)
                                {
                                    continue;
                                }

                                string instanceId = sub.GetValue("NetCfgInstanceId") as string;
                                if (string.IsNullOrEmpty(instanceId))
                                {
                                    continue;
                                }

                                object charsObj = sub.GetValue("Characteristics");
                                int chars = 0;
                                if (charsObj != null)
                                {
                                    try
                                    {
                                        chars = Convert.ToInt32(charsObj, CultureInfo.InvariantCulture);
                                    }
                                    catch
                                    {
                                        chars = 0;
                                    }
                                }

                                map[instanceId] = chars;
                            }
                        }
                        catch
                        {
                        }
                    }
                }
            }
            catch
            {
            }

            return map;
        }

        private static bool HasConnectionRegistryKey(string adapterId)
        {
            try
            {
                string path = NetConnRootPath + "\\" + adapterId + "\\Connection";
                using (RegistryKey key = Registry.LocalMachine.OpenSubKey(path, false))
                {
                    return key != null;
                }
            }
            catch
            {
                return false;
            }
        }
    }
}
