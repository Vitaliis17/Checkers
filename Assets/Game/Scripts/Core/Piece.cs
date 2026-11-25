public struct Piece
{
    public Side Side { get; }
    public PieceKind Kind { get; }

    public Piece(Side side, PieceKind kind)
    {
        Side = side;
        Kind = kind;
    }
}