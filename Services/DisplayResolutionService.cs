using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using ArcadeCabinetUI.Settings;

namespace ArcadeCabinetUI.Services
{
    public sealed class DisplayResolutionService
    {
        private const int EnumCurrentSettings = -1;
        private const int DmPelsWidth = 0x80000;
        private const int DmPelsHeight = 0x100000;
        private const int DmBitsPerPel = 0x40000;
        private const int DispChangeSuccessful = 0;
        private const int DispChangeRestart = 1;

        private readonly Dictionary<string, DevMode> savedModes;

        public DisplayResolutionService()
        {
            savedModes = new Dictionary<string, DevMode>(StringComparer.OrdinalIgnoreCase);
        }

        public void ApplyConfiguredResolutions(AppSettings settings)
        {
            ApplyMonitorIfSpecified(0, settings.PrimaryMonitorWidth, settings.PrimaryMonitorHeight);
            ApplyMonitorIfSpecified(1, settings.SecondaryMonitorWidth, settings.SecondaryMonitorHeight);
        }

        public void RestoreAll()
        {
            foreach (KeyValuePair<string, DevMode> pair in savedModes)
            {
                DevMode restoreMode = pair.Value;
                ChangeDisplaySettingsEx(pair.Key, ref restoreMode, IntPtr.Zero, 0, IntPtr.Zero);
            }

            savedModes.Clear();
        }

        private void ApplyMonitorIfSpecified(int screenIndex, int width, int height)
        {
            if (width <= 0 || height <= 0)
            {
                return;
            }

            Screen[] screens = Screen.AllScreens;
            if (screenIndex < 0 || screenIndex >= screens.Length)
            {
                return;
            }

            string deviceName = screens[screenIndex].DeviceName;
            SaveCurrentMode(deviceName);

            DevMode targetMode = savedModes[deviceName];
            targetMode.dmPelsWidth = width;
            targetMode.dmPelsHeight = height;
            targetMode.dmFields = DmPelsWidth | DmPelsHeight | DmBitsPerPel;

            int result = ChangeDisplaySettingsEx(deviceName, ref targetMode, IntPtr.Zero, 0, IntPtr.Zero);
            if (result != DispChangeSuccessful && result != DispChangeRestart)
            {
                return;
            }
        }

        private void SaveCurrentMode(string deviceName)
        {
            if (savedModes.ContainsKey(deviceName))
            {
                return;
            }

            DevMode currentMode = CreateDevMode();
            if (!EnumDisplaySettings(deviceName, EnumCurrentSettings, ref currentMode))
            {
                return;
            }

            savedModes[deviceName] = currentMode;
        }

        private static DevMode CreateDevMode()
        {
            DevMode mode = new DevMode();
            mode.dmSize = (short)Marshal.SizeOf(typeof(DevMode));
            return mode;
        }

        [DllImport("user32.dll", CharSet = CharSet.Ansi)]
        private static extern bool EnumDisplaySettings(string deviceName, int modeNum, ref DevMode devMode);

        [DllImport("user32.dll", CharSet = CharSet.Ansi)]
        private static extern int ChangeDisplaySettingsEx(
            string deviceName,
            ref DevMode devMode,
            IntPtr hwnd,
            int flags,
            IntPtr lParam);

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Ansi)]
        private struct DevMode
        {
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
            public string dmDeviceName;

            public short dmSpecVersion;
            public short dmDriverVersion;
            public short dmSize;
            public short dmDriverExtra;
            public int dmFields;
            public int dmPositionX;
            public int dmPositionY;
            public int dmDisplayOrientation;
            public int dmDisplayFixedOutput;
            public short dmColor;
            public short dmDuplex;
            public short dmYResolution;
            public short dmTTOption;
            public short dmCollate;

            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
            public string dmFormName;

            public short dmLogPixels;
            public int dmBitsPerPel;
            public int dmPelsWidth;
            public int dmPelsHeight;
            public int dmDisplayFlags;
            public int dmDisplayFrequency;
            public int dmICMMethod;
            public int dmICMIntent;
            public int dmMediaType;
            public int dmDitherType;
            public int dmReserved1;
            public int dmReserved2;
            public int dmPanningWidth;
            public int dmPanningHeight;
        }
    }
}
