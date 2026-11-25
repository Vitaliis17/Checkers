using System;
using System.Collections.Generic;

public class RandomBot
{
    private readonly Random _random = new Random();

    public Move ChooseMove(IReadOnlyList<Move> legalMoves)
        => legalMoves.Count == 0 ? null : legalMoves[_random.Next(legalMoves.Count)];
}
