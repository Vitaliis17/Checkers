using System;
using System.Collections.Generic;
using Checkers.AI;
using R3;
using UnityEngine;
using Zenject;

public class CheckersView : ITickable, IInitializable, IDisposable
{
    private readonly List<Position> _selectedPath = new List<Position>();
    private GameSession _session;
    private CheckersBot _bot;
    private string _chosenBotExplanation;
    private CheckersContainer _checkers;
    private IHaveCellPositionEvent _cellEvent;
    private Transform _whiteTeam;
    private Transform _blackTeam;
    private Vector3Int _boardOrigin;
    private IDisposable _selection;
    private Move _animatedMove;
    private float _animationTime;
    private float _botTime;
    private bool _isPaused;

    public bool IsPaused => _isPaused;
    public bool NeedsRoute { get; private set; }
    public string BotNotice { get; private set; }
    public bool CanUndo => _animatedMove == null && _session.MoveCount > 0;
    internal bool CanPlay => !_isPaused && _animatedMove == null && !_session.IsGameOver &&
        _session.GameState.SideToMove == Side.White;

    internal bool TryPlay(IReadOnlyList<Position> path)
    {
        if (!CanPlay)
            return false;

        foreach (Move move in _session.LegalMoves)
        {
            if (move.Matches(path))
            {
                StartMove(move);
                return true;
            }
        }

        return false;
    }

    [Inject]
    private void Construct(GameSession session, CheckersBot bot, CheckersContainer checkers,
        IHaveCellPositionEvent cellEvent)
    {
        _session = session;
        _bot = bot;
        _checkers = checkers;
        _cellEvent = cellEvent;
    }

    public void SetBoard(Transform whiteTeam, Transform blackTeam, Vector3Int boardOrigin)
    {
        _whiteTeam = whiteTeam;
        _blackTeam = blackTeam;
        _boardOrigin = boardOrigin;
    }

    public void Initialize()
    {
        _checkers.Initialize(_whiteTeam, _blackTeam, _boardOrigin);
        _checkers.Sync(_session.GameState.Board);
        _selection = _cellEvent.SelectedCellPosition.Subscribe(SelectCell);
    }

    public void Dispose()
    {
        _selection?.Dispose();
    }

    public void Tick()
    {

        if (_isPaused || _session.IsGameOver)
            return;

        if (_animatedMove != null)
        {
            AnimateMove();
            return;
        }

        if (_session.GameState.SideToMove == Side.White)
            return;

        _botTime -= Time.unscaledDeltaTime;
        if (_botTime <= 0f && _session.LegalMoves.Count > 0)
        {
            Board board = _session.GameState.Board;
            Move move = _bot.ChooseMove(board, _session.LegalMoves, out _chosenBotExplanation);
            BotNotice = null;
            StartMove(move);
        }
    }

    private void ResetBotTurn()
    {
        _chosenBotExplanation = null;
        BotNotice = null;
        _botTime = 0.25f;
    }

    public void Restart()
    {
        ResetBotTurn();
        _session.Reset();
        _animatedMove = null;
        _isPaused = false;
        ClearSelection();
        _checkers.Sync(_session.GameState.Board);
    }

    public void TogglePause()
        => _isPaused = !_isPaused;

    public void Undo()
    {
        if (CanUndo == false)
            return;

        ResetBotTurn();
        _session.UndoMove();
        if (_session.GameState.SideToMove == Side.Black)
            _session.UndoMove();

        ClearSelection();
        _checkers.Sync(_session.GameState.Board);
    }

    public string GetStatus()
    {
        if (_isPaused)
            return "Пауза";
        if (_session.IsDraw)
            return "Ничья";
        if (_session.Winner.HasValue)
            return _session.Winner.Value == Side.White ? "Вы победили" : "Бот победил";
        if (_selectedPath.Count > 1)
            return "Продолжите взятие";

        return _session.GameState.SideToMove == Side.White ? "Ваш ход" : "Ход бота";
    }

    public bool TryGetSelection(out Position position)
    {
        if (_selectedPath.Count == 0)
        {
            position = default;
            return false;
        }

        position = _selectedPath[0];
        return true;
    }

