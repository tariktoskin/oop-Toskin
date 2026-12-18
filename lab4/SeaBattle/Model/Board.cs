namespace SeaBattle.Model;

public class Board
{
    public const int Size = 10;
    private readonly Cell[,] cells = new Cell[Size, Size];
    private readonly List<Ship> ships = new();
    private static readonly int[] fleet = { 4, 3, 3, 2, 2, 2, 1, 1, 1, 1 };

    public Cell GetCell(int x, int y)
    {
        CheckPosition(x, y);
        return cells[x, y];
    }

    public static bool Inside(int x, int y) => x >= 0 && x < Size && y >= 0 && y < Size;

    private static void CheckPosition(int x, int y)
    {
        if (!Inside(x, y)) throw new RuleException("Клетка вне поля");
    }

    private bool CanPlace(int x, int y, int length, bool horizontal)
    {
        for (int i = 0; i < length; i++)
        {
            int px = x + (horizontal ? i : 0);
            int py = y + (horizontal ? 0 : i);
            if (!Inside(px, py)) return false;
            for (int dx = -1; dx <= 1; dx++)
                for (int dy = -1; dy <= 1; dy++)
                    if (Inside(px + dx, py + dy) && cells[px + dx, py + dy] == Cell.Ship)
                        return false;
        }
        return true;
    }

    private void Place(int x, int y, int length, bool horizontal)
    {
        if (!CanPlace(x, y, length, horizontal))
            throw new RuleException("Корабль нельзя поставить сюда");
        var positions = new List<(int X, int Y)>();
        for (int i = 0; i < length; i++)
        {
            int px = x + (horizontal ? i : 0);
            int py = y + (horizontal ? 0 : i);
            cells[px, py] = Cell.Ship;
            positions.Add((px, py));
        }
        ships.Add(new Ship(positions));
    }

    public void GenerateFleet()
    {
        for (int attempt = 0; attempt < 100; attempt++)
        {
            Array.Clear(cells, 0, cells.Length);
            ships.Clear();
            foreach (int length in fleet)
            {
                var options = new List<(int X, int Y, bool Horizontal)>();
                for (int x = 0; x < Size; x++)
                    for (int y = 0; y < Size; y++)
                        foreach (bool horizontal in new[] { true, false })
                            if (CanPlace(x, y, length, horizontal))
                                options.Add((x, y, horizontal));
                if (options.Count == 0) break;
                var p = options[Random.Shared.Next(options.Count)];
                Place(p.X, p.Y, length, p.Horizontal);
            }
            if (ships.Count == fleet.Length) return;
        }
        Array.Clear(cells, 0, cells.Length);
        ships.Clear();
        Place(0, 0, 4, true); Place(6, 0, 3, true);
        Place(0, 2, 3, true); Place(4, 2, 2, true); Place(8, 2, 2, true);
        Place(0, 4, 2, true); Place(3, 4, 1, true); Place(6, 4, 1, true);
        Place(9, 4, 1, true); Place(0, 6, 1, true);
    }

    public void CheckShot(int x, int y)
    {
        Cell cell = GetCell(x, y);
        if (cell == Cell.Hit || cell == Cell.Miss)
            throw new RuleException("В эту клетку уже нельзя стрелять");
    }

    public ShotInfo ReceiveShot(int x, int y)
    {
        CheckShot(x, y);
        if (cells[x, y] == Cell.Empty)
        {
            cells[x, y] = Cell.Miss;
            return new ShotInfo(ShotResult.Miss, false, Array.Empty<(int, int)>());
        }
        Ship ship = ships.First(s => s.Contains(x, y));
        cells[x, y] = Cell.Hit;
        ship.Hit(x, y);
        if (!ship.IsSunk)
            return new ShotInfo(ShotResult.Hit, false, Array.Empty<(int, int)>());

        MarkAround(ship.Cells);
        return new ShotInfo(ShotResult.Sunk, ships.All(s => s.IsSunk), ship.Cells);
    }

    public void RecordShot(int x, int y, ShotInfo info)
    {
        CheckShot(x, y);
        if (ships.Count != 0) throw new RuleException("Это не поле разведки");
        if (!Enum.IsDefined(info.Result) ||
            (info.AllSunk && info.Result != ShotResult.Sunk) ||
            (info.Result != ShotResult.Sunk && info.SunkCells.Count != 0))
            throw new RuleException("Некорректный результат выстрела");
        if (info.Result == ShotResult.Sunk)
        {
            var positions = info.SunkCells;
            if (positions.Count < 1 || positions.Count > 4 || !positions.Contains((x, y)) ||
                positions.Distinct().Count() != positions.Count ||
                positions.Any(p => !Inside(p.X, p.Y) || (p != (x, y) && cells[p.X, p.Y] != Cell.Hit)))
                throw new RuleException("Некорректные клетки потопленного корабля");
            bool horizontal = positions.All(p => p.Y == y) && positions.Max(p => p.X) - positions.Min(p => p.X) == positions.Count - 1;
            bool vertical = positions.All(p => p.X == x) && positions.Max(p => p.Y) - positions.Min(p => p.Y) == positions.Count - 1;
            if (!horizontal && !vertical) throw new RuleException("Корабль должен быть прямым");
        }
        cells[x, y] = info.Result == ShotResult.Miss ? Cell.Miss : Cell.Hit;
        if (info.Result == ShotResult.Sunk) MarkAround(info.SunkCells);
    }

    private void MarkAround(IReadOnlyList<(int X, int Y)> positions)
    {
        foreach (var p in positions)
            for (int dx = -1; dx <= 1; dx++)
                for (int dy = -1; dy <= 1; dy++)
                {
                    int x = p.X + dx, y = p.Y + dy;
                    if (Inside(x, y) && cells[x, y] == Cell.Empty)
                        cells[x, y] = Cell.Miss;
                }
    }
}
