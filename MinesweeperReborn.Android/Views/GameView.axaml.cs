using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Threading;
using MinesweeperCore;
using MinesweeperReborn.Android;
using MinesweeperReborn.Localization;
using MinesweeperReborn.Views;
using System;
using System.Diagnostics;
using System.IO;
using System.Text.Json.Nodes;
using System.Threading.Tasks;

namespace MinesweeperReborn;

public partial class GameView : MobileView
{
    private Game game = new(GameDetails.Height, GameDetails.Width, GameDetails.MineCount, GameDetails.Seed);
    public Action StartNewGameEvent => StartNewGame;
    public Action LoadGameEvent => LoadGame;
    private bool closePromptOpen;
    private bool allowClose;
    private bool initialized;
    private bool timerPaused;
    private double pausedTimerSeconds;
    private readonly DispatcherTimer uiTimer = new() { Interval = TimeSpan.FromMilliseconds(100) };
    private Draw? boardDraw;
    private MobileTouchInput? mobileTouchInput;

    public override string DisplayTitle => Strings.AppTitle;

    public GameView()
    {
        InitializeComponent();
        ApplyThemeImages();
        uiTimer.Tick += (_, _) =>
        {
            if (!timerPaused)
                Timer.Text = ((int)Math.Max(0, game.ElapsedSeconds - pausedTimerSeconds)).ToString();
        };
        uiTimer.Start();
        AttachedToVisualTree += OnAttachedToVisualTree;
        DrawGameBoard();
        MobileNavigation.BackRequested = HandleBackRequested;
        MobileNavigation.ExitRequested = FinishClosing;
    }

    public override void Close(object? result = null) => RequestClose();

    private void ApplyThemeImages()
    {
        RootGrid.Background = new ImageBrush(AssetPaths.LoadBitmap(ThemeManager.Gui.Background))
        {
            Stretch = Stretch.UniformToFill
        };
        ClockImage.Source = AssetPaths.LoadBitmap(ThemeManager.Gui.Clock);
        FlowerImage.Source = AssetPaths.LoadBitmap(ThemeManager.Gui.Flower);
        TimerBox.Background = new SolidColorBrush(ThemeManager.TextBoxBackgroundColor);
        MineCounterBox.Background = new SolidColorBrush(ThemeManager.TextBoxBackgroundColor);
        Timer.Foreground = new SolidColorBrush(ThemeManager.TextBoxTextColor);
        MineCounter.Foreground = new SolidColorBrush(ThemeManager.TextBoxTextColor);
    }

    private async void OnAttachedToVisualTree(object? sender, VisualTreeAttachmentEventArgs e)
    {
        if (initialized)
            return;

        initialized = true;
        Game.LoadStatistics(AppSettings.StatisticsPath);
        Directory.CreateDirectory(AppSettings.SaveFolder);
        if (!File.Exists(Path.Combine(AppContext.BaseDirectory, "AppSettings.json")))
        {
            FirstStartDifficulty firstStartDifficulty = new();
            await ShowDialogWithPausedTimer(firstStartDifficulty);
            JsonManager.Save();
        }

        StartNewGame();
        if (MobileSaveGameHelper.IsThereAnySavedGame())
            await AskGameLoad();
    }

    public async void NewGame_Click(object? sender, RoutedEventArgs e)
    {
        if (game.IsGameOver || game.IsAllCellsAreHidden)
        {
            StartNewGame();
            return;
        }

        NewGame_MenuDialog newGameMenuDialog = new();
        await ShowDialogWithPausedTimer(newGameMenuDialog);

        if (newGameMenuDialog.Selected == "StartNew")
            StartNewGame();
    }

    private void StartNewGame()
    {
        Sounds.PlayStart();
        game = new Game(GameDetails.Height, GameDetails.Width, GameDetails.MineCount, GameDetails.Seed);
        pausedTimerSeconds = 0;
        DrawGameBoard();
    }

    public void LoadGame() => LoadGame(AppSettings.SaveFileOnExit);

    private void LoadGame(string path)
    {
        game = Game.Load(path);
        pausedTimerSeconds = 0;
        DrawGameBoard();
    }

    private async void OnGameOver()
    {
        MobileView view = game.Result == Game.GameStatus.Win
            ? new GameWin(game, StartNewGameEvent, CloseApplication)
            : new GameLose(game, StartNewGameEvent, ReplayGame, CloseApplication);
        await ShowDialogWithPausedTimer(view);
    }

