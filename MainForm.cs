using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using ArcadeCabinetUI.Models;
using ArcadeCabinetUI.Services;
using ArcadeCabinetUI.Settings;

namespace ArcadeCabinetUI
{
    public sealed class MainForm : Form
    {
        private readonly AppController controller;
        private readonly AppApplicationContext appContext;

        private readonly TextBox searchTextBox;
        private readonly ListView gameListView;
        private readonly PictureBox previewPictureBox;
        private readonly Label gameTitleLabel;
        private readonly Label gameNameLabel;
        private readonly Label statusLabel;
        private readonly ToolStrip toolStrip;
        private readonly Timer idleTimer;
        private ToolStripButton launchButton;
        private ToolStripButton rebuildButton;
        private ToolStripButton settingsButton;
        private ToolStripButton toggleArtworkButton;
        private ToolStripButton favoriteButton;
        private ToolStripButton attractButton;
        private ToolStripComboBox listViewCombo;

        private Image previewImage;

        public MainForm(AppController controller, AppApplicationContext appContext)
        {
            this.controller = controller;
            this.appContext = appContext;

            Text = "Arcade Cabinet UI";
            MinimumSize = new Size(640, 480);
            StartPosition = FormStartPosition.CenterScreen;
            Size = new Size(640, 480);

            MenuStrip menuStrip = BuildMenuStrip();
            toolStrip = BuildToolStrip();
            searchTextBox = BuildSearchBox();
            gameListView = BuildGameListView();
            previewPictureBox = BuildPreviewPictureBox();
            gameTitleLabel = BuildTitleLabel();
            gameNameLabel = BuildNameLabel();
            statusLabel = BuildStatusLabel();

            idleTimer = new Timer();
            idleTimer.Interval = 1000;
            idleTimer.Tick += IdleTimer_Tick;

            SplitContainer split = new SplitContainer();
            split.Dock = DockStyle.Fill;
            split.SplitterDistance = 356;

            Panel leftPanel = new Panel();
            leftPanel.Dock = DockStyle.Fill;
            leftPanel.Padding = new Padding(4);

            Label searchLabel = new Label();
            searchLabel.Text = "Search:";
            searchLabel.Dock = DockStyle.Top;
            searchLabel.Height = 18;

            leftPanel.Controls.Add(gameListView);
            leftPanel.Controls.Add(searchTextBox);
            leftPanel.Controls.Add(searchLabel);

            Panel rightPanel = new Panel();
            rightPanel.Dock = DockStyle.Fill;
            rightPanel.Padding = new Padding(4);

            rightPanel.Controls.Add(previewPictureBox);
            rightPanel.Controls.Add(gameNameLabel);
            rightPanel.Controls.Add(gameTitleLabel);

            split.Panel1.Controls.Add(leftPanel);
            split.Panel2.Controls.Add(rightPanel);

            Controls.Add(split);
            Controls.Add(statusLabel);
            Controls.Add(toolStrip);
            Controls.Add(menuStrip);
            MainMenuStrip = menuStrip;

            FormClosing += MainForm_FormClosing;
            Shown += MainForm_Shown;
            KeyDown += MainForm_KeyDown;
            MouseMove += MainForm_UserActivity;
            MouseClick += MainForm_UserActivity;
            controller.GameRunningChanged += Controller_GameRunningChanged;

            UpdateToggleArtworkButtonText();
            ResetIdleTimer();
        }

        private AppSettings Settings
        {
            get { return controller.Settings; }
        }

