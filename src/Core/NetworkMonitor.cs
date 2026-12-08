using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Net.NetworkInformation;
using ConCon.Platform;
using Microsoft.Win32;

namespace ConCon.Core
{
    internal sealed class NetworkMonitor
    {
        private const string NetClassKeyPath = @"SYSTEM\CurrentControlSet\Control\Class\{4d36e972-e325-11ce-bfc1-08002be10318}";
        private const string NetConnRootPath = @"SYSTEM\CurrentControlSet\Control\Network\{4D36E972-E325-11CE-BFC1-08002BE10318}";
        private const int NCF_HIDDEN = 0x8;
        private const double AdapterCacheTtlSeconds = 30.0;

        private string _lastAdapterId;
        private long _lastBytesSent;
        private long _lastBytesReceived;
        private readonly Stopwatch _stopwatch;
        private readonly Stopwatch _cacheStopwatch;

        private Dictionary<string, int> _cachedCharacteristics;
        private Dictionary<string, bool> _cachedHasConnectionKey;
        private string _cachedSelectedId;
        private AdapterInfo _cachedTargetAdapter;
        private uint _cachedInterfaceIndex;

        private long _sessionBytesSent;
        private long _sessionBytesReceived;
        private double _peakUploadBytesPerSec;
        private double _peakDownloadBytesPerSec;

        public NetworkMonitor()
        {
            _stopwatch = new Stopwatch();
            _cacheStopwatch = new Stopwatch();
        }

        public void InvalidateAdapterCache()
        {
            _cachedCharacteristics = null;
            _cachedHasConnectionKey = null;
            _cachedSelectedId = null;
            _cachedTargetAdapter = null;
            _cachedInterfaceIndex = 0;
            _cacheStopwatch.Reset();
        }

        public void Reset()
        {
            _lastAdapterId = null;
            _lastBytesSent = 0;
            _lastBytesReceived = 0;
            _stopwatch.Reset();
            InvalidateAdapterCache();
        }

        public static List<AdapterInfo> GetVisibleAdapters()
        {
            NetworkInterface[] allNics;
            try
            {
                allNics = NetworkInterface.GetAllNetworkInterfaces();
            }
            catch
            {
                return new List<AdapterInfo>();
            }

            Dictionary<string, int> characteristicsMap = ReadCharacteristicsMap();
            return BuildVisibleAdapters(allNics, characteristicsMap, null);
        }

        private void EnsureAdapterCache(NetworkInterface[] allNics)
        {
            bool expired = _cachedCharacteristics == null ||
                           _cachedHasConnectionKey == null ||
                           !_cacheStopwatch.IsRunning ||
                           _cacheStopwatch.Elapsed.TotalSeconds >= AdapterCacheTtlSeconds;

            if (expired)
            {
                _cachedCharacteristics = ReadCharacteristicsMap();
                _cachedHasConnectionKey = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
                _cacheStopwatch.Restart();
            }

            for (int i = 0; i < allNics.Length; i++)
            {
                NetworkInterface nic = allNics[i];
                if (nic == null || nic.NetworkInterfaceType == NetworkInterfaceType.Loopback)
                {
                    continue;
                }

                string id = nic.Id;
                if (string.IsNullOrEmpty(id))
                {
                    continue;
                }

                if (!_cachedHasConnectionKey.ContainsKey(id))
                {
                    _cachedHasConnectionKey[id] = HasConnectionRegistryKey(id);
                }
            }
        }

