using Zenject;

public class StorageInstaller : MonoInstaller
{
    public override void InstallBindings()
    {
        Container.BindInterfacesAndSelfTo<StoragePlacementService>().AsSingle();
    }
}
