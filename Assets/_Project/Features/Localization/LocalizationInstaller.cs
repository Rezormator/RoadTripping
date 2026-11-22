using UnityEngine;
using Zenject;

public class LocalizationInstaller : MonoInstaller
{
    [SerializeField] private LocalizationTable table;

    public override void InstallBindings()
    {
        Container.BindInstance(table);
        Container.Bind<ILocalizationService>().To<LocalizationService>().AsSingle();
    }
}
