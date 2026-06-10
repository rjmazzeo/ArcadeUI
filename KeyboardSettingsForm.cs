using System;
using System.Drawing;
using System.Windows.Forms;
using ArcadeCabinetUI.Models;
using ArcadeCabinetUI.Settings;

namespace ArcadeCabinetUI
{
    public sealed class KeyboardSettingsForm : Form
    {
        private readonly AppSettings settings;
        private readonly KeyboardBindings workingBindings;
        private readonly ListView bindingListView;
        private readonly Label instructionLabel;
        private readonly Button setKeyButton;
        private readonly Button addAlternateButton;
        private readonly Button clearKeysButton;
        private readonly Button restoreDefaultsButton;
        private readonly Button okButton;
        private readonly Button cancelButton;

        private InputAction? selectedAction;
        private InputAction? capturingAction;
        private bool capturing;
        private bool captureAsAlternate;

        public KeyboardSettingsForm(AppSettings settings)
        {
            this.settings = settings;
            workingBindings = settings.KeyboardBindings.Clone();

            Text = "Keyboard Shortcuts";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(640, 480);
            KeyPreview = true;

            instructionLabel = new Label();
            instructionLabel.Dock = DockStyle.Top;
            instructionLabel.Height = 40;
            instructionLabel.Padding = new Padding(8, 8, 8, 0);
            instructionLabel.Text = "Select an action, then press Set Key or Add Alternate and press the desired key.";

            bindingListView = new ListView();
            bindingListView.Dock = DockStyle.Fill;
            bindingListView.View = View.Details;
            bindingListView.FullRowSelect = true;
            bindingListView.GridLines = true;
            bindingListView.HideSelection = false;
            bindingListView.Columns.Add("Action", 280);
            bindingListView.Columns.Add("Keys", 320);
            bindingListView.SelectedIndexChanged += BindingListView_SelectedIndexChanged;

            Panel buttonPanel = new Panel();
            buttonPanel.Dock = DockStyle.Bottom;
            buttonPanel.Height = 72;

            setKeyButton = new Button();
            setKeyButton.Text = "Set Key";
            setKeyButton.Location = new Point(12, 8);
            setKeyButton.Size = new Size(90, 28);
            setKeyButton.Click += SetKeyButton_Click;

            addAlternateButton = new Button();
            addAlternateButton.Text = "Add Alternate";
            addAlternateButton.Location = new Point(108, 8);
            addAlternateButton.Size = new Size(100, 28);
            addAlternateButton.Click += AddAlternateButton_Click;

            clearKeysButton = new Button();
            clearKeysButton.Text = "Clear Keys";
            clearKeysButton.Location = new Point(214, 8);
            clearKeysButton.Size = new Size(90, 28);
            clearKeysButton.Click += ClearKeysButton_Click;

            restoreDefaultsButton = new Button();
            restoreDefaultsButton.Text = "Restore Defaults";
            restoreDefaultsButton.Location = new Point(310, 8);
            restoreDefaultsButton.Size = new Size(120, 28);
            restoreDefaultsButton.Click += RestoreDefaultsButton_Click;

            okButton = new Button();
            okButton.Text = "OK";
            okButton.Location = new Point(472, 36);
            okButton.Size = new Size(75, 28);
            okButton.Click += OkButton_Click;

            cancelButton = new Button();
            cancelButton.Text = "Cancel";
            cancelButton.Location = new Point(553, 36);
            cancelButton.Size = new Size(75, 28);
            cancelButton.DialogResult = DialogResult.Cancel;

            buttonPanel.Controls.Add(setKeyButton);
            buttonPanel.Controls.Add(addAlternateButton);
            buttonPanel.Controls.Add(clearKeysButton);
            buttonPanel.Controls.Add(restoreDefaultsButton);
            buttonPanel.Controls.Add(okButton);
            buttonPanel.Controls.Add(cancelButton);

            Controls.Add(bindingListView);
            Controls.Add(buttonPanel);
            Controls.Add(instructionLabel);

            AcceptButton = okButton;
            CancelButton = cancelButton;

            KeyDown += KeyboardSettingsForm_KeyDown;
            PopulateBindingList();
            UpdateButtonState();
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (capturing && capturingAction.HasValue)
            {
                if (TryCaptureKey(new KeyEventArgs(keyData)))
                {
                    return true;
                }
            }

            return base.ProcessCmdKey(ref msg, keyData);
        }

