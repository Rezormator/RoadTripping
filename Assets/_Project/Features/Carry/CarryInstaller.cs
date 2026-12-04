using Zenject;

public class CarryInstaller : MonoInstaller
{
    public override void InstallBindings()
    {
        Container.BindInterfacesAndSelfTo<CarryService>().AsSingle();
        Container.BindInterfacesAndSelfTo<CarPushService>().AsSingle();
    }
}
