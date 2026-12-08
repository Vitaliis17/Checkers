using System;
using UnityEngine;
using UnityEngine.Tilemaps;
using Zenject;
using R3;

public class CheckerTranslater : IInitializable, IDisposable, IHaveCellPositionEvent
{
    [Inject] private IHaveMouseEvent _event;
    [Inject] private ICellConverter _cellConverter;
    [Inject] private IRayConverter _rayConverter;
    [Inject] private Tilemap _map;
    [Inject] private MoveHistoryPanel _historyPanel;

    private IDisposable _disposable;
    private Subject<Vector3Int> _selectedCellPosition;
    private Plane _boardPlane;

    public Observable<Vector3Int> SelectedCellPosition => _selectedCellPosition;

    public void Initialize()
    {
        Vector3 center = _cellConverter.CellToWorld(Vector3Int.zero);
        _boardPlane = new Plane(center, _cellConverter.CellToWorld(Vector3Int.right),
            _cellConverter.CellToWorld(Vector3Int.up));
        _selectedCellPosition = new Subject<Vector3Int>();
        _disposable = _event.PositionChanged.Subscribe(Translate);
    }

    public void Dispose()
    {
        _disposable?.Dispose();
        _selectedCellPosition?.Dispose();
    }

    private void Translate(Vector2 pixelPosition)
    {
        if (_historyPanel.BlocksPointer(pixelPosition))
            return;

        Ray ray = _rayConverter.ScreenPointToCell(pixelPosition);
        if (_boardPlane.Raycast(ray, out float distance) == false)
            return;

        Vector3Int cellPosition = _cellConverter.WorldToCell(ray.GetPoint(distance));
        cellPosition.z = 0;
        if (_map.HasTile(cellPosition))
            _selectedCellPosition.OnNext(cellPosition);
    }
}
