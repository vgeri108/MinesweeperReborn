using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using MinesweeperCore;
using System;

namespace MinesweeperReborn;

internal sealed class MobileTouchInput
{
    private static bool boardStarted;

    private readonly Game game;
    private readonly Action drawBoard;
    private readonly Action gameOver;
    private readonly int row;
    private readonly int column;
    private readonly DispatcherTimer holdTimer = new() { Interval = TimeSpan.FromMilliseconds(500) };
    private bool holding;
    private bool longPress;
    private DateTime lastTap;

    private MobileTouchInput(Game game, Action drawBoard, Action gameOver, int row, int column)
    {
        this.game = game;
        this.drawBoard = drawBoard;
        this.gameOver = gameOver;
        this.row = row;
        this.column = column;
        holdTimer.Tick += OnHoldTimer;
    }

    public static void Attach(UniformGrid board, Game game, Action drawBoard, Action gameOver)
    {
        boardStarted = false;

        foreach (Control control in board.Children)
        {
            if (control is not Button { Tag: Point point } button)
                continue;

            var input = new MobileTouchInput(
                game,
                drawBoard,
                gameOver,
                (int)point.X,
                (int)point.Y);
            button.AddHandler(
                InputElement.PointerPressedEvent,
                input.PointerPressed,
                RoutingStrategies.Tunnel,
                handledEventsToo: true);
            button.AddHandler(
                InputElement.PointerReleasedEvent,
                input.PointerReleased,
                RoutingStrategies.Tunnel,
                handledEventsToo: true);
        }
    }

    private void PointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (e.Pointer.Type != PointerType.Touch)
            return;

        e.Handled = true;
        if (game.IsGameOver || sender is not Control control)
            return;

        holding = true;
        longPress = false;
        holdTimer.Start();
        e.Pointer.Capture(control);
    }

    private void PointerReleased(object? sender, PointerReleasedEventArgs e)
    {
        if (e.Pointer.Type != PointerType.Touch)
            return;

        e.Handled = true;
        e.Pointer.Capture(null);
        holding = false;
        holdTimer.Stop();
        if (game.IsGameOver || longPress)
            return;

        DateTime now = DateTime.UtcNow;
        bool isDoubleTap = now - lastTap <= TimeSpan.FromMilliseconds(500);
        lastTap = isDoubleTap ? DateTime.MinValue : now;
        if (isDoubleTap)
            game.EasyMine(row, column);
        else
        {
            if (!boardStarted)
            {
                Sounds.PlayClick();
                boardStarted = true;
            }
            else
                Sounds.PlayEveryClick();

            game.Dig(row, column);
        }

        DrawAndCheckGameOver();
    }

    private void OnHoldTimer(object? sender, EventArgs e)
    {
        holdTimer.Stop();
        if (!holding || game.IsGameOver)
            return;

        longPress = true;
        Sounds.PlayFlag();
        game.Cycle(row, column);
        if (!AppSettings.EnableQuestionMarks && game.Status[row, column] == CellStatus.Questioned)
            game.Cycle(row, column);
        DrawAndCheckGameOver();
    }

    private void DrawAndCheckGameOver()
    {
        drawBoard();
        if (!game.IsGameOver)
            return;

        game.SaveStatistics(AppSettings.StatisticsPath);
        Statistics.Save(AppSettings.StatisticsPath);
        gameOver();
    }
}
