using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using ArcadeCabinetUI.Controls;
using ArcadeCabinetUI.Models;
using ArcadeCabinetUI.Services;
using ArcadeCabinetUI.Settings;

namespace ArcadeCabinetUI
{
    public sealed class CabinetBrowseForm : Form
    {
        private readonly AppController controller;
        private readonly AppApplicationContext appContext;
        private readonly ArcadeGameListControl gameList;
        private readonly Panel artworkPanel;
        private readonly PictureBox artworkBox;
        private readonly FooterPanel footerPanel;
        private readonly LetterJumpIndicator letterIndicator;
        private readonly Timer idleTimer;
        private readonly BackgroundWorker loadWorker;

        private int idleSecondsRemaining;
        private Image previewImage;

        public CabinetBrowseForm(AppController controller, AppApplicationContext appContext)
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

            gameList = new ArcadeGameListControl();
            gameList.Dock = DockStyle.Left;
            gameList.Width = Math.Max(340, (int)(bounds.Width * 0.34f));
            gameList.TabStop = false;
            gameList.SelectedIndexChanged += GameList_SelectedIndexChanged;
            gameList.LaunchRequested += LaunchSelectedGame;

            artworkPanel = new Panel();
            artworkPanel.Dock = DockStyle.Fill;
            artworkPanel.BackColor = Color.FromArgb(8, 8, 12);
            artworkPanel.Paint += ArtworkPanel_Paint;

            Panel artworkInner = new Panel();
            artworkInner.Dock = DockStyle.Fill;
            artworkInner.Padding = new Padding(44, 44, 44, 56);
            artworkInner.BackColor = Color.Transparent;

            artworkBox = new PictureBox();
            artworkBox.SizeMode = PictureBoxSizeMode.Zoom;
            artworkBox.BackColor = Color.Black;
            artworkBox.Dock = DockStyle.Fill;

            artworkInner.Controls.Add(artworkBox);
            artworkPanel.Controls.Add(artworkInner);

            footerPanel = new FooterPanel();
            footerPanel.Dock = DockStyle.Bottom;
            footerPanel.Height = 44;
            footerPanel.SetMessage(BuildFooterHint());

            letterIndicator = new LetterJumpIndicator();
            letterIndicator.Visible = false;

            idleTimer = new Timer();
            idleTimer.Interval = 1000;
            idleTimer.Tick += IdleTimer_Tick;

            loadWorker = new BackgroundWorker();
            loadWorker.DoWork += LoadWorker_DoWork;
            loadWorker.RunWorkerCompleted += LoadWorker_RunWorkerCompleted;

            Controls.Add(artworkPanel);
            Controls.Add(gameList);
            Controls.Add(footerPanel);
            Controls.Add(letterIndicator);

            Resize += CabinetBrowseForm_Resize;
            Shown += CabinetBrowseForm_Shown;
            FormClosing += CabinetBrowseForm_FormClosing;
            KeyDown += CabinetBrowseForm_KeyDown;
            MouseMove += ResetIdleTimer;
            MouseClick += ResetIdleTimer;
            controller.GameRunningChanged += Controller_GameRunningChanged;
        }

        private AppSettings Settings
        {
            get { return controller.Settings; }
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            ResetIdleTimer();
            if (HandleBrowseInput(new KeyEventArgs(keyData)))
            {
                return true;
            }

            return base.ProcessCmdKey(ref msg, keyData);
        }

        private void CabinetBrowseForm_Shown(object sender, EventArgs e)
        {
            idleTimer.Start();
            ResetIdleTimer();
            Activate();
            Focus();

            if (string.IsNullOrEmpty(Settings.MameExePath))
            {
                footerPanel.SetMessage("MAME is not configured. Press F2 for Classic editor, then open Settings.");
                return;
            }

            if (!loadWorker.IsBusy)
            {
                loadWorker.RunWorkerAsync();
            }
        }