        private MenuStrip BuildMenuStrip()
        {
            MenuStrip menu = new MenuStrip();

            ToolStripMenuItem fileMenu = new ToolStripMenuItem("&File");
            ToolStripMenuItem rebuildItem = new ToolStripMenuItem("&Rebuild Game Cache", null, RebuildGameCache_Click);
            rebuildItem.ShortcutKeys = Keys.F5;
            ToolStripMenuItem settingsItem = new ToolStripMenuItem("&Settings...", null, Settings_Click);
            ToolStripMenuItem exitItem = new ToolStripMenuItem("E&xit", null, ExitApplication_Click);

            fileMenu.DropDownItems.Add(rebuildItem);
            fileMenu.DropDownItems.Add(settingsItem);
            fileMenu.DropDownItems.Add(new ToolStripSeparator());
            fileMenu.DropDownItems.Add(exitItem);

            ToolStripMenuItem gameMenu = new ToolStripMenuItem("&Game");
            ToolStripMenuItem launchItem = new ToolStripMenuItem("&Launch", null, LaunchGame_Click);
            launchItem.ShortcutKeys = Keys.Control | Keys.L;
            ToolStripMenuItem toggleFavoriteItem = new ToolStripMenuItem("Toggle &Favorite", null, ToggleFavorite_Click);
            toggleFavoriteItem.ShortcutKeys = Keys.Control | Keys.D;
            ToolStripMenuItem showFavoritesItem = new ToolStripMenuItem("Show &Favorites", null, ShowFavoritesView_Click);
            ToolStripMenuItem showAllItem = new ToolStripMenuItem("Show &All Games", null, ShowAllGamesView_Click);
            ToolStripMenuItem showRecommendedItem = new ToolStripMenuItem("Show &Recommended", null, ShowRecommendedView_Click);
            ToolStripMenuItem keyboardItem = new ToolStripMenuItem("Keyboard Shortcuts...", null, KeyboardSettings_Click);
            ToolStripMenuItem showParentSetsItem = new ToolStripMenuItem("Show &Parent Sets (Working)", null, ShowParentSetsView_Click);
            gameMenu.DropDownItems.Add(launchItem);
            gameMenu.DropDownItems.Add(new ToolStripSeparator());
            gameMenu.DropDownItems.Add(toggleFavoriteItem);
            gameMenu.DropDownItems.Add(showFavoritesItem);
            gameMenu.DropDownItems.Add(showRecommendedItem);
            gameMenu.DropDownItems.Add(showAllItem);
            gameMenu.DropDownItems.Add(showParentSetsItem);
            gameMenu.DropDownItems.Add(new ToolStripSeparator());
            gameMenu.DropDownItems.Add(keyboardItem);

            ToolStripMenuItem displayMenu = new ToolStripMenuItem("&Display");
            ToolStripMenuItem attractItem = new ToolStripMenuItem("&Attract Mode", null, ReturnToAttract_Click);
            ToolStripMenuItem cabinetItem = new ToolStripMenuItem("&Cabinet Browse", null, OpenCabinetBrowse_Click);
            cabinetItem.ShortcutKeys = Keys.F2;
            ToolStripMenuItem toggleArtworkItem = new ToolStripMenuItem("&Toggle Artwork Monitors", null, ToggleArtwork_Click);
            toggleArtworkItem.ShortcutKeys = Keys.F11;
            ToolStripMenuItem monitorSettingsItem = new ToolStripMenuItem("&Monitor Settings...", null, Settings_Click);
            displayMenu.DropDownItems.Add(attractItem);
            displayMenu.DropDownItems.Add(cabinetItem);
            displayMenu.DropDownItems.Add(toggleArtworkItem);
            displayMenu.DropDownItems.Add(monitorSettingsItem);

            menu.Items.Add(fileMenu);
            menu.Items.Add(gameMenu);
            menu.Items.Add(displayMenu);
            return menu;
        }

