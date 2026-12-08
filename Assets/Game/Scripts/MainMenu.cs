using TMPro;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Zenject;

public class MainMenu : MonoBehaviour, IInitializable
{
    [SerializeField] private GameObject _menuPanel;
    [SerializeField] private GameObject _archivePanel;
    [SerializeField] private Button _continueButton;
    [SerializeField] private TMP_Text _message;
    [SerializeField] private TMP_Text _archiveTitle;
    [SerializeField] private TMP_Text _archiveEmpty;
    [SerializeField] private TMP_Text _pageLabel;
    [SerializeField] private Button _previousButton;
    [SerializeField] private Button _nextButton;
    [SerializeField] private Button[] _rows;
    [SerializeField] private TMP_Text[] _rowLabels;

    private readonly MoveNotation _notation = new MoveNotation();
    private GameSession _session;
    private IReadOnlyList<ActiveGameSave> _games;
    private ActiveGameSave _selectedGame;
    private int _page;
    private int _archivePage;
    private bool _loading;

    [Inject]
    private void Construct(GameSession session)
        => _session = session;

    public void Initialize()
    {
        _continueButton.interactable = _session.HasResumableSave();
        _message.text = string.Empty;
        _archivePanel.SetActive(false);
        _menuPanel.SetActive(true);
    }

    public void StartNewGame()
    {
        if (_loading)
            return;

        if (_session.PrepareNewGame())
            LoadGame();
        else
            _message.text = "Не удалось подготовить новую партию";
    }

    public void ContinueGame()
    {
        if (!_loading && _continueButton.interactable)
            LoadGame();
    }

    public void OpenArchive()
    {
        _games = _session.ReadArchive();
        _selectedGame = null;
        _page = 0;
        _menuPanel.SetActive(false);
        _archivePanel.SetActive(true);
        RefreshArchive();
    }

    public void Back()
    {
        if (_selectedGame != null)
        {
            _selectedGame = null;
            _page = _archivePage;
            RefreshArchive();
            return;
        }

        _archivePanel.SetActive(false);
        _menuPanel.SetActive(true);
    }

    public void PreviousPage()
    {
        if (_page > 0)
            _page--;

        RefreshArchive();
    }

    public void NextPage()
    {
        if (_page < GetLastPage())
            _page++;

        RefreshArchive();
    }

    public void SelectRow(int row)
    {
        if (_selectedGame != null || row < 0 || row >= _rows.Length)
            return;

        int index = _page * _rows.Length + row;
        if (index >= _games.Count)
            return;

        _archivePage = _page;
        _selectedGame = _games[index];
        _page = 0;
        RefreshArchive();
    }

    private void LoadGame()
    {
        _loading = true;
        SceneManager.LoadScene("SampleScene");
    }

    private void RefreshArchive()
    {
        _archiveTitle.text = _selectedGame == null ? "Архив партий" : "Партия №" + _selectedGame.gameNumber;
        int count = GetEntryCount();
        _archiveEmpty.gameObject.SetActive(count == 0);
        _pageLabel.text = count == 0 ? string.Empty : (_page + 1) + " / " + (GetLastPage() + 1);
        _previousButton.interactable = _page > 0;
        _nextButton.interactable = _page < GetLastPage();

        for (int row = 0; row < _rows.Length; row++)
        {
            int index = _page * _rows.Length + row;
            bool visible = index < count;
            _rows[row].gameObject.SetActive(visible);
            if (!visible)
                continue;

            _rows[row].interactable = _selectedGame == null;
            _rowLabels[row].text = _selectedGame == null ? FormatGame(_games[index]) : _notation.FormatMove(_selectedGame.moves[index]);
        }
    }

    private string FormatGame(ActiveGameSave game)
    {
        string result = game.result == 3 ? "Ничья" : game.result == 1 ? "Победа" : "Поражение";
        return "Партия №" + game.gameNumber + " · " + result;
    }

    private int GetEntryCount()
        => _selectedGame == null ? _games.Count : _selectedGame.moves.Length;

    private int GetLastPage()
        => Mathf.Max(0, (GetEntryCount() - 1) / _rows.Length);
}
