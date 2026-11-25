using System.Collections.Generic;
using UnityEngine;
using Zenject;

public class CheckersContainer
{
    private readonly Dictionary<Position, Checker> _checkers = new Dictionary<Position, Checker>();
    private readonly Dictionary<Checker, Vector3> _scales = new Dictionary<Checker, Vector3>();
    private readonly Dictionary<Checker, Vector3> _offsets = new Dictionary<Checker, Vector3>();

    [Inject] private ICellConverter _cellConverter;

    private Checker[] _whiteCheckers;
    private Checker[] _blackCheckers;
    private Vector3Int _boardOrigin;

    public void Initialize(Transform whiteTeam, Transform blackTeam, Vector3Int boardOrigin)
    {
        _boardOrigin = boardOrigin;
        _whiteCheckers = whiteTeam.GetComponentsInChildren<Checker>(true);
        _blackCheckers = blackTeam.GetComponentsInChildren<Checker>(true);

        Vector3 center = _cellConverter.CellToWorld(boardOrigin);
        Vector3 right = _cellConverter.CellToWorld(boardOrigin + Vector3Int.right) - center;
        Vector3 forward = _cellConverter.CellToWorld(boardOrigin + Vector3Int.up) - center;
        Vector3 normal = Vector3.Cross(right, forward).normalized;
        CacheCheckers(_whiteCheckers, center, normal);
        CacheCheckers(_blackCheckers, center, normal);
    }

    public void Sync(Board board)
    {
        _checkers.Clear();
        int whiteIndex = 0;
        int blackIndex = 0;
        for (int row = 0; row < 8; row++)
        for (int column = 0; column < 8; column++)
        {
            Position position = new Position(column, row);
            Piece? piece = board.GetPiece(position);
            if (piece.HasValue == false)
                continue;

            Checker checker = piece.Value.Side == Side.White
                ? _whiteCheckers[whiteIndex++] : _blackCheckers[blackIndex++];
            SetKind(checker, piece.Value.Kind);
            checker.transform.position = GetWorldPosition(checker, position);
            checker.gameObject.SetActive(true);
            _checkers.Add(position, checker);
        }

        HideCheckers(_whiteCheckers, whiteIndex);
        HideCheckers(_blackCheckers, blackIndex);
    }

    public Checker GetChecker(Position position)
        => _checkers[position];

    public Vector3Int GetCell(Position position)
        => _boardOrigin + new Vector3Int(position.Column, position.Row, 0);

    public Position GetPosition(Vector3Int cell)
        => new Position(cell.x - _boardOrigin.x, cell.y - _boardOrigin.y);

    public Vector3 GetWorldPosition(Checker checker, Position position)
        => _cellConverter.CellToWorld(GetCell(position)) + _offsets[checker];

    public void SetKind(Checker checker, PieceKind kind)
    {
        Vector3 scale = _scales[checker];
        checker.transform.localScale = kind == PieceKind.King ? scale * 1.22f : scale;
    }

    private void CacheCheckers(Checker[] checkers, Vector3 center, Vector3 normal)
    {
        foreach (Checker checker in checkers)
        {
            _scales.Add(checker, checker.transform.localScale);
            _offsets.Add(checker, Vector3.Project(checker.transform.position - center, normal));
        }
    }

    private void HideCheckers(Checker[] checkers, int startIndex)
    {
        for (int index = startIndex; index < checkers.Length; index++)
            checkers[index].gameObject.SetActive(false);
    }
}
