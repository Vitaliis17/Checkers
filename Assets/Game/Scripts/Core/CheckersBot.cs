using System;
using System.Collections.Generic;
using Zenject;

public sealed class CheckersBot
{
    private const int WinScore = 100000;
    private readonly CheckersRules _rules;

    [Inject]
    public CheckersBot(CheckersRules rules)
    {
        _rules = rules;
    }

    public Move ChooseMove(Board board, IReadOnlyList<Move> moves, out string explanation)
    {
        Board next = board.Clone();
        Board replyBoard = board.Clone();
        Move bestMove = null;
        int bestScore = int.MinValue;
        int bestLoss = int.MaxValue;
        int safeMoves = 0;
        bool wins = false;
        Move bestReply = null;
        (Move Move, Move Reply, int Score, int Loss) alternative = (null, null, int.MinValue, int.MaxValue);
        (Move Move, Move Reply) risky = (null, null);

        foreach (Move move in moves)
        {
            next.CopyFrom(board);
            move.ApplyTo(next);
            IReadOnlyList<Move> replies = _rules.GetLegalMoves(next, Side.White);
            int score = WinScore;
            int maxLoss = 0;
            Move worstReply = null;
            Move strongestCapture = null;
            foreach (Move reply in replies)
            {
                if (reply.Captures.Count > maxLoss)
                {
                    maxLoss = reply.Captures.Count;
                    strongestCapture = reply;
                }
                replyBoard.CopyFrom(next);
                reply.ApplyTo(replyBoard);
                int replyScore = _rules.GetLegalMoves(replyBoard, Side.Black).Count == 0
                    ? -WinScore
                    : Evaluate(replyBoard);
                if (replyScore < score)
                {
                    score = replyScore;
                    worstReply = reply;
                }
            }

            if (maxLoss == 0)
                safeMoves++;
            else if (risky.Move == null)
                risky = (move, strongestCapture);

            if (bestMove == null || IsBetter(score, maxLoss, bestScore, bestLoss))
            {
                alternative = (bestMove, bestReply, bestScore, bestLoss);
                bestMove = move;
                bestScore = score;
                bestLoss = maxLoss;
                bestReply = worstReply;
                wins = replies.Count == 0;
            }
            else if (alternative.Move == null || IsBetter(score, maxLoss, alternative.Score, alternative.Loss))
                alternative = (move, worstReply, score, maxLoss);
        }

        explanation = bestMove == null ? null : Explain(bestReply, alternative, risky,
            safeMoves, bestLoss, bestScore, wins);
        return bestMove;
    }

    private static bool IsBetter(int score, int loss, int otherScore, int otherLoss)
        => score > otherScore || (score == otherScore && loss < otherLoss);

    private static int Evaluate(Board board)
    {
        int score = 0;
        for (int row = 0; row < 8; row++)
        for (int column = 0; column < 8; column++)
        {
            Piece? piece = board.GetPiece(new Position(column, row));
            if (!piece.HasValue)
                continue;

            bool black = piece.Value.Side == Side.Black;
            int center = Math.Min(column, 7 - column) + Math.Min(row, 7 - row);
            int value = piece.Value.Kind == PieceKind.King
                ? 300 + center
                : 100 + 2 * center + (black ? 7 - row : row);
            score += black ? value : -value;
        }

        return score;
    }

    private static string Explain(Move reply,
        (Move Move, Move Reply, int Score, int Loss) alternative, (Move Move, Move Reply) risky,
        int safeMoves, int loss, int score, bool wins)
    {
        if (wins)
            return "Я закрываю партию этим ходом. У белых больше нет хода.";

        if (alternative.Move == null)
        {
            string next = reply == null ? "" : $" Теперь посмотрим на ответ белых {Route(reply)}.";
            return "Здесь выбора нет: правила допускают только этот маршрут." + next;
        }

        if (safeMoves == 1 && loss == 0)
            return $"Сначала проверяю угрозы. На {Route(risky.Move)} белые ответят взятием {Route(risky.Reply)}. " +
                "Мой ход — единственный, который не даёт им взять фигуру сразу.";

        if (score == alternative.Score)
            return loss < alternative.Loss
                ? $"После {Route(alternative.Move)} белые могут взять больше фигур. При равной оценке я выбираю ход с меньшим риском."
                : $"Я сравнил этот ход с {Route(alternative.Move)}. После сильнейших ответов оценка одинакова, поэтому выбираю один из равноценных вариантов.";

        if (alternative.Score == -WinScore && score > -WinScore && alternative.Reply != null)
            return $"Если сыграть {Route(alternative.Move)}, после ответа {Route(alternative.Reply)} у чёрных не останется хода. Мой ход сохраняет возможность играть.";

        string threat = alternative.Reply == null ? "" : $" белые могут ответить {Route(alternative.Reply)}.";
        if (threat.Length > 0)
            return $"Смотрю на ход вперёд. После {Route(alternative.Move)}{threat} " +
                $"На мой ход возможен ответ {Route(reply)}, но даже после него позиция чёрных оценивается выше.";

        return "Я выбираю ход по позиции, которая остаётся после сильнейшего ответа белых.";
    }

    private static string Route(Move move)
    {
        var cells = new string[move.Path.Count];
        for (int i = 0; i < move.Path.Count; i++)
        {
            Position cell = move.Path[i];
            cells[i] = $"{(char)('a' + cell.Column)}{cell.Row + 1}";
        }

        return string.Join(move.Captures.Count > 0 ? "×" : "–", cells);
    }
}