        private void PopulateBindingList()
        {
            int selectedIndex = bindingListView.SelectedIndices.Count > 0
                ? bindingListView.SelectedIndices[0]
                : 0;

            bindingListView.BeginUpdate();
            bindingListView.Items.Clear();

            InputAction[] actions = (InputAction[])Enum.GetValues(typeof(InputAction));
            for (int i = 0; i < actions.Length; i++)
            {
                InputAction action = actions[i];
                ListViewItem item = new ListViewItem(KeyboardBindings.GetActionLabel(action));
                item.SubItems.Add(KeyboardBindings.FormatKeys(workingBindings.GetKeys(action)));
                item.Tag = action;
                bindingListView.Items.Add(item);
            }

            bindingListView.EndUpdate();

            if (bindingListView.Items.Count > 0)
            {
                int index = Math.Max(0, Math.Min(selectedIndex, bindingListView.Items.Count - 1));
                bindingListView.Items[index].Selected = true;
                bindingListView.Items[index].Focused = true;
            }
        }

        private void BindingListView_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (capturing)
            {
                return;
            }

            selectedAction = null;
            if (bindingListView.SelectedItems.Count > 0)
            {
                selectedAction = (InputAction)bindingListView.SelectedItems[0].Tag;
            }

            UpdateButtonState();
        }

        private void SetKeyButton_Click(object sender, EventArgs e)
        {
            if (!selectedAction.HasValue)
            {
                return;
            }

            captureAsAlternate = false;
            BeginCapture("Press the key to assign to \"" +
                         KeyboardBindings.GetActionLabel(selectedAction.Value) + "\" (Esc cancels).");
        }

        private void AddAlternateButton_Click(object sender, EventArgs e)
        {
            if (!selectedAction.HasValue)
            {
                return;
            }

            captureAsAlternate = true;
            BeginCapture("Press an alternate key for \"" +
                         KeyboardBindings.GetActionLabel(selectedAction.Value) + "\" (Esc cancels).");
        }

        private void ClearKeysButton_Click(object sender, EventArgs e)
        {
            if (!selectedAction.HasValue)
            {
                return;
            }

            workingBindings.SetKeys(selectedAction.Value, new Keys[0]);
            PopulateBindingList();
        }

        private void RestoreDefaultsButton_Click(object sender, EventArgs e)
        {
            workingBindings.ApplyDefaults();
            PopulateBindingList();
        }

        private void OkButton_Click(object sender, EventArgs e)
        {
            settings.KeyboardBindings = workingBindings.Clone();
            settings.Save();
            DialogResult = DialogResult.OK;
            Close();
        }

        private void BeginCapture(string message)
        {
            if (!selectedAction.HasValue)
            {
                return;
            }

            capturingAction = selectedAction;
            capturing = true;
            instructionLabel.Text = message;
            bindingListView.Enabled = false;
            setKeyButton.Enabled = false;
            addAlternateButton.Enabled = false;
            clearKeysButton.Enabled = false;
            restoreDefaultsButton.Enabled = false;
            okButton.Enabled = false;
            Focus();
        }

        private void CancelCapture()
        {
            capturing = false;
            capturingAction = null;
            instructionLabel.Text =
                "Select an action, then press Set Key or Add Alternate and press the desired key.";
            bindingListView.Enabled = true;
            okButton.Enabled = true;
            restoreDefaultsButton.Enabled = true;
            UpdateButtonState();
        }

        private bool TryCaptureKey(KeyEventArgs e)
        {
            if (!capturing || !capturingAction.HasValue)
            {
                return false;
            }

            if (e.KeyCode == Keys.Escape)
            {
                CancelCapture();
                return true;
            }

            if (KeyboardBindings.IsModifierOnly(e))
            {
                return true;
            }

            Keys captured = KeyboardBindings.NormalizeKeyData(e.KeyData);
            if (captureAsAlternate)
            {
                workingBindings.AddKey(capturingAction.Value, captured);
            }
            else
            {
                workingBindings.SetPrimaryKey(capturingAction.Value, captured);
            }

            InputAction savedAction = capturingAction.Value;
            CancelCapture();
            PopulateBindingList();
            SelectAction(savedAction);
            return true;
        }

        private void SelectAction(InputAction action)
        {
            for (int i = 0; i < bindingListView.Items.Count; i++)
            {
                ListViewItem item = bindingListView.Items[i];
                if (item.Tag is InputAction && (InputAction)item.Tag == action)
                {
                    item.Selected = true;
                    item.Focused = true;
                    selectedAction = action;
                    break;
                }
            }

            UpdateButtonState();
        }

        private void KeyboardSettingsForm_KeyDown(object sender, KeyEventArgs e)
        {
            if (TryCaptureKey(e))
            {
                e.Handled = true;
                e.SuppressKeyPress = true;
            }
        }

        private void UpdateButtonState()
        {
            bool hasSelection = selectedAction.HasValue;
            setKeyButton.Enabled = hasSelection;
            addAlternateButton.Enabled = hasSelection;
            clearKeysButton.Enabled = hasSelection;
        }
    }
}
