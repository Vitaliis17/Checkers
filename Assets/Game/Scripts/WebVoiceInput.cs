#if UNITY_WEBGL && !UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;

internal sealed class WebVoiceInput : IDisposable
{
    private readonly CheckersView _view;
    private readonly GameSession _session;
    private IReadOnlyList<Move> _turnMoves;
    private Move _pending;
    private bool _enabled;

    public WebVoiceInput(CheckersView view, GameSession session)
    {
        _view = view;
        _session = session;
        CheckersVoiceMount();
    }

    public void Update()
    {
        bool enabled = _view.CanPlay;
        if (enabled != _enabled || !ReferenceEquals(_turnMoves, _session.LegalMoves))
        {
            _enabled = enabled;
            _turnMoves = _session.LegalMoves;
            _pending = null;
            CheckersVoiceReset(enabled ? 1 : 0);
        }

        if (!enabled)
            return;

        IntPtr message = CheckersVoicePoll();
        if (message == IntPtr.Zero)
            return;

        string command;
        try
        {
            command = Marshal.PtrToStringUTF8(message);
        }
        finally
        {
            CheckersVoiceFree(message);
        }

        if (command == "confirm")
        {
            if (_pending != null && _view.TryPlay(_pending.Path))
                CheckersVoicePresent("Ход выполнен.", 0);
            _pending = null;
        }
        else if (command.StartsWith("speech:", StringComparison.Ordinal))
            Preview(command.Substring(7));
    }

    private void Preview(string speech)
    {
        _pending = null;
        if (!VoiceMoveParser.TryParse(speech, out List<Position> path))
        {
            CheckersVoicePresent("Скажите, например: «с цэ три на дэ четыре».", 0);
            return;
        }

        if (!VoiceMoveParser.TryResolve(_turnMoves, path, out _pending, out bool ambiguous))
        {
            CheckersVoicePresent(ambiguous
                ? "Назовите все промежуточные клетки взятия."
                : "Этот ход сейчас недоступен. Попробуйте снова.", 0);
            return;
        }

        var route = new StringBuilder();
        foreach (Position cell in _pending.Path)
        {
            if (route.Length > 0)
                route.Append(" → ");
            route.Append((char)('a' + cell.Column)).Append(cell.Row + 1);
        }

        CheckersVoicePresent(route.ToString(), 1);
    }

    public void Dispose() => CheckersVoiceUnmount();

    [DllImport("__Internal")] private static extern void CheckersVoiceMount();
    [DllImport("__Internal")] private static extern void CheckersVoiceReset(int enabled);
    [DllImport("__Internal")] private static extern void CheckersVoicePresent(string text, int canConfirm);
    [DllImport("__Internal")] private static extern IntPtr CheckersVoicePoll();
    [DllImport("__Internal")] private static extern void CheckersVoiceFree(IntPtr message);
    [DllImport("__Internal")] private static extern void CheckersVoiceUnmount();
}
#endif