        private ToolStrip BuildToolStrip()
        {
            ToolStrip strip = new ToolStrip();
            strip.GripStyle = ToolStripGripStyle.Hidden;

            launchButton = new ToolStripButton("Launch");
            launchButton.Click += LaunchGame_Click;

            rebuildButton = new ToolStripButton("Rebuild");
            rebuildButton.Click += RebuildGameCache_Click;

            favoriteButton = new ToolStripButton("Add Favorite");
            favoriteButton.Click += ToggleFavorite_Click;

            listViewCombo = new ToolStripComboBox();
            listViewCombo.DropDownStyle = ComboBoxStyle.DropDownList;
            listViewCombo.Items.Add("Favorites");
            listViewCombo.Items.Add("Recommended");
            listViewCombo.Items.Add("Parent Sets (Working)");
            listViewCombo.Items.Add("All Games");
            listViewCombo.SelectedIndex = GetBrowseListComboIndex(Settings.BrowseListMode);
            listViewCombo.SelectedIndexChanged += ListViewCombo_SelectedIndexChanged;

            attractButton = new ToolStripButton("Attract Mode");
            attractButton.Click += ReturnToAttract_Click;

            ToolStripButton cabinetButton = new ToolStripButton("Cabinet Browse");
            cabinetButton.Click += OpenCabinetBrowse_Click;

            settingsButton = new ToolStripButton("Settings");
            settingsButton.Click += Settings_Click;

            toggleArtworkButton = new ToolStripButton("Hide Artwork");
            toggleArtworkButton.Click += ToggleArtwork_Click;

            strip.Items.Add(launchButton);
            strip.Items.Add(rebuildButton);
            strip.Items.Add(favoriteButton);
            strip.Items.Add(new ToolStripSeparator());
            strip.Items.Add(listViewCombo);
            strip.Items.Add(new ToolStripSeparator());
            strip.Items.Add(attractButton);
            strip.Items.Add(cabinetButton);
            strip.Items.Add(settingsButton);
            strip.Items.Add(toggleArtworkButton);
            return strip;
        }

        private TextBox BuildSearchBox()
        {
            TextBox box = new TextBox();
            box.Dock = DockStyle.Top;
            box.TextChanged += SearchTextBox_TextChanged;
            return box;
        }

        private ListView BuildGameListView()
        {
            ListView list = new ListView();
            list.Dock = DockStyle.Fill;
            list.View = View.Details;
            list.FullRowSelect = true;
            list.HideSelection = false;
            list.GridLines = true;
            list.MultiSelect = false;
            list.Columns.Add("*", 18);
            list.Columns.Add("Game", 96);
            list.Columns.Add("ROM", 64);
            for (int i = 0; i < ArtworkService.AllArtworkTypes.Length; i++)
            {
                ArtworkType artworkType = ArtworkService.AllArtworkTypes[i];
                list.Columns.Add(ArtworkService.GetCompactColumnHeader(artworkType), 26);
            }
            list.SelectedIndexChanged += GameListView_SelectedIndexChanged;
            list.DoubleClick += LaunchGame_Click;
            list.ContextMenuStrip = BuildGameListContextMenu();
            return list;
        }

        private ContextMenuStrip BuildGameListContextMenu()
        {
            ContextMenuStrip menu = new ContextMenuStrip();
            ToolStripMenuItem launchItem = new ToolStripMenuItem("Launch", null, LaunchGame_Click);
            ToolStripMenuItem favoriteItem = new ToolStripMenuItem("Toggle Favorite", null, ToggleFavorite_Click);
            menu.Items.Add(launchItem);
            menu.Items.Add(favoriteItem);
            return menu;
        }

        private PictureBox BuildPreviewPictureBox()
        {
            PictureBox box = new PictureBox();
            box.Dock = DockStyle.Fill;
            box.BackColor = Color.Black;
            box.SizeMode = PictureBoxSizeMode.Zoom;
            return box;
        }

        private Label BuildTitleLabel()
        {
            Label label = new Label();
            label.Dock = DockStyle.Top;
            label.Height = 22;
            label.Font = new Font(Font.FontFamily, 12f, FontStyle.Bold);
            label.TextAlign = ContentAlignment.MiddleLeft;
            return label;
        }

        private Label BuildNameLabel()
        {
            Label label = new Label();
            label.Dock = DockStyle.Top;
            label.Height = 16;
            label.ForeColor = SystemColors.GrayText;
            label.TextAlign = ContentAlignment.MiddleLeft;
            return label;
        }

