using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Windows.Forms;
using ArcadeCabinetUI.Models;
using ArcadeCabinetUI.Settings;

namespace ArcadeCabinetUI.Services
{
    public sealed class AppController : IDisposable
    {
        private readonly GameListService gameListService;
        private readonly GameCacheService gameCacheService;

        private IList<GameInfo> favoritesList;
        private IList<GameInfo> recommendedList;
        private IList<GameInfo> allGamesList;
        private IList<GameInfo> parentSetsList;
        private bool favoritesListLoaded;
        private bool recommendedListLoaded;
        private bool allGamesListLoaded;
        private bool parentSetsListLoaded;
        private bool favoritesListDirty;
        private Process activeGameProcess;
        private bool artworkHiddenForActiveGame;

        public AppController()
        {
            Settings = AppSettings.Load();
            gameListService = new GameListService();
            gameCacheService = new GameCacheService();
            ArtworkService = new ArtworkService();
            MameLauncher = new MameLauncher();
            DisplayResolutionService = new DisplayResolutionService();
            MonitorManager = new ArtworkMonitorManager(ArtworkService);
            GamesByName = new Dictionary<string, GameInfo>(StringComparer.OrdinalIgnoreCase);

            DisplayResolutionService.ApplyConfiguredResolutions(Settings);
            MonitorManager.ApplySettings(Settings);
        }

        public AppSettings Settings { get; private set; }

        public ArtworkService ArtworkService { get; private set; }

        public MameLauncher MameLauncher { get; private set; }

        public DisplayResolutionService DisplayResolutionService { get; private set; }

        public ArtworkMonitorManager MonitorManager { get; private set; }

        public Dictionary<string, GameInfo> GamesByName { get; private set; }

        public event EventHandler GameRunningChanged;

        public bool IsGameRunning
        {
            get { return activeGameProcess != null && !activeGameProcess.HasExited; }
        }

        public bool IsGameCacheAvailable
        {
            get { return gameCacheService.CacheExists(); }
        }

        public bool IsGameCacheValid
        {
            get { return gameCacheService.IsCacheValid(Settings); }
        }

        public void ReloadSettings()
        {
            Settings = AppSettings.Load();
            MonitorManager.ApplySettings(Settings);
            ArtworkService.RefreshIndex(Settings.ArtworkRootPath);

            if (!IsGameCacheValid)
            {
                InvalidateAllBrowseLists();
            }
        }

        public void RebuildGameCache(IWin32Window owner)
        {
            ArtworkService.RefreshIndex(Settings.ArtworkRootPath);

            if (string.IsNullOrEmpty(Settings.MameExePath))
            {
                ClearBrowseLists();
                return;
            }

            IList<GameInfo> masterGames = gameListService.LoadGames(
                Settings.MameExePath,
                Settings.RomPath,
                Settings.ShowOnlyAvailableRoms);

            IList<GameInfo> allGames = CopyGames(masterGames);
            IList<GameInfo> recommended = BuildRecommendedList(masterGames);
            IList<GameInfo> parentSets = BuildParentSetsList(masterGames);
            IList<GameInfo> favorites = BuildFavoritesList(masterGames);

            gameCacheService.SaveCacheInfo(Settings);
            gameCacheService.SaveList(BrowseListMode.AllGames, allGames);
            gameCacheService.SaveList(BrowseListMode.Recommended, recommended);
            gameCacheService.SaveList(BrowseListMode.ParentSets, parentSets);
            gameCacheService.SaveList(BrowseListMode.Favorites, favorites);

            favoritesList = favorites;
            recommendedList = recommended;
            allGamesList = allGames;
            parentSetsList = parentSets;
            favoritesListLoaded = true;
            recommendedListLoaded = true;
            allGamesListLoaded = true;
            parentSetsListLoaded = true;
            favoritesListDirty = false;

            RebuildGameIndex(allGames);
        }

        public GameInfo FindGame(string gameName)
        {
            if (string.IsNullOrEmpty(gameName))
            {
                return null;
            }

            GameInfo game;
            if (GamesByName.TryGetValue(gameName, out game))
            {
                return game;
            }

            EnsureBrowseListLoaded(BrowseListMode.AllGames);
            if (GamesByName.TryGetValue(gameName, out game))
            {
                return game;
            }

            return null;
        }

        public IList<GameInfo> GetAttractGames()
        {
            if (Settings.AttractUseFavoritesOnly)
            {
                IList<GameInfo> favorites = GetBrowseList(BrowseListMode.Favorites);
                if (favorites.Count > 0)
                {
                    return favorites;
                }

                return GetBrowseList(BrowseListMode.AllGames);
            }

            return GetBrowseList(BrowseListMode.AllGames);
        }

