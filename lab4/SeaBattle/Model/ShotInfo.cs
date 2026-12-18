namespace SeaBattle.Model;

public record ShotInfo(ShotResult Result, bool AllSunk, IReadOnlyList<(int X, int Y)> SunkCells);
