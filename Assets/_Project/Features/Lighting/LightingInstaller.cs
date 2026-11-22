using Zenject;

public class LightingInstaller : MonoInstaller
{
    public override void InstallBindings()
    {
        Container.Bind<LightFlickerService>().AsSingle();
    }
}
