using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using ArcadeCabinetUI.Models;
using ArcadeCabinetUI.Settings;

namespace ArcadeCabinetUI
{
    public sealed class SettingsForm : Form
    {
        private readonly AppSettings settings;
        private readonly TextBox mamePathTextBox;
        private readonly TextBox romPathTextBox;
        private readonly TextBox artworkPathTextBox;
        private readonly ComboBox previewArtworkCombo;
        private readonly CheckBox onlyAvailableCheck;
        private readonly CheckBox hideOnLaunchCheck;
        private readonly NumericUpDown primaryWidthInput;
        private readonly NumericUpDown primaryHeightInput;
        private readonly NumericUpDown secondaryWidthInput;
        private readonly NumericUpDown secondaryHeightInput;
        private readonly CheckBox startInAttractCheck;
        private readonly CheckBox attractFavoritesCheck;
        private readonly NumericUpDown attractIntervalInput;
        private readonly NumericUpDown browserIdleInput;
        private readonly ComboBox attractArtworkCombo;
        private readonly ListView monitorListView;
        private readonly Button saveButton;
        private readonly Button cancelButton;

        public SettingsForm(AppSettings settings)
        {
            this.settings = settings;

            Text = "Settings";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(640, 676);

            Label mameLabel = new Label();
            mameLabel.Text = "MAME executable:";
            mameLabel.Location = new Point(12, 16);
            mameLabel.AutoSize = true;

            mamePathTextBox = new TextBox();
            mamePathTextBox.Location = new Point(12, 36);
            mamePathTextBox.Size = new Size(520, 20);

            Button mameBrowse = new Button();
            mameBrowse.Text = "Browse...";
            mameBrowse.Location = new Point(540, 34);
            mameBrowse.Size = new Size(88, 24);
            mameBrowse.Click += delegate { BrowseExecutable(mamePathTextBox); };

            Label romLabel = new Label();
            romLabel.Text = "ROM folder (optional, filters available games):";
            romLabel.Location = new Point(12, 68);
            romLabel.AutoSize = true;

            romPathTextBox = new TextBox();
            romPathTextBox.Location = new Point(12, 88);
            romPathTextBox.Size = new Size(520, 20);

            Button romBrowse = new Button();
            romBrowse.Text = "Browse...";
            romBrowse.Location = new Point(540, 86);
            romBrowse.Size = new Size(88, 24);
            romBrowse.Click += delegate { BrowseFolder(romPathTextBox); };

            Label artworkLabel = new Label();
            artworkLabel.Text = "Artwork root folder:";
            artworkLabel.Location = new Point(12, 120);
            artworkLabel.AutoSize = true;

            artworkPathTextBox = new TextBox();
            artworkPathTextBox.Location = new Point(12, 140);
            artworkPathTextBox.Size = new Size(520, 20);

            Button artworkBrowse = new Button();
            artworkBrowse.Text = "Browse...";
            artworkBrowse.Location = new Point(540, 138);
            artworkBrowse.Size = new Size(88, 24);
            artworkBrowse.Click += delegate { BrowseFolder(artworkPathTextBox); };

            Label previewLabel = new Label();
            previewLabel.Text = "Main preview artwork type:";
            previewLabel.Location = new Point(12, 172);
            previewLabel.AutoSize = true;

            previewArtworkCombo = new ComboBox();
            previewArtworkCombo.DropDownStyle = ComboBoxStyle.DropDownList;
            previewArtworkCombo.Location = new Point(180, 168);
            previewArtworkCombo.Size = new Size(160, 21);
            previewArtworkCombo.Items.AddRange(new object[]
            {
                ArtworkType.Snap,
                ArtworkType.Marquee,
                ArtworkType.Cabinet,
                ArtworkType.Flyer,
                ArtworkType.Title,
                ArtworkType.Logo
            });

            onlyAvailableCheck = new CheckBox();
            onlyAvailableCheck.Text = "Show only games with ROMs in the ROM folder";
            onlyAvailableCheck.Location = new Point(12, 204);
            onlyAvailableCheck.AutoSize = true;

            hideOnLaunchCheck = new CheckBox();
            hideOnLaunchCheck.Text = "Hide artwork monitors while a game is running";
            hideOnLaunchCheck.Location = new Point(12, 228);
            hideOnLaunchCheck.AutoSize = true;

            Label displayLabel = new Label();
            displayLabel.Text = "Launcher display resolutions (0 = leave unchanged, restored on exit):";
            displayLabel.Location = new Point(12, 252);
            displayLabel.Size = new Size(610, 16);

            Label primaryDisplayLabel = new Label();
            primaryDisplayLabel.Text = "Primary monitor:";
            primaryDisplayLabel.Location = new Point(12, 276);
            primaryDisplayLabel.AutoSize = true;

            primaryWidthInput = CreateResolutionInput(120, 272);
            primaryHeightInput = CreateResolutionInput(190, 272);

            Label primaryByLabel = new Label();
            primaryByLabel.Text = "x";
            primaryByLabel.Location = new Point(172, 276);
            primaryByLabel.AutoSize = true;

            Label secondaryDisplayLabel = new Label();
            secondaryDisplayLabel.Text = "Secondary monitor:";
            secondaryDisplayLabel.Location = new Point(250, 276);
            secondaryDisplayLabel.AutoSize = true;

            secondaryWidthInput = CreateResolutionInput(370, 272);
            secondaryHeightInput = CreateResolutionInput(440, 272);

            Label secondaryByLabel = new Label();
            secondaryByLabel.Text = "x";
            secondaryByLabel.Location = new Point(422, 276);
            secondaryByLabel.AutoSize = true;

            Label attractLabel = new Label();
            attractLabel.Text = "Attract mode:";
            attractLabel.Location = new Point(12, 308);
            attractLabel.AutoSize = true;

            startInAttractCheck = new CheckBox();
            startInAttractCheck.Text = "Start in attract mode (off = start in cabinet browse, favorites list)";
            startInAttractCheck.Location = new Point(12, 328);
            startInAttractCheck.AutoSize = true;

            attractFavoritesCheck = new CheckBox();
            attractFavoritesCheck.Text = "Cycle favorites only (falls back to all games if empty)";
            attractFavoritesCheck.Location = new Point(12, 352);
            attractFavoritesCheck.AutoSize = true;

            Label attractIntervalLabel = new Label();
            attractIntervalLabel.Text = "Seconds per game:";
            attractIntervalLabel.Location = new Point(12, 380);
            attractIntervalLabel.AutoSize = true;

            attractIntervalInput = new NumericUpDown();
            attractIntervalInput.Location = new Point(120, 376);
            attractIntervalInput.Size = new Size(60, 20);
            attractIntervalInput.Minimum = 3;
            attractIntervalInput.Maximum = 300;
            attractIntervalInput.Value = 12;

            Label browserIdleLabel = new Label();
            browserIdleLabel.Text = "Return to attract after idle (seconds, 0 = off):";
            browserIdleLabel.Location = new Point(200, 380);
            browserIdleLabel.AutoSize = true;

            browserIdleInput = new NumericUpDown();
            browserIdleInput.Location = new Point(480, 376);
            browserIdleInput.Size = new Size(60, 20);
            browserIdleInput.Minimum = 0;
            browserIdleInput.Maximum = 3600;
            browserIdleInput.Value = 180;

            Label attractArtworkLabel = new Label();
            attractArtworkLabel.Text = "Attract artwork type:";
            attractArtworkLabel.Location = new Point(12, 408);
            attractArtworkLabel.AutoSize = true;

            attractArtworkCombo = new ComboBox();
            attractArtworkCombo.DropDownStyle = ComboBoxStyle.DropDownList;
            attractArtworkCombo.Location = new Point(140, 404);
            attractArtworkCombo.Size = new Size(160, 21);
            attractArtworkCombo.Items.AddRange(new object[]
            {
                ArtworkType.Snap,
                ArtworkType.Marquee,
                ArtworkType.Cabinet,
                ArtworkType.Flyer,
                ArtworkType.Title,
                ArtworkType.Logo
            });

            Label monitorLabel = new Label();
            monitorLabel.Text = "Secondary monitor artwork assignments:";
            monitorLabel.Location = new Point(12, 440);
            monitorLabel.AutoSize = true;

            monitorListView = new ListView();
            monitorListView.Location = new Point(12, 460);
            monitorListView.Size = new Size(616, 160);
            monitorListView.View = View.Details;
            monitorListView.FullRowSelect = true;
            monitorListView.GridLines = true;
            monitorListView.Columns.Add("Monitor", 120);
            monitorListView.Columns.Add("Artwork", 120);
            monitorListView.Columns.Add("Enabled", 70);
            monitorListView.Columns.Add("Full Screen", 80);
            monitorListView.DoubleClick += MonitorListView_DoubleClick;

            saveButton = new Button();
            saveButton.Text = "Save";
            saveButton.Location = new Point(472, 632);
            saveButton.Size = new Size(75, 28);
            saveButton.Click += SaveButton_Click;

            cancelButton = new Button();
            cancelButton.Text = "Cancel";
            cancelButton.Location = new Point(553, 632);
            cancelButton.Size = new Size(75, 28);
            cancelButton.DialogResult = DialogResult.Cancel;

            Button keyboardButton = new Button();
            keyboardButton.Text = "Keyboard...";
            keyboardButton.Location = new Point(12, 632);
            keyboardButton.Size = new Size(100, 28);
            keyboardButton.Click += KeyboardButton_Click;

            AcceptButton = saveButton;
            CancelButton = cancelButton;

            Controls.Add(mameLabel);
            Controls.Add(mamePathTextBox);
            Controls.Add(mameBrowse);
            Controls.Add(romLabel);
            Controls.Add(romPathTextBox);
            Controls.Add(romBrowse);
            Controls.Add(artworkLabel);
            Controls.Add(artworkPathTextBox);
            Controls.Add(artworkBrowse);
            Controls.Add(previewLabel);
            Controls.Add(previewArtworkCombo);
            Controls.Add(onlyAvailableCheck);
            Controls.Add(hideOnLaunchCheck);
            Controls.Add(displayLabel);
            Controls.Add(primaryDisplayLabel);
            Controls.Add(primaryWidthInput);
            Controls.Add(primaryByLabel);
            Controls.Add(primaryHeightInput);
            Controls.Add(secondaryDisplayLabel);
            Controls.Add(secondaryWidthInput);
            Controls.Add(secondaryByLabel);
            Controls.Add(secondaryHeightInput);
            Controls.Add(attractLabel);
            Controls.Add(startInAttractCheck);
            Controls.Add(attractFavoritesCheck);
            Controls.Add(attractIntervalLabel);
            Controls.Add(attractIntervalInput);
            Controls.Add(browserIdleLabel);
            Controls.Add(browserIdleInput);
            Controls.Add(attractArtworkLabel);
            Controls.Add(attractArtworkCombo);
            Controls.Add(monitorLabel);
            Controls.Add(monitorListView);
            Controls.Add(keyboardButton);
            Controls.Add(saveButton);
            Controls.Add(cancelButton);

            LoadValues();
        }

