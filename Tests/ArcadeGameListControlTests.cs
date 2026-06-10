using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using ArcadeCabinetUI.Controls;
using ArcadeCabinetUI.Models;
using NUnit.Framework;

namespace ArcadeCabinetUI.Tests
{
    [TestFixture]
    [RequiresSTA]
    public sealed class ArcadeGameListControlTests
    {
        [Test]
        public void GetSelectedSortLetter_uses_first_letter_of_description_uppercased()
        {
            ArcadeGameListControl list = CreateListWithGames(
                CreateGame("galaga", "Galaga"),
                CreateGame("pacman", "pac-man"));

            list.SelectedIndex = 1;

            Assert.AreEqual('P', list.GetSelectedSortLetter());
        }

        [Test]
        public void GetSelectedSortLetter_falls_back_to_rom_name_when_description_is_empty()
        {
            ArcadeGameListControl list = CreateListWithGames(CreateGame("dkong", string.Empty));

            list.SelectedIndex = 0;

            Assert.AreEqual('D', list.GetSelectedSortLetter());
        }

        [Test]
        public void GetSelectedSortLetter_returns_hash_when_list_is_empty()
        {
            ArcadeGameListControl list = new ArcadeGameListControl();
            list.SetGames(new List<GameInfo>());

            Assert.AreEqual('#', list.GetSelectedSortLetter());
        }

        [Test]
        public void MovePage_advances_selection_by_visible_row_count()
        {
            ArcadeGameListControl list = new ArcadeGameListControl();
            list.Size = new Size(300, 600);

            List<GameInfo> games = new List<GameInfo>();
            for (int i = 0; i < 30; i++)
            {
                games.Add(CreateGame("game" + i, "Game " + i));
            }

            list.SetGames(games);
            list.SelectedIndex = 0;

            list.MovePage(1);

            int visibleRows = System.Math.Max(1, (600 - 56 - 8) / 52);
            Assert.AreEqual(visibleRows, list.SelectedIndex);
        }

        [Test]
        public void MovePage_updates_sort_letter_for_new_selection()
        {
            ArcadeGameListControl list = new ArcadeGameListControl();
            list.Size = new Size(300, 600);

            List<GameInfo> games = new List<GameInfo>();
            games.Add(CreateGame("alpha", "Alpha"));
            for (int i = 0; i < 20; i++)
            {
                games.Add(CreateGame("mgame" + i, "Mid " + i));
            }

            list.SetGames(games);
            list.SelectedIndex = 0;
            Assert.AreEqual('A', list.GetSelectedSortLetter());

            list.MovePage(1);

            Assert.AreEqual('M', list.GetSelectedSortLetter());
        }

        private static ArcadeGameListControl CreateListWithGames(params GameInfo[] games)
        {
            ArcadeGameListControl list = new ArcadeGameListControl();
            list.SetGames(games);
            return list;
        }

        private static GameInfo CreateGame(string name, string description)
        {
            GameInfo game = new GameInfo();
            game.Name = name;
            game.Description = description;
            return game;
        }
    }
}
