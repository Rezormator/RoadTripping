using UnityEngine;
using Zenject;

public class InteractionInstaller : MonoInstaller
{
    [SerializeField] private InteractionConfig config;
    [SerializeField] private InteractionDotView dotPrefab;

    public override void InstallBindings()
    {
        Container.BindInstance(config);
        Container.BindInterfacesAndSelfTo<InteractionService>().AsSingle();
        Container.Bind<InteractionDotView>().FromComponentInNewPrefab(dotPrefab)
            .UnderTransform(context => context.Container.Resolve<UIRoot>().Hud).AsSingle().NonLazy();
    }
}
