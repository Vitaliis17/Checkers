using System;
using Zenject;

public class Board
{
    private readonly int _size = 8;
    private readonly Piece?[,] _cells;

    [Inject]
    public Board()
        => _cells = new Piece?[_size, _size];

    private Board(Piece?[,] cells)
        => _cells = cells;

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
        => new Board((Piece?[,])_cells.Clone());

    public void CopyFrom(Board board)
        => Array.Copy(board._cells, _cells, _cells.Length);
}
