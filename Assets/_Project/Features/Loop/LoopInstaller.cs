using UnityEngine;
using Zenject;

public class LoopInstaller : MonoInstaller
{
    [SerializeField] private LoopConfig config;

    public override void InstallBindings()
    {
        Container.BindInstance(config);
        Container.BindInterfacesAndSelfTo<LoopService>().AsSingle();
    }
}
