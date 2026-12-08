using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using Zenject;

public class ActiveGameJsonStore : IActiveGameStore
{
    private readonly string _path;
    private readonly string _archiveDirectory;

    [Inject]
    public ActiveGameJsonStore()
    {
        _path = Path.Combine(Application.persistentDataPath, "active-game.json");
        _archiveDirectory = Path.Combine(Application.persistentDataPath, "games");
    }

    public ActiveGameSave Read()
        => ReadFile(_path);

    public bool Write(ActiveGameSave save)
        => WriteFile(_path, save);

    public bool Archive(ActiveGameSave save)
    {
        if (!Guid.TryParseExact(save.gameId, "D", out Guid gameId) || save.result < 1 || save.result > 3)
            return false;

        string path = Path.Combine(_archiveDirectory, gameId.ToString("D") + ".json");
        ActiveGameSave existing = ReadFile(path);
        if (existing != null && existing.gameId == save.gameId && existing.result == save.result && existing.gameNumber > 0)
            return true;

        int lastNumber = 0;
        if (!TryReadArchive(out List<ActiveGameSave> games))
            return false;
        foreach (ActiveGameSave game in games)
            lastNumber = Math.Max(lastNumber, game.gameNumber);

        save.gameNumber = lastNumber + 1;
        return WriteFile(path, save);
    }

    public IReadOnlyList<ActiveGameSave> ReadArchive()
    {
        TryReadArchive(out List<ActiveGameSave> games);
        return games.AsReadOnly();
    }

    public bool PreserveInvalid()
    {
        try
        {
            if (!File.Exists(_path))
                return true;

            string backup = _path + ".invalid-" + Guid.NewGuid().ToString("N");
            File.Move(_path, backup);
            Debug.LogWarning("Сохранение не удалось восстановить. Оригинал сохранён в " + backup);
            return true;
        }
        catch (Exception error) when (error is IOException || error is UnauthorizedAccessException)
        {
            Debug.LogWarning("Автосохранение отключено: не удалось сохранить копию повреждённого файла. " + error.Message);
            return false;
        }
    }

    public bool Delete()
    {
        try
        {
            File.Delete(_path);
            File.Delete(_path + ".tmp");
            return true;
        }
        catch (Exception error) when (error is IOException || error is UnauthorizedAccessException)
        {
            Debug.LogWarning("Не удалось удалить сохранение: " + error.Message);
            return false;
        }
    }

    private bool TryReadArchive(out List<ActiveGameSave> games)
    {
        games = new List<ActiveGameSave>();
        try
        {
            if (Directory.Exists(_archiveDirectory))
            {
                foreach (string path in Directory.EnumerateFiles(_archiveDirectory, "*.json"))
                {
                    ActiveGameSave game = ReadFile(path);
                    if (game != null && game.version == 2 && game.result >= 1 && game.result <= 3 &&
                        game.gameNumber > 0 && game.moves != null)
                        games.Add(game);
                }
            }
            games.Sort((left, right) => right.gameNumber.CompareTo(left.gameNumber));
            return true;
        }
        catch (Exception error) when (error is IOException || error is UnauthorizedAccessException)
        {
            Debug.LogWarning("Не удалось прочитать архив: " + error.Message);
            return false;
        }
    }

    private ActiveGameSave ReadFile(string path)
    {
        try
        {
            FileInfo file = new FileInfo(path);
            if (!file.Exists || file.Length == 0 || file.Length > 1048576)
                return null;

            return JsonUtility.FromJson<ActiveGameSave>(File.ReadAllText(path));
        }
        catch (Exception error) when (error is IOException || error is UnauthorizedAccessException || error is ArgumentException)
        {
            Debug.LogWarning("Не удалось прочитать сохранение: " + error.Message);
            return null;
        }
    }

    private bool WriteFile(string path, ActiveGameSave save)
    {
        string temporaryPath = path + ".tmp";
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            string json = JsonUtility.ToJson(save, true);
            using (FileStream stream = new FileStream(temporaryPath, FileMode.Create, FileAccess.Write, FileShare.None))
            using (StreamWriter writer = new StreamWriter(stream))
            {
                writer.Write(json);
                writer.Flush();
                stream.Flush(true);
            }

            if (File.Exists(path))
                File.Replace(temporaryPath, path, null);
            else
                File.Move(temporaryPath, path);

            return true;
        }
        catch (Exception error) when (error is IOException || error is UnauthorizedAccessException || error is NotSupportedException)
        {
            Debug.LogWarning("Не удалось записать сохранение: " + error.Message);
            return false;
        }
    }
}
