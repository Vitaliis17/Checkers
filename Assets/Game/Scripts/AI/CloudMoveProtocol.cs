using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace Checkers.AI
{
    internal static class CloudMoveProtocol
    {
        public static string CreatePrompt(Board board, IReadOnlyList<Move> moves)
        {
            var prompt = new StringBuilder(
                "Ты играешь за чёрных в русские шашки. Выбери один ход из списка. " +
                "Верни только JSON вида {\"move\":1,\"explanation\":\"Краткая причина на русском\"}. " +
                "Объясни, какую пользу даёт выбранный ход в этой позиции. Назови конкретную причину одним предложением до 100 символов. " +
                "Фигуры: w — белая шашка, W — белая дамка, b — чёрная шашка, B — чёрная дамка.\nПозиция:");
            for (int row = 0; row < 8; row++)
            {
                for (int column = 0; column < 8; column++)
                {
                    var position = new Position(column, row);
                    Piece? piece = board.GetPiece(position);
                    if (!piece.HasValue)
                        continue;

                    char symbol = piece.Value.Side == Side.White ? 'w' : 'b';
                    prompt.Append(' ').Append(piece.Value.Kind == PieceKind.King ? char.ToUpperInvariant(symbol) : symbol);
                    AppendCell(prompt, position);
                }
            }

            prompt.Append("\nДопустимые ходы (весь маршрут):\n");
            for (int index = 0; index < moves.Count; index++)
            {
                Move move = moves[index];
                prompt.Append(index + 1).Append(") ");
                AppendPath(prompt, move, move.Captures.Count == 0 ? "-" : "x");

                prompt.AppendLine();
            }

            return prompt.ToString();
        }

        public static bool TryReadMove(string response, int moveCount, out int index, out string explanation)
        {
            index = -1;
            explanation = null;
            string json = response.Trim();
            if (json.StartsWith("```", StringComparison.Ordinal) && json.EndsWith("```", StringComparison.Ordinal))
            {
                int lineEnd = json.IndexOf('\n');
                if (lineEnd < 0 || lineEnd >= json.Length - 3)
                    return false;

                json = json.Substring(lineEnd + 1, json.Length - lineEnd - 4).Trim();
            }

            if (!json.StartsWith("{", StringComparison.Ordinal) || !json.EndsWith("}", StringComparison.Ordinal))
                return false;

            MoveChoice choice;
            try
            {
                choice = JsonUtility.FromJson<MoveChoice>(json);
            }
            catch (ArgumentException)
            {
                return false;
            }

            if (choice == null || choice.move < 1 || choice.move > moveCount)
                return false;

            index = choice.move - 1;
            string reason = choice.explanation?.Replace('\r', ' ').Replace('\n', ' ').Trim();
            explanation = string.IsNullOrEmpty(reason)
                ? "ИИ не указал причину."
                : reason.Length > 120 ? reason.Substring(0, 120) + "…" : reason;
            return true;
        }

        public static string FormatMoveNotice(Move move, string explanation)
        {
            var notice = new StringBuilder("Ход чёрных  ");
            AppendPath(notice, move, " → ");
            return notice.Append('\n').Append(explanation).ToString();
        }

        private static void AppendPath(StringBuilder text, Move move, string separator)
        {
            AppendCell(text, move.Path[0]);
            for (int step = 1; step < move.Path.Count; step++)
            {
                text.Append(separator);
                AppendCell(text, move.Path[step]);
            }
        }

        private static void AppendCell(StringBuilder text, Position cell)
            => text.Append((char)('a' + cell.Column)).Append(cell.Row + 1);
    }
}