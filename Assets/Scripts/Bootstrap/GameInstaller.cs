using UniDi;
using UnityEngine;

namespace ZooWorld
{
    public class GameInstaller : MonoInstaller
    {
        [SerializeField] TextAsset configFile;
        [SerializeField] Camera gameCamera;
        [SerializeField] Transform poolRoot;

        public override void InstallBindings()
        {
            Container.Bind<AnimalCatalog>()
                .AsSingle()
                .WithArguments(configFile.text);

            Container.Bind<PlayArea>().AsSingle().WithArguments(gameCamera);
            Container.Bind<FoodChain>().AsSingle();
            Container.Bind<DeathCounter>().AsSingle();
            Container.Bind<AnimalPool>().AsSingle().WithArguments(poolRoot);

            Container.Bind<AnimalSpawner>().FromComponentInHierarchy().AsSingle();
            Container.Bind<DeathCounterView>().FromComponentInHierarchy().AsSingle();
            Container.Bind<TastyLabels>().FromComponentInHierarchy().AsSingle();
        }
    }
}
