using System;
using System.Drawing;
using System.IO;
using ArcadeCabinetUI.Models;
using ArcadeCabinetUI.Services;
using NUnit.Framework;

namespace ArcadeCabinetUI.Tests
{
    [TestFixture]
    public sealed class ArtworkServiceTests
    {
        private string tempFolder;

        [SetUp]
        public void SetUp()
        {
            tempFolder = Path.Combine(Path.GetTempPath(), "ArcadeCabinetUI.Tests." + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempFolder);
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
        public void FindArtworkPath_finds_flat_snap_image()
        {
            string snapFolder = Path.Combine(tempFolder, "snap");
            Directory.CreateDirectory(snapFolder);
            string imagePath = Path.Combine(snapFolder, "galaga.png");
            CreateTinyPng(imagePath);

            ArtworkService service = new ArtworkService();

            Assert.AreEqual(imagePath, service.FindArtworkPath(tempFolder, ArtworkType.Snap, "galaga"));
        }

        [Test]
        public void FindArtworkPath_finds_nested_snap_image()
        {
            string snapFolder = Path.Combine(Path.Combine(tempFolder, "snaps"), "galaga");
            Directory.CreateDirectory(snapFolder);
            string imagePath = Path.Combine(snapFolder, "galaga.png");
            CreateTinyPng(imagePath);

            ArtworkService service = new ArtworkService();

            Assert.AreEqual(imagePath, service.FindArtworkPath(tempFolder, ArtworkType.Snap, "galaga"));
        }

        [Test]
        public void RefreshIndex_makes_HasArtwork_reflect_indexed_files()
        {
            string marqueeFolder = Path.Combine(tempFolder, "marquees");
            Directory.CreateDirectory(marqueeFolder);
            CreateTinyPng(Path.Combine(marqueeFolder, "pacman.png"));

            ArtworkService service = new ArtworkService();
            service.RefreshIndex(tempFolder);

            Assert.IsTrue(service.HasArtwork("pacman", ArtworkType.Marquee));
            Assert.IsFalse(service.HasArtwork("galaga", ArtworkType.Marquee));
        }

        [Test]
        public void LoadArtworkWithFallback_prefers_requested_type_before_others()
        {
            string snapFolder = Path.Combine(tempFolder, "snap");
            string marqueeFolder = Path.Combine(tempFolder, "marquees");
            Directory.CreateDirectory(snapFolder);
            Directory.CreateDirectory(marqueeFolder);
            CreateTinyPng(Path.Combine(snapFolder, "galaga.png"));
            CreateTinyPng(Path.Combine(marqueeFolder, "galaga.png"));

            ArtworkService service = new ArtworkService();
            Image image = service.LoadArtworkWithFallback(tempFolder, ArtworkType.Marquee, "galaga");

            try
            {
                Assert.IsNotNull(image);
                Assert.AreEqual(
                    Path.Combine(marqueeFolder, "galaga.png"),
                    service.FindArtworkPath(tempFolder, ArtworkType.Marquee, "galaga"));
            }
            finally
            {
                if (image != null)
                {
                    image.Dispose();
                }
            }
        }

        private static void CreateTinyPng(string path)
        {
            using (Bitmap bitmap = new Bitmap(1, 1))
            {
                bitmap.SetPixel(0, 0, Color.Red);
                bitmap.Save(path, System.Drawing.Imaging.ImageFormat.Png);
            }
        }
    }
}
