using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Text;
using System.Windows.Forms;
using System.Xml;
using ArcadeCabinetUI.Models;

namespace ArcadeCabinetUI.Settings
{
    public sealed class AppSettings
    {
        private const string SettingsFileName = "settings.xml";

        public string MameExePath { get; set; }
        public string RomPath { get; set; }
        public string ArtworkRootPath { get; set; }
        public ArtworkType PreviewArtworkType { get; set; }
        public bool ShowOnlyAvailableRoms { get; set; }
        public bool HideArtworkWhenGameLaunches { get; set; }
        public BrowseListMode BrowseListMode { get; set; }
        public bool StartInAttractMode { get; set; }
        public bool AttractUseFavoritesOnly { get; set; }
        public int AttractIntervalSeconds { get; set; }
        public int BrowserIdleSeconds { get; set; }
        public ArtworkType AttractArtworkType { get; set; }
        public int PrimaryMonitorWidth { get; set; }
        public int PrimaryMonitorHeight { get; set; }
        public int SecondaryMonitorWidth { get; set; }
        public int SecondaryMonitorHeight { get; set; }
        public List<MonitorAssignment> MonitorAssignments { get; set; }
        public List<string> FavoriteGameNames { get; set; }
        public KeyboardBindings KeyboardBindings { get; set; }

        public AppSettings()
        {
            PreviewArtworkType = ArtworkType.Snap;
            ShowOnlyAvailableRoms = true;
            HideArtworkWhenGameLaunches = false;
            BrowseListMode = BrowseListMode.Favorites;
            StartInAttractMode = false;
            AttractUseFavoritesOnly = true;
            AttractIntervalSeconds = 12;
            BrowserIdleSeconds = 180;
            AttractArtworkType = ArtworkType.Snap;
            PrimaryMonitorWidth = 0;
            PrimaryMonitorHeight = 0;
            SecondaryMonitorWidth = 1920;
            SecondaryMonitorHeight = 360;
            MonitorAssignments = new List<MonitorAssignment>();
            FavoriteGameNames = new List<string>();
            KeyboardBindings = KeyboardBindings.CreateDefaults();
        }

