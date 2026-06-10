using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using ArcadeCabinetUI.Models;

namespace ArcadeCabinetUI.Services
{
    public sealed class GameListService
    {
        public IList<GameInfo> LoadGames(string mameExePath, string romPath, bool onlyAvailableRoms)
        {
            List<GameInfo> games = new List<GameInfo>();
            if (string.IsNullOrEmpty(mameExePath) || !File.Exists(mameExePath))
            {
                return games;
            }

            Dictionary<string, MameMetadata> metadata = LoadMameMetadata(mameExePath);
            HashSet<string> availableRoms = LoadAvailableRoms(romPath);
            string output = RunMameCommand(mameExePath, "-listfull");
            if (string.IsNullOrEmpty(output))
            {
                return games;
            }

            using (StringReader reader = new StringReader(output))
            {
                string line;
                while ((line = reader.ReadLine()) != null)
                {
                    line = line.Trim();
                    if (line.Length == 0)
                    {
                        continue;
                    }

                    GameInfo game = ParseListFullLine(line);
                    if (game == null)
                    {
                        continue;
                    }

                    MameMetadata entry;
                    if (metadata.TryGetValue(game.Name, out entry))
                    {
                        ApplyMetadata(game, entry);
                    }

                    game.HasRom = availableRoms.Count == 0 || availableRoms.Contains(game.Name);
                    if (onlyAvailableRoms && availableRoms.Count > 0 && !game.HasRom)
                    {
                        continue;
                    }

                    games.Add(game);
                }
            }

            games.Sort(delegate(GameInfo a, GameInfo b)
            {
                return string.Compare(a.Description, b.Description, StringComparison.OrdinalIgnoreCase);
            });

            return games;
        }

        private static void ApplyMetadata(GameInfo game, MameMetadata entry)
        {
            game.CloneOf = entry.CloneOf;
            game.RomOf = entry.RomOf;
            game.IsBios = entry.IsBios;
            game.IsDevice = entry.IsDevice;
            game.DriverOverallStatus = entry.DriverOverallStatus;
            game.ControlStatus = entry.ControlStatus;
            game.SoundStatus = entry.SoundStatus;
            game.ColorStatus = entry.ColorStatus;
            game.GraphicStatus = entry.GraphicStatus;
        }

        private static GameInfo ParseListFullLine(string line)
        {
            int firstQuote = line.IndexOf('"');
            if (firstQuote <= 0)
            {
                return null;
            }

            string name = line.Substring(0, firstQuote).Trim();
            if (name.Length == 0)
            {
                return null;
            }

            int secondQuote = line.IndexOf('"', firstQuote + 1);
            string description = secondQuote > firstQuote
                ? line.Substring(firstQuote + 1, secondQuote - firstQuote - 1)
                : name;

            GameInfo game = new GameInfo();
            game.Name = name;
            game.Description = description;
            game.CloneOf = string.Empty;
            game.RomOf = string.Empty;
            return game;
        }

        private static Dictionary<string, MameMetadata> LoadMameMetadata(string mameExePath)
        {
            Dictionary<string, MameMetadata> metadata =
                new Dictionary<string, MameMetadata>(StringComparer.OrdinalIgnoreCase);

            string output = RunMameCommand(mameExePath, "-listxml");
            if (!string.IsNullOrEmpty(output))
            {
                ParseListXmlMetadata(output, metadata);
            }

            if (!HasDriverMetadata(metadata))
            {
                MergeListInfoMetadata(mameExePath, metadata);
            }

            return metadata;
        }

        private static void ParseListXmlMetadata(string output, Dictionary<string, MameMetadata> metadata)
        {
            string currentName = null;

            using (StringReader reader = new StringReader(output))
            {
                string line;
                while ((line = reader.ReadLine()) != null)
                {
                    line = line.Trim();
                    if (line.Length == 0)
                    {
                        continue;
                    }

                    if (IsGameOpenTag(line))
                    {
                        currentName = ExtractXmlAttribute(line, "name");
                        if (currentName.Length == 0)
                        {
                            continue;
                        }

                        MameMetadata entry = GetOrCreateMetadata(metadata, currentName);
                        entry.CloneOf = ExtractXmlAttribute(line, "cloneof");
                        entry.RomOf = ExtractXmlAttribute(line, "romof");
                        entry.IsBios = IsXmlFlagSet(line, "isbios");
                        entry.IsDevice = IsXmlFlagSet(line, "isdevice");
                        continue;
                    }

                    if (currentName == null)
                    {
                        continue;
                    }

                    if (line.IndexOf("<driver") >= 0)
                    {
                        MameMetadata entry = metadata[currentName];
                        entry.DriverOverallStatus = CoalesceStatus(
                            entry.DriverOverallStatus,
                            ExtractXmlAttribute(line, "status"));
                        entry.ControlStatus = CoalesceStatus(
                            entry.ControlStatus,
                            ExtractXmlAttribute(line, "controls"));
                        entry.SoundStatus = CoalesceStatus(
                            entry.SoundStatus,
                            ExtractXmlAttribute(line, "sound"));
                        entry.ColorStatus = CoalesceStatus(
                            entry.ColorStatus,
                            ExtractXmlAttribute(line, "color"));
                        entry.GraphicStatus = CoalesceStatus(
                            entry.GraphicStatus,
                            ExtractXmlAttribute(line, "graphic"));
                        continue;
                    }

                    if (line.IndexOf("<feature") >= 0)
                    {
                        ApplyFeatureMetadata(metadata[currentName], line);
                        continue;
                    }

                    if (line.StartsWith("</game") || line.StartsWith("</machine"))
                    {
                        currentName = null;
                    }
                }
            }
        }

