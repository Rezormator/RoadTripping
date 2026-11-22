using UnityEngine;
using Zenject;

public class UIInstaller : MonoInstaller
{
    [SerializeField] private UIRoot rootPrefab;
    [SerializeField] private InputHintsView inputHintsPrefab;

    public override void InstallBindings()
    {
        Container.Bind<UIRoot>().FromComponentInNewPrefab(rootPrefab).AsSingle().NonLazy();
        Container.Bind<InputHintsView>().FromComponentInNewPrefab(inputHintsPrefab)
            .UnderTransform(context => context.Container.Resolve<UIRoot>().Hud).AsSingle().NonLazy();
    }
}
