using System;
using System.Collections.Generic;
using System.IO;
using System.Xml;
using ArcadeCabinetUI.Models;
using ArcadeCabinetUI.Settings;

namespace ArcadeCabinetUI.Services
{
    public sealed class GameCacheService
    {
        private const string CacheInfoFileName = "games-cache-info.xml";
        private const string AllGamesFileName = "list-all.xml";
        private const string FavoritesFileName = "list-favorites.xml";
        private const string RecommendedFileName = "list-recommended.xml";
        private const string ParentSetsFileName = "list-parents.xml";

        public bool CacheExists()
        {
            return File.Exists(GetCacheInfoPath()) &&
                   File.Exists(GetListPath(BrowseListMode.AllGames));
        }

        public bool IsCacheValid(AppSettings settings)
        {
            if (!CacheExists())
            {
                return false;
            }

            try
            {
                XmlDocument doc = new XmlDocument();
                doc.Load(GetCacheInfoPath());

                if (!PathsEqual(GetNodeText(doc, "/GameCacheInfo/MameExePath"), settings.MameExePath))
                {
                    return false;
                }

                if (!PathsEqual(GetNodeText(doc, "/GameCacheInfo/RomPath"), settings.RomPath))
                {
                    return false;
                }

                bool cachedOnlyAvailable = ParseBool(GetNodeText(doc, "/GameCacheInfo/ShowOnlyAvailableRoms"), true);
                return cachedOnlyAvailable == settings.ShowOnlyAvailableRoms;
            }
            catch
            {
                return false;
            }
        }

        public void SaveCacheInfo(AppSettings settings)
        {
            string folder = GetCacheFolder();
            if (!Directory.Exists(folder))
            {
                Directory.CreateDirectory(folder);
            }

            XmlDocument doc = new XmlDocument();
            XmlElement root = doc.CreateElement("GameCacheInfo");
            doc.AppendChild(root);

            AppendTextNode(doc, root, "MameExePath", settings.MameExePath);
            AppendTextNode(doc, root, "RomPath", settings.RomPath);
            AppendTextNode(doc, root, "ShowOnlyAvailableRoms", settings.ShowOnlyAvailableRoms ? "true" : "false");
            AppendTextNode(doc, root, "BuiltUtc", DateTime.UtcNow.ToString("o"));

            doc.Save(GetCacheInfoPath());
        }

        public void SaveList(BrowseListMode mode, IList<GameInfo> games)
        {
            string folder = GetCacheFolder();
            if (!Directory.Exists(folder))
            {
                Directory.CreateDirectory(folder);
            }

            XmlDocument doc = new XmlDocument();
            XmlElement root = doc.CreateElement("GameListCache");
            doc.AppendChild(root);

            AppendTextNode(doc, root, "ListMode", mode.ToString());

            XmlElement gamesElement = doc.CreateElement("Games");
            root.AppendChild(gamesElement);

            for (int i = 0; i < games.Count; i++)
            {
                AppendGameNode(doc, gamesElement, games[i]);
            }

            doc.Save(GetListPath(mode));
        }

        public IList<GameInfo> LoadList(BrowseListMode mode)
        {
            string path = GetListPath(mode);
            if (!File.Exists(path))
            {
                return new List<GameInfo>();
            }

            try
            {
                XmlDocument doc = new XmlDocument();
                doc.Load(path);

                List<GameInfo> games = new List<GameInfo>();
                XmlNodeList gameNodes = doc.SelectNodes("/GameListCache/Games/Game");
                if (gameNodes == null)
                {
                    return games;
                }

                foreach (XmlNode node in gameNodes)
                {
                    GameInfo game = ReadGameNode(node);
                    if (game != null)
                    {
                        games.Add(game);
                    }
                }

                return games;
            }
            catch
            {
                return new List<GameInfo>();
            }
        }

        private static string cacheFolderOverride;

        internal static void SetCacheFolderForTesting(string folder)
        {
            cacheFolderOverride = folder;
        }

        internal static void ResetCacheFolderForTesting()
        {
            cacheFolderOverride = null;
        }

        public static string GetCacheFolder()
        {
            if (!string.IsNullOrEmpty(cacheFolderOverride))
            {
                return cacheFolderOverride;
            }

            return Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "ArcadeCabinetUI");
        }

