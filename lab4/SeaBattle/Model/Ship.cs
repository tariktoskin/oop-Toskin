namespace SeaBattle.Model;

public class Ship
{
    public IReadOnlyList<(int X, int Y)> Cells { get; }
    private readonly HashSet<(int X, int Y)> hits = new();

    public Ship(IEnumerable<(int X, int Y)> cells)
    {
        Cells = cells.ToList().AsReadOnly();
    }

    public bool IsSunk => hits.Count == Cells.Count;

    public bool Contains(int x, int y) => Cells.Contains((x, y));

    public void Hit(int x, int y)
    {
        if (!Contains(x, y))
            throw new RuleException("Эта клетка не принадлежит кораблю");
        hits.Add((x, y));
    }
}
