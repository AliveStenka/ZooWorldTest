using UniDi;
using UnityEngine;

namespace ZooWorld
{
    public class Animal : MonoBehaviour
    {
        const float EdgeSlack = 0.02f;

        [SerializeField] string speciesId;
        [SerializeField] Transform visual;
        [SerializeField] float restHeight = 0.5f;
        [SerializeField] Rigidbody body;
        [SerializeField] Collider bodyCollider;

        AnimalPool pool;
        FoodChain foodChain;
        DeathCounter deaths;
        TastyLabels tasty;
        PlayArea playArea;

        AnimalConfig config;
        AnimalMovement movement;
        bool pendingRelease;

        public string SpeciesId => speciesId;
        public int Rank => config.rank;
        public bool IsAlive { get; private set; }
        public Rigidbody Body => body;
        public PlayArea Area => playArea;

        [Inject]
        public void Construct(
            AnimalPool pool,
            FoodChain foodChain,
            DeathCounter deaths,
            TastyLabels tasty,
            PlayArea playArea)
        {
            this.pool = pool;
            this.foodChain = foodChain;
            this.deaths = deaths;
            this.tasty = tasty;
            this.playArea = playArea;
        }

        void Awake()
        {
            if (body == null)
                body = GetComponent<Rigidbody>();
            if (bodyCollider == null)
                bodyCollider = GetComponent<Collider>();
        }

        public void Prepare(AnimalConfig config)
        {
            this.config = config;
            IsAlive = true;
            pendingRelease = false;
            bodyCollider.enabled = true;
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
            body.position = transform.position;
            SetHop(0f);

            movement?.Stop();
            movement = MovementFactory.Create(config);
            movement.Begin(this);
        }

        public void SetHop(float height)
        {
            if (visual == null)
                return;

            var local = visual.localPosition;
            local.y = restHeight + height;
            visual.localPosition = local;
        }

        public void Face(Vector3 direction)
        {
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.0001f)
                return;

            body.MoveRotation(Quaternion.LookRotation(direction, Vector3.up));
        }

        void FixedUpdate()
        {
            if (!IsAlive || movement == null)
                return;

            movement.Tick(Time.fixedDeltaTime);
        }

        void LateUpdate()
        {
            if (pendingRelease)
            {
                pendingRelease = false;
                pool.Release(this);
                return;
            }

            if (!IsAlive)
                return;

            var pos = body.position;
            var clamped = playArea.Clamp(pos);
            if ((clamped - pos).sqrMagnitude < EdgeSlack * EdgeSlack)
                return;

            body.position = clamped;
            var velocity = body.linearVelocity;
            if (!Mathf.Approximately(pos.x, clamped.x))
                velocity.x = 0f;
            if (!Mathf.Approximately(pos.z, clamped.z))
                velocity.z = 0f;
            velocity.y = 0f;
            body.linearVelocity = velocity;
            movement.TurnInside();
        }

        void OnCollisionEnter(Collision collision)
        {
            var other = collision.collider.GetComponent<Animal>();
            if (other == null || !IsAlive || !other.IsAlive)
                return;

            // Both sides get this callback. The first one kills the loser, the second sees a corpse.
            var loser = foodChain.PickLoser(this, other);
            if (loser == null)
            {
                movement.ReleaseToPhysics();
                return;
            }

            var winner = loser == this ? other : this;
            loser.Die();
            deaths.Register(loser.Rank);

            if (winner.Rank > 0)
                tasty.Show(winner);
        }

        public void Die()
        {
            if (!IsAlive)
                return;

            IsAlive = false;
            movement?.Stop();
            bodyCollider.enabled = false;
            body.linearVelocity = Vector3.zero;
            SetHop(0f);
            // SetActive from inside OnCollisionEnter makes the physics engine complain.
            pendingRelease = true;
        }
    }
}
