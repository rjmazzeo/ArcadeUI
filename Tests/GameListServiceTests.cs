using System;
using System.Collections.Generic;
using System.IO;
using ArcadeCabinetUI.Models;
using ArcadeCabinetUI.Services;
using NUnit.Framework;

namespace ArcadeCabinetUI.Tests
{
    [TestFixture]
    public sealed class GameListServiceTests
    {
        private string tempFolder;
        private string fakeMamePath;
        private string romFolder;

        [SetUp]
        public void SetUp()
        {
            tempFolder = Path.Combine(Path.GetTempPath(), "ArcadeCabinetUI.Tests." + Guid.NewGuid().ToString("N"));
            romFolder = Path.Combine(tempFolder, "roms");
            Directory.CreateDirectory(romFolder);

            fakeMamePath = Path.Combine(
                AppDomain.CurrentDomain.BaseDirectory,
                "FakeMame.exe");
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(tempFolder))
            {
                Directory.Delete(tempFolder, true);
            }
        }

        [Test]
        public void LoadGames_returns_empty_list_when_mame_exe_is_missing()
        {
            GameListService service = new GameListService();

            IList<GameInfo> games = service.LoadGames(@"C:\missing\mame.exe", romFolder, false);

            Assert.IsNotNull(games);
            Assert.AreEqual(0, games.Count);
        }

        [Test]
        public void LoadGames_sorts_games_by_description()
        {
            Assume.That(File.Exists(fakeMamePath), "FakeMame.exe was not built.");

            GameListService service = new GameListService();
            IList<GameInfo> games = service.LoadGames(fakeMamePath, romFolder, false);

            Assert.AreEqual(3, games.Count);
            Assert.AreEqual("Galaga", games[0].Description);
            Assert.AreEqual("Pac-Man", games[1].Description);
            Assert.AreEqual("Pac-Man (Unemulated)", games[2].Description);
        }

        [Test]
        public void LoadGames_onlyAvailableRoms_filters_games_without_matching_zip()
        {
            Assume.That(File.Exists(fakeMamePath), "FakeMame.exe was not built.");
            CreateEmptyZip(Path.Combine(romFolder, "galaga.zip"));

            GameListService service = new GameListService();
            IList<GameInfo> games = service.LoadGames(fakeMamePath, romFolder, true);

            Assert.AreEqual(1, games.Count);
            Assert.AreEqual("galaga", games[0].Name);
        }

        [Test]
        public void LoadGames_marks_only_working_parent_sets_as_playable()
        {
            Assume.That(File.Exists(fakeMamePath), "FakeMame.exe was not built.");

            GameListService service = new GameListService();
            IList<GameInfo> games = service.LoadGames(fakeMamePath, romFolder, false);

            GameInfo galaga = FindGame(games, "galaga");
            GameInfo pacmanu = FindGame(games, "pacmanu");

            Assert.IsTrue(galaga.IsPlayableParentSet);
            Assert.IsFalse(pacmanu.IsPlayableParentSet);
            Assert.IsTrue(pacmanu.IsClone);
        }

        private static GameInfo FindGame(IList<GameInfo> games, string name)
        {
            for (int i = 0; i < games.Count; i++)
            {
                if (games[i].Name == name)
                {
                    return games[i];
                }
            }

            Assert.Fail("Game not found: " + name);
            return null;
        }

        private static void CreateEmptyZip(string zipPath)
        {
            File.WriteAllBytes(zipPath, new byte[0]);
        }
    }
}