        private void LoadValues()
        {
            mamePathTextBox.Text = settings.MameExePath ?? string.Empty;
            romPathTextBox.Text = settings.RomPath ?? string.Empty;
            artworkPathTextBox.Text = settings.ArtworkRootPath ?? string.Empty;
            previewArtworkCombo.SelectedItem = settings.PreviewArtworkType;
            if (previewArtworkCombo.SelectedIndex < 0)
            {
                previewArtworkCombo.SelectedItem = ArtworkType.Snap;
            }
            onlyAvailableCheck.Checked = settings.ShowOnlyAvailableRoms;
            hideOnLaunchCheck.Checked = settings.HideArtworkWhenGameLaunches;
            primaryWidthInput.Value = ClampResolution(settings.PrimaryMonitorWidth);
            primaryHeightInput.Value = ClampResolution(settings.PrimaryMonitorHeight);
            secondaryWidthInput.Value = ClampResolution(settings.SecondaryMonitorWidth);
            secondaryHeightInput.Value = ClampResolution(settings.SecondaryMonitorHeight);
            startInAttractCheck.Checked = settings.StartInAttractMode;
            attractFavoritesCheck.Checked = settings.AttractUseFavoritesOnly;
            attractIntervalInput.Value = Math.Max(3, Math.Min(300, settings.AttractIntervalSeconds));
            browserIdleInput.Value = Math.Max(0, Math.Min(3600, settings.BrowserIdleSeconds));
            attractArtworkCombo.SelectedItem = settings.AttractArtworkType;
            if (attractArtworkCombo.SelectedIndex < 0)
            {
                attractArtworkCombo.SelectedItem = ArtworkType.Marquee;
            }
            PopulateMonitorList();
        }

