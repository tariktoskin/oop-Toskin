using System;
using System.ComponentModel;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using SeaBattle.Model;
using SeaBattle.Network;

namespace SeaBattle;

public partial class MainWindow : Window
{
    private readonly Game game = new();
    private Connection? connection;
    private readonly CancellationTokenSource cancellation = new();
    private readonly Button[,] myButtons = new Button[Board.Size, Board.Size];
    private readonly Button[,] enemyButtons = new Button[Board.Size, Board.Size];
    private bool closing;
    private bool sendingReply;

    public MainWindow()
    {
        InitializeComponent();
        CreateBoard(myGrid, myButtons, false);
        CreateBoard(enemyGrid, enemyButtons, true);
        UpdateBoards();
        UpdateStatus();
    }

    private async void HostButton_Click(object sender, RoutedEventArgs e)
    {
        await ConnectAsync(true);
    }

    private async void JoinButton_Click(object sender, RoutedEventArgs e)
    {
        await ConnectAsync(false);
    }

    private static void AddLabel(Grid grid, string text, int column, int row)
    {
        var label = new TextBlock
        {
            Text = text,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };
        Grid.SetColumn(label, column);
        Grid.SetRow(label, row);
        grid.Children.Add(label);
    }

    private void CreateBoard(Grid grid, Button[,] buttons, bool enemy)
    {
        for (int i = 0; i <= Board.Size; i++)
        {
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(32) });
            grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(32) });
        }
        const string letters = "АБВГДЕЖЗИК";
        for (int i = 0; i < Board.Size; i++)
        {
            AddLabel(grid, letters[i].ToString(), i + 1, 0);
            AddLabel(grid, (i + 1).ToString(), 0, i + 1);
        }
        for (int y = 0; y < Board.Size; y++)
            for (int x = 0; x < Board.Size; x++)
            {
                int px = x, py = y;
                var button = new Button
                {
                    Margin = new Thickness(1),
                    BorderBrush = Brushes.LightSlateGray,
                    BorderThickness = new Thickness(1),
                    FontSize = 17,
                    FontWeight = FontWeights.Bold,
                    Focusable = false,
                    IsHitTestVisible = enemy
                };
                if (enemy) button.Click += async (_, _) => await ShootAsync(px, py);
                buttons[x, y] = button;
                Grid.SetColumn(button, x + 1);
                Grid.SetRow(button, y + 1);
                grid.Children.Add(button);
            }
    }

    private async Task ConnectAsync(bool host)
    {
        hostButton.IsEnabled = joinButton.IsEnabled = address.IsEnabled = false;
        status.Text = host ? "Ожидаем соперника..." : "Подключение...";
        result.Text = "";
        try
        {
            connection = host ? await Connection.HostAsync(cancellation.Token)
                : await Connection.JoinAsync(address.Text.Trim(), cancellation.Token);
            if (closing) { connection.Dispose(); return; }
            game.Start(host);
            UpdateStatus();
            await ReceiveLoopAsync();
        }
        catch (Exception ex)
        {
            if (!closing) ShowConnectionError(ex);
        }
    }

    private async Task ShootAsync(int x, int y)
    {
        try
        {
            if (sendingReply) throw new RuleException("Дождитесь отправки ответа");
            game.Shoot(x, y);
            UpdateStatus();
            await connection!.SendShotAsync(x, y);
        }
        catch (RuleException ex)
        {
            MessageBox.Show(this, ex.Message, "Правила игры");
        }
        catch (Exception ex)
        {
            if (!closing) ShowConnectionError(ex);
        }
    }

    private async Task ReceiveLoopAsync()
    {
        while (!closing && game.State != GameState.Over)
        {
            string[] parts = await connection!.ReceiveAsync(cancellation.Token);
            if (parts.Length == 0) throw new RuleException("Пустое сообщение");
            if (parts[0] == "SHOT")
            {
                var p = Connection.ReadShot(parts);
                ShotInfo info = game.ReceiveShot(p.X, p.Y);
                sendingReply = true;
                try { await connection.SendResultAsync(info); }
                finally { sendingReply = false; }
                result.Text = "Выстрел соперника: " + Describe(info.Result);
            }
            else if (parts[0] == "RESULT")
            {
                ShotInfo info = Connection.ReadResult(parts);
                game.ApplyResult(info);
                result.Text = "Ваш выстрел: " + Describe(info.Result);
            }
            else throw new RuleException("Неизвестная команда");
            UpdateBoards();
            UpdateStatus();
        }
        if (!closing) connection?.Dispose();
    }

    private void ShowConnectionError(Exception ex)
    {
        connection?.Dispose();
        if (game.State == GameState.Placing)
        {
            hostButton.IsEnabled = joinButton.IsEnabled = address.IsEnabled = true;
            status.Text = "Не удалось подключиться";
        }
        else
        {
            game.Stop();
            status.Text = "Соединение прервано";
        }
        result.Text = ex.Message;
    }

    private static string Describe(ShotResult shot) => shot switch
    {
        ShotResult.Miss => "мимо", ShotResult.Hit => "ранил", ShotResult.Sunk => "убил", _ => "?"
    };

    private void UpdateStatus()
    {
        status.Text = game.State switch
        {
            GameState.Placing => "Флот расставлен. Создайте игру или подключитесь.",
            GameState.MyTurn => game.WaitingForResult ? "Ожидаем результат выстрела..." : "Ваш ход",
            GameState.EnemyTurn => "Ход соперника",
            GameState.Over => game.Won == true ? "Победа!" : game.Won == false ? "Поражение" : "Игра остановлена",
            _ => ""
        };
    }

    private void UpdateBoards()
    {
        for (int y = 0; y < Board.Size; y++)
            for (int x = 0; x < Board.Size; x++)
            {
                PaintCell(myButtons[x, y], game.MyBoard.GetCell(x, y));
                PaintCell(enemyButtons[x, y], game.EnemyBoard.GetCell(x, y));
            }
    }

    private static void PaintCell(Button button, Cell cell)
    {
        button.Background = cell switch
        {
            Cell.Ship => Brushes.LightSkyBlue,
            Cell.Hit => Brushes.MistyRose,
            Cell.Miss => Brushes.Gainsboro,
            _ => Brushes.WhiteSmoke
        };
        button.Foreground = cell == Cell.Hit ? Brushes.Firebrick : Brushes.DimGray;
        button.Content = cell == Cell.Hit ? "×" : cell == Cell.Miss ? "•" : "";
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        base.OnClosing(e);
        if (e.Cancel) return;
        closing = true;
        cancellation.Cancel();
        connection?.Dispose();
    }
}