        private Label BuildStatusLabel()
        {
            Label label = new Label();
            label.Dock = DockStyle.Bottom;
            label.Height = 22;
            label.BorderStyle = BorderStyle.Fixed3D;
            label.TextAlign = ContentAlignment.MiddleLeft;
            label.Padding = new Padding(4, 0, 0, 0);
            return label;
        }

        private void MainForm_Shown(object sender, EventArgs e)
        {
            idleTimer.Start();

            if (string.IsNullOrEmpty(Settings.MameExePath))
            {
                MessageBox.Show(
                    this,
                    "Configure your MAME executable, ROM folder, and artwork folder in Settings before loading games.",
                    Text,
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
                OpenSettings();
            }
            else
            {
                LoadCurrentBrowseList();
            }
        }

        private void MainForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            idleTimer.Stop();
            controller.GameRunningChanged -= Controller_GameRunningChanged;
            SetPreviewImage(null);
        }

        private void Controller_GameRunningChanged(object sender, EventArgs e)
        {
            if (InvokeRequired)
            {
                BeginInvoke(new EventHandler(Controller_GameRunningChanged), sender, e);
                return;
            }

            UpdateToggleArtworkButtonText();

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

        private void MainForm_UserActivity(object sender, EventArgs e)
        {
            ResetIdleTimer();
        }

        private void MainForm_KeyDown(object sender, KeyEventArgs e)
        {
            ResetIdleTimer();
            if (e.KeyCode == Keys.Escape)
            {
                ReturnToAttract_Click(this, EventArgs.Empty);
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.F2)
            {
                OpenCabinetBrowse_Click(this, EventArgs.Empty);
                e.Handled = true;
            }
        }

        private void OpenCabinetBrowse_Click(object sender, EventArgs e)
        {
            idleTimer.Stop();
            appContext.ShowCabinetBrowse();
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
                idleTimer.Stop();
                ReturnToAttract_Click(this, EventArgs.Empty);
            }
        }

        private int idleSecondsRemaining;

        private void ResetIdleTimer()
        {
            idleSecondsRemaining = Settings.BrowserIdleSeconds;
        }

        private void ReturnToAttract_Click(object sender, EventArgs e)
        {
            if (controller.IsGameRunning)
            {
                return;
            }

            idleTimer.Stop();
            appContext.ShowAttractMode();
        }

        private void ExitApplication_Click(object sender, EventArgs e)
        {
            idleTimer.Stop();
            appContext.ExitApplication();
        }

        private void Settings_Click(object sender, EventArgs e)
        {
            OpenSettings();
        }

        private void KeyboardSettings_Click(object sender, EventArgs e)
        {
            using (KeyboardSettingsForm form = new KeyboardSettingsForm(Settings))
            {
                if (form.ShowDialog(this) == DialogResult.OK)
                {
                    controller.ReloadSettings();
                }
            }
        }

        private void OpenSettings()
        {
            using (SettingsForm form = new SettingsForm(Settings))
            {
                if (form.ShowDialog(this) == DialogResult.OK)
                {
                    controller.ReloadSettings();
                    UpdateToggleArtworkButtonText();
                    listViewCombo.SelectedIndex = GetBrowseListComboIndex(Settings.BrowseListMode);
                    ResetIdleTimer();
                    LoadCurrentBrowseList();
                }
            }
        }

        private void ToggleArtwork_Click(object sender, EventArgs e)
        {
            controller.MonitorManager.ToggleArtworkVisible();
            UpdateToggleArtworkButtonText();
        }

        private void UpdateToggleArtworkButtonText()
        {
            toggleArtworkButton.Text = controller.MonitorManager.ArtworkVisible ? "Hide Artwork" : "Show Artwork";
        }

        private void LoadCurrentBrowseList()
        {
            if (!controller.IsGameCacheValid)
            {
                gameListView.Items.Clear();
                statusLabel.Text = controller.IsGameCacheAvailable
                    ? "Game cache is out of date. Use Rebuild to scan MAME."
                    : "No game cache yet. Use Rebuild to scan MAME.";
                return;
            }

            ApplySearchFilter();
        }

