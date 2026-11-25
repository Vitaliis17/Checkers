using System;
using Zenject;

public class GameState : IInitializable
{
    public Board Board { get; }
    public Side SideToMove { get; private set; }

    [Inject]
    public GameState(Board board) : this(board, Side.White)
    {
    }

    private GameState(Board board, Side sideToMove)
    {
        Board = board ?? throw new ArgumentNullException(nameof(board));
        SideToMove = sideToMove;
    }

    public void Initialize()
        => Reset();

    public void Reset()
    {
        Board.SetInitialPosition();
        SideToMove = Side.White;
    }

    public void AdvanceTurn()
        => SideToMove = SideToMove == Side.White ? Side.Black : Side.White;

    public GameState Clone()
        => new GameState(Board.Clone(), SideToMove);
}
