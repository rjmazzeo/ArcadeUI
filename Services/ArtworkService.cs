using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using ArcadeCabinetUI.Models;

namespace ArcadeCabinetUI.Services
{
    public sealed class ArtworkService
    {
        private static readonly string[] ImageExtensions = new string[] { ".png", ".jpg", ".jpeg", ".bmp", ".gif" };

        private static readonly Dictionary<ArtworkType, string[]> FolderNames = new Dictionary<ArtworkType, string[]>
        {
            { ArtworkType.Snap, new string[] { "snap", "snaps", "screenshot", "screenshots" } },
            { ArtworkType.Marquee, new string[] { "marquees", "marquee", "marq" } },
            { ArtworkType.Cabinet, new string[] { "cabinets", "cabinet", "cab" } },
            { ArtworkType.Flyer, new string[] { "flyers", "flyer" } },
            { ArtworkType.Title, new string[] { "titles", "title" } },
            { ArtworkType.Logo, new string[] { "logo", "logos" } }
        };

        public static readonly ArtworkType[] AllArtworkTypes = new ArtworkType[]
        {
            ArtworkType.Snap,
            ArtworkType.Marquee,
            ArtworkType.Cabinet,
            ArtworkType.Flyer,
            ArtworkType.Title,
            ArtworkType.Logo
        };

        private Dictionary<string, HashSet<ArtworkType>> artworkIndex;
        private string indexedArtworkRoot;

        public void RefreshIndex(string artworkRoot)
        {
            artworkIndex = new Dictionary<string, HashSet<ArtworkType>>(StringComparer.OrdinalIgnoreCase);
            indexedArtworkRoot = artworkRoot;

            if (string.IsNullOrEmpty(artworkRoot) || !Directory.Exists(artworkRoot))
            {
                return;
            }

            foreach (KeyValuePair<ArtworkType, string[]> pair in FolderNames)
            {
                foreach (string folderName in pair.Value)
                {
                    string folderPath = Path.Combine(artworkRoot, folderName);
                    if (!Directory.Exists(folderPath))
                    {
                        continue;
                    }

                    IndexFolder(folderPath, pair.Key);
                }
            }
        }

        public bool HasArtwork(string gameName, ArtworkType artworkType)
        {
            if (string.IsNullOrEmpty(gameName))
            {
                return false;
            }

            HashSet<ArtworkType> types;
            if (artworkIndex != null && artworkIndex.TryGetValue(gameName, out types))
            {
                return types.Contains(artworkType);
            }

            return !string.IsNullOrEmpty(FindArtworkPath(indexedArtworkRoot, artworkType, gameName));
        }

        public bool HasAnyArtwork(string gameName)
        {
            if (string.IsNullOrEmpty(gameName))
            {
                return false;
            }

            HashSet<ArtworkType> types;
            if (artworkIndex != null && artworkIndex.TryGetValue(gameName, out types))
            {
                return types.Count > 0;
            }

            foreach (ArtworkType artworkType in FolderNames.Keys)
            {
                if (HasArtwork(gameName, artworkType))
                {
                    return true;
                }
            }

            return false;
        }

        public string FindArtworkPath(string artworkRoot, ArtworkType artworkType, string gameName)
        {
            if (string.IsNullOrEmpty(artworkRoot) || string.IsNullOrEmpty(gameName))
            {
                return null;
            }

            string[] folders;
            if (!FolderNames.TryGetValue(artworkType, out folders))
            {
                return null;
            }

            foreach (string folderName in folders)
            {
                string folderPath = Path.Combine(artworkRoot, folderName);
                if (!Directory.Exists(folderPath))
                {
                    continue;
                }

                string imagePath = FindImageInFolder(folderPath, gameName);
                if (!string.IsNullOrEmpty(imagePath))
                {
                    return imagePath;
                }
            }

            return null;
        }