    public void GetMoveHints(Dictionary<Position, string> hints, HashSet<Position> finalCells)
    {
        hints.Clear();
        finalCells.Clear();
        foreach (Move move in _session.LegalMoves)
        {
            if (_selectedPath.Count == 0 || MatchesSelection(move) == false)
                continue;

            int finalIndex = move.Path.Count - 1;
            finalCells.Add(move.Path[finalIndex]);
            for (int index = _selectedPath.Count; index <= finalIndex; index++)
            {
                Position cell = move.Path[index];
                if (move.Captures.Count == 0)
                    continue;

                string step = index.ToString();
                if (hints.TryGetValue(cell, out string steps) == false)
                    hints.Add(cell, step);
                else if (Array.IndexOf(steps.Split('/'), step) < 0)
                    hints[cell] = steps + "/" + step;
            }
        }
    }

    public void GetRequiredCaptureStarts(HashSet<Position> positions)
    {
        positions.Clear();
        foreach (Move move in _session.LegalMoves)
            if (move.Captures.Count > 0)
                positions.Add(move.Path[0]);
    }

    private void SelectCell(Vector3Int cell)
    {
        if (!CanPlay)
            return;

        Position position = _checkers.GetPosition(cell);
        Board board = _session.GameState.Board;
        if (board.IsPlayableCell(position) == false)
            return;

        if (_selectedPath.Count > 0 && TrySelectDestination(position))
            return;

        Piece? piece = board.GetPiece(position);
        if (piece.HasValue && piece.Value.Side == Side.White)
        {
            ClearSelection();
            _selectedPath.Add(position);
        }
        else if (_selectedPath.Count <= 1)
            ClearSelection();
    }

    private bool TrySelectDestination(Position position)
    {
        Move destination = null;
        Move nextStep = null;
        int endings = 0;
        foreach (Move move in _session.LegalMoves)
        {
            if (MatchesSelection(move) == false)
                continue;

            if (move.Path[move.Path.Count - 1].Equals(position))
            {
                destination = move;
                endings++;
            }

            if (move.Path[_selectedPath.Count].Equals(position))
                nextStep = move;
        }

        if (endings == 1)
        {
            StartMove(destination);
            return true;
        }

        if (nextStep != null)
        {
            _selectedPath.Add(position);
            NeedsRoute = false;
            return true;
        }

        if (endings == 0)
            return false;

        NeedsRoute = true;
        return true;
    }


    private bool MatchesSelection(Move move)
    {
        if (move.Path.Count <= _selectedPath.Count)
            return false;

        for (int index = 0; index < _selectedPath.Count; index++)
            if (move.Path[index].Equals(_selectedPath[index]) == false)
                return false;

        return true;
    }

    private void StartMove(Move move)
    {
        ClearSelection();
        _animatedMove = move;
        _animationTime = 0f;
    }

    private void AnimateMove()
    {
        _animationTime += Time.unscaledDeltaTime * 3.5f;
        int lastStep = _animatedMove.Path.Count - 1;
        if (_animationTime >= lastStep)
        {
            if (_session.TryApplyMove(_animatedMove.Path) && _chosenBotExplanation != null)
                BotNotice = CloudMoveProtocol.FormatMoveNotice(_animatedMove, _chosenBotExplanation);

            _chosenBotExplanation = null;
            _checkers.Sync(_session.GameState.Board);
            _animatedMove = null;
            _botTime = 0.25f;
            return;
        }

        Checker checker = _checkers.GetChecker(_animatedMove.Path[0]);
        int step = (int)_animationTime;
        Vector3 from = _checkers.GetWorldPosition(checker, _animatedMove.Path[step]);
        Vector3 to = _checkers.GetWorldPosition(checker, _animatedMove.Path[step + 1]);
        checker.transform.position = Vector3.Lerp(from, to, _animationTime - step);

        Piece piece = _session.GameState.Board.GetPiece(_animatedMove.Path[0]).Value;
        int promotionRow = piece.Side == Side.White ? 7 : 0;
        for (int index = 1; index <= step; index++)
            if (_animatedMove.Path[index].Row == promotionRow)
                _checkers.SetKind(checker, PieceKind.King);
    }

    private void ClearSelection()
        {
        _selectedPath.Clear();
        NeedsRoute = false;
    }
}
