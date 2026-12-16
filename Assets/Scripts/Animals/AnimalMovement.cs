using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace ZooWorld
{
    public abstract class AnimalMovement
    {
        const float BouncePause = 0.55f;

        protected readonly AnimalConfig Config;
        protected Animal Animal;
        protected bool Yielding;

        CancellationTokenSource cts;

        protected AnimalMovement(AnimalConfig config)
        {
            Config = config;
        }

        public void Begin(Animal animal)
        {
            Animal = animal;
            Yielding = false;
            OnBegin();
            StartLoops(Restart());
        }

        public void Stop()
        {
            cts?.Cancel();
            cts?.Dispose();
            cts = null;
        }

        public void ReleaseToPhysics()
        {
            Yielding = true;
            OnReleaseToPhysics();
            var token = Restart();
            HoldThenStart(token).Forget();
        }

        public virtual void Tick(float dt)
        {
        }

        protected virtual void OnReleaseToPhysics()
        {
        }

        protected abstract void OnBegin();
        protected abstract void StartLoops(CancellationToken token);
        public abstract void TurnInside();

        CancellationToken Restart()
        {
            Stop();
            cts = CancellationTokenSource.CreateLinkedTokenSource(Animal.GetCancellationTokenOnDestroy());
            return cts.Token;
        }

        async UniTaskVoid HoldThenStart(CancellationToken token)
        {
            await UniTask.WaitForSeconds(BouncePause, cancellationToken: token);
            Yielding = false;
            StartLoops(token);
        }
    }

    public class JumpMovement : AnimalMovement
    {
        const float ShortPause = 0.2f;
        const float MinDistance = 0.15f;
        const float MinDuration = 0.05f;
        const int DirectionTries = 8;

        bool firstWait = true;
        bool forceInward;
        bool hopping;
        bool abortJump;

        public JumpMovement(AnimalConfig config) : base(config)
        {
        }

        protected override void OnBegin()
        {
            firstWait = true;
            forceInward = false;
            hopping = false;
            abortJump = false;
            Animal.SetHop(0f);
            Animal.Body.linearVelocity = Vector3.zero;
        }

        protected override void OnReleaseToPhysics()
        {
            abortJump = false;
            hopping = false;
            Animal.SetHop(0f);
        }

        protected override void StartLoops(CancellationToken token)
        {
            float pause = firstWait
                ? Random.Range(0f, Config.jumpInterval)
                : Config.jumpInterval;
            firstWait = false;
            JumpLoop(pause, token).Forget();
        }

        public override void TurnInside()
        {
            forceInward = true;
            if (hopping)
                abortJump = true;
        }

        async UniTaskVoid JumpLoop(float firstPause, CancellationToken token)
        {
            await UniTask.WaitForSeconds(firstPause, cancellationToken: token);

            while (!token.IsCancellationRequested)
            {
                bool jumped = await JumpOnce(token);
                float pause = jumped ? Config.jumpInterval : ShortPause;
                await UniTask.WaitForSeconds(pause, cancellationToken: token);
            }
        }

        async UniTask<bool> JumpOnce(CancellationToken token)
        {
            var origin = Animal.transform.position;
            origin.y = 0f;

            Vector3 dir = forceInward
                ? Animal.Area.Inward(origin)
                : PickDirection(origin);
            forceInward = false;

            Animal.Face(dir);

            float room = Animal.Area.DistanceInside(origin, dir);
            float distance = Mathf.Min(Config.jumpDistance, room);
            if (distance < MinDistance)
                return false;

            var from = origin;
            var to = Animal.Area.Clamp(origin + dir * distance);
            float duration = Mathf.Max(MinDuration, Config.jumpDuration);
            float elapsed = 0f;
            hopping = true;

            while (elapsed < duration)
            {
                await UniTask.Yield(PlayerLoopTiming.FixedUpdate, token);
                if (abortJump)
                {
                    abortJump = false;
                    hopping = false;
                    Animal.SetHop(0f);
                    Animal.Body.linearVelocity = Vector3.zero;
                    return true;
                }

                elapsed += Time.fixedDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                var pos = Vector3.Lerp(from, to, t);
                pos.y = 0f;
                Animal.Body.MovePosition(pos);
                Animal.SetHop(Mathf.Sin(t * Mathf.PI) * Config.jumpHeight);
            }

            hopping = false;
            Animal.SetHop(0f);
            Animal.Body.linearVelocity = Vector3.zero;
            return true;
        }

        Vector3 PickDirection(Vector3 origin)
        {
            Vector3 best = Animal.Area.Inward(origin);
            float bestRoom = 0f;

            for (int i = 0; i < DirectionTries; i++)
            {
                var candidate = PlayArea.RandomDirection();
                float room = Animal.Area.DistanceInside(origin, candidate);
                if (room > bestRoom)
                {
                    bestRoom = room;
                    best = candidate;
                }
            }

            return best;
        }
    }

    public class CruiseMovement : AnimalMovement
    {
        const float EdgePadding = 0.2f;
        const int DirectionTries = 6;

        Vector3 direction;
        bool firstWait = true;

        public CruiseMovement(AnimalConfig config) : base(config)
        {
        }

        protected override void OnBegin()
        {
            firstWait = true;
            direction = PlayArea.RandomDirection();
            Apply();
        }

        protected override void StartLoops(CancellationToken token)
        {
            float pause = firstWait
                ? Random.Range(0f, Config.turnInterval)
                : Config.turnInterval;
            firstWait = false;
            TurnLoop(pause, token).Forget();
        }

        public override void Tick(float dt)
        {
            if (Yielding)
                return;

            var pos = Animal.transform.position;
            float room = Animal.Area.DistanceInside(pos, direction);
            if (room < Config.speed * dt + EdgePadding)
                direction = Animal.Area.Inward(pos);

            Apply();
        }

        public override void TurnInside()
        {
            direction = Animal.Area.Inward(Animal.transform.position);
            Apply();
        }

        async UniTaskVoid TurnLoop(float firstPause, CancellationToken token)
        {
            await UniTask.WaitForSeconds(firstPause, cancellationToken: token);

            while (!token.IsCancellationRequested)
            {
                if (!Yielding)
                    direction = PickDirection(Animal.transform.position);

                await UniTask.WaitForSeconds(Config.turnInterval, cancellationToken: token);
            }
        }

        void Apply()
        {
            Animal.Face(direction);
            Animal.Body.linearVelocity = direction * Config.speed;
        }

        Vector3 PickDirection(Vector3 pos)
        {
            Vector3 best = Animal.Area.Inward(pos);
            float bestRoom = 0f;

            for (int i = 0; i < DirectionTries; i++)
            {
                var candidate = PlayArea.RandomDirection();
                float room = Animal.Area.DistanceInside(pos, candidate);
                if (room > bestRoom)
                {
                    bestRoom = room;
                    best = candidate;
                }
            }

            return best;
        }
    }

    public static class MovementFactory
    {
        public static AnimalMovement Create(AnimalConfig config)
        {
            switch (config.movement)
            {
                case "jump":
                    return new JumpMovement(config);
                case "cruise":
                    return new CruiseMovement(config);
                default:
                    Debug.LogError("Unknown movement '" + config.movement + "' on " + config.id);
                    return new CruiseMovement(config);
            }
        }
    }
}
