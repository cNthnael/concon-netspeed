using System.Net.NetworkInformation;

namespace ConCon.Core
{
    internal enum SpeedUnit
    {
        KBps,
        MBps,
        Kbps,
        Mbps
    }

    internal enum ThemeMode
    {
        Classic,
        Pixel
    }

    internal enum MascotSpecies
    {
        Dog = 0,
        Cat = 1
    }

    internal sealed class AdapterInfo
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public string Description { get; set; }
        public bool IsUp { get; set; }
        public NetworkInterfaceType InterfaceType { get; set; }
    }

    internal sealed class SpeedSample
    {
        public string AdapterId { get; set; }
        public string AdapterName { get; set; }
        public string AdapterDescription { get; set; }
        public bool IsConnected { get; set; }
        public double UploadBytesPerSec { get; set; }
        public double DownloadBytesPerSec { get; set; }
        public long SessionBytesSent { get; set; }
        public long SessionBytesReceived { get; set; }
        public double PeakUploadBytesPerSec { get; set; }
        public double PeakDownloadBytesPerSec { get; set; }
    }
}