        private void RebuildGameCache_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrEmpty(Settings.MameExePath))
            {
                MessageBox.Show(
                    this,
                    "Configure your MAME executable in Settings before rebuilding the game cache.",
                    Text,
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
                OpenSettings();
                return;
            }

            Cursor previous = Cursor;
            Cursor = Cursors.WaitCursor;
            statusLabel.Text = "Rebuilding game cache from MAME...";
            Refresh();

            try
            {
                controller.RebuildGameCache(this);
                ApplySearchFilter();
                statusLabel.Text = "Cache rebuilt. " + controller.GetBrowseList(Settings.BrowseListMode).Count +
                                   " games in " + AppSettings.GetBrowseListModeLabel(Settings.BrowseListMode) + ".";
                ResetIdleTimer();
            }
            catch (Exception ex)
            {
                statusLabel.Text = "Failed to rebuild game cache.";
                MessageBox.Show(this, ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                Cursor = previous;
            }
        }

        private void SearchTextBox_TextChanged(object sender, EventArgs e)
        {
            ApplySearchFilter();
        }

        private void ApplySearchFilter()
        {
            string filter = searchTextBox.Text.Trim();
            gameListView.BeginUpdate();
            gameListView.Items.Clear();

            PopulateBrowseItems(filter);

            gameListView.EndUpdate();
            UpdateFavoriteButtonText();
            UpdateListStatusText();
        }

        private void PopulateBrowseItems(string filter)
        {
            IList<GameInfo> games = controller.GetFilteredGames(filter);
            for (int i = 0; i < games.Count; i++)
            {
                AddGameListItem(games[i]);
            }
        }

        private void AddGameListItem(GameInfo game)
        {
            ListViewItem item = new ListViewItem(Settings.IsFavorite(game.Name) ? "*" : string.Empty);
            item.SubItems.Add(game.Description);
            item.SubItems.Add(game.Name);
            for (int i = 0; i < ArtworkService.AllArtworkTypes.Length; i++)
            {
                ArtworkType artworkType = ArtworkService.AllArtworkTypes[i];
                item.SubItems.Add(controller.ArtworkService.GetAvailabilityText(game.Name, artworkType));
            }
            item.Tag = game;
            gameListView.Items.Add(item);
        }

        private void UpdateListStatusText()
        {
            switch (Settings.BrowseListMode)
            {
                case BrowseListMode.Favorites:
                    statusLabel.Text = gameListView.Items.Count + " favorites shown (" +
                                       Settings.FavoriteGameNames.Count + " total).";
                    break;
                case BrowseListMode.Recommended:
                    statusLabel.Text = gameListView.Items.Count + " recommended games shown.";
                    break;
                case BrowseListMode.ParentSets:
                    statusLabel.Text = gameListView.Items.Count + " playable parent sets shown.";
                    break;
                default:
                    statusLabel.Text = gameListView.Items.Count + " games shown.";
                    break;
            }
        }

        private void UpdateFavoriteButtonText()
        {
            GameInfo game = GetSelectedGame();
            if (game == null)
            {
                favoriteButton.Text = "Add Favorite";
                favoriteButton.Enabled = false;
                return;
            }

            favoriteButton.Enabled = true;
            favoriteButton.Text = Settings.IsFavorite(game.Name) ? "Remove Favorite" : "Add Favorite";
        }

        private void ListViewCombo_SelectedIndexChanged(object sender, EventArgs e)
        {
            Settings.BrowseListMode = GetBrowseListModeFromComboIndex(listViewCombo.SelectedIndex);
            Settings.Save();
            ApplySearchFilter();
        }

        private static int GetBrowseListComboIndex(BrowseListMode mode)
        {
            switch (mode)
            {
                case BrowseListMode.Favorites:
                    return 0;
                case BrowseListMode.Recommended:
                    return 1;
                case BrowseListMode.ParentSets:
                    return 2;
                default:
                    return 3;
            }
        }

        private static BrowseListMode GetBrowseListModeFromComboIndex(int index)
        {
            switch (index)
            {
                case 0:
                    return BrowseListMode.Favorites;
                case 1:
                    return BrowseListMode.Recommended;
                case 2:
                    return BrowseListMode.ParentSets;
                default:
                    return BrowseListMode.AllGames;
            }
        }

        private void ShowFavoritesView_Click(object sender, EventArgs e)
        {
            Settings.BrowseListMode = BrowseListMode.Favorites;
            listViewCombo.SelectedIndex = 0;
            Settings.Save();
            ApplySearchFilter();
        }

        private void ShowRecommendedView_Click(object sender, EventArgs e)
        {
            Settings.BrowseListMode = BrowseListMode.Recommended;
            listViewCombo.SelectedIndex = 1;
            Settings.Save();
            ApplySearchFilter();
        }

        private void ShowAllGamesView_Click(object sender, EventArgs e)
        {
            Settings.BrowseListMode = BrowseListMode.AllGames;
            listViewCombo.SelectedIndex = 3;
            Settings.Save();
            ApplySearchFilter();
        }

        private void ShowParentSetsView_Click(object sender, EventArgs e)
        {
            Settings.BrowseListMode = BrowseListMode.ParentSets;
            listViewCombo.SelectedIndex = 2;
            Settings.Save();
            ApplySearchFilter();
        }

        private void ToggleFavorite_Click(object sender, EventArgs e)
        {
            GameInfo game = GetSelectedGame();
            if (game == null)
            {
                MessageBox.Show(this, "Select a game first.", Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            Settings.ToggleFavorite(game.Name);
            Settings.Save();
            controller.NotifyFavoritesChanged();
            ApplySearchFilter();

            if (gameListView.Items.Count > 0)
            {
                SelectGameInList(game.Name);
            }
        }

        private void SelectGameInList(string gameName)
        {
            foreach (ListViewItem item in gameListView.Items)
            {
                GameInfo itemGame = item.Tag as GameInfo;
                if (itemGame != null && itemGame.Name.Equals(gameName, StringComparison.OrdinalIgnoreCase))
                {
                    item.Selected = true;
                    item.Focused = true;
                    item.EnsureVisible();
                    return;
                }
            }
        }

        private void GameListView_SelectedIndexChanged(object sender, EventArgs e)
        {
            GameInfo game = GetSelectedGame();
            if (game == null)
            {
                gameTitleLabel.Text = string.Empty;
                gameNameLabel.Text = string.Empty;
                SetPreviewImage(null);
                controller.MonitorManager.ClearArtwork();
                UpdateFavoriteButtonText();
                return;
            }

            gameTitleLabel.Text = game.Description;
            gameNameLabel.Text = game.Name;

            Image image = controller.ArtworkService.LoadArtwork(
                Settings.ArtworkRootPath,
                Settings.PreviewArtworkType,
                game.Name);
            SetPreviewImage(image);

            controller.MonitorManager.ShowArtwork(Settings, game.Name);
            UpdateFavoriteButtonText();
        }

        private void LaunchGame_Click(object sender, EventArgs e)
        {
            GameInfo game = GetSelectedGame();
            if (game == null)
            {
                MessageBox.Show(this, "Select a game first.", Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            try
            {
                controller.LaunchGame(game.Name);
                UpdateToggleArtworkButtonText();
                statusLabel.Text = "Launched " + game.Name + ".";
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private GameInfo GetSelectedGame()
        {
            if (gameListView.SelectedItems.Count == 0)
            {
                return null;
            }
            return gameListView.SelectedItems[0].Tag as GameInfo;
        }

        private void SetPreviewImage(Image image)
        {
            if (previewImage != null)
            {
                previewImage.Dispose();
                previewImage = null;
            }

            previewImage = image;
            previewPictureBox.Image = previewImage;
        }
    }
}
