using System;
using System.Collections.Generic;
using Zenject;

public class GameSession : IInitializable
{
    private readonly GameState _gameState;
    private readonly CheckersRules _rules;
    private readonly IActiveGameStore _store;
    private readonly ActiveGameSnapshot _snapshot;
    private readonly List<SavedMove> _moveHistory = new List<SavedMove>();
    private readonly Stack<Board> _previousBoards = new Stack<Board>();
    private readonly List<string> _positions = new List<string>();
    private readonly List<int> _kingTurns = new List<int>();

    private Board _initialBoard;
    private Side _initialSide;
    private bool _canSave = true;
    private bool _archivePending;

    public Guid GameId { get; private set; }
    public IReadOnlyList<SavedMove> MoveHistory => _moveHistory;
    public IReadOnlyList<ActiveGameSave> ReadArchive()
        => _store.ReadArchive();

    public GameState GameState => _gameState;
    public IReadOnlyList<Move> LegalMoves { get; private set; } = Array.Empty<Move>();
    public Side? Winner { get; private set; }
    public bool IsDraw { get; private set; }
    public bool IsGameOver => Winner.HasValue || IsDraw;
    public int MoveCount => _previousBoards.Count;

    [Inject]
    public GameSession(GameState gameState, CheckersRules rules, IActiveGameStore store, ActiveGameSnapshot snapshot)
    {
        _gameState = gameState;
        _rules = rules;
        _store = store;
        _snapshot = snapshot;
    }

    public bool HasResumableSave()
    {
        GameSession preview = new GameSession(new GameState(new Board()), _rules, _store, _snapshot);
        if (!preview.TryRestore(_store.Read()))
            return false;

        if (preview.IsGameOver)
        {
            preview.SaveProgress();
            return false;
        }

        return true;
    }

    public bool PrepareNewGame()
    {
        if (!TryRestore(_store.Read()))
            return _store.PreserveInvalid();

        if (IsGameOver)
        {
            SaveProgress();
            if (_archivePending)
                return false;
        }

        return _store.Delete();
    }

    public void Initialize()
    {
        ActiveGameSave save = _store.Read();
        if (!TryRestore(save))
        {
            _canSave = _store.PreserveInvalid();
            StartNewGame();
            return;
        }

        if (save.version == 1 || IsGameOver)
            SaveProgress();
    }

    public void Reset()
    {
        if (_archivePending)
        {
            SaveProgress();
            if (_archivePending)
                return;
        }

        if (_canSave)
            _store.Delete();
        else
            _canSave = _store.PreserveInvalid();

        StartNewGame();
    }

    private void StartNewGame()
    {
        GameId = Guid.NewGuid();
        _gameState.Reset();
        _initialBoard = _gameState.Board.Clone();
        _initialSide = _gameState.SideToMove;
        _archivePending = false;
        _moveHistory.Clear();
        ResetPositionHistory();
    }

    private bool TryRestore(ActiveGameSave save)
    {
        if (!_snapshot.TryRead(save, out Guid gameId, out Board initial, out Board expected))
            return false;

        Side initialSide = save.version == 1 ? Side.White : (Side)(save.initialSideToMove - 1);
        GameState replayState = new GameState(new Board());
        replayState.Restore(initial, initialSide);
        GameSession replay = new GameSession(replayState, _rules, _store, _snapshot);
        replay.ResetPositionHistory();

        foreach (SavedMove recorded in save.moves)
        {
            if (!_snapshot.TryDecodePath(recorded, out Position[] path) || !replay.ApplyMove(path, false))
                return false;

            SavedMove actual = replay._moveHistory[replay._moveHistory.Count - 1];
            if (!_snapshot.MatchesMove(recorded, actual, save.version == 1))
                return false;
        }

        if (save.sideToMove != (int)replayState.SideToMove + 1 || save.result != replay.GetResultCode() ||
            !_snapshot.MatchesBoard(expected, replayState.Board))
            return false;

        GameId = gameId;
        _initialBoard = initial;
        _initialSide = initialSide;
        _gameState.Restore(replayState.Board, replayState.SideToMove);
        _moveHistory.Clear();
        _moveHistory.AddRange(replay._moveHistory);
        _positions.Clear();
        _positions.AddRange(replay._positions);
        _kingTurns.Clear();
        _kingTurns.AddRange(replay._kingTurns);
        _previousBoards.Clear();
        Board[] previousBoards = replay._previousBoards.ToArray();
        for (int index = previousBoards.Length - 1; index >= 0; index--)
            _previousBoards.Push(previousBoards[index]);

        UpdateResult();
        return true;
    }

    private void ResetPositionHistory()
    {
        _previousBoards.Clear();
        _positions.Clear();
        _kingTurns.Clear();
        _positions.Add(GetPositionKey());
        _kingTurns.Add(0);
        UpdateResult();
    }

    public bool TryApplyMove(IReadOnlyList<Position> path)
        => ApplyMove(path, true);

    private bool ApplyMove(IReadOnlyList<Position> path, bool save)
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
            _moveHistory.Add(_snapshot.RecordMove(_moveHistory.Count + 1, _gameState.SideToMove, piece, move));
            move.ApplyTo(board);

            _gameState.MakeTurn();
            _positions.Add(GetPositionKey());
            _kingTurns.Add(kingTurns);
            UpdateResult();
            if (save)
                SaveProgress();
            return true;
        }

        return false;
    }

    public bool UndoMove()
    {
        if (_previousBoards.Count == 0)
            return false;

        _gameState.Board.CopyFrom(_previousBoards.Pop());
        _moveHistory.RemoveAt(_moveHistory.Count - 1);
        _gameState.MakeTurn();
        _positions.RemoveAt(_positions.Count - 1);
        _kingTurns.RemoveAt(_kingTurns.Count - 1);
        UpdateResult();
        SaveProgress();
        return true;
    }

    private void SaveProgress()
    {
        if (!_canSave)
            return;

        ActiveGameSave save = _snapshot.Create(GameId, _initialBoard, _initialSide, _gameState, _moveHistory, GetResultCode());
        _archivePending = IsGameOver;
        _store.Write(save);
        if (!_archivePending)
            return;

        if (!_store.Archive(save))
            return;

        _archivePending = false;
        _store.Delete();
    }

    private int GetResultCode()
        => IsDraw ? 3 : Winner.HasValue ? (int)Winner.Value + 1 : 0;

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
