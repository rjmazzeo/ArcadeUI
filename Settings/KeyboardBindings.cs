using System;
using System.Collections.Generic;
using System.Text;
using System.Windows.Forms;
using System.Xml;
using ArcadeCabinetUI.Models;

namespace ArcadeCabinetUI.Settings
{
    public sealed class KeyboardBindings
    {
        private readonly Dictionary<InputAction, List<Keys>> bindings;

        public KeyboardBindings()
        {
            bindings = new Dictionary<InputAction, List<Keys>>();
        }

        public IList<Keys> GetKeys(InputAction action)
        {
            List<Keys> keys;
            if (bindings.TryGetValue(action, out keys))
            {
                return new List<Keys>(keys);
            }

            return new List<Keys>();
        }

        public void SetKeys(InputAction action, IList<Keys> keys)
        {
            List<Keys> copy = new List<Keys>();
            if (keys != null)
            {
                for (int i = 0; i < keys.Count; i++)
                {
                    copy.Add(keys[i]);
                }
            }

            bindings[action] = copy;
        }

        public void SetPrimaryKey(InputAction action, Keys key)
        {
            SetKeys(action, new Keys[] { key });
        }

        public void AddKey(InputAction action, Keys key)
        {
            List<Keys> keys;
            if (!bindings.TryGetValue(action, out keys))
            {
                keys = new List<Keys>();
                bindings[action] = keys;
            }

            for (int i = 0; i < keys.Count; i++)
            {
                if (keys[i] == key)
                {
                    return;
                }
            }

            keys.Add(key);
        }

        public void RemoveKeyAt(InputAction action, int index)
        {
            List<Keys> keys;
            if (!bindings.TryGetValue(action, out keys))
            {
                return;
            }

            if (index >= 0 && index < keys.Count)
            {
                keys.RemoveAt(index);
            }
        }

        public bool Matches(InputAction action, KeyEventArgs e)
        {
            List<Keys> keys;
            if (!bindings.TryGetValue(action, out keys))
            {
                return false;
            }

            for (int i = 0; i < keys.Count; i++)
            {
                if (KeyEventMatches(keys[i], e))
                {
                    return true;
                }
            }

            return false;
        }

        public InputAction? TryGetAction(KeyEventArgs e)
        {
            InputAction[] actions = GetBrowseActionsInPriorityOrder();
            for (int i = 0; i < actions.Length; i++)
            {
                if (Matches(actions[i], e))
                {
                    return actions[i];
                }
            }

            return null;
        }

        public KeyboardBindings Clone()
        {
            KeyboardBindings copy = new KeyboardBindings();
            foreach (KeyValuePair<InputAction, List<Keys>> pair in bindings)
            {
                copy.SetKeys(pair.Key, pair.Value);
            }

            return copy;
        }

        public void ApplyDefaults()
        {
            bindings.Clear();
            AddDefaults(bindings);
        }

        public static KeyboardBindings CreateDefaults()
        {
            KeyboardBindings defaults = new KeyboardBindings();
            AddDefaults(defaults.bindings);
            return defaults;
        }

        public static void LoadInto(KeyboardBindings target, XmlDocument doc)
        {
            target.bindings.Clear();
            AddDefaults(target.bindings);

            XmlNodeList actionNodes = doc.SelectNodes("/Settings/KeyboardBindings/Action");
            if (actionNodes == null)
            {
                return;
            }

            foreach (XmlNode actionNode in actionNodes)
            {
                InputAction action;
                if (!TryParseAction(GetAttribute(actionNode, "name"), out action))
                {
                    continue;
                }

                List<Keys> keys = new List<Keys>();
                XmlNodeList keyNodes = actionNode.SelectNodes("Key");
                if (keyNodes != null)
                {
                    foreach (XmlNode keyNode in keyNodes)
                    {
                        Keys key;
                        if (TryParseKey(keyNode.InnerText, out key))
                        {
                            keys.Add(key);
                        }
                    }
                }

                if (keys.Count > 0)
                {
                    target.bindings[action] = keys;
                }
            }
        }