        public IList<GameInfo> GetBrowseGames()
        {
            return GetBrowseList(Settings.BrowseListMode);
        }

        public IList<GameInfo> GetBrowseList(BrowseListMode mode)
        {
            EnsureBrowseListLoaded(mode);
            return GetLoadedBrowseList(mode);
        }

        public IList<GameInfo> GetFilteredGames(string filter)
        {
            IList<GameInfo> source = GetBrowseList(Settings.BrowseListMode);
            if (string.IsNullOrEmpty(filter))
            {
                return source;
            }

            List<GameInfo> games = new List<GameInfo>();
            for (int i = 0; i < source.Count; i++)
            {
                GameInfo game = source[i];
                if (MatchesFilter(game, filter))
                {
                    games.Add(game);
                }
            }

            return games;
        }

        public void InvalidateFavoritesBrowseList()
        {
            favoritesListDirty = true;
            favoritesListLoaded = false;
            favoritesList = null;
        }

        public void InvalidateAllBrowseLists()
        {
            favoritesList = null;
            recommendedList = null;
            allGamesList = null;
            parentSetsList = null;
            favoritesListLoaded = false;
            recommendedListLoaded = false;
            allGamesListLoaded = false;
            parentSetsListLoaded = false;
            favoritesListDirty = false;
            GamesByName.Clear();
        }

        public void NotifyFavoritesChanged()
        {
            InvalidateFavoritesBrowseList();

            if (!allGamesListLoaded)
            {
                return;
            }

            IList<GameInfo> favorites = BuildFavoritesList(allGamesList);
            gameCacheService.SaveList(BrowseListMode.Favorites, favorites);
            AssignLoadedBrowseList(BrowseListMode.Favorites, favorites);
        }

        public void LaunchGame(string gameName)
        {
            if (IsGameRunning)
            {
                throw new InvalidOperationException("A game is already running.");
            }

            if (Settings.HideArtworkWhenGameLaunches)
            {
                MonitorManager.SetArtworkVisible(false);
                artworkHiddenForActiveGame = true;
            }

            Process process = MameLauncher.LaunchGame(Settings.MameExePath, gameName);
            AttachActiveGameProcess(process);
        }

        public void Dispose()
        {
            DetachActiveGameProcess();
            DisplayResolutionService.RestoreAll();
            MonitorManager.Dispose();
        }

        private void AttachActiveGameProcess(Process process)
        {
            DetachActiveGameProcess();
            activeGameProcess = process;
            activeGameProcess.EnableRaisingEvents = true;
            activeGameProcess.Exited += ActiveGameProcess_Exited;
            OnGameRunningChanged();
        }

        private void DetachActiveGameProcess()
        {
            if (activeGameProcess == null)
            {
                return;
            }

            activeGameProcess.Exited -= ActiveGameProcess_Exited;
            activeGameProcess.Dispose();
            activeGameProcess = null;
        }

        private void ActiveGameProcess_Exited(object sender, EventArgs e)
        {
            DetachActiveGameProcess();

            if (artworkHiddenForActiveGame)
            {
                MonitorManager.SetArtworkVisible(true);
                artworkHiddenForActiveGame = false;
            }

            OnGameRunningChanged();
        }

        private void OnGameRunningChanged()
        {
            EventHandler handler = GameRunningChanged;
            if (handler != null)
            {
                handler(this, EventArgs.Empty);
            }
        }

        private void EnsureBrowseListLoaded(BrowseListMode mode)
        {
            if (!IsGameCacheValid)
            {
                AssignLoadedBrowseList(mode, new List<GameInfo>());
                return;
            }

            switch (mode)
            {
                case BrowseListMode.Favorites:
                    if (!favoritesListLoaded || favoritesListDirty)
                    {
                        IList<GameInfo> favorites;
                        if (favoritesListDirty)
                        {
                            EnsureBrowseListLoaded(BrowseListMode.AllGames);
                            favorites = BuildFavoritesList(allGamesList);
                        }
                        else
                        {
                            favorites = gameCacheService.LoadList(BrowseListMode.Favorites);
                        }

                        AssignLoadedBrowseList(BrowseListMode.Favorites, favorites);
                    }
                    break;

                case BrowseListMode.Recommended:
                    if (!recommendedListLoaded)
                    {
                        IList<GameInfo> recommended = gameCacheService.LoadList(BrowseListMode.Recommended);
                        if (recommended.Count == 0)
                        {
                            EnsureBrowseListLoaded(BrowseListMode.AllGames);
                            if (allGamesList != null && allGamesList.Count > 0)
                            {
                                recommended = BuildRecommendedList(allGamesList);
                                gameCacheService.SaveList(BrowseListMode.Recommended, recommended);
                            }
                        }

                        AssignLoadedBrowseList(BrowseListMode.Recommended, recommended);
                    }
                    break;

                case BrowseListMode.ParentSets:
                    if (!parentSetsListLoaded)
                    {
                        AssignLoadedBrowseList(
                            BrowseListMode.ParentSets,
                            gameCacheService.LoadList(BrowseListMode.ParentSets));
                    }
                    break;

                case BrowseListMode.AllGames:
                    if (!allGamesListLoaded)
                    {
                        AssignLoadedBrowseList(
                            BrowseListMode.AllGames,
                            gameCacheService.LoadList(BrowseListMode.AllGames));
                    }
                    break;
            }
        }

