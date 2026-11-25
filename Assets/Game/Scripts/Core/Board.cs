using System;

public class Board
{
    private readonly int _size = 8;
    private readonly Piece?[,] _cells;

    public Board()
    {
        _cells = new Piece?[_size, _size];
    }

    private Board(Piece?[,] cells)
    {
        _cells = cells;
    }

    internal void SetInitialPosition()
    {
        Array.Clear(_cells, 0, _cells.Length);

        for (int row = 0; row < _size; row++)
        {
            if (row == 3 || row == 4)
                continue;

            Piece piece = new Piece(row < 3 ? Side.White : Side.Black, PieceKind.Man);

            for (int column = row % 2; column < _size; column += 2)
                SetPiece(new Position(column, row), piece);
        }
    }

    public bool Contains(Position position)
        => position.Column >= 0 && position.Column < _size && position.Row >= 0 && position.Row < _size;

    public bool IsPlayable(Position position)
        => Contains(position) && (position.Column + position.Row) % 2 == 0;

    public bool IsEmpty(Position position)
        => Contains(position) && GetPiece(position) == null;

    public Piece? GetPiece(Position position)
    {
        ValidatePosition(position);

        return _cells[position.Column, position.Row];
    }

    public void SetPiece(Position position, Piece? piece)
    {
        ValidatePosition(position);

        if (piece.HasValue && IsPlayable(position) == false)
            throw new ArgumentException("Pieces must be placed on dark squares.", nameof(position));

        _cells[position.Column, position.Row] = piece;
    }

    public Board Clone()
        => new Board((Piece?[,])_cells.Clone());

    internal void CopyFrom(Board board)
        => Array.Copy(board._cells, _cells, _cells.Length);

    private void ValidatePosition(Position position)
    {
        if (Contains(position) == false)
            throw new ArgumentOutOfRangeException(nameof(position));
    }
}
