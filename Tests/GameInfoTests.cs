using ArcadeCabinetUI.Models;
using NUnit.Framework;

namespace ArcadeCabinetUI.Tests
{
    [TestFixture]
    public sealed class GameInfoTests
    {
        [Test]
        public void IsWorkingStatus_treats_good_and_imperfect_as_working()
        {
            Assert.IsTrue(GameInfo.IsWorkingStatus("good"));
            Assert.IsTrue(GameInfo.IsWorkingStatus("imperfect"));
            Assert.IsTrue(GameInfo.IsWorkingStatus(string.Empty));
        }

        [Test]
        public void IsWorkingStatus_treats_preliminary_and_unemulated_as_not_working()
        {
            Assert.IsFalse(GameInfo.IsWorkingStatus("preliminary"));
            Assert.IsFalse(GameInfo.IsWorkingStatus("unemulated"));
        }

        [Test]
        public void IsParentSet_is_true_only_for_non_clone_non_bios_parent_roms()
        {
            GameInfo parent = new GameInfo();
            parent.Name = "galaga";
            parent.CloneOf = string.Empty;
            parent.RomOf = string.Empty;
            parent.IsBios = false;
            parent.IsDevice = false;

            GameInfo clone = new GameInfo();
            clone.CloneOf = "galaga";

            GameInfo bios = new GameInfo();
            bios.IsBios = true;

            GameInfo device = new GameInfo();
            device.IsDevice = true;

            GameInfo chdChild = new GameInfo();
            chdChild.RomOf = "neogeo";

            Assert.IsTrue(parent.IsParentSet);
            Assert.IsFalse(clone.IsParentSet);
            Assert.IsFalse(bios.IsParentSet);
            Assert.IsFalse(device.IsParentSet);
            Assert.IsFalse(chdChild.IsParentSet);
        }

        [Test]
        public void IsPlayableParentSet_requires_working_driver_controls_sound_and_video()
        {
            GameInfo workingParent = CreateParent("galaga");
            workingParent.DriverOverallStatus = "good";
            workingParent.ControlStatus = "good";
            workingParent.SoundStatus = "good";
            workingParent.ColorStatus = "good";
            workingParent.GraphicStatus = "good";

            GameInfo brokenSound = CreateParent("pacman");
            brokenSound.DriverOverallStatus = "good";
            brokenSound.ControlStatus = "good";
            brokenSound.SoundStatus = "preliminary";
            brokenSound.ColorStatus = "good";
            brokenSound.GraphicStatus = "good";

            Assert.IsTrue(workingParent.IsPlayableParentSet);
            Assert.IsFalse(brokenSound.IsPlayableParentSet);
        }

        [Test]
        public void DisplayText_includes_description_and_rom_name()
        {
            GameInfo game = new GameInfo();
            game.Name = "galaga";
            game.Description = "Galaga";

            Assert.AreEqual("Galaga (galaga)", game.DisplayText);
        }

        private static GameInfo CreateParent(string name)
        {
            GameInfo game = new GameInfo();
            game.Name = name;
            game.CloneOf = string.Empty;
            game.RomOf = string.Empty;
            game.IsBios = false;
            game.IsDevice = false;
            return game;
        }
    }
}
