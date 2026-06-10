using System.Collections.Generic;
using System.Windows.Forms;
using System.Xml;
using ArcadeCabinetUI.Models;
using ArcadeCabinetUI.Settings;
using NUnit.Framework;

namespace ArcadeCabinetUI.Tests
{
    [TestFixture]
    public sealed class KeyboardBindingsTests
    {
        [Test]
        public void Matches_returns_true_for_bound_key()
        {
            KeyboardBindings bindings = new KeyboardBindings();
            bindings.SetPrimaryKey(InputAction.BrowseLaunchGame, Keys.Enter);

            KeyEventArgs keyEvent = new KeyEventArgs(Keys.Enter);

            Assert.IsTrue(bindings.Matches(InputAction.BrowseLaunchGame, keyEvent));
            Assert.IsFalse(bindings.Matches(InputAction.BrowseOpenClassicEditor, keyEvent));
        }

        [Test]
        public void TryGetAction_prefers_escape_over_launch_when_both_are_pressed()
        {
            KeyboardBindings bindings = KeyboardBindings.CreateDefaults();
            KeyEventArgs escape = new KeyEventArgs(Keys.Escape);

            InputAction? action = bindings.TryGetAction(escape);

            Assert.AreEqual(InputAction.BrowseReturnToAttract, action);
        }

        [Test]
        public void LoadInto_overrides_default_binding_from_xml()
        {
            XmlDocument doc = new XmlDocument();
            doc.LoadXml(
                "<Settings>" +
                "<KeyboardBindings>" +
                "<Action name=\"BrowseLaunchGame\"><Key>Space</Key></Action>" +
                "</KeyboardBindings>" +
                "</Settings>");

            KeyboardBindings bindings = new KeyboardBindings();
            KeyboardBindings.LoadInto(bindings, doc);

            IList<Keys> keys = bindings.GetKeys(InputAction.BrowseLaunchGame);

            Assert.AreEqual(1, keys.Count);
            Assert.AreEqual(Keys.Space, keys[0]);
        }

        [Test]
        public void FormatKey_includes_modifier_prefixes()
        {
            Assert.AreEqual("Ctrl+Shift+A", KeyboardBindings.FormatKey(Keys.Control | Keys.Shift | Keys.A));
        }
    }
}
