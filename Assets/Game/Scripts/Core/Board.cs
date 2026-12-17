using System;
using Zenject;

public class Board
{
    private readonly int _size = 8;
    private readonly Piece?[,] _cells;

    [Inject]
    public Board()
        => _cells = new Piece?[_size, _size];

    public void ResetPositions()
    {
        Array.Clear(_cells, 0, _cells.Length);

        for (int row = 0; row < _size; row++)
        {
            if (row == 3 || row == 4)
                continue;

            Side side = row < 3 ? Side.White : Side.Black;
            Piece piece = new(side, PieceKind.Man);

            for (int column = row % 2; column < _size; column += 2)
                SetPiece(new Position(column, row), piece);
        }
    }

    public bool IsContainCell(Position position)
        => position.Column >= 0 && position.Column < _size && position.Row >= 0 && position.Row < _size;

    public bool IsPlayableCell(Position position)
        => IsContainCell(position) && (position.Column + position.Row) % 2 == 0;

    public bool IsEmpty(Position position)
        => IsContainCell(position) && GetPiece(position) == null;

    public Piece? GetPiece(Position position)
    {
        if (IsContainCell(position) == false)
            return null;

        return _cells[position.Column, position.Row];
    }

    public void SetPiece(Position position, Piece? piece)
    {
        if (IsContainCell(position) == false)
            return;

        if (piece.HasValue && IsPlayableCell(position) == false)
            throw new ArgumentException("Pieces must be placed on dark squares.", nameof(position));

        _cells[position.Column, position.Row] = piece;
    }

    public Board Clone()
    {
        var copy = new Board();
        copy.CopyFrom(this);
        return copy;
    }

    public void CopyFrom(Board board)
    {
        // Keep nullable cells typed when copying the board on IL2CPP.
        for (int row = 0; row < _size; row++)
        for (int column = 0; column < _size; column++)
            _cells[column, row] = board._cells[column, row];
    }
}
