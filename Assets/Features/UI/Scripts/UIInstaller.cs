using UnityEngine;
using Zenject;

public class UIInstaller : MonoInstaller
{
    [SerializeField] private UIRoot rootPrefab;
    [SerializeField] private InputHintsView inputHintsPrefab;
    [SerializeField] private HandSlotsView handSlotsPrefab;
    [SerializeField] private PauseMenuView pauseMenuPrefab;

    public override void InstallBindings()
    {
        Container.Bind<UIRoot>().FromComponentInNewPrefab(rootPrefab).AsSingle().NonLazy();
        Container.Bind<InputHintsView>().FromComponentInNewPrefab(inputHintsPrefab)
            .UnderTransform(context => context.Container.Resolve<UIRoot>().Hud).AsSingle().NonLazy();
        Container.Bind<HandSlotsView>().FromComponentInNewPrefab(handSlotsPrefab)
            .UnderTransform(context => context.Container.Resolve<UIRoot>().Hud).AsSingle().NonLazy();
        Container.Bind<PauseMenuView>().FromComponentInNewPrefab(pauseMenuPrefab)
            .UnderTransform(context => context.Container.Resolve<UIRoot>().Screens).AsSingle().NonLazy();
    }
}