        private static string GetCacheInfoPath()
        {
            return Path.Combine(GetCacheFolder(), CacheInfoFileName);
        }

        private static string GetListPath(BrowseListMode mode)
        {
            string fileName;
            switch (mode)
            {
                case BrowseListMode.Favorites:
                    fileName = FavoritesFileName;
                    break;
                case BrowseListMode.Recommended:
                    fileName = RecommendedFileName;
                    break;
                case BrowseListMode.ParentSets:
                    fileName = ParentSetsFileName;
                    break;
                default:
                    fileName = AllGamesFileName;
                    break;
            }

            return Path.Combine(GetCacheFolder(), fileName);
        }

        private static void AppendGameNode(XmlDocument doc, XmlElement parent, GameInfo game)
        {
            XmlElement gameElement = doc.CreateElement("Game");
            parent.AppendChild(gameElement);

            AppendTextNode(doc, gameElement, "Name", game.Name);
            AppendTextNode(doc, gameElement, "Description", game.Description);
            AppendTextNode(doc, gameElement, "HasRom", game.HasRom ? "true" : "false");
            AppendTextNode(doc, gameElement, "CloneOf", game.CloneOf);
            AppendTextNode(doc, gameElement, "RomOf", game.RomOf);
            AppendTextNode(doc, gameElement, "IsBios", game.IsBios ? "true" : "false");
            AppendTextNode(doc, gameElement, "IsDevice", game.IsDevice ? "true" : "false");
            AppendTextNode(doc, gameElement, "DriverOverallStatus", game.DriverOverallStatus);
            AppendTextNode(doc, gameElement, "ControlStatus", game.ControlStatus);
            AppendTextNode(doc, gameElement, "SoundStatus", game.SoundStatus);
            AppendTextNode(doc, gameElement, "ColorStatus", game.ColorStatus);
            AppendTextNode(doc, gameElement, "GraphicStatus", game.GraphicStatus);
        }

        private static GameInfo ReadGameNode(XmlNode node)
        {
            string name = GetChildText(node, "Name");
            if (name.Length == 0)
            {
                return null;
            }

            GameInfo game = new GameInfo();
            game.Name = name;
            game.Description = GetChildText(node, "Description");
            game.HasRom = ParseBool(GetChildText(node, "HasRom"), false);
            game.CloneOf = GetChildText(node, "CloneOf");
            game.RomOf = GetChildText(node, "RomOf");
            game.IsBios = ParseBool(GetChildText(node, "IsBios"), false);
            game.IsDevice = ParseBool(GetChildText(node, "IsDevice"), false);
            game.DriverOverallStatus = GetChildText(node, "DriverOverallStatus");
            game.ControlStatus = GetChildText(node, "ControlStatus");
            game.SoundStatus = GetChildText(node, "SoundStatus");
            game.ColorStatus = GetChildText(node, "ColorStatus");
            game.GraphicStatus = GetChildText(node, "GraphicStatus");
            return game;
        }

        private static bool PathsEqual(string left, string right)
        {
            return string.Equals(
                NormalizePath(left),
                NormalizePath(right),
                StringComparison.OrdinalIgnoreCase);
        }

        private static string NormalizePath(string path)
        {
            if (string.IsNullOrEmpty(path))
            {
                return string.Empty;
            }

            try
            {
                return Path.GetFullPath(path.Trim());
            }
            catch
            {
                return path.Trim();
            }
        }

        private static string GetNodeText(XmlDocument doc, string xpath)
        {
            XmlNode node = doc.SelectSingleNode(xpath);
            return node == null ? string.Empty : node.InnerText;
        }

        private static string GetChildText(XmlNode parent, string name)
        {
            XmlNode node = parent.SelectSingleNode(name);
            return node == null ? string.Empty : node.InnerText;
        }

        private static void AppendTextNode(XmlDocument doc, XmlElement parent, string name, string value)
        {
            XmlElement element = doc.CreateElement(name);
            element.InnerText = value ?? string.Empty;
            parent.AppendChild(element);
        }

        private static bool ParseBool(string value, bool fallback)
        {
            if (string.IsNullOrEmpty(value))
            {
                return fallback;
            }

            return value.Equals("true", StringComparison.OrdinalIgnoreCase) ||
                   value.Equals("1", StringComparison.OrdinalIgnoreCase);
        }
    }
}
