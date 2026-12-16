using System.Threading;
using Cysharp.Threading.Tasks;
using UniDi;
using UnityEngine;

namespace ZooWorld
{
    public class AnimalSpawner : MonoBehaviour
    {
        [SerializeField] float clearRadius = 0.6f;
        [SerializeField] int placeAttempts = 5;

        AnimalCatalog catalog;
        AnimalPool pool;
        PlayArea playArea;

        [Inject]
        public void Construct(AnimalCatalog catalog, AnimalPool pool, PlayArea playArea)
        {
            this.catalog = catalog;
            this.pool = pool;
            this.playArea = playArea;
        }

        void Start()
        {
            SpawnLoop(this.GetCancellationTokenOnDestroy()).Forget();
        }

        async UniTaskVoid SpawnLoop(CancellationToken token)
        {
            while (!token.IsCancellationRequested)
            {
                float wait = Random.Range(catalog.Spawn.minInterval, catalog.Spawn.maxInterval);
                await UniTask.WaitForSeconds(wait, cancellationToken: token);

                var species = catalog.Roll();
                if (species == null)
                    continue;

                pool.Get(species.id, PickPoint());
            }
        }

        Vector3 PickPoint()
        {
            var point = playArea.RandomPoint();
            for (int i = 0; i < placeAttempts; i++)
            {
                if (!Physics.CheckSphere(point, clearRadius))
                    return point;

                point = playArea.RandomPoint();
            }

            return point;
        }
    }
}
