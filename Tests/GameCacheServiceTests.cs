using System;
using System.Collections.Generic;
using System.IO;
using ArcadeCabinetUI.Models;
using ArcadeCabinetUI.Services;
using ArcadeCabinetUI.Settings;
using NUnit.Framework;

namespace ArcadeCabinetUI.Tests
{
    [TestFixture]
    public sealed class GameCacheServiceTests
    {
        private string tempFolder;

        [SetUp]
        public void SetUp()
        {
            tempFolder = Path.Combine(Path.GetTempPath(), "ArcadeCabinetUI.Tests." + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempFolder);
            GameCacheService.SetCacheFolderForTesting(tempFolder);
        }

        [TearDown]
        public void TearDown()
        {
            GameCacheService.ResetCacheFolderForTesting();

            if (Directory.Exists(tempFolder))
            {
                Directory.Delete(tempFolder, true);
            }
        }

        [Test]
        public void CacheExists_is_false_until_cache_info_and_all_games_list_exist()
        {
            GameCacheService service = new GameCacheService();

            Assert.IsFalse(service.CacheExists());

            service.SaveCacheInfo(CreateSettings());
            Assert.IsFalse(service.CacheExists());

            service.SaveList(BrowseListMode.AllGames, new List<GameInfo>());
            Assert.IsTrue(service.CacheExists());
        }

        [Test]
        public void IsCacheValid_returns_true_when_settings_match_saved_cache_info()
        {
            GameCacheService service = new GameCacheService();
            AppSettings settings = CreateSettings();

            service.SaveCacheInfo(settings);
            service.SaveList(BrowseListMode.AllGames, new List<GameInfo>());

            Assert.IsTrue(service.IsCacheValid(settings));
        }

        [Test]
        public void IsCacheValid_returns_false_when_rom_path_changes()
        {
            GameCacheService service = new GameCacheService();
            AppSettings settings = CreateSettings();

            service.SaveCacheInfo(settings);
            service.SaveList(BrowseListMode.AllGames, new List<GameInfo>());

            settings.RomPath = @"D:\Different\Roms";

            Assert.IsFalse(service.IsCacheValid(settings));
        }

        [Test]
        public void SaveList_then_LoadList_round_trips_game_fields()
        {
            GameCacheService service = new GameCacheService();
            GameInfo game = new GameInfo();
            game.Name = "galaga";
            game.Description = "Galaga";
            game.HasRom = true;
            game.CloneOf = string.Empty;
            game.RomOf = string.Empty;
            game.IsBios = false;
            game.IsDevice = false;
            game.DriverOverallStatus = "good";
            game.ControlStatus = "good";
            game.SoundStatus = "good";
            game.ColorStatus = "good";
            game.GraphicStatus = "good";

            service.SaveList(BrowseListMode.AllGames, new List<GameInfo> { game });
            IList<GameInfo> loaded = service.LoadList(BrowseListMode.AllGames);

            Assert.AreEqual(1, loaded.Count);
            Assert.AreEqual("galaga", loaded[0].Name);
            Assert.AreEqual("Galaga", loaded[0].Description);
            Assert.IsTrue(loaded[0].HasRom);
            Assert.AreEqual("good", loaded[0].DriverOverallStatus);
            Assert.IsTrue(loaded[0].IsPlayableParentSet);
        }

        private static AppSettings CreateSettings()
        {
            AppSettings settings = new AppSettings();
            settings.MameExePath = @"C:\Mame\mame.exe";
            settings.RomPath = @"C:\Mame\roms";
            settings.ShowOnlyAvailableRoms = true;
            return settings;
        }
    }
}