        public Image LoadArtwork(string artworkRoot, ArtworkType artworkType, string gameName)
        {
            string path = FindArtworkPath(artworkRoot, artworkType, gameName);
            if (string.IsNullOrEmpty(path))
            {
                return null;
            }

            try
            {
                using (FileStream stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                {
                    return Image.FromStream(stream);
                }
            }
            catch
            {
                return null;
            }
        }

        public Image LoadArtworkWithFallback(string artworkRoot, ArtworkType preferredType, string gameName)
        {
            ArtworkType[] order = GetFallbackOrder(preferredType);
            for (int i = 0; i < order.Length; i++)
            {
                Image image = LoadArtwork(artworkRoot, order[i], gameName);
                if (image != null)
                {
                    return image;
                }
            }

            return null;
        }

        private static ArtworkType[] GetFallbackOrder(ArtworkType preferredType)
        {
            ArtworkType[] allTypes = new ArtworkType[]
            {
                ArtworkType.Snap,
                ArtworkType.Marquee,
                ArtworkType.Cabinet,
                ArtworkType.Flyer,
                ArtworkType.Title,
                ArtworkType.Logo
            };

            List<ArtworkType> order = new List<ArtworkType>();
            order.Add(preferredType);

            for (int i = 0; i < allTypes.Length; i++)
            {
                if (allTypes[i] != preferredType)
                {
                    order.Add(allTypes[i]);
                }
            }

            return order.ToArray();
        }

        public string GetArtworkTypeLabel(ArtworkType artworkType)
        {
            switch (artworkType)
            {
                case ArtworkType.Snap: return "Snap";
                case ArtworkType.Marquee: return "Marquee";
                case ArtworkType.Cabinet: return "Cabinet";
                case ArtworkType.Flyer: return "Flyer";
                case ArtworkType.Title: return "Title";
                case ArtworkType.Logo: return "Logo";
                default: return artworkType.ToString();
            }
        }

        public static string GetColumnHeader(ArtworkType artworkType)
        {
            switch (artworkType)
            {
                case ArtworkType.Snap: return "Snap";
                case ArtworkType.Marquee: return "Marquee";
                case ArtworkType.Cabinet: return "Cabinet";
                case ArtworkType.Flyer: return "Flyer";
                case ArtworkType.Title: return "Title";
                case ArtworkType.Logo: return "Logo";
                default: return artworkType.ToString();
            }
        }

        public static string GetCompactColumnHeader(ArtworkType artworkType)
        {
            switch (artworkType)
            {
                case ArtworkType.Snap: return "Sn";
                case ArtworkType.Marquee: return "Mq";
                case ArtworkType.Cabinet: return "Cb";
                case ArtworkType.Flyer: return "Fl";
                case ArtworkType.Title: return "Ti";
                case ArtworkType.Logo: return "Lo";
                default: return artworkType.ToString();
            }
        }

        public string GetAvailabilityText(string gameName, ArtworkType artworkType)
        {
            return HasArtwork(gameName, artworkType) ? "Yes" : "-";
        }

        public string GetAvailabilityMark(string gameName, ArtworkType artworkType)
        {
            return HasArtwork(gameName, artworkType) ? "+" : "-";
        }

        private void IndexFolder(string folderPath, ArtworkType artworkType)
        {
            string[] files = Directory.GetFiles(folderPath);
            foreach (string file in files)
            {
                string extension = Path.GetExtension(file);
                if (!IsImageExtension(extension))
                {
                    continue;
                }

                AddIndexedGame(Path.GetFileNameWithoutExtension(file), artworkType);
            }

            string[] directories = Directory.GetDirectories(folderPath);
            foreach (string directory in directories)
            {
                AddIndexedGame(Path.GetFileName(directory), artworkType);
            }
        }

        private void AddIndexedGame(string gameName, ArtworkType artworkType)
        {
            if (string.IsNullOrEmpty(gameName))
            {
                return;
            }

            HashSet<ArtworkType> types;
            if (!artworkIndex.TryGetValue(gameName, out types))
            {
                types = new HashSet<ArtworkType>();
                artworkIndex[gameName] = types;
            }

            types.Add(artworkType);
        }

        private static bool IsImageExtension(string extension)
        {
            foreach (string allowed in ImageExtensions)
            {
                if (extension.Equals(allowed, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        private static string FindImageInFolder(string folderPath, string gameName)
        {
            foreach (string extension in ImageExtensions)
            {
                string direct = Path.Combine(folderPath, gameName + extension);
                if (File.Exists(direct))
                {
                    return direct;
                }
            }

            string nestedFolder = Path.Combine(folderPath, gameName);
            if (Directory.Exists(nestedFolder))
            {
                foreach (string extension in ImageExtensions)
                {
                    string nested = Path.Combine(nestedFolder, gameName + extension);
                    if (File.Exists(nested))
                    {
                        return nested;
                    }
                }

                string[] files = Directory.GetFiles(nestedFolder);
                foreach (string file in files)
                {
                    string ext = Path.GetExtension(file);
                    foreach (string allowed in ImageExtensions)
                    {
                        if (ext.Equals(allowed, StringComparison.OrdinalIgnoreCase))
                        {
                            return file;
                        }
                    }
                }
            }

            return null;
        }
    }
}