        private static void MergeListInfoMetadata(string mameExePath, Dictionary<string, MameMetadata> metadata)
        {
            string output = RunMameCommand(mameExePath, "-listinfo");
            if (string.IsNullOrEmpty(output))
            {
                return;
            }

            string currentName = null;

            using (StringReader reader = new StringReader(output))
            {
                string line;
                while ((line = reader.ReadLine()) != null)
                {
                    line = line.Trim();
                    if (line.Length == 0)
                    {
                        continue;
                    }

                    if (IsGameOpenTag(line))
                    {
                        currentName = ExtractXmlAttribute(line, "name");
                        if (currentName.Length == 0)
                        {
                            currentName = ExtractXmlAttribute(line, "index");
                        }
                        continue;
                    }

                    if (currentName == null)
                    {
                        continue;
                    }

                    MameMetadata entry = GetOrCreateMetadata(metadata, currentName);
                    string elementValue = ExtractSimpleElementText(line);
                    if (elementValue.Length == 0)
                    {
                        if (line.StartsWith("</game") || line.StartsWith("</machine"))
                        {
                            currentName = null;
                        }
                        continue;
                    }

                    if (line.StartsWith("<control"))
                    {
                        entry.ControlStatus = CoalesceStatus(entry.ControlStatus, elementValue);
                    }
                    else if (line.StartsWith("<sound"))
                    {
                        entry.SoundStatus = CoalesceStatus(entry.SoundStatus, elementValue);
                    }
                    else if (line.StartsWith("<video"))
                    {
                        entry.ColorStatus = CoalesceStatus(entry.ColorStatus, elementValue);
                        entry.GraphicStatus = CoalesceStatus(entry.GraphicStatus, elementValue);
                    }
                    else if (line.StartsWith("</game") || line.StartsWith("</machine"))
                    {
                        currentName = null;
                    }
                }
            }
        }

        private static void ApplyFeatureMetadata(MameMetadata entry, string line)
        {
            string type = ExtractXmlAttribute(line, "type");
            if (type.Length == 0)
            {
                return;
            }

            string status = WorstFeatureStatus(
                ExtractXmlAttribute(line, "status"),
                ExtractXmlAttribute(line, "overall"));

            if (type.Equals("controls", StringComparison.OrdinalIgnoreCase) ||
                type.Equals("keyboard", StringComparison.OrdinalIgnoreCase) ||
                type.Equals("mouse", StringComparison.OrdinalIgnoreCase))
            {
                entry.ControlStatus = CoalesceStatus(entry.ControlStatus, status);
                return;
            }

            if (type.Equals("sound", StringComparison.OrdinalIgnoreCase))
            {
                entry.SoundStatus = CoalesceStatus(entry.SoundStatus, status);
                return;
            }

            if (type.Equals("graphics", StringComparison.OrdinalIgnoreCase) ||
                type.Equals("graphic", StringComparison.OrdinalIgnoreCase) ||
                type.Equals("palette", StringComparison.OrdinalIgnoreCase))
            {
                entry.ColorStatus = CoalesceStatus(entry.ColorStatus, status);
                entry.GraphicStatus = CoalesceStatus(entry.GraphicStatus, status);
            }
        }

        private static MameMetadata GetOrCreateMetadata(Dictionary<string, MameMetadata> metadata, string name)
        {
            MameMetadata entry;
            if (!metadata.TryGetValue(name, out entry))
            {
                entry = new MameMetadata();
                metadata[name] = entry;
            }
            return entry;
        }