        private static List<AdapterInfo> BuildVisibleAdapters(
            NetworkInterface[] allNics,
            Dictionary<string, int> characteristicsMap,
            Dictionary<string, bool> hasConnectionMap)
        {
            List<AdapterInfo> result = new List<AdapterInfo>();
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
                if (characteristicsMap != null && characteristicsMap.TryGetValue(id, out chars))
                {
                    if ((chars & NCF_HIDDEN) != 0)
                    {
                        continue;
                    }
                }

                bool hasConn;
                if (hasConnectionMap != null && hasConnectionMap.TryGetValue(id, out hasConn))
                {
                    if (!hasConn)
                    {
                        continue;
                    }
                }
                else if (!HasConnectionRegistryKey(id))
                {
                    continue;
                }

                AdapterInfo info = new AdapterInfo();
                info.Id = id;
                info.Name = nic.Name;
                info.Description = nic.Description;
                info.IsUp = (nic.OperationalStatus == OperationalStatus.Up);
                info.InterfaceType = nic.NetworkInterfaceType;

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
            sample.SessionBytesSent = _sessionBytesSent;
            sample.SessionBytesReceived = _sessionBytesReceived;
            sample.PeakUploadBytesPerSec = _peakUploadBytesPerSec;
            sample.PeakDownloadBytesPerSec = _peakDownloadBytesPerSec;

            // Fast path: query only the active adapter's 64-bit counters via Win32 GetIfEntry2 (zero managed allocations).
            if (_cachedTargetAdapter != null &&
                _cachedInterfaceIndex > 0 &&
                _cacheStopwatch.IsRunning &&
                _cacheStopwatch.Elapsed.TotalSeconds < AdapterCacheTtlSeconds &&
                string.Equals(_cachedSelectedId, selectedAdapterId, StringComparison.OrdinalIgnoreCase))
            {
                long fastSent;
                long fastRecv;
                int fastOperStatus;
                if (TryReadIfEntry(_cachedInterfaceIndex, out fastSent, out fastRecv, out fastOperStatus) &&
                    fastOperStatus == NativeMethods.IF_OPER_STATUS_UP)
                {
                    sample.AdapterId = _cachedTargetAdapter.Id;
                    sample.AdapterName = _cachedTargetAdapter.Name;
                    sample.AdapterDescription = _cachedTargetAdapter.Description;
                    FinalizeConnectedSample(sample, _cachedTargetAdapter.Id, fastSent, fastRecv);
                    return sample;
                }

                _cachedTargetAdapter = null;
                _cachedInterfaceIndex = 0;
            }

            NetworkInterface[] allNics;
            try
            {
                allNics = NetworkInterface.GetAllNetworkInterfaces();
            }
            catch
            {
                ResetDeltaBaseline();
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

            EnsureAdapterCache(allNics);
            List<AdapterInfo> visible = BuildVisibleAdapters(allNics, _cachedCharacteristics, _cachedHasConnectionKey);
            AdapterInfo targetInfo = ResolveTargetAdapter(visible, selectedAdapterId);

            if (targetInfo == null)
            {
                _cachedSelectedId = null;
                _cachedTargetAdapter = null;
                _cachedInterfaceIndex = 0;
                ResetDeltaBaseline();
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
                _cachedSelectedId = null;
                _cachedTargetAdapter = null;
                _cachedInterfaceIndex = 0;
                ResetDeltaBaseline();
                sample.IsConnected = false;
                return sample;
            }

            _cachedSelectedId = selectedAdapterId;
            _cachedTargetAdapter = targetInfo;
            _cachedInterfaceIndex = TryGetInterfaceIndex(targetNic);

            long bytesSent;
            long bytesReceived;
            int operStatus;
            if (!TryReadIfEntry(_cachedInterfaceIndex, out bytesSent, out bytesReceived, out operStatus) ||
                operStatus != NativeMethods.IF_OPER_STATUS_UP)
            {
                _cachedInterfaceIndex = 0;
                try
                {
                    IPInterfaceStatistics stats = targetNic.GetIPStatistics();
                    bytesSent = stats.BytesSent;
                    bytesReceived = stats.BytesReceived;
                }
                catch
                {
                    ResetDeltaBaseline();
                    sample.IsConnected = false;
                    return sample;
                }
            }

            FinalizeConnectedSample(sample, targetInfo.Id, bytesSent, bytesReceived);
            return sample;
        }

        internal static bool TryReadIfEntry(uint interfaceIndex, out long bytesSent, out long bytesReceived, out int operStatus)
        {
            bytesSent = 0;
            bytesReceived = 0;
            operStatus = 0;
            if (interfaceIndex == 0)
            {
                return false;
            }

            NativeMethods.MIB_IF_ROW2 row = new NativeMethods.MIB_IF_ROW2();
            row.InterfaceIndex = interfaceIndex;
            if (NativeMethods.GetIfEntry2(ref row) != 0)
            {
                return false;
            }

            operStatus = row.OperStatus;
            bytesSent = unchecked((long)row.OutOctets);
            bytesReceived = unchecked((long)row.InOctets);
            return true;
        }

        internal static uint TryGetInterfaceIndex(NetworkInterface nic)
        {
            if (nic == null)
            {
                return 0;
            }

            try
            {
                IPInterfaceProperties props = nic.GetIPProperties();
                if (props != null)
                {
                    if (nic.Supports(NetworkInterfaceComponent.IPv4))
                    {
                        IPv4InterfaceProperties v4 = props.GetIPv4Properties();
                        if (v4 != null && v4.Index > 0)
                        {
                            return (uint)v4.Index;
                        }
                    }
                    if (nic.Supports(NetworkInterfaceComponent.IPv6))
                    {
                        IPv6InterfaceProperties v6 = props.GetIPv6Properties();
                        if (v6 != null && v6.Index > 0)
                        {
                            return (uint)v6.Index;
                        }
                    }
                }
            }
            catch
            {
            }

            return 0;
        }

        private void FinalizeConnectedSample(SpeedSample sample, string adapterId, long bytesSent, long bytesReceived)
        {
            sample.IsConnected = true;

            bool sameAdapter = string.Equals(_lastAdapterId, adapterId, StringComparison.OrdinalIgnoreCase);
            if (!sameAdapter || !_stopwatch.IsRunning)
            {
                _lastAdapterId = adapterId;
                _lastBytesSent = bytesSent;
                _lastBytesReceived = bytesReceived;
                _stopwatch.Restart();
                sample.UploadBytesPerSec = 0;
                sample.DownloadBytesPerSec = 0;
                return;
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
                _sessionBytesSent += deltaSent;
                _sessionBytesReceived += deltaRecv;

                double upRate = deltaSent / elapsedSec;
                double downRate = deltaRecv / elapsedSec;

                if (upRate > _peakUploadBytesPerSec)
                {
                    _peakUploadBytesPerSec = upRate;
                }
                if (downRate > _peakDownloadBytesPerSec)
                {
                    _peakDownloadBytesPerSec = downRate;
                }

                sample.UploadBytesPerSec = upRate;
                sample.DownloadBytesPerSec = downRate;
                sample.SessionBytesSent = _sessionBytesSent;
                sample.SessionBytesReceived = _sessionBytesReceived;
                sample.PeakUploadBytesPerSec = _peakUploadBytesPerSec;
                sample.PeakDownloadBytesPerSec = _peakDownloadBytesPerSec;
            }
            else
            {
                sample.UploadBytesPerSec = 0;
                sample.DownloadBytesPerSec = 0;
            }
        }

        private void ResetDeltaBaseline()
        {
            _lastAdapterId = null;
            _lastBytesSent = 0;
            _lastBytesReceived = 0;
            _stopwatch.Reset();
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

        public static string FormatBytes(long bytes)
        {
            if (bytes < 0)
            {
                bytes = 0;
            }

            const long kb = 1024L;
            const long mb = kb * 1024L;
            const long gb = mb * 1024L;
            const long tb = gb * 1024L;

            if (bytes < kb)
            {
                return string.Format(CultureInfo.InvariantCulture, "{0} B", bytes);
            }
            if (bytes < mb)
            {
                return string.Format(CultureInfo.InvariantCulture, "{0:0.0} KB", bytes / (double)kb);
            }
            if (bytes < gb)
            {
                return string.Format(CultureInfo.InvariantCulture, "{0:0.0} MB", bytes / (double)mb);
            }
            if (bytes < tb)
            {
                return string.Format(CultureInfo.InvariantCulture, "{0:0.00} GB", bytes / (double)gb);
            }
            return string.Format(CultureInfo.InvariantCulture, "{0:0.00} TB", bytes / (double)tb);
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
