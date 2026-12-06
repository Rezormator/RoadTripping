using UnityEngine;
using Zenject;

public class AudioInstaller : MonoInstaller
{
    [SerializeField] private AudioConfig config;

    public override void InstallBindings()
    {
        Container.BindInstance(config);
        Container.BindInterfacesAndSelfTo<AudioSettingsService>().AsSingle();
    }
}
