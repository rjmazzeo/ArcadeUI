using System;
using System.Diagnostics;
using System.IO;

namespace ArcadeCabinetUI.Services
{
    public sealed class MameLauncher
    {
        public Process LaunchGame(string mameExePath, string gameName)
        {
            if (string.IsNullOrEmpty(mameExePath) || !File.Exists(mameExePath))
            {
                throw new InvalidOperationException("MAME executable path is not configured.");
            }

            if (string.IsNullOrEmpty(gameName))
            {
                throw new InvalidOperationException("No game selected.");
            }

            ProcessStartInfo startInfo = new ProcessStartInfo();
            startInfo.FileName = mameExePath;
            startInfo.Arguments = QuoteArgument(gameName);
            startInfo.WorkingDirectory = Path.GetDirectoryName(mameExePath);
            startInfo.UseShellExecute = false;

            Process process = Process.Start(startInfo);
            if (process == null)
            {
                throw new InvalidOperationException("Failed to start MAME.");
            }

            return process;
        }

        private static string QuoteArgument(string value)
        {
            if (value.IndexOf(' ') >= 0)
            {
                return "\"" + value + "\"";
            }
            return value;
        }
    }
}
