using UnityEngine;
using Zenject;

public class MenuInstaller : MonoInstaller
{
    [SerializeField] private MainMenu _menu;

    public override void InstallBindings()
    {
        Container.Bind<Board>().AsSingle();
        Container.Bind<GameState>().AsSingle();
        Container.Bind<CheckersRules>().AsSingle();
        Container.Bind<IActiveGameStore>().To<ActiveGameJsonStore>().AsSingle();
        Container.Bind<ActiveGameSnapshot>().AsSingle();
        Container.Bind<GameSession>().AsSingle();
        Container.BindInterfacesAndSelfTo<MainMenu>().FromInstance(_menu).AsSingle();
    }
}
