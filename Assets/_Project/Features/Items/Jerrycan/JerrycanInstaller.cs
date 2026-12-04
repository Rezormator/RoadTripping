using UnityEngine;
using Zenject;

public class JerrycanInstaller : MonoInstaller
{
    [SerializeField] private JerrycanReadoutView readoutPrefab;

    public override void InstallBindings()
    {
        Container.Bind<JerrycanReadoutView>().FromComponentInNewPrefab(readoutPrefab)
            .UnderTransform(context => context.Container.Resolve<UIRoot>().Hud).AsSingle().NonLazy();
    }
}
