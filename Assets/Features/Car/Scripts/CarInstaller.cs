using UnityEngine;
using Zenject;

public class CarInstaller : MonoInstaller
{
    [SerializeField] private CarConfig config;
    [SerializeField] private GearboxConfig gearboxConfig;
    [SerializeField] private GearShifterView gearShifterPrefab;

    public override void InstallBindings()
    {
        Container.BindInstance(config);
        Container.BindInstance(gearboxConfig);
        Container.Bind<ICarInput>().To<CarInputReader>().AsSingle();
        Container.BindInterfacesAndSelfTo<CarGearboxService>().AsSingle();
        Container.Bind<CarFuelTank>().AsSingle();
        Container.Bind<CarEngineService>().AsSingle();
        Container.Bind<CarFuelService>().AsSingle();
        Container.Bind<CarLightsService>().AsSingle();
        Container.BindInterfacesTo<CarControlsHints>().AsSingle();
        Container.Bind<CarDrivingService>().AsSingle();
        Container.Bind<GearShifterView>().FromComponentInNewPrefab(gearShifterPrefab)
            .UnderTransform(context => context.Container.Resolve<UIRoot>().Hud).AsSingle().NonLazy();
    }
}
