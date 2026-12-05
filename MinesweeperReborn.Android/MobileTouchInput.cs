using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Threading;
using MinesweeperCore;
using System;
using System.Collections.Generic;

namespace MinesweeperReborn;

internal sealed class MobileTouchInput : IDisposable
{
    private const double MinZoom = 0.5;
    private const double MaxZoom = 4;
    private const double PanThreshold = 8;
    private static bool boardStarted;

    private readonly Game game;
    private readonly Action drawBoard;
    private readonly Action gameOver;
    private readonly ScrollViewer scrollViewer;
    private readonly LayoutTransformControl boardTransform;
    private readonly Viewbox boardBaseViewbox;
    private readonly DispatcherTimer holdTimer = new() { Interval = TimeSpan.FromMilliseconds(AppSettings.LongPressDuration) };
    private readonly Dictionary<IPointer, TouchState> touches = new();
    private IPointer? heldPointer;
    private double zoom = 1;
    private double pinchStartDistance;
    private double pinchStartZoom;
    private Point pinchStartCenter;
    private Vector pinchStartOffset;
    private DateTime lastTap;
    private int lastTapRow;
    private int lastTapColumn;

    private MobileTouchInput(
        UniformGrid board,
        ScrollViewer scrollViewer,
        LayoutTransformControl boardTransform,
        Viewbox boardBaseViewbox,
        Game game,
        Action drawBoard,
        Action gameOver)
    {
        this.scrollViewer = scrollViewer;
        this.boardTransform = boardTransform;
        this.boardBaseViewbox = boardBaseViewbox;
        boardTransform.LayoutTransform = new ScaleTransform(1, 1);
        boardBaseViewbox.Width = 0;
        boardBaseViewbox.Height = 0;
        scrollViewer.Offset = Vector.Zero;
        this.game = game;
        this.drawBoard = drawBoard;
        this.gameOver = gameOver;
        holdTimer.Tick += OnHoldTimer;

        foreach (Control control in board.Children)
        {
            if (control is not Button { Tag: Point point } button)
                continue;

            int row = (int)point.X;
            int column = (int)point.Y;
            button.AddHandler(
                InputElement.PointerPressedEvent,
                (_, e) => PointerPressed(row, column, e),
                RoutingStrategies.Tunnel,
                handledEventsToo: true);
        }

        scrollViewer.AddHandler(
            InputElement.PointerMovedEvent,
            PointerMoved,
            RoutingStrategies.Tunnel,
            handledEventsToo: true);
        scrollViewer.AddHandler(
            InputElement.PointerReleasedEvent,
            PointerReleased,
            RoutingStrategies.Tunnel,
            handledEventsToo: true);
        scrollViewer.SizeChanged += ScrollViewerSizeChanged;
        Dispatcher.UIThread.Post(UpdateBaseViewboxSize);
    }

    public static MobileTouchInput Attach(
        UniformGrid board,
        ScrollViewer scrollViewer,
        LayoutTransformControl boardTransform,
        Viewbox boardBaseViewbox,
        Game game,
        Action drawBoard,
        Action gameOver)
    {
        boardStarted = false;
        return new MobileTouchInput(
            board,
            scrollViewer,
            boardTransform,
            boardBaseViewbox,
            game,
            drawBoard,
            gameOver);
    }

    public void Dispose()
    {
        holdTimer.Stop();
        scrollViewer.RemoveHandler(InputElement.PointerMovedEvent, PointerMoved);
        scrollViewer.RemoveHandler(InputElement.PointerReleasedEvent, PointerReleased);
        scrollViewer.SizeChanged -= ScrollViewerSizeChanged;
    }

    private void PointerPressed(int row, int column, PointerPressedEventArgs e)
    {
        if (e.Pointer.Type != PointerType.Touch)
            return;

        e.Handled = true;
        if (game.IsGameOver)
            return;

        Point position = e.GetPosition(scrollViewer);
        TouchState state = new(row, column, position);
        touches[e.Pointer] = state;
        e.Pointer.Capture(scrollViewer);

        if (touches.Count == 1)
        {
            heldPointer = e.Pointer;
            holdTimer.Interval = TimeSpan.FromMilliseconds(AppSettings.LongPressDuration);
            holdTimer.Start();
        }
        else
        {
            holdTimer.Stop();
            heldPointer = null;
            lastTap = DateTime.MinValue;
            foreach (TouchState touch in touches.Values)
                touch.Moved = true;
            BeginPinch();
        }
    }

    private void PointerMoved(object? sender, PointerEventArgs e)
    {
        if (e.Pointer.Type != PointerType.Touch || !touches.TryGetValue(e.Pointer, out TouchState? state))
            return;

        Point position = e.GetPosition(scrollViewer);
        if (touches.Count >= 2)
        {
            state.Position = position;
            foreach (TouchState touch in touches.Values)
                touch.Moved = true;
            holdTimer.Stop();
            heldPointer = null;
            UpdatePinch();
            e.Handled = true;
            return;
        }

        Vector delta = new(position.X - state.Position.X, position.Y - state.Position.Y);
        state.Position = position;
        if (!state.Moved && Distance(position, state.StartPosition) >= PanThreshold)
        {
            state.Moved = true;
            holdTimer.Stop();
            heldPointer = null;
            lastTap = DateTime.MinValue;
        }

        if (state.Moved)
            scrollViewer.Offset = new Vector(scrollViewer.Offset.X - delta.X, scrollViewer.Offset.Y - delta.Y);

        e.Handled = true;
    }

