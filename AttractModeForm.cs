using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;
using ArcadeCabinetUI.Models;
using ArcadeCabinetUI.Services;

namespace ArcadeCabinetUI
{
    public sealed class AttractModeForm : Form
    {
        private readonly AppController controller;
        private readonly AppApplicationContext appContext;
        private readonly PictureBox artworkBox;
        private readonly Label titleLabel;
        private readonly Label hintLabel;
        private readonly Label statusLabel;
        private readonly Label emptyLabel;
        private readonly Button browseButton;
        private readonly Timer rotateTimer;
        private readonly BackgroundWorker loadWorker;

        private IList<GameInfo> attractGames;
        private int currentIndex;
        private Image currentImage;

        public AttractModeForm(AppController controller, AppApplicationContext appContext)
        {
            this.controller = controller;
            this.appContext = appContext;

            Text = "Arcade Cabinet UI";
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            BackColor = Color.Black;
            KeyPreview = true;

            Rectangle bounds = Screen.PrimaryScreen.Bounds;
            Bounds = bounds;
            Location = bounds.Location;

            artworkBox = new PictureBox();
            artworkBox.Dock = DockStyle.Fill;
            artworkBox.BackColor = Color.Black;
            artworkBox.SizeMode = PictureBoxSizeMode.Zoom;

            Panel bottomPanel = new Panel();
            bottomPanel.Dock = DockStyle.Bottom;
            bottomPanel.Height = 120;
            bottomPanel.BackColor = Color.FromArgb(200, 0, 0, 0);

            titleLabel = new Label();
            titleLabel.Dock = DockStyle.Top;
            titleLabel.Height = 48;
            titleLabel.ForeColor = Color.White;
            titleLabel.BackColor = Color.Transparent;
            titleLabel.Font = new Font("Tahoma", 18f, FontStyle.Bold);
            titleLabel.TextAlign = ContentAlignment.MiddleCenter;

            browseButton = new Button();
            browseButton.Text = "Browse Games";
            browseButton.Size = new Size(220, 44);
            browseButton.Font = new Font("Tahoma", 12f, FontStyle.Bold);
            browseButton.Anchor = AnchorStyles.None;
            browseButton.Click += UserActivated;

            bottomPanel.Controls.Add(browseButton);
            bottomPanel.Controls.Add(titleLabel);
            bottomPanel.Resize += BottomPanel_Resize;
            CenterBrowseButton(bottomPanel);

            hintLabel = new Label();
            hintLabel.Dock = DockStyle.Top;
            hintLabel.Height = 40;
            hintLabel.ForeColor = Color.White;
            hintLabel.BackColor = Color.FromArgb(160, 0, 0, 0);
            hintLabel.Font = new Font("Tahoma", 11f, FontStyle.Regular);
            hintLabel.TextAlign = ContentAlignment.MiddleCenter;
            hintLabel.Text = "Click Browse Games, press any key, or press Enter to open the game list";

            statusLabel = new Label();
            statusLabel.Dock = DockStyle.Top;
            statusLabel.Height = 24;
            statusLabel.ForeColor = Color.Silver;
            statusLabel.BackColor = Color.FromArgb(120, 0, 0, 0);
            statusLabel.Font = new Font("Tahoma", 9f, FontStyle.Italic);
            statusLabel.TextAlign = ContentAlignment.MiddleCenter;
            statusLabel.Text = "Loading game list...";

            emptyLabel = new Label();
            emptyLabel.Dock = DockStyle.Fill;
            emptyLabel.ForeColor = Color.White;
            emptyLabel.BackColor = Color.Black;
            emptyLabel.Font = new Font("Tahoma", 16f, FontStyle.Regular);
            emptyLabel.TextAlign = ContentAlignment.MiddleCenter;
            emptyLabel.Text = "No games to display yet.\r\nUse Browse Games to configure MAME and add favorites.";
            emptyLabel.Visible = false;

            rotateTimer = new Timer();
            rotateTimer.Interval = Math.Max(3, controller.Settings.AttractIntervalSeconds) * 1000;
            rotateTimer.Tick += RotateTimer_Tick;

            loadWorker = new BackgroundWorker();
            loadWorker.DoWork += LoadWorker_DoWork;
            loadWorker.RunWorkerCompleted += LoadWorker_RunWorkerCompleted;

            Controls.Add(emptyLabel);
            Controls.Add(artworkBox);
            Controls.Add(bottomPanel);
            Controls.Add(statusLabel);
            Controls.Add(hintLabel);

            Click += UserActivated;
            artworkBox.Click += UserActivated;
            titleLabel.Click += UserActivated;
            hintLabel.Click += UserActivated;
            statusLabel.Click += UserActivated;
            emptyLabel.Click += UserActivated;
            KeyDown += AttractModeForm_KeyDown;

            Shown += AttractModeForm_Shown;
            FormClosing += AttractModeForm_FormClosing;
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            OpenBrowser();
            return true;
        }

