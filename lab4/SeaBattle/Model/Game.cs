namespace SeaBattle.Model;

public class Game
{
    public Board MyBoard { get; } = new();
    public Board EnemyBoard { get; } = new();
    public GameState State { get; private set; } = GameState.Placing;
    public bool? Won { get; private set; }
    private (int X, int Y)? pendingShot;
    public bool WaitingForResult => pendingShot.HasValue;

    public Game() => MyBoard.GenerateFleet();

    public void Start(bool first)
    {
        if (State != GameState.Placing) throw new RuleException("Игра уже началась");
        State = first ? GameState.MyTurn : GameState.EnemyTurn;
    }

    public void Shoot(int x, int y)
    {
        if (State == GameState.Over) throw new RuleException("Игра завершена");
        if (State == GameState.Placing) throw new RuleException("Сначала подключитесь к сопернику");
        if (State != GameState.MyTurn) throw new RuleException("Сейчас ход соперника");
        if (WaitingForResult) throw new RuleException("Дождитесь результата выстрела");
        EnemyBoard.CheckShot(x, y);
        pendingShot = (x, y);
    }

    public void ApplyResult(ShotInfo info)
    {
        if (State != GameState.MyTurn || pendingShot is not { } shot)
            throw new RuleException("Нет ожидающего выстрела");
        EnemyBoard.RecordShot(shot.X, shot.Y, info);
        pendingShot = null;
        if (info.AllSunk)
        {
            Won = true;
            State = GameState.Over;
        }
        else if (info.Result == ShotResult.Miss) State = GameState.EnemyTurn;
    }

    public ShotInfo ReceiveShot(int x, int y)
    {
        if (State != GameState.EnemyTurn) throw new RuleException("Соперник не может стрелять сейчас");
        ShotInfo info = MyBoard.ReceiveShot(x, y);
        if (info.AllSunk)
        {
            Won = false;
            State = GameState.Over;
        }
        else if (info.Result == ShotResult.Miss) State = GameState.MyTurn;
        return info;
    }

    public void Stop()
    {
        pendingShot = null;
        State = GameState.Over;
    }
}
