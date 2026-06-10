using System;
using System.Threading;
using System.Windows.Forms;

namespace ArcadeCabinetUI
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            Application.ThreadException += Application_ThreadException;
            AppDomain.CurrentDomain.UnhandledException += CurrentDomain_UnhandledException;
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new AppApplicationContext());
        }

        private static void Application_ThreadException(object sender, ThreadExceptionEventArgs e)
        {
            ShowFatalError(e.Exception);
        }

        private static void CurrentDomain_UnhandledException(object sender, UnhandledExceptionEventArgs e)
        {
            ShowFatalError(e.ExceptionObject as Exception);
        }

        private static void ShowFatalError(Exception exception)
        {
            string message = exception == null
                ? "An unknown error occurred."
                : exception.Message;
            MessageBox.Show(
                message,
                "Arcade Cabinet UI",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
    }
}