        private void AssignLoadedBrowseList(BrowseListMode mode, IList<GameInfo> games)
        {
            switch (mode)
            {
                case BrowseListMode.Favorites:
                    favoritesList = games;
                    favoritesListLoaded = true;
                    favoritesListDirty = false;
                    break;
                case BrowseListMode.Recommended:
                    recommendedList = games;
                    recommendedListLoaded = true;
                    break;
                case BrowseListMode.ParentSets:
                    parentSetsList = games;
                    parentSetsListLoaded = true;
                    break;
                case BrowseListMode.AllGames:
                    allGamesList = games;
                    allGamesListLoaded = true;
                    RebuildGameIndex(allGamesList);
                    break;
            }

            MergeIntoGameIndex(games);
        }

        private IList<GameInfo> GetLoadedBrowseList(BrowseListMode mode)
        {
            switch (mode)
            {
                case BrowseListMode.Favorites:
                    return favoritesList ?? new List<GameInfo>();
                case BrowseListMode.Recommended:
                    return recommendedList ?? new List<GameInfo>();
                case BrowseListMode.ParentSets:
                    return parentSetsList ?? new List<GameInfo>();
                default:
                    return allGamesList ?? new List<GameInfo>();
            }
        }

        private static IList<GameInfo> BuildRecommendedList(IList<GameInfo> masterGames)
        {
            Dictionary<string, GameInfo> masterByName =
                new Dictionary<string, GameInfo>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < masterGames.Count; i++)
            {
                GameInfo game = masterGames[i];
                masterByName[game.Name] = game;
            }

            List<GameInfo> games = new List<GameInfo>();
            for (int i = 0; i < RecommendedGames.RomNames.Length; i++)
            {
                GameInfo game;
                if (masterByName.TryGetValue(RecommendedGames.RomNames[i], out game))
                {
                    games.Add(game);
                }
            }

            return games;
        }

        private static IList<GameInfo> BuildParentSetsList(IList<GameInfo> masterGames)
        {
            List<GameInfo> games = new List<GameInfo>();
            for (int i = 0; i < masterGames.Count; i++)
            {
                GameInfo game = masterGames[i];
                if (game.IsPlayableParentSet)
                {
                    games.Add(game);
                }
            }

            return games;
        }

        private IList<GameInfo> BuildFavoritesList(IList<GameInfo> masterGames)
        {
            Dictionary<string, GameInfo> masterByName =
                new Dictionary<string, GameInfo>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < masterGames.Count; i++)
            {
                GameInfo game = masterGames[i];
                masterByName[game.Name] = game;
            }

            List<GameInfo> games = new List<GameInfo>();
            for (int i = 0; i < Settings.FavoriteGameNames.Count; i++)
            {
                GameInfo game;
                if (masterByName.TryGetValue(Settings.FavoriteGameNames[i], out game))
                {
                    games.Add(game);
                }
            }

            return games;
        }

        private static IList<GameInfo> CopyGames(IList<GameInfo> source)
        {
            List<GameInfo> copy = new List<GameInfo>(source.Count);
            for (int i = 0; i < source.Count; i++)
            {
                copy.Add(source[i]);
            }

            return copy;
        }

        private static bool MatchesFilter(GameInfo game, string filter)
        {
            if (string.IsNullOrEmpty(filter))
            {
                return true;
            }

            return game.Name.IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0 ||
                   game.Description.IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private void MergeIntoGameIndex(IList<GameInfo> games)
        {
            for (int i = 0; i < games.Count; i++)
            {
                GameInfo game = games[i];
                GamesByName[game.Name] = game;
            }
        }

        private void RebuildGameIndex(IList<GameInfo> games)
        {
            GamesByName.Clear();
            MergeIntoGameIndex(games);
        }

        private void ClearBrowseLists()
        {
            InvalidateAllBrowseLists();
        }
    }
}