    private void PointerReleased(object? sender, PointerReleasedEventArgs e)
    {
        if (e.Pointer.Type != PointerType.Touch || !touches.Remove(e.Pointer, out TouchState? state))
            return;

        e.Handled = true;
        e.Pointer.Capture(null);
        if (heldPointer == e.Pointer)
        {
            holdTimer.Stop();
            heldPointer = null;
        }

        if (touches.Count < 2)
            pinchStartDistance = 0;

        if (game.IsGameOver || state.Moved || state.LongPress)
            return;

        DateTime now = DateTime.UtcNow;
        bool isDoubleTap = now - lastTap <= TimeSpan.FromMilliseconds(500)
            && state.Row == lastTapRow
            && state.Column == lastTapColumn;
        lastTap = isDoubleTap ? DateTime.MinValue : now;
        lastTapRow = state.Row;
        lastTapColumn = state.Column;
        if (isDoubleTap)
            game.EasyMine(state.Row, state.Column);
        else
        {
            if (!boardStarted)
            {
                Sounds.PlayClick();
                boardStarted = true;
            }
            else
                Sounds.PlayEveryClick();

            if (game.Status[state.Row, state.Column] is CellStatus.Covered or CellStatus.Questioned)
                VibrationHelper.Vibrate(AppSettings.MineVibration);
            game.Dig(state.Row, state.Column);
        }

        DrawAndCheckGameOver();
    }

    private void BeginPinch()
    {
        using IEnumerator<TouchState> iterator = touches.Values.GetEnumerator();
        iterator.MoveNext();
        Point first = iterator.Current.Position;
        iterator.MoveNext();
        Point second = iterator.Current.Position;

        pinchStartDistance = Distance(first, second);
        pinchStartZoom = zoom;
        pinchStartCenter = new Point((first.X + second.X) / 2, (first.Y + second.Y) / 2);
        pinchStartOffset = scrollViewer.Offset;
    }

    private void UpdatePinch()
    {
        if (pinchStartDistance <= 0 || touches.Count < 2)
            return;

        using IEnumerator<TouchState> iterator = touches.Values.GetEnumerator();
        iterator.MoveNext();
        Point first = iterator.Current.Position;
        iterator.MoveNext();
        Point second = iterator.Current.Position;

        double newZoom = Math.Clamp(pinchStartZoom * Distance(first, second) / pinchStartDistance, MinZoom, MaxZoom);
        Point center = new((first.X + second.X) / 2, (first.Y + second.Y) / 2);
        double contentX = (pinchStartOffset.X + pinchStartCenter.X) / pinchStartZoom;
        double contentY = (pinchStartOffset.Y + pinchStartCenter.Y) / pinchStartZoom;
        Vector newOffset = new(contentX * newZoom - center.X, contentY * newZoom - center.Y);

        zoom = newZoom;
        ApplyScale();
        Dispatcher.UIThread.Post(() =>
        {
            double maxX = Math.Max(0, scrollViewer.Extent.Width - scrollViewer.Viewport.Width);
            double maxY = Math.Max(0, scrollViewer.Extent.Height - scrollViewer.Viewport.Height);
            scrollViewer.Offset = new Vector(
                Math.Clamp(newOffset.X, 0, maxX),
                Math.Clamp(newOffset.Y, 0, maxY));
        });
    }

    private void ScrollViewerSizeChanged(object? sender, SizeChangedEventArgs e) => UpdateBaseViewboxSize();

    private void UpdateBaseViewboxSize()
    {
        double width = scrollViewer.Bounds.Width;
        double height = scrollViewer.Bounds.Height;
        if (width <= 0 || height <= 0)
            return;

        boardBaseViewbox.Width = width;
        boardBaseViewbox.Height = height;
    }

    private void ApplyScale()
    {
        boardTransform.LayoutTransform = new ScaleTransform(zoom, zoom);
    }

    private void OnHoldTimer(object? sender, EventArgs e)
    {
        holdTimer.Stop();
        if (heldPointer is null
            || !touches.TryGetValue(heldPointer, out TouchState? state)
            || state.Moved
            || game.IsGameOver)
        {
            return;
        }

        state.LongPress = true;
        Sounds.PlayFlag();
        if (game.Status[state.Row, state.Column] != CellStatus.Uncovered)
            VibrationHelper.Vibrate(AppSettings.ActionVibration);
        game.Cycle(state.Row, state.Column);
        if (!AppSettings.EnableQuestionMarks && game.Status[state.Row, state.Column] == CellStatus.Questioned)
            game.Cycle(state.Row, state.Column);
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

    private static double Distance(Point first, Point second)
    {
        double x = second.X - first.X;
        double y = second.Y - first.Y;
        return Math.Sqrt(x * x + y * y);
    }

    private sealed class TouchState(int row, int column, Point position)
    {
        public int Row { get; } = row;
        public int Column { get; } = column;
        public Point StartPosition { get; } = position;
        public Point Position { get; set; } = position;
        public bool Moved { get; set; }
        public bool LongPress { get; set; }
    }
}