        public static void SaveFrom(XmlDocument doc, XmlElement root, KeyboardBindings source)
        {
            XmlElement bindingsElement = doc.CreateElement("KeyboardBindings");
            root.AppendChild(bindingsElement);

            InputAction[] actions = GetAllActions();
            for (int i = 0; i < actions.Length; i++)
            {
                InputAction action = actions[i];
                IList<Keys> keys = source.GetKeys(action);
                if (keys.Count == 0)
                {
                    continue;
                }

                XmlElement actionElement = doc.CreateElement("Action");
                XmlAttribute nameAttribute = doc.CreateAttribute("name");
                nameAttribute.Value = action.ToString();
                actionElement.Attributes.Append(nameAttribute);
                bindingsElement.AppendChild(actionElement);

                for (int k = 0; k < keys.Count; k++)
                {
                    XmlElement keyElement = doc.CreateElement("Key");
                    keyElement.InnerText = keys[k].ToString();
                    actionElement.AppendChild(keyElement);
                }
            }
        }

        public static string GetActionLabel(InputAction action)
        {
            switch (action)
            {
                case InputAction.BrowseNavigateUp: return "Browse: Navigate Up";
                case InputAction.BrowseNavigateDown: return "Browse: Navigate Down";
                case InputAction.BrowseNavigatePreviousLetter: return "Browse: Previous Letter";
                case InputAction.BrowseNavigateNextLetter: return "Browse: Next Letter";
                case InputAction.BrowsePageUp: return "Browse: Page Up";
                case InputAction.BrowsePageDown: return "Browse: Page Down";
                case InputAction.BrowseFirst: return "Browse: First Game";
                case InputAction.BrowseLast: return "Browse: Last Game";
                case InputAction.BrowseLaunchGame: return "Browse: Launch Game";
                case InputAction.BrowseOpenSettings: return "Browse: Open Settings";
                case InputAction.BrowseAddFavorite: return "Browse: Add Favorite";
                case InputAction.BrowseRemoveFavorite: return "Browse: Remove Favorite";
                case InputAction.BrowseListNext: return "Browse: Next List";
                case InputAction.BrowseListPrevious: return "Browse: Previous List";
                case InputAction.BrowseOpenClassicEditor: return "Browse: Classic Editor";
                case InputAction.BrowseReturnToAttract: return "Browse: Return To Attract";
                default: return action.ToString();
            }
        }

        public static string FormatKeys(IList<Keys> keys)
        {
            if (keys == null || keys.Count == 0)
            {
                return "(none)";
            }

            StringBuilder builder = new StringBuilder();
            for (int i = 0; i < keys.Count; i++)
            {
                if (i > 0)
                {
                    builder.Append(", ");
                }

                builder.Append(FormatKey(keys[i]));
            }

            return builder.ToString();
        }

        public static string FormatKey(Keys keyData)
        {
            Keys keyCode = keyData & Keys.KeyCode;
            Keys modifiers = keyData & Keys.Modifiers;

            StringBuilder builder = new StringBuilder();
            if ((modifiers & Keys.Control) == Keys.Control)
            {
                AppendPart(builder, "Ctrl");
            }

            if ((modifiers & Keys.Alt) == Keys.Alt)
            {
                AppendPart(builder, "Alt");
            }

            if ((modifiers & Keys.Shift) == Keys.Shift)
            {
                AppendPart(builder, "Shift");
            }

            AppendPart(builder, FormatKeyCode(keyCode));
            return builder.ToString();
        }

        public static bool KeyEventMatches(Keys binding, KeyEventArgs e)
        {
            return NormalizeKeyData(binding) == NormalizeKeyData(e.KeyData);
        }

        public static Keys NormalizeKeyData(Keys keyData)
        {
            Keys keyCode = keyData & Keys.KeyCode;
            Keys modifiers = keyData & Keys.Modifiers;
            return keyCode | modifiers;
        }

        public static bool IsModifierOnly(KeyEventArgs e)
        {
            return IsModifierKey(e.KeyCode);
        }

        private static void AddDefaults(Dictionary<InputAction, List<Keys>> map)
        {
            SetDefault(map, InputAction.BrowseNavigateUp, Keys.Up);
            SetDefault(map, InputAction.BrowseNavigateDown, Keys.Down);
            SetDefault(map, InputAction.BrowseNavigatePreviousLetter, Keys.Left);
            SetDefault(map, InputAction.BrowseNavigateNextLetter, Keys.Right);
            SetDefault(map, InputAction.BrowsePageUp, Keys.R, Keys.PageUp);
            SetDefault(map, InputAction.BrowsePageDown, Keys.F, Keys.PageDown);
            SetDefault(map, InputAction.BrowseFirst, Keys.Home);
            SetDefault(map, InputAction.BrowseLast, Keys.End);
            SetDefault(map, InputAction.BrowseLaunchGame, Keys.Enter, Keys.D1, Keys.NumPad1);
            SetDefault(map, InputAction.BrowseOpenSettings, Keys.D2, Keys.NumPad2);
            SetDefault(map, InputAction.BrowseAddFavorite, Keys.A);
            SetDefault(map, InputAction.BrowseRemoveFavorite, Keys.S);
            SetDefault(map, InputAction.BrowseListNext, Keys.Tab, Keys.D3, Keys.NumPad3);
            SetDefault(map, InputAction.BrowseListPrevious, Keys.D5, Keys.NumPad5);
            SetDefault(map, InputAction.BrowseOpenClassicEditor, Keys.F2);
            SetDefault(map, InputAction.BrowseReturnToAttract, Keys.Escape);
        }

