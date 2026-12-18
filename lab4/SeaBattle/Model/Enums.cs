namespace SeaBattle.Model;

public enum Cell { Empty, Ship, Miss, Hit }
public enum ShotResult { Miss, Hit, Sunk }
public enum GameState { Placing, MyTurn, EnemyTurn, Over }