        private void BottomPanel_Resize(object sender, EventArgs e)
        {
            CenterBrowseButton((Panel)sender);
        }

        private static void CenterBrowseButton(Panel panel)
        {
            Control button = panel.Controls[0];
            if (!(button is Button))
            {
                return;
            }

            button.Left = Math.Max(0, (panel.ClientSize.Width - button.Width) / 2);
            button.Top = panel.ClientSize.Height - button.Height - 8;
        }

        private void AttractModeForm_Shown(object sender, EventArgs e)
        {
            Activate();
            Focus();
            browseButton.Focus();

            if (string.IsNullOrEmpty(controller.Settings.MameExePath))
            {
                statusLabel.Text = "MAME is not configured yet. Click Browse Games to open Settings.";
                ShowEmptyState();
                return;
            }

            if (!loadWorker.IsBusy)
            {
                loadWorker.RunWorkerAsync();
            }
        }

        private void LoadWorker_DoWork(object sender, DoWorkEventArgs e)
        {
            controller.ArtworkService.RefreshIndex(controller.Settings.ArtworkRootPath);
        }

        private void LoadWorker_RunWorkerCompleted(object sender, RunWorkerCompletedEventArgs e)
        {
            if (e.Error != null)
            {
                statusLabel.Text = "Could not refresh artwork index.";
                ShowEmptyState();
                return;
            }

            if (!controller.IsGameCacheValid)
            {
                statusLabel.Text = "No game cache yet. Open Classic editor and use Rebuild.";
                ShowEmptyState();
                return;
            }

            attractGames = controller.GetAttractGames();
            currentIndex = 0;
            statusLabel.Text = string.Empty;

            if (attractGames.Count == 0)
            {
                statusLabel.Text = "No favorites yet. Click Browse Games to add games.";
                ShowEmptyState();
                return;
            }

            ShowCurrentGame();
            rotateTimer.Start();
        }

        private void AttractModeForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            rotateTimer.Stop();
            SetArtworkImage(null);
            controller.MonitorManager.ClearArtwork();
        }

        private void RotateTimer_Tick(object sender, EventArgs e)
        {
            if (attractGames == null || attractGames.Count == 0)
            {
                return;
            }

            currentIndex = (currentIndex + 1) % attractGames.Count;
            ShowCurrentGame();
        }

        private void ShowCurrentGame()
        {
            GameInfo game = attractGames[currentIndex];
            titleLabel.Text = game.Description;
            emptyLabel.Visible = false;
            artworkBox.Visible = true;

            Image image = controller.ArtworkService.LoadArtworkWithFallback(
                controller.Settings.ArtworkRootPath,
                controller.Settings.AttractArtworkType,
                game.Name);
            SetArtworkImage(image);

            controller.MonitorManager.ShowArtwork(controller.Settings, game.Name);
        }

        private void ShowEmptyState()
        {
            rotateTimer.Stop();
            titleLabel.Text = string.Empty;
            artworkBox.Visible = false;
            emptyLabel.Visible = true;
            SetArtworkImage(null);
            controller.MonitorManager.ClearArtwork();
        }

        private void SetArtworkImage(Image image)
        {
            if (currentImage != null)
            {
                currentImage.Dispose();
                currentImage = null;
            }

            currentImage = image;
            artworkBox.Image = currentImage;
        }

        private void UserActivated(object sender, EventArgs e)
        {
            OpenBrowser();
        }

        private void AttractModeForm_KeyDown(object sender, KeyEventArgs e)
        {
            OpenBrowser();
        }

        private void OpenBrowser()
        {
            rotateTimer.Stop();
            appContext.ShowCabinetBrowse();
        }
    }
}
