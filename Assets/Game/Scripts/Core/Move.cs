using System;
using System.Collections.Generic;

public class Move
{
    public IReadOnlyList<Position> Path { get; }
    public IReadOnlyList<Position> Captures { get; }
    public Piece ResultPiece { get; }

    internal Move(List<Position> path, List<Position> captures, Piece resultPiece)
    {
        Path = Array.AsReadOnly(path.ToArray());
        Captures = Array.AsReadOnly(captures.ToArray());
        ResultPiece = resultPiece;
    }

    internal void ApplyTo(Board board)
    {
        board.SetPiece(Path[0], null);
        foreach (Position capture in Captures)
            board.SetPiece(capture, null);
        board.SetPiece(Path[Path.Count - 1], ResultPiece);
    }

    public bool Matches(IReadOnlyList<Position> path)
    {
        if (path == null || path.Count != Path.Count)
            return false;

        for (int index = 0; index < Path.Count; index++)
            if (Path[index].Equals(path[index]) == false)
                return false;

        return true;
    }
}
