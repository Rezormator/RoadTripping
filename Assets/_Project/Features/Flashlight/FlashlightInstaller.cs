using Zenject;

public class FlashlightInstaller : MonoInstaller
{
    public override void InstallBindings()
    {
        Container.BindInterfacesAndSelfTo<FlashlightService>().AsSingle();
    }
}
