using System;
using System.Collections.Generic;

[Serializable]
public class ActiveGameSave
{
    public int version;
    public string gameId;
    public string savedAtUtc;
    public int initialSideToMove;
    public SavedPiece[] initialPieces;
    public int sideToMove;
    public SavedPiece[] pieces;
    public SavedMove[] moves;
    public int result;
    public int gameNumber;
}

[Serializable]
public class SavedPiece
{
    public int column;
    public int row;
    public int side;
    public int kind;
}

[Serializable]
public class SavedMove
{
    public int number;
    public int side;
    public int[] path;
    public bool isCapture;
    public int[] captures;
    public bool crowned;
}

public interface IActiveGameStore
{
    ActiveGameSave Read();
    bool Write(ActiveGameSave save);
    bool Delete();
    bool PreserveInvalid();
    bool Archive(ActiveGameSave save);
    IReadOnlyList<ActiveGameSave> ReadArchive();
}
