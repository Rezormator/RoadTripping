using UnityEngine;
using Zenject;

public class WorldInstaller : MonoInstaller
{
    [SerializeField] private WorldConfig config;

    public override void InstallBindings()
    {
        Container.BindInstance(config);
        Container.BindInterfacesAndSelfTo<WorldService>().AsSingle();
    }
}
