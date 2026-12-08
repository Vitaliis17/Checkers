using System;
using System.Collections.Generic;
using System.Globalization;

public class ActiveGameSnapshot
{
    private readonly int _version = 2;

    public ActiveGameSave Create(Guid gameId, Board initialBoard, Side initialSide, GameState state, List<SavedMove> moves, int result)
        => new ActiveGameSave
        {
            version = _version,
            gameId = gameId.ToString("D"),
            savedAtUtc = DateTimeOffset.UtcNow.ToString("O"),
            initialSideToMove = (int)initialSide + 1,
            initialPieces = ReadPieces(initialBoard),
            sideToMove = (int)state.SideToMove + 1,
            pieces = ReadPieces(state.Board),
            moves = moves.ToArray(),
            result = result
        };

    public bool TryRead(ActiveGameSave save, out Guid gameId, out Board initial, out Board expected)
    {
        gameId = Guid.Empty;
        initial = null;
        expected = null;
        if (save == null || (save.version != 1 && save.version != _version) ||
            !Guid.TryParseExact(save.gameId, "D", out gameId) || gameId == Guid.Empty ||
            !DateTimeOffset.TryParseExact(save.savedAtUtc, "O", CultureInfo.InvariantCulture,
                DateTimeStyles.None, out DateTimeOffset timestamp) || timestamp.Offset != TimeSpan.Zero ||
            save.sideToMove < 1 || save.sideToMove > 2 || save.moves == null ||
            save.result < 0 || save.result > 3 || !TryReadBoard(save.pieces, out expected))
            return false;

        if (save.version == 1)
        {
            initial = new Board();
            initial.ResetPositions();
            return save.result == 0;
        }

        return save.initialSideToMove >= 1 && save.initialSideToMove <= 2 &&
            TryReadBoard(save.initialPieces, out initial);
    }

    public SavedMove RecordMove(int number, Side side, Piece piece, Move move)
        => new SavedMove
        {
            number = number,
            side = (int)side + 1,
            path = Encode(move.Path),
            isCapture = move.Captures.Count > 0,
            captures = Encode(move.Captures),
            crowned = piece.Kind == PieceKind.Man && move.ResultPiece.Kind == PieceKind.King
        };

    public bool TryDecodePath(SavedMove move, out Position[] path)
    {
        path = null;
        if (move == null || move.path == null || move.path.Length < 2 || move.path.Length > 13)
            return false;

        path = new Position[move.path.Length];
        for (int index = 0; index < path.Length; index++)
        {
            int encoded = move.path[index] - 1;
            if (encoded < 0 || encoded >= 64)
                return false;

            path[index] = new Position(encoded % 8, encoded / 8);
        }
        return true;
    }

    public bool MatchesMove(SavedMove recorded, SavedMove replayed, bool legacy)
    {
        if (recorded.side != replayed.side || recorded.isCapture != replayed.isCapture)
            return false;

        if (legacy)
            return true;

        if (recorded.number != replayed.number || recorded.crowned != replayed.crowned ||
            recorded.captures == null || recorded.captures.Length != replayed.captures.Length)
            return false;

        for (int index = 0; index < replayed.captures.Length; index++)
            if (recorded.captures[index] != replayed.captures[index])
                return false;

        return true;
    }

    public bool MatchesBoard(Board left, Board right)
    {
        for (int row = 0; row < 8; row++)
        for (int column = 0; column < 8; column++)
        {
            Position cell = new Position(column, row);
            if (!Nullable.Equals(left.GetPiece(cell), right.GetPiece(cell)))
                return false;
        }
        return true;
    }

    private int[] Encode(IReadOnlyList<Position> positions)
    {
        int[] result = new int[positions.Count];
        for (int index = 0; index < result.Length; index++)
            result[index] = 1 + positions[index].Column + positions[index].Row * 8;

        return result;
    }

    private SavedPiece[] ReadPieces(Board board)
    {
        List<SavedPiece> pieces = new List<SavedPiece>();
        for (int row = 0; row < 8; row++)
        for (int column = 0; column < 8; column++)
        {
            Piece? piece = board.GetPiece(new Position(column, row));
            if (piece.HasValue)
                pieces.Add(new SavedPiece
                {
                    column = column + 1,
                    row = row + 1,
                    side = (int)piece.Value.Side + 1,
                    kind = (int)piece.Value.Kind + 1
                });
        }
        return pieces.ToArray();
    }

    private bool TryReadBoard(SavedPiece[] pieces, out Board board)
    {
        board = null;
        if (pieces == null || pieces.Length < 1 || pieces.Length > 24)
            return false;

        Board candidate = new Board();
        int[] counts = new int[2];
        foreach (SavedPiece piece in pieces)
        {
            if (piece == null || piece.side < 1 || piece.side > 2 || piece.kind < 1 || piece.kind > 2)
                return false;

            Position cell = new Position(piece.column - 1, piece.row - 1);
            if (!candidate.IsPlayableCell(cell) || !candidate.IsEmpty(cell) || ++counts[piece.side - 1] > 12)
                return false;

            Side side = (Side)(piece.side - 1);
            PieceKind kind = (PieceKind)(piece.kind - 1);
            if (kind == PieceKind.Man && cell.Row == (side == Side.White ? 7 : 0))
                return false;

            candidate.SetPiece(cell, new Piece(side, kind));
        }

        board = candidate;
        return true;
    }
}