        private void PopulateMonitorList()
        {
            monitorListView.Items.Clear();
            settings.EnsureDefaultMonitorAssignments();

            if (settings.MonitorAssignments.Count == 0)
            {
                ListViewItem empty = new ListViewItem("No secondary monitors detected");
                empty.SubItems.Add(string.Empty);
                empty.SubItems.Add(string.Empty);
                empty.SubItems.Add(string.Empty);
                monitorListView.Items.Add(empty);
                return;
            }

            foreach (MonitorAssignment assignment in settings.MonitorAssignments)
            {
                ListViewItem item = new ListViewItem(assignment.ScreenLabel);
                item.SubItems.Add(assignment.ArtworkType.ToString());
                item.SubItems.Add(assignment.Enabled ? "Yes" : "No");
                item.SubItems.Add(assignment.FullScreen ? "Yes" : "No");
                item.Tag = assignment;
                monitorListView.Items.Add(item);
            }
        }

        private void KeyboardButton_Click(object sender, EventArgs e)
        {
            using (KeyboardSettingsForm form = new KeyboardSettingsForm(settings))
            {
                form.ShowDialog(this);
            }
        }

        private void MonitorListView_DoubleClick(object sender, EventArgs e)
        {
            if (monitorListView.SelectedItems.Count == 0)
            {
                return;
            }

            MonitorAssignment assignment = monitorListView.SelectedItems[0].Tag as MonitorAssignment;
            if (assignment == null)
            {
                return;
            }

            using (MonitorEditForm editor = new MonitorEditForm(assignment))
            {
                if (editor.ShowDialog(this) == DialogResult.OK)
                {
                    PopulateMonitorList();
                }
            }
        }

