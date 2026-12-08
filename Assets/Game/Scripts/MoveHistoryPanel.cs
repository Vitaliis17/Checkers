using System;
using R3;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using Zenject;

public class MoveHistoryPanel : MonoBehaviour, IInitializable, IDisposable
{
    private readonly MoveNotation _notation = new MoveNotation();
    private GameSession _session;
    private IHaveMouseEvent _pointer;
    private IDisposable _subscription;
    private LazyInject<CheckersView> _view;
    private bool _isOpen;
    private int _page;
    private Guid _openGameId;

    private bool IsOpen => _isOpen && _openGameId == _session.GameId && !_session.IsGameOver;

    public void SetUndoView(LazyInject<CheckersView> view)
        => _view = view;

    private GameHud _hud;

    [Inject]
    private void Construct(GameSession session, IHaveMouseEvent pointer)
    {
        _session = session;
        _pointer = pointer;
    }

    public void Initialize()
        => _subscription = _pointer.PositionChanged.Subscribe(HandlePress);

    public void Dispose()
    {
        _subscription?.Dispose();
        _hud?.Dispose();
    }

    private void OnDisable() => _hud?.Hide();

    public bool BlocksPointer(Vector2 screenPoint)
    {
        Vector2 point = ToGuiPoint(screenPoint);
        return IsOpen ||
            (!_session.IsGameOver && GetToggle().Contains(point));
    }

    private void HandlePress(Vector2 screenPoint)
    {
        Vector2 point = ToGuiPoint(screenPoint);
        if (!_session.IsGameOver && GetToggle().Contains(point))
        {
            _isOpen = !IsOpen;
            _openGameId = _session.GameId;
            _page = GetLastPage();
            return;
        }

        if (!IsOpen)
            return;

        Rect panel = GetPanel();
        if (GetPageButton(panel, false).Contains(point))
        {
            _page = Mathf.Max(0, _page - 1);
            return;
        }
        if (GetPageButton(panel, true).Contains(point))
        {
            _page = Mathf.Min(GetLastPage(), _page + 1);
            return;
        }

        if (IsOpen && GetGameMenuButton(panel).Contains(point))
        {
            SceneManager.LoadScene("MainMenu");
            return;
        }

        if (IsOpen && GetUndoButton(panel).Contains(point))
        {
            _view.Value.Undo();
            _page = GetLastPage();
            return;
        }

    }

    private void LateUpdate()
    {
        if (_session == null)
            return;

        _hud ??= new GameHud(transform, "Move history", 101);
        _hud.Begin();
        if (IsOpen)
            DrawPanel();

        if (!_session.IsGameOver)
            DrawToggle(IsOpen ? "×" : "≡");
        _hud.End();
    }

    private void DrawToggle(string label)
    {
        Rect toggle = GetToggle();
        _hud.Fill(toggle, new Color(0.035f, 0.035f, 0.04f), 7f);
        _hud.Label(toggle, label, 18f);
    }

    private void DrawPanel()
    {
        _hud.Fill(new Rect(0f, 0f, Screen.width, Screen.height), new Color(0f, 0f, 0f, 0.26f), 0f);
        Rect panel = GetPanel();
        _hud.Fill(panel, new Color(0.10f, 0.12f, 0.15f), 10f);
        _hud.Label(new Rect(panel.x + 12f, panel.y + 8f, panel.width - 24f, 28f), "История ходов", 18f);
        DrawPageButton(GetUndoButton(panel), "Отменить ход", _view.Value.CanUndo);
        DrawPageButton(GetGameMenuButton(panel), "В меню", true);

        int pageSize = GetPageSize();
        int page = Mathf.Clamp(_page, 0, GetLastPage());
        int start = page * pageSize;
        int total = _session.MoveHistory.Count;
        int count = Mathf.Min(pageSize, total - start);
        if (count == 0)
        {
            string empty = "Ходов пока нет";
            _hud.Label(new Rect(panel.x + 12f, panel.y + 70f, panel.width - 24f, 32f), empty, 12f, bold: false, alignment: TextAlignmentOptions.Left, wrapping: TextWrappingModes.Normal);
        }

        for (int row = 0; row < count; row++)
        {
            int index = start + row;
            Rect rect = GetRowRect(panel, row);
            SavedMove move = _session.MoveHistory[index];
            if (move == null || move.path == null)
                continue;
            bool player = move.side == (int)Side.White + 1;
            _hud.Fill(rect, player ? new Color(0.16f, 0.33f, 0.31f) : new Color(0.25f, 0.25f, 0.36f), 5f);
            Rect label = new Rect(rect.x + 8f, rect.y, rect.width - 16f, rect.height);
            _hud.Label(label, _notation.FormatMove(move), 12f, bold: false, alignment: TextAlignmentOptions.Left, wrapping: TextWrappingModes.Normal);
        }

        if (GetLastPage() == 0)
            return;

        DrawPageButton(GetPageButton(panel, false), "‹", page > 0);
        DrawPageButton(GetPageButton(panel, true), "›", page < GetLastPage());
        _hud.Label(new Rect(panel.x, panel.yMax - 36f, panel.width, 30f),
            (page + 1) + " / " + (GetLastPage() + 1), 14f);
    }

    private void DrawPageButton(Rect rect, string label, bool enabled)
    {
        _hud.Fill(rect, enabled ? new Color(0.30f, 0.35f, 0.41f) : new Color(0.19f, 0.21f, 0.24f), 5f);
        _hud.Label(rect, label, 14f);
    }

    private int GetPageSize()
        => Mathf.Max(1, Mathf.FloorToInt((GetPanel().height - 110f) / 46f));

    private int GetLastPage()
        => Mathf.Max(0, ((_session.MoveHistory.Count) - 1) / GetPageSize());

    private Vector2 ToGuiPoint(Vector2 point)
        => new Vector2(point.x, Screen.height - point.y);

    private Rect GetToggle()
    {
        Rect safe = Screen.safeArea;
        return new Rect(safe.xMax - 50f, Screen.height - safe.yMax + 10f, 40f, 40f);
    }

    private Rect GetPanel()
    {
        Rect safe = Screen.safeArea;
        float width = Mathf.Min(345f, safe.width - 20f);
        return new Rect(safe.xMax - width - 10f, GetToggle().yMax + 8f, width, Mathf.Max(140f, safe.height - 70f));
    }

    private Rect GetUndoButton(Rect panel)
        => new Rect(panel.x + 10f, panel.y + 36f, (panel.width - 28f) / 2f, 28f);

    private Rect GetGameMenuButton(Rect panel)
        => new Rect(panel.center.x + 4f, panel.y + 36f, (panel.width - 28f) / 2f, 28f);

    private Rect GetRowRect(Rect panel, int row)
        => new Rect(panel.x + 10f, panel.y + 68f + row * 46f, panel.width - 20f, 42f);

    private Rect GetPageButton(Rect panel, bool next)
        => new Rect(next ? panel.xMax - 56f : panel.x + 12f, panel.yMax - 36f, 44f, 28f);

}
