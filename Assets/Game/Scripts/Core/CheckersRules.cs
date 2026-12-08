using System.Collections.Generic;

public class CheckersRules
{
    public IReadOnlyList<Move> GetLegalMoves(Board board, Side side)
    {
        List<Move> captures = new List<Move>();
        List<Move> moves = new List<Move>();
        Board searchBoard = board.Clone();

        for (int row = 0; row < 8; row++)
        for (int column = 0; column < 8; column++)
        {
            Position start = new Position(column, row);
            Piece? piece = board.GetPiece(start);
            if (piece.HasValue == false || piece.Value.Side != side)
                continue;

            List<Position> path = new List<Position> { start };
            List<Move> pieceCaptures = new List<Move>();
            FindCaptures(searchBoard, piece.Value, path, new List<Position>(), pieceCaptures);
            AddLongestCaptures(pieceCaptures, captures);
            if (captures.Count == 0)
                FindQuietMoves(board, start, piece.Value, moves);
        }

        return (captures.Count > 0 ? captures : moves).AsReadOnly();
    }

    private void AddLongestCaptures(List<Move> pieceCaptures, List<Move> captures)
    {
        int longest = 0;
        foreach (Move move in pieceCaptures)
            if (move.Captures.Count > longest)
                longest = move.Captures.Count;

        foreach (Move move in pieceCaptures)
            if (move.Captures.Count == longest)
                captures.Add(move);
    }

    internal Piece Promote(Piece piece, Position landing)
    {
        int promotionRow = piece.Side == Side.White ? 7 : 0;
        return landing.Row == promotionRow ? new Piece(piece.Side, PieceKind.King) : piece;
    }

    private void FindQuietMoves(Board board, Position start, Piece piece, List<Move> moves)
    {
        for (int columnStep = -1; columnStep <= 1; columnStep += 2)
        for (int rowStep = -1; rowStep <= 1; rowStep += 2)
        {
            if (piece.Kind == PieceKind.Man && rowStep != (piece.Side == Side.White ? 1 : -1))
                continue;

            Position target = Offset(start, columnStep, rowStep);
            while (board.IsEmpty(target))
            {
                moves.Add(new Move(new List<Position> { start, target }, new List<Position>(), Promote(piece, target)));
                if (piece.Kind == PieceKind.Man)
                    break;
                target = Offset(target, columnStep, rowStep);
            }
        }
    }

    private void FindCaptures(Board board, Piece piece, List<Position> path, List<Position> captures, List<Move> moves)
    {
        Position start = path[path.Count - 1];
        int initialMoveCount = moves.Count;

        for (int columnStep = -1; columnStep <= 1; columnStep += 2)
        for (int rowStep = -1; rowStep <= 1; rowStep += 2)
        {
            Position victim = Offset(start, columnStep, rowStep);
            while (piece.Kind == PieceKind.King && board.IsEmpty(victim))
                victim = Offset(victim, columnStep, rowStep);

            if (board.IsContainCell(victim) == false || captures.Contains(victim))
                continue;
            Piece? occupant = board.GetPiece(victim);
            if (occupant.HasValue == false || occupant.Value.Side == piece.Side)
                continue;

            Position landing = Offset(victim, columnStep, rowStep);
            while (board.IsEmpty(landing))
            {
                Piece promotedPiece = Promote(piece, landing);
                // Captured pieces block the diagonals until the full turn ends.
                board.SetPiece(start, null);
                board.SetPiece(landing, promotedPiece);
                path.Add(landing);
                captures.Add(victim);
                FindCaptures(board, promotedPiece, path, captures, moves);
                captures.RemoveAt(captures.Count - 1);
                path.RemoveAt(path.Count - 1);
                board.SetPiece(landing, null);
                board.SetPiece(start, piece);

                if (piece.Kind == PieceKind.Man)
                    break;
                landing = Offset(landing, columnStep, rowStep);
            }
        }

        if (moves.Count == initialMoveCount && captures.Count > 0)
            moves.Add(new Move(path, captures, piece));
    }

    private Position Offset(Position position, int columnStep, int rowStep)
        => new Position(position.Column + columnStep, position.Row + rowStep);
}
