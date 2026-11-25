using System;
using System.Collections.Generic;
using Zenject;

public class GameSession : IInitializable
{
    private readonly GameState _gameState;
    private readonly CheckersRules _rules;
    private readonly Stack<Board> _previousBoards = new Stack<Board>();
    private readonly List<string> _positions = new List<string>();
    private readonly List<int> _kingTurns = new List<int>();

    public GameState GameState => _gameState;
    public IReadOnlyList<Move> LegalMoves { get; private set; } = Array.Empty<Move>();
    public Side? Winner { get; private set; }
    public bool IsDraw { get; private set; }
    public bool IsGameOver => Winner.HasValue || IsDraw;
    public int MoveCount => _previousBoards.Count;

    [Inject]
    public GameSession(GameState gameState, CheckersRules rules)
    {
        _gameState = gameState;
        _rules = rules;
    }

    public void Initialize()
        => Reset();

    public void Reset()
    {
        _gameState.Reset();
        _previousBoards.Clear();
        _positions.Clear();
        _kingTurns.Clear();
        _positions.Add(GetPositionKey());
        _kingTurns.Add(0);
        UpdateResult();
    }

    public bool TryApplyMove(IReadOnlyList<Position> path)
    {
        if (IsGameOver)
            return false;

        foreach (Move move in LegalMoves)
        {
            if (move.Matches(path) == false)
                continue;

            Board board = _gameState.Board;
            Position start = move.Path[0];
            Piece piece = board.GetPiece(start).Value;
            int kingTurns = piece.Kind == PieceKind.King && move.Captures.Count == 0
                ? _kingTurns[_kingTurns.Count - 1] + 1 : 0;

            _previousBoards.Push(board.Clone());
            board.SetPiece(start, null);
            foreach (Position capture in move.Captures)
                board.SetPiece(capture, null);
            board.SetPiece(move.Path[move.Path.Count - 1], move.ResultPiece);

            _gameState.AdvanceTurn();
            _positions.Add(GetPositionKey());
            _kingTurns.Add(kingTurns);
            UpdateResult();
            return true;
        }

        return false;
    }

    public bool UndoMove()
    {
        if (_previousBoards.Count == 0)
            return false;

        _gameState.Board.CopyFrom(_previousBoards.Pop());
        _gameState.AdvanceTurn();
        _positions.RemoveAt(_positions.Count - 1);
        _kingTurns.RemoveAt(_kingTurns.Count - 1);
        UpdateResult();
        return true;
    }

    private void UpdateResult()
    {
        LegalMoves = _rules.GetLegalMoves(_gameState.Board, _gameState.SideToMove);
        Winner = null;
        IsDraw = false;
        if (LegalMoves.Count == 0)
        {
            Winner = _gameState.SideToMove == Side.White ? Side.Black : Side.White;
            return;
        }

        int repetitions = 0;
        string currentPosition = _positions[_positions.Count - 1];
        foreach (string position in _positions)
            if (position == currentPosition)
                repetitions++;

        IsDraw = repetitions >= 3 || _kingTurns[_kingTurns.Count - 1] >= 30 || IsMaterialDraw(currentPosition);
        if (IsDraw)
            LegalMoves = Array.Empty<Move>();
    }

    private bool IsMaterialDraw(string currentPosition)
    {
        int currentMaterial = GetMaterial(currentPosition);
        int whiteMen = currentMaterial & 15;
        int whiteKings = (currentMaterial >> 4) & 15;
        int blackMen = (currentMaterial >> 8) & 15;
        int blackKings = (currentMaterial >> 12) & 15;
        if (whiteKings == 0 || blackKings == 0)
            return false;

        int totalPieces = whiteMen + whiteKings + blackMen + blackKings;
        bool whiteHasKingAdvantage = whiteKings >= 3 && blackKings == 1 && blackMen == 0;
        bool blackHasKingAdvantage = blackKings >= 3 && whiteKings == 1 && whiteMen == 0;
        if (!whiteHasKingAdvantage && !blackHasKingAdvantage && (totalPieces < 4 || totalPieces > 7))
            return false;

        int unchangedTurns = 0;
        for (int index = _positions.Count - 2; index >= 0; index--)
        {
            if (GetMaterial(_positions[index]) != currentMaterial)
                break;
            unchangedTurns++;
        }

        if (whiteHasKingAdvantage || blackHasKingAdvantage)
        {
            Side strongerSide = whiteHasKingAdvantage ? Side.White : Side.Black;
            int strongerTurns = unchangedTurns / 2;
            if (unchangedTurns % 2 != 0 && _gameState.SideToMove != strongerSide)
                strongerTurns++;
            if (strongerTurns >= 15)
                return true;
        }

        if (totalPieces < 4 || totalPieces > 7)
            return false;

        return unchangedTurns >= (totalPieces <= 5 ? 60 : 120);
    }

    private int GetMaterial(string position)
    {
        int material = 0;
        for (int index = 0; index < 64; index++)
        {
            int piece = position[index];
            if (piece != 0)
                material += 1 << ((piece - 1) * 4);
        }
        return material;
    }

    private string GetPositionKey()
    {
        char[] cells = new char[65];
        cells[64] = (char)_gameState.SideToMove;
        for (int row = 0; row < 8; row++)
        for (int column = 0; column < 8; column++)
        {
            Piece? piece = _gameState.Board.GetPiece(new Position(column, row));
            cells[row * 8 + column] = piece.HasValue
                ? (char)(1 + (int)piece.Value.Side * 2 + (int)piece.Value.Kind)
                : (char)0;
        }
        return new string(cells);
    }
}