    private void ReplayGame()
    {
        string replayPath = Path.Combine(Path.GetTempPath(), $"MinesweeperReplay-{Guid.NewGuid():N}.mine");
        try
        {
            game.Save(replayPath);
            JsonObject replayData = JsonNode.Parse(File.ReadAllText(replayPath))!.AsObject();
            replayData["TimerSeconds"] = 0;

            foreach (JsonArray row in replayData["Status"]!.AsArray())
            {
                for (int column = 0; column < row.Count; column++)
                    row[column] = 0;
            }

            File.WriteAllText(replayPath, replayData.ToJsonString());
            game = Game.Load(replayPath);
        }
        finally
        {
            if (File.Exists(replayPath))
                File.Delete(replayPath);
        }

        pausedTimerSeconds = 0;
        DrawGameBoard();
    }

    public async void Stats_Click(object? sender, RoutedEventArgs e) =>
        await ShowDialogWithPausedTimer(new Stats(game));

    public async void Settings_Click(object? sender, RoutedEventArgs e)
    {
        Settings settings = new(game, StartNewGameEvent);
        await ShowDialogWithPausedTimer(settings);
    }

    private async void ApplicationSettings_Click(object? sender, RoutedEventArgs e)
    {
        AppSettingsMenu appSettingsMenu = new();
        await ShowDialogWithPausedTimer(appSettingsMenu);
        if (appSettingsMenu.RestartRequested)
            FinishClosing();
    }

    public async void AppearanceMenu_Click(object? sender, RoutedEventArgs e)
    {
        await ShowDialogWithPausedTimer(new ThemeSelect());
        ApplyThemeImages();
        DrawGameBoard();
    }

    private void DrawGameBoard()
    {
        boardDraw = new Draw(game, GameBoard, MineCounter, OnGameOver, useMobileTouchInput: true);
        mobileTouchInput?.Dispose();
        mobileTouchInput = MobileTouchInput.Attach(
            GameBoard,
            BoardScrollViewer,
            BoardTransform,
            BoardBaseViewbox,
            game,
            boardDraw.DrawBoard,
            OnGameOver);
    }

    public void Exit_Click(object? sender, RoutedEventArgs e) => RequestClose();

    public async void CheckForUpdates_Click(object? sender, RoutedEventArgs e) =>
        await MobileNavigation.LaunchUriAsync(new Uri("https://github.com/vgeri108/MinesweeperReborn/releases"));

    public async void Help_Click(object? sender, RoutedEventArgs e) =>
        await ShowDialogWithPausedTimer(new Help());

    private async Task ShowDialogWithPausedTimer(MobileView view)
    {
        Game currentGame = game;
        Stopwatch pauseDuration = Stopwatch.StartNew();
        timerPaused = true;
        try
        {
            await MobileNavigation.ShowDialogAsync(view);
        }
        finally
        {
            pauseDuration.Stop();
            if (ReferenceEquals(currentGame, game) && !currentGame.IsGameOver)
                pausedTimerSeconds += pauseDuration.Elapsed.TotalSeconds;
            timerPaused = false;
        }
    }

    private void CloseApplication() => RequestClose();

    public async void About_Click(object? sender, RoutedEventArgs e) =>
        await ShowDialogWithPausedTimer(new About());

    public async void MoreGames_Click(object? sender, RoutedEventArgs e) =>
        await MobileNavigation.LaunchUriAsync(new Uri("https://github.com/vgeri108"));

    private bool HandleBackRequested()
    {
        RequestClose();
        return true;
    }

    private async void RequestClose()
    {
        if (allowClose)
            return;

        if (closePromptOpen)
            return;

        if (game.IsAllCellsAreHidden || game.IsGameOver)
        {
            FinishClosing();
            return;
        }

        closePromptOpen = true;
        SaveGame_CloseDialog saveDialog = new(game);
        try
        {
            await ShowDialogWithPausedTimer(saveDialog);
            if (!saveDialog.IsCanceled)
                FinishClosing();
        }
        finally
        {
            closePromptOpen = false;
        }
    }

    private void FinishClosing()
    {
        if (allowClose)
            return;

        allowClose = true;
        uiTimer.Stop();
        JsonManager.Save();
        MainActivity.ExitApplication();
    }

    private async Task AskGameLoad()
    {
        if (!AppSettings.AlwaysContinueSavedGame)
        {
            LoadGame_OpenDialog loadDialog = new(game, LoadGameEvent);
            await ShowDialogWithPausedTimer(loadDialog);
        }
        else
        {
            LoadGame();
        }
    }
}