        private void SaveButton_Click(object sender, EventArgs e)
        {
            settings.MameExePath = mamePathTextBox.Text.Trim();
            settings.RomPath = romPathTextBox.Text.Trim();
            settings.ArtworkRootPath = artworkPathTextBox.Text.Trim();
            settings.PreviewArtworkType = (ArtworkType)previewArtworkCombo.SelectedItem;
            settings.ShowOnlyAvailableRoms = onlyAvailableCheck.Checked;
            settings.HideArtworkWhenGameLaunches = hideOnLaunchCheck.Checked;
            settings.PrimaryMonitorWidth = (int)primaryWidthInput.Value;
            settings.PrimaryMonitorHeight = (int)primaryHeightInput.Value;
            settings.SecondaryMonitorWidth = (int)secondaryWidthInput.Value;
            settings.SecondaryMonitorHeight = (int)secondaryHeightInput.Value;
            settings.StartInAttractMode = startInAttractCheck.Checked;
            settings.AttractUseFavoritesOnly = attractFavoritesCheck.Checked;
            settings.AttractIntervalSeconds = (int)attractIntervalInput.Value;
            settings.BrowserIdleSeconds = (int)browserIdleInput.Value;
            settings.AttractArtworkType = (ArtworkType)attractArtworkCombo.SelectedItem;
            settings.Save();
            DialogResult = DialogResult.OK;
            Close();
        }

        private static NumericUpDown CreateResolutionInput(int x, int y)
        {
            NumericUpDown input = new NumericUpDown();
            input.Location = new Point(x, y);
            input.Size = new Size(60, 20);
            input.Minimum = 0;
            input.Maximum = 10000;
            input.Increment = 10;
            return input;
        }

