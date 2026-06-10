using System.Diagnostics;
using System.Linq;

namespace VRChatHeartRateOSC
{
    internal static class VrChatProcess
    {
        public static bool IsRunning()
        {
            // VRChat の受信可否そのものではなく、プロセス起動状態を見る。
            Process[] processes = Process.GetProcessesByName("VRChat");

            try
            {
                return processes.Any(process => !process.HasExited);
            }
            finally
            {
                foreach (Process process in processes)
                {
                    process.Dispose();
                }
            }
        }
    }
}
