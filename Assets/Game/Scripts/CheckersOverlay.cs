using System;
using System.Collections.Generic;
using R3;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using Zenject;

public class CheckersOverlay : MonoBehaviour, IInitializable, IDisposable
{
    private readonly Dictionary<Position, string> _captureSteps = new Dictionary<Position, string>();
    private readonly HashSet<Position> _finalCells = new HashSet<Position>();

    private readonly HashSet<Position> _requiredCaptureStarts = new HashSet<Position>();

    private CheckersView _view;
    [Inject] private MoveHistoryPanel _historyPanel;
    private GameSession _session;
    private CheckersContainer _checkers;
    private ICellConverter _cellConverter;
    private Camera _camera;
    private IHaveMouseEvent _pointerEvent;
    private IDisposable _pointerSubscription;

    private GameHud _hud;
#if UNITY_WEBGL && !UNITY_EDITOR
    private WebVoiceInput _voiceInput;
#endif

    [Inject]
    private void Construct(CheckersView view, GameSession session, CheckersContainer checkers,
        ICellConverter cellConverter, Camera camera, IHaveMouseEvent pointerEvent)
    {
        _view = view;
        _session = session;
        _checkers = checkers;
        _cellConverter = cellConverter;
        _camera = camera;
        _pointerEvent = pointerEvent;
    }

    public void Initialize()
        => _pointerSubscription = _pointerEvent.PositionChanged.Subscribe(HandlePress);

    public void Dispose()
    {
        _pointerSubscription?.Dispose();
        _hud?.Dispose();
    }

    private void OnDisable()
    {
        _hud?.Hide();
#if UNITY_WEBGL && !UNITY_EDITOR
        _voiceInput?.Dispose();
        _voiceInput = null;
#endif
    }

    private void LateUpdate()
    {
        if (_session == null)
            return;

#if UNITY_WEBGL && !UNITY_EDITOR
        _voiceInput ??= new WebVoiceInput(_view, _session);
        _voiceInput.Update();
#endif
        _hud ??= new GameHud(transform, "Game overlay", 100);
        _hud.Begin();
        if (_session.IsGameOver)
            DrawResult();
        else if (_view.TryGetSelection(out Position selected))
            DrawSelection(selected);
        if (!string.IsNullOrEmpty(_view.BotNotice))
            DrawBotNotice(_view.BotNotice);
        _hud.End();
    }

    private void DrawBotNotice(string message)
    {
        Rect safe = Screen.safeArea;
        float width = Mathf.Min(560f, safe.width - 16f);
        var panel = new Rect(safe.center.x - width / 2f, Screen.height - safe.yMin - 120f, width, 112f);
        _hud.Fill(panel, new Color(0.09f, 0.13f, 0.18f, 0.94f), 10f);
        var label = _hud.Label(new Rect(panel.x + 10f, panel.y + 4f, panel.width - 20f, panel.height - 8f),
            message, 16f, false, wrapping: TextWrappingModes.Normal);
        label.overflowMode = TextOverflowModes.Ellipsis;
    }

    private void DrawSelection(Position selected)
    {
        _view.GetMoveHints(_captureSteps, _finalCells);
        bool hasMoves = _finalCells.Count > 0;

        foreach (KeyValuePair<Position, string> step in _captureSteps)
        {
            if (_finalCells.Contains(step.Key) == false)
                DrawMarker(step.Key, step.Value, new Color(0.17f, 0.38f, 0.57f));
        }

        foreach (Position cell in _finalCells)
        {
            _captureSteps.TryGetValue(cell, out string step);
            DrawMarker(cell, step ?? string.Empty, new Color(0.12f, 0.50f, 0.31f));
        }

        if (!TryProject(selected, out Vector2 point, out float size))
            return;

        if (!_finalCells.Contains(selected))
        {
            Color color = hasMoves ? new Color(0.83f, 0.58f, 0.19f) : new Color(0.59f, 0.19f, 0.17f);
            Rect indicator = new Rect(point.x - size * 0.22f, point.y + size * 0.36f, size * 0.44f, 4f);
            _hud.Fill(indicator, color, 2f);
        }

        if (!hasMoves)
        {
            _view.GetRequiredCaptureStarts(_requiredCaptureStarts);
            foreach (Position cell in _requiredCaptureStarts)
                DrawRequiredCapture(cell);

            string message = _requiredCaptureStarts.Count == 0
                ? "Нет доступных ходов" : "Обязательное взятие: выберите отмеченную шашку";
            DrawNotice(point, size, message);
        }
        else if (_view.NeedsRoute)
            DrawNotice(point, size, "Выберите первую клетку маршрута");
    }

    private void DrawRequiredCapture(Position cell)
    {
        if (!TryProject(cell, out Vector2 point, out float size))
            return;

        float radius = size * 0.20f;
        Rect marker = new Rect(point.x - radius, point.y - size * 0.50f - radius, radius * 2f, radius * 2f);
        _hud.Fill(marker, new Color(0.64f, 0.25f, 0.03f), radius);
        _hud.Label(marker, "!", Mathf.Clamp(Mathf.RoundToInt(size * 0.26f), 10, 21));
    }

