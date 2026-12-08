using Zenject;

public class GameState : IInitializable
{
    public Board Board { get; }
    public Side SideToMove { get; private set; }

    [Inject]
    public GameState(Board board, Side sideToMove = Side.White)
    {
        if (board == null)
            return;

        Board = board;
        SideToMove = sideToMove;
    }

    public void Initialize()
        => Reset();

    public void Reset()
    {
        Board.ResetPositions();

        SideToMove = Side.White;
    }

    internal void Restore(Board board, Side sideToMove)
    {
        Board.CopyFrom(board);
        SideToMove = sideToMove;
    }

    public void MakeTurn()
        => SideToMove = SideToMove == Side.White ? Side.Black : Side.White;
}