        private static decimal ClampResolution(int value)
        {
            if (value < 0)
            {
                return 0;
            }
            if (value > 10000)
            {
                return 10000;
            }
            return value;
        }

        private static void BrowseExecutable(TextBox target)
        {
            using (OpenFileDialog dialog = new OpenFileDialog())
            {
                dialog.Filter = "MAME executable|mame.exe;*.exe|All files|*.*";
                dialog.CheckFileExists = true;
                if (!string.IsNullOrEmpty(target.Text))
                {
                    dialog.InitialDirectory = Path.GetDirectoryName(target.Text);
                }

                if (dialog.ShowDialog() == DialogResult.OK)
                {
                    target.Text = dialog.FileName;
                }
            }
        }

        private static void BrowseFolder(TextBox target)
        {
            using (FolderBrowserDialog dialog = new FolderBrowserDialog())
            {
                if (!string.IsNullOrEmpty(target.Text) && Directory.Exists(target.Text))
                {
                    dialog.SelectedPath = target.Text;
                }

                if (dialog.ShowDialog() == DialogResult.OK)
                {
                    target.Text = dialog.SelectedPath;
                }
            }
        }
    }

    internal sealed class MonitorEditForm : Form
    {
        private readonly MonitorAssignment assignment;
        private readonly ComboBox artworkCombo;
        private readonly CheckBox enabledCheck;
        private readonly CheckBox fullScreenCheck;

        public MonitorEditForm(MonitorAssignment assignment)
        {
            this.assignment = assignment;

            Text = "Edit Monitor - " + assignment.ScreenLabel;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(320, 180);

            Label artworkLabel = new Label();
            artworkLabel.Text = "Artwork type:";
            artworkLabel.Location = new Point(12, 16);
            artworkLabel.AutoSize = true;

            artworkCombo = new ComboBox();
            artworkCombo.DropDownStyle = ComboBoxStyle.DropDownList;
            artworkCombo.Location = new Point(120, 12);
            artworkCombo.Size = new Size(180, 21);
            artworkCombo.Items.AddRange(new object[]
            {
                ArtworkType.Snap,
                ArtworkType.Marquee,
                ArtworkType.Cabinet,
                ArtworkType.Flyer,
                ArtworkType.Title,
                ArtworkType.Logo
            });
            artworkCombo.SelectedItem = assignment.ArtworkType;

            enabledCheck = new CheckBox();
            enabledCheck.Text = "Enabled";
            enabledCheck.Location = new Point(12, 52);
            enabledCheck.AutoSize = true;
            enabledCheck.Checked = assignment.Enabled;

            fullScreenCheck = new CheckBox();
            fullScreenCheck.Text = "Full screen on monitor";
            fullScreenCheck.Location = new Point(12, 76);
            fullScreenCheck.AutoSize = true;
            fullScreenCheck.Checked = assignment.FullScreen;

            Button okButton = new Button();
            okButton.Text = "OK";
            okButton.Location = new Point(152, 132);
            okButton.Size = new Size(75, 28);
            okButton.DialogResult = DialogResult.OK;
            okButton.Click += OkButton_Click;

            Button cancelButton = new Button();
            cancelButton.Text = "Cancel";
            cancelButton.Location = new Point(233, 132);
            cancelButton.Size = new Size(75, 28);
            cancelButton.DialogResult = DialogResult.Cancel;

            AcceptButton = okButton;
            CancelButton = cancelButton;

            Controls.Add(artworkLabel);
            Controls.Add(artworkCombo);
            Controls.Add(enabledCheck);
            Controls.Add(fullScreenCheck);
            Controls.Add(okButton);
            Controls.Add(cancelButton);
        }

        private void OkButton_Click(object sender, EventArgs e)
        {
            assignment.ArtworkType = (ArtworkType)artworkCombo.SelectedItem;
            assignment.Enabled = enabledCheck.Checked;
            assignment.FullScreen = fullScreenCheck.Checked;
        }
    }
}
