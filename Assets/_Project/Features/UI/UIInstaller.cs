using UnityEngine;
using Zenject;

public class UIInstaller : MonoInstaller
{
    [SerializeField] private UIRoot rootPrefab;

    public override void InstallBindings()
    {
        Container.Bind<UIRoot>().FromComponentInNewPrefab(rootPrefab).AsSingle().NonLazy();
    }
}