    private void DrawMarker(Position cell, string label, Color color)
    {
        if (!TryProject(cell, out Vector2 point, out float size))
            return;

        float radius = label.Length == 0 ? size * 0.13f : size * 0.25f;
        Rect disc = new Rect(point.x - radius, point.y - radius, radius * 2f, radius * 2f);
        _hud.Fill(disc, new Color(0.97f, 0.97f, 0.91f), radius);
        if (radius > 2f)
            _hud.Fill(new Rect(disc.x + 2f, disc.y + 2f, disc.width - 4f, disc.height - 4f), color, radius - 2f);

        if (label.Length > 0)
        {
            _hud.Label(disc, label, Mathf.Clamp(Mathf.RoundToInt(size * (label.Length > 2 ? 0.18f : 0.27f)), 9, 22));
        }
    }

    private void DrawNotice(Vector2 point, float size, string message)
    {
        var background = _hud.Fill(default, new Color(0.10f, 0.12f, 0.15f, 0.94f), 6f);
        var label = _hud.Label(default, message, 13f, wrapping: TextWrappingModes.Normal);
        float width = Mathf.Min(Screen.width, label.GetPreferredValues(message).x + 24f);
        float textWidth = Mathf.Max(1f, width - 12f);
        float height = Mathf.Max(26f, label.GetPreferredValues(message, textWidth, float.PositiveInfinity).y + 8f);
        Rect rect = new Rect(Mathf.Clamp(point.x - width / 2f, 0f, Mathf.Max(0f, Screen.width - width)),
            Mathf.Max(0f, point.y - size * 0.60f - height - 2f), width, height);
        GameHud.Place(background.rectTransform, rect);
        GameHud.Place(label.rectTransform, new Rect(rect.x + 6f, rect.y, textWidth, rect.height));
    }

    private void DrawResult()
    {
        Rect panel = GetResultPanel();
        _hud.Fill(new Rect(0f, 0f, Screen.width, Screen.height), new Color(0.04f, 0.06f, 0.08f, 0.55f), 0f);
        _hud.Fill(panel, new Color(0.11f, 0.15f, 0.18f), 14f);
        string result = _session.IsDraw ? "Ничья" : _session.Winner == Side.White ? "Победа" : "Поражение";
        _hud.Label(new Rect(panel.x + 12f, panel.y + 12f, panel.width - 24f, 62f), result, 29f);

        Rect restart = GetRestartButton(panel);
        _hud.Fill(restart, new Color(0.18f, 0.50f, 0.35f), 8f);
        _hud.Label(restart, "Начать заново", 16f);
        Rect menu = GetMenuButton(panel);
        _hud.Fill(menu, new Color(0.24f, 0.29f, 0.34f), 8f);
        _hud.Label(menu, "В меню", 16f);
    }

    private void HandlePress(Vector2 screenPosition)
    {
        if (_session.IsGameOver == false || _historyPanel.BlocksPointer(screenPosition))
            return;

        Vector2 pointer = new Vector2(screenPosition.x, Screen.height - screenPosition.y);
        Rect panel = GetResultPanel();
        if (GetRestartButton(panel).Contains(pointer))
            _view.Restart();
        else if (GetMenuButton(panel).Contains(pointer))
            SceneManager.LoadScene("MainMenu");
    }

    private Rect GetResultPanel()
    {
        Rect safeArea = Screen.safeArea;
        float width = Mathf.Min(350f, Mathf.Max(1f, safeArea.width - 24f));
        return new Rect(safeArea.center.x - width / 2f, Screen.height - safeArea.center.y - 73f, width, 146f);
    }

    private Rect GetRestartButton(Rect panel)
        => new Rect(panel.x + 12f, panel.y + 82f, (panel.width - 32f) / 2f, 46f);

    private Rect GetMenuButton(Rect panel)
        => new Rect(panel.center.x + 4f, panel.y + 82f, (panel.width - 32f) / 2f, 46f);

    private bool TryProject(Position position, out Vector2 point, out float size)
    {
        Vector3Int cell = _checkers.GetCell(position);
        Vector3 center = _camera.WorldToScreenPoint(_cellConverter.CellToWorld(cell));
        Vector3 right = _camera.WorldToScreenPoint(_cellConverter.CellToWorld(cell + Vector3Int.right));
        Vector3 up = _camera.WorldToScreenPoint(_cellConverter.CellToWorld(cell + Vector3Int.up));
        point = new Vector2(center.x, Screen.height - center.y);
        size = Mathf.Clamp(Mathf.Min(Vector2.Distance(center, right), Vector2.Distance(center, up)), 16f, 80f);
        return center.z > 0f;
    }

}
