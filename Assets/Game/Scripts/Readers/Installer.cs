using UnityEngine.Tilemaps;
using UnityEngine;
using Zenject;

public class Installer : MonoInstaller
{
    [SerializeField] private Tilemap _map;
    [SerializeField] private Camera _mainCamera;
    [SerializeField] private Transform _whiteTeam;
    [SerializeField] private Transform _blackTeam;
    [SerializeField] private Vector3Int _boardOrigin = new Vector3Int(-5, -4, 0);

    public override void InstallBindings()
    {
        Container.Bind<Board>().AsSingle();
        Container.Bind<GameState>().AsSingle();
        Container.Bind<CheckersRules>().AsSingle();
        Container.Bind<RandomBot>().AsSingle();
        Container.BindInterfacesAndSelfTo<GameSession>().AsSingle();
        Container.Bind<CheckersContainer>().AsSingle();

        Container.BindInterfacesAndSelfTo<CheckersView>().AsSingle().OnInstantiated<CheckersView>(
            (context, view) => view.SetBoard(_whiteTeam, _blackTeam, _boardOrigin));

        Container.BindInterfacesAndSelfTo<CheckersOverlay>().FromNewComponentOn(gameObject).AsSingle().NonLazy();
        Container.BindInterfacesTo<MouseReader>().AsSingle();
        Container.BindInterfacesTo<CheckerTranslater>().AsSingle();

        Container.BindExecutionOrder<MouseReader>(-30);
        Container.BindExecutionOrder<CheckerTranslater>(-20);
        Container.BindExecutionOrder<GameSession>(-10);
        Container.BindExecutionOrder<CheckersOverlay>(10);

        Container.Bind<Tilemap>().FromInstance(_map).AsSingle();
        Container.Bind<Camera>().FromInstance(_mainCamera).AsSingle();

        Container.Bind<IRayConverter>().To<RayConverter>().AsSingle();
        Container.Bind<ICellConverter>().To<CellConverter>().AsSingle();
    }
}
