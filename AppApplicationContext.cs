using System;
using System.Windows.Forms;
using ArcadeCabinetUI.Services;

namespace ArcadeCabinetUI
{
    public sealed class AppApplicationContext : ApplicationContext
    {
        private readonly AppController controller;
        private AttractModeForm attractForm;
        private CabinetBrowseForm cabinetBrowseForm;
        private MainForm browserForm;
        private bool exiting;
        private bool switchingViews;

        public AppApplicationContext()
        {
            controller = new AppController();
            if (controller.Settings.StartInAttractMode)
            {
                ShowAttractMode();
            }
            else
            {
                ShowCabinetBrowse();
            }
        }

        public AppController Controller
        {
            get { return controller; }
        }

        public void ShowAttractMode()
        {
            AttractModeForm nextForm = new AttractModeForm(controller, this);

            MainForm = nextForm;
            attractForm = nextForm;

            HideCabinetBrowse();
            HideBrowser();

            AttachExitOnClose(nextForm);
            nextForm.Show();
        }

        public void ShowCabinetBrowse()
        {
            CabinetBrowseForm nextForm = new CabinetBrowseForm(controller, this);

            MainForm = nextForm;
            cabinetBrowseForm = nextForm;

            HideAttract();
            HideBrowser();

            AttachExitOnClose(nextForm);
            nextForm.Show();
        }

        public void ShowBrowser()
        {
            MainForm nextForm = new MainForm(controller, this);

            MainForm = nextForm;
            browserForm = (MainForm)nextForm;

            HideAttract();
            HideCabinetBrowse();

            AttachExitOnClose(nextForm);
            nextForm.Show();
        }

        public void ExitApplication()
        {
            if (exiting)
            {
                return;
            }

            exiting = true;
            HideAttract();
            HideCabinetBrowse();
            HideBrowser();
            controller.Dispose();
            ExitThread();
        }

        private void AttachExitOnClose(Form form)
        {
            form.FormClosing += Form_FormClosing;
        }

        private void DetachExitOnClose(Form form)
        {
            form.FormClosing -= Form_FormClosing;
        }

        private void Form_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (switchingViews || exiting)
            {
                return;
            }

            ExitApplication();
        }

        private void HideAttract()
        {
            if (attractForm == null)
            {
                return;
            }

            switchingViews = true;
            try
            {
                DetachExitOnClose(attractForm);
                attractForm.Close();
                attractForm.Dispose();
                attractForm = null;
            }
            finally
            {
                switchingViews = false;
            }
        }

        private void HideCabinetBrowse()
        {
            if (cabinetBrowseForm == null)
            {
                return;
            }

            switchingViews = true;
            try
            {
                DetachExitOnClose(cabinetBrowseForm);
                cabinetBrowseForm.Close();
                cabinetBrowseForm.Dispose();
                cabinetBrowseForm = null;
            }
            finally
            {
                switchingViews = false;
            }
        }

        private void HideBrowser()
        {
            if (browserForm == null)
            {
                return;
            }

            switchingViews = true;
            try
            {
                DetachExitOnClose(browserForm);
                browserForm.Close();
                browserForm.Dispose();
                browserForm = null;
            }
            finally
            {
                switchingViews = false;
            }
        }
    }
}
