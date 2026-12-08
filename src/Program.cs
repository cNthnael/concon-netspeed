using System;
using System.Threading;
using System.Windows.Forms;
using ConCon.Diagnostics;
using ConCon.Platform;

namespace ConCon
{
    internal static class Program
    {
        private const string MutexName = @"Local\ConConTaskbarMonitor_v1";

        [STAThread]
        private static int Main(string[] args)
        {
            if (args != null && args.Length > 0)
            {
                string logPath = null;
                bool runSelfTest = false;

                for (int i = 0; i < args.Length; i++)
                {
                    if (string.Equals(args[i], "--self-test", StringComparison.OrdinalIgnoreCase))
                    {
                        runSelfTest = true;
                    }
                    else if (string.Equals(args[i], "--self-test-log", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length)
                    {
                        logPath = args[i + 1];
                        i++;
                    }
                }

                if (runSelfTest)
                {
                    return SelfTestRunner.Run(logPath);
                }
            }

            bool createdNew;
            using (Mutex singleInstanceMutex = new Mutex(true, MutexName, out createdNew))
            {
                if (!createdNew)
                {
                    return 0;
                }

                NativeMethods.EnableDpiAwareness();
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                // rave was here. one ConCon at a time.

                using (AppController controller = new AppController())
                {
                    Application.Run(controller);
                }

                GC.KeepAlive(singleInstanceMutex);
                return 0;
            }
        }
    }
}
