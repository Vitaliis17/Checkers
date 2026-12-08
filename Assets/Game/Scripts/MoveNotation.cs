using System.Text;

public class MoveNotation
{
    public string FormatMove(SavedMove move)
    {
        if (move == null || move.path == null)
            return "Ход недоступен";

        bool player = move.side == (int)Side.White + 1;
        return move.number + ". " + (player ? "Вы · белые" : "Бот · чёрные") + "\n" + FormatPath(move);
    }

    private string FormatPath(SavedMove move)
    {
        StringBuilder text = new StringBuilder();
        foreach (int encoded in move.path)
        {
            if (text.Length > 0)
                text.Append(move.isCapture ? '×' : '–');

            int cell = encoded - 1;
            text.Append((char)('a' + cell % 8));
            text.Append(cell / 8 + 1);
        }
        return text.ToString();
    }
}