        private void CabinetBrowseForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            idleTimer.Stop();
            letterIndicator.StopTimer();
            controller.GameRunningChanged -= Controller_GameRunningChanged;
            SetPreviewImage(null);
            controller.MonitorManager.ClearArtwork();
        }

        private void Controller_GameRunningChanged(object sender, EventArgs e)
        {
            if (InvokeRequired)
            {
                BeginInvoke(new EventHandler(Controller_GameRunningChanged), sender, e);
                return;
            }

            if (controller.IsGameRunning)
            {
                idleTimer.Stop();
                return;
            }

            if (!IsDisposed && Visible)
            {
                ResetIdleTimer();
                idleTimer.Start();
            }
        }

        private void LoadWorker_DoWork(object sender, DoWorkEventArgs e)
        {
            controller.ArtworkService.RefreshIndex(Settings.ArtworkRootPath);
        }

        private void LoadWorker_RunWorkerCompleted(object sender, RunWorkerCompletedEventArgs e)
        {
            if (e.Error != null)
            {
                footerPanel.SetMessage("Could not refresh artwork index.");
                return;
            }

            RefreshGameList();
        }

        private void RefreshGameList()
        {
            gameList.SetHeaderText(AppSettings.GetBrowseListModeLabel(Settings.BrowseListMode));

            if (!controller.IsGameCacheValid)
            {
                gameList.SetGames(new List<GameInfo>());
                footerPanel.SetMessage(controller.IsGameCacheAvailable
                    ? "Game cache is out of date. Press F2 for Classic editor, then Rebuild."
                    : "No game cache yet. Open Classic editor (F2) and use Rebuild.");
                return;
            }

            gameList.SetGames(controller.GetBrowseGames());
            footerPanel.SetMessage(BuildFooterHint());

            if (gameList.GameCount > 0 && gameList.SelectedIndex < 0)
            {
                gameList.SelectedIndex = 0;
            }
            else
            {
                UpdateSelectionPreview();
            }
        }

        private void GameList_SelectedIndexChanged(object sender, EventArgs e)
        {
            UpdateSelectionPreview();
            ResetIdleTimer();
        }

        private void UpdateSelectionPreview()
        {
            GameInfo game = gameList.SelectedGame;
            if (game == null)
            {
                footerPanel.SetTitle(string.Empty, string.Empty);
                SetPreviewImage(null);
                controller.MonitorManager.ClearArtwork();
                artworkPanel.Invalidate();
                return;
            }

            footerPanel.SetTitle(game.Description, game.Name);

            Image image = controller.ArtworkService.LoadArtworkWithFallback(
                Settings.ArtworkRootPath,
                Settings.PreviewArtworkType,
                game.Name);
            SetPreviewImage(image);
            controller.MonitorManager.ShowArtwork(Settings, game.Name);
            artworkPanel.Invalidate();
        }

        private void ArtworkPanel_Paint(object sender, PaintEventArgs e)
        {
            GameInfo game = gameList.SelectedGame;
            if (game == null)
            {
                DrawEmptyArtworkMessage(e.Graphics, artworkPanel.ClientRectangle);
                return;
            }

            Rectangle frame = GetArtworkFrame(artworkPanel.ClientRectangle);
            DrawArtworkFrame(e.Graphics, frame);

            if (previewImage == null)
            {
                DrawMissingArtworkMessage(e.Graphics, frame, game.Name);
            }
        }

        private void DrawArtworkFrame(Graphics g, Rectangle frame)
        {
            using (LinearGradientBrush bezel = new LinearGradientBrush(
                frame,
                Color.FromArgb(255, 45, 40, 28),
                Color.FromArgb(255, 18, 16, 12),
                LinearGradientMode.Vertical))
            {
                g.FillRectangle(bezel, frame);
            }

            using (Pen outer = new Pen(Color.FromArgb(220, 255, 190, 70), 3f))
            using (Pen inner = new Pen(Color.FromArgb(80, 255, 255, 255)))
            {
                g.DrawRectangle(outer, frame.X, frame.Y, frame.Width - 1, frame.Height - 1);
                Rectangle inset = frame;
                inset.Inflate(-8, -8);
                g.DrawRectangle(inner, inset.X, inset.Y, inset.Width - 1, inset.Height - 1);
            }
        }

        private static Rectangle GetArtworkFrame(Rectangle panelBounds)
        {
            int margin = 36;
            int titleSpace = 72;
            Rectangle frame = new Rectangle(
                panelBounds.Left + margin,
                panelBounds.Top + margin,
                panelBounds.Width - (margin * 2),
                panelBounds.Height - (margin * 2) - titleSpace);
            return frame;
        }

        private void DrawEmptyArtworkMessage(Graphics g, Rectangle bounds)
        {
            string message = "Select a game";
            using (Font font = new Font("Tahoma", 20f, FontStyle.Bold))
            using (Brush brush = new SolidBrush(Color.FromArgb(120, 255, 255, 255)))
            {
                DrawCenteredString(g, message, font, brush, bounds);
            }
        }

        private void DrawMissingArtworkMessage(Graphics g, Rectangle frame, string gameName)
        {
            string message = "No artwork for " + gameName;
            using (Font font = new Font("Tahoma", 14f, FontStyle.Italic))
            using (Brush brush = new SolidBrush(Color.FromArgb(140, 220, 220, 230)))
            {
                DrawCenteredString(g, message, font, brush, frame);
            }
        }

        private static void DrawCenteredString(Graphics g, string text, Font font, Brush brush, Rectangle bounds)
        {
            SizeF size = g.MeasureString(text, font);
            float x = bounds.Left + ((bounds.Width - size.Width) / 2f);
            float y = bounds.Top + ((bounds.Height - size.Height) / 2f);
            g.DrawString(text, font, brush, x, y);
        }

        private void CabinetBrowseForm_Resize(object sender, EventArgs e)
        {
            if (letterIndicator.Visible)
            {
                letterIndicator.UpdateLayout(ClientSize);
            }
        }

        private void ShowPageLetterIndicator()
        {
            if (gameList.SelectedGame == null)
            {
                return;
            }

            letterIndicator.ShowLetter(gameList.GetSelectedSortLetter(), ClientSize);
        }

        private void CabinetBrowseForm_KeyDown(object sender, KeyEventArgs e)
        {
            ResetIdleTimer();

            if (HandleBrowseInput(e))
            {
                e.Handled = true;
            }
        }

        private bool HandleBrowseInput(KeyEventArgs e)
        {
            KeyboardBindings bindings = Settings.KeyboardBindings;
            InputAction? action = bindings.TryGetAction(e);
            if (!action.HasValue)
            {
                return false;
            }

            switch (action.Value)
            {
                case InputAction.BrowseReturnToAttract:
                    ReturnToAttract();
                    return true;
                case InputAction.BrowseLaunchGame:
                    LaunchSelectedGame(this, EventArgs.Empty);
                    return true;
                case InputAction.BrowseNavigateUp:
                    gameList.MoveSelection(-1);
                    return true;
                case InputAction.BrowseNavigateDown:
                    gameList.MoveSelection(1);
                    return true;
                case InputAction.BrowseNavigatePreviousLetter:
                    gameList.MoveByLetter(-1);
                    return true;
                case InputAction.BrowseNavigateNextLetter:
                    gameList.MoveByLetter(1);
                    return true;
                case InputAction.BrowsePageUp:
                    gameList.MovePage(-1);
                    ShowPageLetterIndicator();
                    return true;
                case InputAction.BrowsePageDown:
                    gameList.MovePage(1);
                    ShowPageLetterIndicator();
                    return true;
                case InputAction.BrowseFirst:
                    gameList.MoveToFirst();
                    return true;
                case InputAction.BrowseLast:
                    gameList.MoveToLast();
                    return true;
                case InputAction.BrowseAddFavorite:
                    AddFavorite();
                    return true;
                case InputAction.BrowseRemoveFavorite:
                    RemoveFavorite();
                    return true;
                case InputAction.BrowseListNext:
                    CycleBrowseListMode(1);
                    return true;
                case InputAction.BrowseListPrevious:
                    CycleBrowseListMode(-1);
                    return true;
                case InputAction.BrowseOpenClassicEditor:
                    OpenClassicBrowser();
                    return true;
                default:
                    return false;
            }
        }

        private void CycleBrowseListMode(int direction)
        {
            int modeCount = 4;
            int next = ((int)Settings.BrowseListMode + direction + modeCount) % modeCount;
            Settings.BrowseListMode = (BrowseListMode)next;
            Settings.Save();
            RefreshGameList();
        }

        private void AddFavorite()
        {
            GameInfo game = gameList.SelectedGame;
            if (game == null || Settings.IsFavorite(game.Name))
            {
                return;
            }

            Settings.AddFavorite(game.Name);
            Settings.Save();
            controller.NotifyFavoritesChanged();
            RefreshGameList();
        }

        private void RemoveFavorite()
        {
            GameInfo game = gameList.SelectedGame;
            if (game == null || !Settings.IsFavorite(game.Name))
            {
                return;
            }

            Settings.RemoveFavorite(game.Name);
            Settings.Save();
            controller.NotifyFavoritesChanged();
            RefreshGameList();
        }

        private void LaunchSelectedGame(object sender, EventArgs e)
        {
            GameInfo game = gameList.SelectedGame;
            if (game == null)
            {
                footerPanel.SetMessage("Select a game to launch.");
                return;
            }

            try
            {
                controller.LaunchGame(game.Name);
                footerPanel.SetMessage("Launched " + game.Name + ".");
            }
            catch (Exception ex)
            {
                footerPanel.SetMessage(ex.Message);
            }
        }

        private void OpenClassicBrowser()
        {
            idleTimer.Stop();
            appContext.ShowBrowser();
        }

        private void ReturnToAttract()
        {
            if (controller.IsGameRunning)
            {
                return;
            }

            idleTimer.Stop();
            appContext.ShowAttractMode();
        }

        private void IdleTimer_Tick(object sender, EventArgs e)
        {
            if (Settings.BrowserIdleSeconds <= 0 || controller.IsGameRunning)
            {
                return;
            }

            idleSecondsRemaining--;
            if (idleSecondsRemaining <= 0)
            {
                ReturnToAttract();
            }
        }

        private void ResetIdleTimer(object sender, EventArgs e)
        {
            ResetIdleTimer();
        }

        private void ResetIdleTimer()
        {
            idleSecondsRemaining = Settings.BrowserIdleSeconds;
        }

        private string BuildFooterHint()
        {
            return "Keys configurable in Settings > Keyboard";
        }

        private void SetPreviewImage(Image image)
        {
            if (previewImage != null)
            {
                previewImage.Dispose();
                previewImage = null;
            }

            previewImage = image;
            artworkBox.Image = previewImage;
        }

        private sealed class LetterJumpIndicator : Panel
        {
            private const int HideDelayMs = 1000;
            private char letter;
            private readonly Timer hideTimer;

            public LetterJumpIndicator()
            {
                hideTimer = new Timer();
                hideTimer.Interval = HideDelayMs;
                hideTimer.Tick += HideTimer_Tick;

                DoubleBuffered = true;
                TabStop = false;
                Visible = false;
            }

            public void ShowLetter(char value, Size formClientSize)
            {
                letter = value;
                UpdateLayout(formClientSize);
                Visible = true;
                BringToFront();
                Invalidate();

                hideTimer.Stop();
                hideTimer.Start();
            }

            public void UpdateLayout(Size formClientSize)
            {
                int width = Math.Max(80, (int)(formClientSize.Width * 0.25f));
                int height = Math.Max(80, (int)(formClientSize.Height * 0.25f));
                Size = new Size(width, height);
                Location = new Point(
                    (formClientSize.Width - width) / 2,
                    (formClientSize.Height - height) / 2);
            }

            public void StopTimer()
            {
                hideTimer.Stop();
            }

            private void HideTimer_Tick(object sender, EventArgs e)
            {
                hideTimer.Stop();
                Visible = false;
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                base.OnPaint(e);
                Graphics g = e.Graphics;
                Rectangle bounds = ClientRectangle;

                using (LinearGradientBrush background = new LinearGradientBrush(
                    bounds,
                    Color.FromArgb(245, 18, 16, 28),
                    Color.FromArgb(245, 8, 8, 14),
                    LinearGradientMode.Vertical))
                {
                    g.FillRectangle(background, bounds);
                }

                using (Pen outer = new Pen(Color.FromArgb(240, 255, 190, 70), 4f))
                using (Pen inner = new Pen(Color.FromArgb(100, 255, 255, 255)))
                {
                    g.DrawRectangle(outer, 2, 2, bounds.Width - 5, bounds.Height - 5);
                    Rectangle inset = bounds;
                    inset.Inflate(-10, -10);
                    g.DrawRectangle(inner, inset.X, inset.Y, inset.Width - 1, inset.Height - 1);
                }

                string text = letter.ToString();
                float fontSize = bounds.Height * 0.62f;
                using (Font font = new Font("Tahoma", fontSize, FontStyle.Bold, GraphicsUnit.Pixel))
                using (Brush textBrush = new SolidBrush(Color.FromArgb(255, 255, 210, 90)))
                {
                    SizeF textSize = g.MeasureString(text, font);
                    float x = (bounds.Width - textSize.Width) / 2f;
                    float y = (bounds.Height - textSize.Height) / 2f;
                    g.DrawString(text, font, textBrush, x, y);
                }
            }
        }

        private sealed class FooterPanel : Panel
        {
            private string titleText;
            private string romText;
            private string messageText;

            public FooterPanel()
            {
                titleText = string.Empty;
                romText = string.Empty;
                messageText = string.Empty;
                DoubleBuffered = true;
                BackColor = Color.FromArgb(220, 8, 8, 14);
                Height = 44;
            }

            public void SetTitle(string title, string romName)
            {
                titleText = title ?? string.Empty;
                romText = romName ?? string.Empty;
                Invalidate();
            }

            public void SetMessage(string message)
            {
                messageText = message ?? string.Empty;
                Invalidate();
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                base.OnPaint(e);
                Graphics g = e.Graphics;
                Rectangle bounds = ClientRectangle;

                using (LinearGradientBrush background = new LinearGradientBrush(
                    bounds,
                    Color.FromArgb(255, 18, 16, 24),
                    Color.FromArgb(255, 8, 8, 12),
                    LinearGradientMode.Vertical))
                {
                    g.FillRectangle(background, bounds);
                }

                using (Pen line = new Pen(Color.FromArgb(120, 255, 190, 60), 2f))
                {
                    g.DrawLine(line, 0, 0, bounds.Width, 0);
                }

                if (titleText.Length > 0)
                {
                    using (Font titleFont = new Font("Tahoma", 12f, FontStyle.Bold))
                    using (Brush titleBrush = new SolidBrush(Color.FromArgb(255, 240, 210, 90)))
                    {
                        g.DrawString(titleText, titleFont, titleBrush, 16f, 6f);
                    }

                    using (Font romFont = new Font("Tahoma", 9f, FontStyle.Regular))
                    using (Brush romBrush = new SolidBrush(Color.FromArgb(180, 190, 200)))
                    {
                        g.DrawString(romText, romFont, romBrush, 16f, 24f);
                    }
                }

                using (Font messageFont = new Font("Tahoma", 9f, FontStyle.Regular))
                using (Brush messageBrush = new SolidBrush(Color.FromArgb(170, 200, 205, 215)))
                {
                    SizeF size = g.MeasureString(messageText, messageFont);
                    float x = bounds.Width - size.Width - 16f;
                    float y = (bounds.Height - size.Height) / 2f;
                    g.DrawString(messageText, messageFont, messageBrush, x, y);
                }
            }
        }
    }
}