        private static void SetDefault(Dictionary<InputAction, List<Keys>> map, InputAction action, params Keys[] keys)
        {
            List<Keys> list = new List<Keys>();
            for (int i = 0; i < keys.Length; i++)
            {
                list.Add(keys[i]);
            }

            map[action] = list;
        }

        private static InputAction[] GetAllActions()
        {
            return (InputAction[])Enum.GetValues(typeof(InputAction));
        }

        private static InputAction[] GetBrowseActionsInPriorityOrder()
        {
            return new InputAction[]
            {
                InputAction.BrowseReturnToAttract,
                InputAction.BrowseLaunchGame,
                InputAction.BrowseOpenSettings,
                InputAction.BrowseOpenClassicEditor,
                InputAction.BrowseAddFavorite,
                InputAction.BrowseRemoveFavorite,
                InputAction.BrowseListNext,
                InputAction.BrowseListPrevious,
                InputAction.BrowsePageUp,
                InputAction.BrowsePageDown,
                InputAction.BrowseFirst,
                InputAction.BrowseLast,
                InputAction.BrowseNavigateUp,
                InputAction.BrowseNavigateDown,
                InputAction.BrowseNavigatePreviousLetter,
                InputAction.BrowseNavigateNextLetter
            };
        }

        private static bool TryParseAction(string value, out InputAction action)
        {
            action = InputAction.BrowseNavigateUp;
            if (string.IsNullOrEmpty(value))
            {
                return false;
            }

            try
            {
                action = (InputAction)Enum.Parse(typeof(InputAction), value, true);
                return true;
            }
            catch
            {
                return false;
            }
        }

        private static bool TryParseKey(string value, out Keys key)
        {
            key = Keys.None;
            if (string.IsNullOrEmpty(value))
            {
                return false;
            }

            try
            {
                key = (Keys)Enum.Parse(typeof(Keys), value.Trim(), true);
                return true;
            }
            catch
            {
                return false;
            }
        }

        private static string GetAttribute(XmlNode node, string name)
        {
            XmlAttribute attribute = node.Attributes[name];
            return attribute == null ? string.Empty : attribute.Value;
        }

        private static string FormatKeyCode(Keys keyCode)
        {
            if (keyCode == Keys.Return || keyCode == Keys.Enter)
            {
                return "Enter";
            }

            switch (keyCode)
            {
                case Keys.Escape:
                    return "Esc";
                case Keys.PageUp:
                    return "Page Up";
                case Keys.PageDown:
                    return "Page Down";
                case Keys.NumPad0:
                case Keys.NumPad1:
                case Keys.NumPad2:
                case Keys.NumPad3:
                case Keys.NumPad4:
                case Keys.NumPad5:
                case Keys.NumPad6:
                case Keys.NumPad7:
                case Keys.NumPad8:
                case Keys.NumPad9:
                    return "Num " + ((int)keyCode - (int)Keys.NumPad0);
                case Keys.D0:
                case Keys.D1:
                case Keys.D2:
                case Keys.D3:
                case Keys.D4:
                case Keys.D5:
                case Keys.D6:
                case Keys.D7:
                case Keys.D8:
                case Keys.D9:
                    return ((char)('0' + (keyCode - Keys.D0))).ToString();
                default:
                    return keyCode.ToString();
            }
        }

        private static void AppendPart(StringBuilder builder, string part)
        {
            if (builder.Length > 0)
            {
                builder.Append('+');
            }

            builder.Append(part);
        }

        private static bool IsModifierKey(Keys keyCode)
        {
            return keyCode == Keys.ShiftKey ||
                   keyCode == Keys.ControlKey ||
                   keyCode == Keys.Menu ||
                   keyCode == Keys.LShiftKey ||
                   keyCode == Keys.RShiftKey ||
                   keyCode == Keys.LControlKey ||
                   keyCode == Keys.RControlKey ||
                   keyCode == Keys.LMenu ||
                   keyCode == Keys.RMenu;
        }
    }
}