        public bool IsFavorite(string gameName)
        {
            if (string.IsNullOrEmpty(gameName))
            {
                return false;
            }

            foreach (string favorite in FavoriteGameNames)
            {
                if (favorite.Equals(gameName, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
            return false;
        }

        public void AddFavorite(string gameName)
        {
            if (string.IsNullOrEmpty(gameName) || IsFavorite(gameName))
            {
                return;
            }

            FavoriteGameNames.Add(gameName);
        }

        public void RemoveFavorite(string gameName)
        {
            if (string.IsNullOrEmpty(gameName))
            {
                return;
            }

            for (int i = FavoriteGameNames.Count - 1; i >= 0; i--)
            {
                if (FavoriteGameNames[i].Equals(gameName, StringComparison.OrdinalIgnoreCase))
                {
                    FavoriteGameNames.RemoveAt(i);
                }
            }
        }

        public void ToggleFavorite(string gameName)
        {
            if (IsFavorite(gameName))
            {
                RemoveFavorite(gameName);
            }
            else
            {
                AddFavorite(gameName);
            }
        }

        public static string SettingsPath
        {
            get
            {
                string folder = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    "ArcadeCabinetUI");
                if (!Directory.Exists(folder))
                {
                    Directory.CreateDirectory(folder);
                }
                return Path.Combine(folder, SettingsFileName);
            }
        }

        public static string GetBrowseListModeLabel(BrowseListMode mode)
        {
            switch (mode)
            {
                case BrowseListMode.Favorites:
                    return "Favorites";
                case BrowseListMode.Recommended:
                    return "Recommended";
                case BrowseListMode.AllGames:
                    return "All Games";
                case BrowseListMode.ParentSets:
                    return "Parent Sets (Working)";
                default:
                    return mode.ToString();
            }
        }

        public static AppSettings Load()
        {
            AppSettings settings = new AppSettings();
            string path = SettingsPath;
            if (!File.Exists(path))
            {
                settings.EnsureDefaultMonitorAssignments();
                return settings;
            }

            try
            {
                XmlDocument doc = new XmlDocument();
                doc.Load(path);

                settings.MameExePath = GetNodeText(doc, "/Settings/MameExePath");
                settings.RomPath = GetNodeText(doc, "/Settings/RomPath");
                settings.ArtworkRootPath = GetNodeText(doc, "/Settings/ArtworkRootPath");
                settings.PreviewArtworkType = ParseArtworkType(GetNodeText(doc, "/Settings/PreviewArtworkType"), ArtworkType.Snap);
                settings.ShowOnlyAvailableRoms = ParseBool(GetNodeText(doc, "/Settings/ShowOnlyAvailableRoms"), true);
                settings.HideArtworkWhenGameLaunches = ParseBool(GetNodeText(doc, "/Settings/HideArtworkWhenGameLaunches"), false);
                settings.BrowseListMode = ParseBrowseListMode(
                    GetNodeText(doc, "/Settings/BrowseListMode"),
                    ParseBool(GetNodeText(doc, "/Settings/ShowFavoritesOnly"), true));
                settings.StartInAttractMode = ParseBool(GetNodeText(doc, "/Settings/StartInAttractMode"), false);
                settings.AttractUseFavoritesOnly = ParseBool(GetNodeText(doc, "/Settings/AttractUseFavoritesOnly"), true);
                settings.AttractIntervalSeconds = ParseInt(GetNodeText(doc, "/Settings/AttractIntervalSeconds"), 12);
                settings.BrowserIdleSeconds = ParseInt(GetNodeText(doc, "/Settings/BrowserIdleSeconds"), 180);
                settings.AttractArtworkType = ParseArtworkType(GetNodeText(doc, "/Settings/AttractArtworkType"), ArtworkType.Snap);
                settings.PrimaryMonitorWidth = ParseInt(GetNodeText(doc, "/Settings/PrimaryMonitorWidth"), 0);
                settings.PrimaryMonitorHeight = ParseInt(GetNodeText(doc, "/Settings/PrimaryMonitorHeight"), 0);
                settings.SecondaryMonitorWidth = ParseInt(GetNodeText(doc, "/Settings/SecondaryMonitorWidth"), 0);
                settings.SecondaryMonitorHeight = ParseInt(GetNodeText(doc, "/Settings/SecondaryMonitorHeight"), 0);

                if (settings.SecondaryMonitorWidth <= 0)
                {
                    settings.SecondaryMonitorWidth = ParseInt(
                        GetNodeText(doc, "/Settings/SecondaryMonitorLaunchWidth"), 1920);
                }
                if (settings.SecondaryMonitorHeight <= 0)
                {
                    settings.SecondaryMonitorHeight = ParseInt(
                        GetNodeText(doc, "/Settings/SecondaryMonitorLaunchHeight"), 360);
                }

                XmlNodeList favoriteNodes = doc.SelectNodes("/Settings/Favorites/Game");
                if (favoriteNodes != null)
                {
                    foreach (XmlNode node in favoriteNodes)
                    {
                        string name = GetChildText(node, "Name");
                        if (name.Length == 0)
                        {
                            name = node.InnerText.Trim();
                        }
                        if (name.Length > 0)
                        {
                            settings.AddFavorite(name);
                        }
                    }
                }

                KeyboardBindings.LoadInto(settings.KeyboardBindings, doc);

                XmlNodeList monitorNodes = doc.SelectNodes("/Settings/Monitors/Monitor");
                if (monitorNodes != null)
                {
                    foreach (XmlNode node in monitorNodes)
                    {
                        MonitorAssignment assignment = new MonitorAssignment();
                        assignment.ScreenIndex = ParseInt(GetChildText(node, "ScreenIndex"), 0);
                        assignment.ArtworkType = ParseArtworkType(GetChildText(node, "ArtworkType"), ArtworkType.Marquee);
                        assignment.Enabled = ParseBool(GetChildText(node, "Enabled"), true);
                        assignment.FullScreen = ParseBool(GetChildText(node, "FullScreen"), true);
                        assignment.BackgroundColor = ParseColor(GetChildText(node, "BackgroundColor"), Color.Black);
                        settings.MonitorAssignments.Add(assignment);
                    }
                }
            }
            catch
            {
                settings = new AppSettings();
            }

            settings.EnsureDefaultMonitorAssignments();
            return settings;
        }

        public void Save()
        {
            EnsureDefaultMonitorAssignments();

            XmlDocument doc = new XmlDocument();
            XmlElement root = doc.CreateElement("Settings");
            doc.AppendChild(root);

            AppendTextNode(doc, root, "MameExePath", MameExePath);
            AppendTextNode(doc, root, "RomPath", RomPath);
            AppendTextNode(doc, root, "ArtworkRootPath", ArtworkRootPath);
            AppendTextNode(doc, root, "PreviewArtworkType", PreviewArtworkType.ToString());
            AppendTextNode(doc, root, "ShowOnlyAvailableRoms", ShowOnlyAvailableRoms ? "true" : "false");
            AppendTextNode(doc, root, "HideArtworkWhenGameLaunches", HideArtworkWhenGameLaunches ? "true" : "false");
            AppendTextNode(doc, root, "BrowseListMode", BrowseListMode.ToString());
            AppendTextNode(doc, root, "StartInAttractMode", StartInAttractMode ? "true" : "false");
            AppendTextNode(doc, root, "AttractUseFavoritesOnly", AttractUseFavoritesOnly ? "true" : "false");
            AppendTextNode(doc, root, "AttractIntervalSeconds", AttractIntervalSeconds.ToString());
            AppendTextNode(doc, root, "BrowserIdleSeconds", BrowserIdleSeconds.ToString());
            AppendTextNode(doc, root, "AttractArtworkType", AttractArtworkType.ToString());
            AppendTextNode(doc, root, "PrimaryMonitorWidth", PrimaryMonitorWidth.ToString());
            AppendTextNode(doc, root, "PrimaryMonitorHeight", PrimaryMonitorHeight.ToString());
            AppendTextNode(doc, root, "SecondaryMonitorWidth", SecondaryMonitorWidth.ToString());
            AppendTextNode(doc, root, "SecondaryMonitorHeight", SecondaryMonitorHeight.ToString());

            XmlElement favorites = doc.CreateElement("Favorites");
            root.AppendChild(favorites);
            foreach (string gameName in FavoriteGameNames)
            {
                XmlElement game = doc.CreateElement("Game");
                favorites.AppendChild(game);
                AppendTextNode(doc, game, "Name", gameName);
            }

            KeyboardBindings.SaveFrom(doc, root, KeyboardBindings);

            XmlElement monitors = doc.CreateElement("Monitors");
            root.AppendChild(monitors);
            foreach (MonitorAssignment assignment in MonitorAssignments)
            {
                XmlElement monitor = doc.CreateElement("Monitor");
                monitors.AppendChild(monitor);
                AppendTextNode(doc, monitor, "ScreenIndex", assignment.ScreenIndex.ToString());
                AppendTextNode(doc, monitor, "ArtworkType", assignment.ArtworkType.ToString());
                AppendTextNode(doc, monitor, "Enabled", assignment.Enabled ? "true" : "false");
                AppendTextNode(doc, monitor, "FullScreen", assignment.FullScreen ? "true" : "false");
                AppendTextNode(doc, monitor, "BackgroundColor", ColorToString(assignment.BackgroundColor));
            }

            doc.Save(SettingsPath);
        }

        public void EnsureDefaultMonitorAssignments()
        {
            Screen[] screens = Screen.AllScreens;
            if (screens.Length <= 1)
            {
                MonitorAssignments.Clear();
                return;
            }

            List<MonitorAssignment> updated = new List<MonitorAssignment>();
            ArtworkType[] defaults = new ArtworkType[]
            {
                ArtworkType.Marquee,
                ArtworkType.Cabinet,
                ArtworkType.Flyer,
                ArtworkType.Snap
            };

            for (int i = 1; i < screens.Length; i++)
            {
                MonitorAssignment existing = FindAssignment(i);
                if (existing != null)
                {
                    existing.ScreenIndex = i;
                    updated.Add(existing);
                }
                else
                {
                    MonitorAssignment created = new MonitorAssignment();
                    created.ScreenIndex = i;
                    created.ArtworkType = defaults[(i - 1) % defaults.Length];
                    updated.Add(created);
                }
            }

            MonitorAssignments = updated;
        }

        private MonitorAssignment FindAssignment(int screenIndex)
        {
            foreach (MonitorAssignment assignment in MonitorAssignments)
            {
                if (assignment.ScreenIndex == screenIndex)
                {
                    return assignment;
                }
            }
            return null;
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

        private static BrowseListMode ParseBrowseListMode(string value, bool showFavoritesOnly)
        {
            if (!string.IsNullOrEmpty(value))
            {
                try
                {
                    return (BrowseListMode)Enum.Parse(typeof(BrowseListMode), value, true);
                }
                catch
                {
                }
            }

            return showFavoritesOnly ? BrowseListMode.Favorites : BrowseListMode.AllGames;
        }

        private static ArtworkType ParseArtworkType(string value, ArtworkType fallback)
        {
            try
            {
                return (ArtworkType)Enum.Parse(typeof(ArtworkType), value, true);
            }
            catch
            {
                return fallback;
            }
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

        private static int ParseInt(string value, int fallback)
        {
            int parsed;
            if (int.TryParse(value, out parsed))
            {
                return parsed;
            }
            return fallback;
        }

        private static Color ParseColor(string value, Color fallback)
        {
            if (string.IsNullOrEmpty(value))
            {
                return fallback;
            }

            string[] parts = value.Split(',');
            if (parts.Length != 3)
            {
                return fallback;
            }

            int r;
            int g;
            int b;
            if (int.TryParse(parts[0], out r) &&
                int.TryParse(parts[1], out g) &&
                int.TryParse(parts[2], out b))
            {
                return Color.FromArgb(r, g, b);
            }

            return fallback;
        }

        private static string ColorToString(Color color)
        {
            return color.R + "," + color.G + "," + color.B;
        }
    }
}
