using ArcadeCabinetUI.Settings;
using NUnit.Framework;

namespace ArcadeCabinetUI.Tests
{
    [TestFixture]
    public sealed class AppSettingsTests
    {
        [Test]
        public void AddFavorite_ignores_duplicate_names_case_insensitively()
        {
            AppSettings settings = new AppSettings();

            settings.AddFavorite("galaga");
            settings.AddFavorite("GALAGA");

            Assert.AreEqual(1, settings.FavoriteGameNames.Count);
            Assert.IsTrue(settings.IsFavorite("galaga"));
        }

        [Test]
        public void RemoveFavorite_removes_case_insensitive_match()
        {
            AppSettings settings = new AppSettings();
            settings.AddFavorite("Pac-Man");

            settings.RemoveFavorite("pac-man");

            Assert.IsFalse(settings.IsFavorite("Pac-Man"));
        }

        [Test]
        public void ToggleFavorite_adds_then_removes_favorite()
        {
            AppSettings settings = new AppSettings();

            settings.ToggleFavorite("dkong");
            Assert.IsTrue(settings.IsFavorite("dkong"));

            settings.ToggleFavorite("dkong");
            Assert.IsFalse(settings.IsFavorite("dkong"));
        }
    }
}
