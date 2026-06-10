using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using ArcadeCabinetUI.Models;
using ArcadeCabinetUI.Settings;

namespace ArcadeCabinetUI.Services
{
    public sealed class ArtworkMonitorManager : IDisposable
    {
        private readonly ArtworkService artworkService;
        private readonly Dictionary<int, ArtworkDisplayForm> displayForms;
        private bool artworkVisible;

        public ArtworkMonitorManager(ArtworkService artworkService)
        {
            this.artworkService = artworkService;
            displayForms = new Dictionary<int, ArtworkDisplayForm>();
            artworkVisible = true;
        }

        public bool ArtworkVisible
        {
            get { return artworkVisible; }
        }

        public void ApplySettings(AppSettings settings)
        {
            CloseAllForms();

            Screen[] screens = Screen.AllScreens;
            foreach (MonitorAssignment assignment in settings.MonitorAssignments)
            {
                if (!assignment.Enabled || assignment.ScreenIndex <= 0 || assignment.ScreenIndex >= screens.Length)
                {
                    continue;
                }

                ArtworkDisplayForm form = new ArtworkDisplayForm(screens[assignment.ScreenIndex], assignment);
                displayForms[assignment.ScreenIndex] = form;
                if (artworkVisible)
                {
                    form.Show();
                }
            }
        }

        public void ShowArtwork(AppSettings settings, string gameName)
        {
            foreach (KeyValuePair<int, ArtworkDisplayForm> pair in displayForms)
            {
                MonitorAssignment assignment = pair.Value.Assignment;
                Image image = artworkService.LoadArtwork(settings.ArtworkRootPath, assignment.ArtworkType, gameName);
                pair.Value.SetArtwork(image);
            }
        }

        public void ClearArtwork()
        {
            foreach (ArtworkDisplayForm form in displayForms.Values)
            {
                form.ClearArtwork();
            }
        }

        public void SetArtworkVisible(bool visible)
        {
            artworkVisible = visible;
            foreach (ArtworkDisplayForm form in displayForms.Values)
            {
                if (visible)
                {
                    form.Show();
                }
                else
                {
                    form.Hide();
                }
            }
        }

        public void ToggleArtworkVisible()
        {
            SetArtworkVisible(!artworkVisible);
        }

        public void Dispose()
        {
            CloseAllForms();
        }

        private void CloseAllForms()
        {
            foreach (ArtworkDisplayForm form in displayForms.Values)
            {
                form.Close();
                form.Dispose();
            }
            displayForms.Clear();
        }
    }
}