        private static bool HasDriverMetadata(Dictionary<string, MameMetadata> metadata)
        {
            foreach (KeyValuePair<string, MameMetadata> pair in metadata)
            {
                MameMetadata entry = pair.Value;
                if (!string.IsNullOrEmpty(entry.DriverOverallStatus) ||
                    !string.IsNullOrEmpty(entry.ControlStatus) ||
                    !string.IsNullOrEmpty(entry.SoundStatus) ||
                    !string.IsNullOrEmpty(entry.ColorStatus) ||
                    !string.IsNullOrEmpty(entry.GraphicStatus))
                {
                    return true;
                }
            }
            return false;
        }

        private static bool IsGameOpenTag(string line)
        {
            return line.StartsWith("<machine ") ||
                   line.StartsWith("<machine>") ||
                   line.StartsWith("<game ") ||
                   line.StartsWith("<game>");
        }

        private static string ExtractSimpleElementText(string line)
        {
            int start = line.IndexOf('>');
            if (start < 0)
            {
                return string.Empty;
            }

            start++;
            int end = line.IndexOf('<', start);
            if (end < 0)
            {
                return string.Empty;
            }

            return line.Substring(start, end - start).Trim();
        }

        private static string WorstFeatureStatus(string status, string overall)
        {
            if (IsNonWorkingStatus(status))
            {
                return status;
            }

            if (IsNonWorkingStatus(overall))
            {
                return overall;
            }

            if (IsImperfectStatus(status))
            {
                return status;
            }

            return overall;
        }

        private static string CoalesceStatus(string existing, string incoming)
        {
            if (string.IsNullOrEmpty(incoming))
            {
                return existing;
            }

            if (string.IsNullOrEmpty(existing))
            {
                return incoming;
            }

            if (IsNonWorkingStatus(existing) || IsNonWorkingStatus(incoming))
            {
                return IsNonWorkingStatus(existing) ? existing : incoming;
            }

            if (IsImperfectStatus(existing) || IsImperfectStatus(incoming))
            {
                return IsImperfectStatus(existing) ? existing : incoming;
            }

            return existing;
        }

        private static bool IsNonWorkingStatus(string status)
        {
            if (string.IsNullOrEmpty(status))
            {
                return false;
            }

            string normalized = status.Trim().ToLowerInvariant();
            return normalized == "preliminary" || normalized == "unemulated";
        }

        private static bool IsImperfectStatus(string status)
        {
            if (string.IsNullOrEmpty(status))
            {
                return false;
            }

            return status.Trim().Equals("imperfect", StringComparison.OrdinalIgnoreCase);
        }

        private static string ExtractXmlAttribute(string line, string attributeName)
        {
            string token = attributeName + "=\"";
            int start = line.IndexOf(token);
            if (start < 0)
            {
                return string.Empty;
            }

            start += token.Length;
            int end = line.IndexOf('"', start);
            if (end < 0)
            {
                return string.Empty;
            }

            return line.Substring(start, end - start);
        }

        private static bool IsXmlFlagSet(string line, string attributeName)
        {
            string value = ExtractXmlAttribute(line, attributeName);
            return value.Equals("yes", StringComparison.OrdinalIgnoreCase);
        }

        private static string RunMameCommand(string mameExePath, string arguments)
        {
            ProcessStartInfo startInfo = new ProcessStartInfo();
            startInfo.FileName = mameExePath;
            startInfo.Arguments = arguments;
            startInfo.WorkingDirectory = Path.GetDirectoryName(mameExePath);
            startInfo.UseShellExecute = false;
            startInfo.RedirectStandardOutput = true;
            startInfo.RedirectStandardError = true;
            startInfo.CreateNoWindow = true;

            StringBuilder output = new StringBuilder();
            using (Process process = Process.Start(startInfo))
            {
                if (process == null)
                {
                    return string.Empty;
                }

                output.Append(process.StandardOutput.ReadToEnd());
                process.WaitForExit(120000);
            }

            return output.ToString();
        }

        private static HashSet<string> LoadAvailableRoms(string romPath)
        {
            HashSet<string> roms = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (string.IsNullOrEmpty(romPath) || !Directory.Exists(romPath))
            {
                return roms;
            }

            string[] files = Directory.GetFiles(romPath, "*.zip", SearchOption.TopDirectoryOnly);
            foreach (string file in files)
            {
                roms.Add(Path.GetFileNameWithoutExtension(file));
            }

            return roms;
        }

        private sealed class MameMetadata
        {
            public string CloneOf;
            public string RomOf;
            public bool IsBios;
            public bool IsDevice;
            public string DriverOverallStatus;
            public string ControlStatus;
            public string SoundStatus;
            public string ColorStatus;
            public string GraphicStatus;
        }
    }
}
