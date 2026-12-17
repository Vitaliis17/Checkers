using System.Collections.Generic;
using System.Text.RegularExpressions;

internal static class VoiceMoveParser
{
    private static readonly Regex Tokens = new Regex(@"[a-zа-яё]+|[0-9]+",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    private static readonly Dictionary<string, int> Columns = new Dictionary<string, int>
    {
        ["a"] = 0, ["а"] = 0, ["эй"] = 0,
        ["b"] = 1, ["б"] = 1, ["бэ"] = 1, ["бе"] = 1, ["би"] = 1,
        ["c"] = 2, ["с"] = 2, ["ц"] = 2, ["це"] = 2, ["цэ"] = 2, ["си"] = 2,
        ["d"] = 3, ["д"] = 3, ["дэ"] = 3, ["де"] = 3, ["ди"] = 3,
        ["e"] = 4, ["е"] = 4, ["э"] = 4, ["и"] = 4,
        ["f"] = 5, ["ф"] = 5, ["эф"] = 5, ["еф"] = 5,
        ["g"] = 6, ["г"] = 6, ["гэ"] = 6, ["ге"] = 6, ["джи"] = 6,
        ["h"] = 7, ["х"] = 7, ["аш"] = 7, ["ха"] = 7, ["эйч"] = 7
    };

    private static readonly Dictionary<string, int> Rows = new Dictionary<string, int>
    {
        ["1"] = 0, ["один"] = 0, ["одна"] = 0,
        ["2"] = 1, ["два"] = 1, ["две"] = 1,
        ["3"] = 2, ["три"] = 2, ["4"] = 3, ["четыре"] = 3,
        ["5"] = 4, ["пять"] = 4, ["6"] = 5, ["шесть"] = 5,
        ["7"] = 6, ["семь"] = 6, ["8"] = 7, ["восемь"] = 7
    };

    public static bool TryParse(string speech, out List<Position> path)
    {
        path = new List<Position>();
        if (string.IsNullOrWhiteSpace(speech) || speech.Length > 300)
            return false;

        MatchCollection words = Tokens.Matches(speech.ToLowerInvariant());
        for (int index = 0; index < words.Count; index++)
        {
            string word = words[index].Value;
            if (Columns.TryGetValue(word, out int column) && index + 1 < words.Count &&
                Rows.TryGetValue(words[index + 1].Value, out int row))
            {
                path.Add(new Position(column, row));
                index++;
            }
            else if (!IsConnector(word))
                return false;
        }

        return path.Count >= 2;
    }

    public static bool TryResolve(IReadOnlyList<Move> moves, IReadOnlyList<Position> path,
        out Move selected, out bool ambiguous)
    {
        selected = null;
        ambiguous = false;
        foreach (Move move in moves)
        {
            bool matches = path.Count == 2
                ? move.Path[0].Equals(path[0]) && move.Path[move.Path.Count - 1].Equals(path[1])
                : move.Matches(path);
            if (!matches)
                continue;

            if (selected != null)
            {
                selected = null;
                ambiguous = true;
                return false;
            }

            selected = move;
        }

        return selected != null;
    }

    private static bool IsConnector(string word)
        => word == "с" || word == "из" || word == "на" || word == "в" || word == "через" ||
           word == "потом" || word == "затем" || word == "ход" || word == "клетку" ||
           word == "клетки" || word == "x" || word == "х";
}
