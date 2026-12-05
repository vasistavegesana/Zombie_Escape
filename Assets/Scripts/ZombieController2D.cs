using System.Collections.Generic;
using UnityEngine;

namespace ZombieEscape
{
    [RequireComponent(typeof(Rigidbody2D), typeof(CircleCollider2D))]
    public class ZombieController2D : MonoBehaviour
    {
        public enum Behavior { Idle, Wander, Detect, Chase, Attack, Search }
        public Behavior State { get; private set; }
        public string DemoLabel => tracker ? $"Tracker {State}" : runner ? $"Runner {State}" : State.ToString();

        private Rigidbody2D body;
        private CircleCollider2D ownCollider;
        private Collider2D playerCollider;
        private Transform player;
        private WorldDecomposer2D world;
        private float moveSpeed = 2.25f;
        private int health = 3;
        private Vector2 home, destination, lastSeen, idleFacing;
        private float stateUntil, nextAttack, nextRoute;
        private int waypoint;
        private List<Vector2> route;
        private bool reachedLastSeen;
        private SpriteRenderer art;
        private Color normalColor;
        private const float AttackRange = 0.94f;

        private bool runner, tracker;

        public void Configure(float speed, bool isTracker)
        {
            moveSpeed = speed;
            runner = speed > 2.7f;
            tracker = isTracker;
        }

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            ownCollider = GetComponent<CircleCollider2D>();
            body.gravityScale = 0f;
            body.freezeRotation = true;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        }

        private void Start()
        {
            PlayerController2D controller = transform.parent.GetComponentInChildren<PlayerController2D>();
            player = controller.transform;
            playerCollider = controller.GetComponent<Collider2D>();
            world = transform.parent.GetComponentInChildren<WorldDecomposer2D>();
            home = body.position;
            art = GetComponent<SpriteRenderer>();
            normalColor = art.color;
            Enter(Behavior.Idle);
        }

        private void FixedUpdate()
        {
            if (player == null || !GameManager.Instance.IsGameplayActive) return;

            Vector2 playerPosition = player.position;
            float distance = Vector2.Distance(body.position, playerPosition);
            float sightRange = State == Behavior.Chase || State == Behavior.Attack ? 7f : 5.5f;
            // Physical contact also counts as detection if a ray grazes nearby scenery.
            bool seesPlayer = distance <= sightRange &&
                (ownCollider.IsTouching(playerCollider) || WorldDecomposer2D.HasClearLine(body.position, playerPosition));
            if (seesPlayer) lastSeen = playerPosition;

            // The state chooses a goal. The weighted A* grid handles navigation.
            switch (State)
            {
                case Behavior.Idle:
                    Face(Quaternion.Euler(0, 0, Mathf.Sin(Time.time * 3f) * 62f) * idleFacing);
                    if (seesPlayer) DetectPlayer();
                    else if (Time.time >= stateUntil) Enter(Behavior.Wander);
                    break;
                case Behavior.Wander:
                    if (seesPlayer) DetectPlayer();
                    else if (Time.time >= stateUntil || Travel(destination, 0.52f, 0.24f)) Enter(Behavior.Idle);
                    break;
                case Behavior.Detect:
                    Face(lastSeen - body.position);
                    if (!seesPlayer) Enter(Behavior.Search);
                    else if (Time.time >= stateUntil) Enter(Behavior.Chase);
                    break;
                case Behavior.Chase:
                    if (!seesPlayer) Enter(Behavior.Search);
                    else if (distance <= AttackRange) Enter(Behavior.Attack);
                    else Travel(playerPosition, 1f, 0.08f);
                    break;
                case Behavior.Attack:
                    if (!seesPlayer) Enter(Behavior.Search);
                    else if (distance > AttackRange) Enter(Behavior.Chase);
                    else
                    {
                        Face(playerPosition - body.position);
                        if (Time.time >= nextAttack)
                        {
                            nextAttack = Time.time + 1.1f;
                            GameManager.Instance.DamagePlayer(1);
                        }
                    }
                    break;
                case Behavior.Search:
                    if (seesPlayer) DetectPlayer();
                    else if (Time.time >= stateUntil) Enter(Behavior.Idle);
                    else if (!reachedLastSeen && Travel(lastSeen, 0.75f, 0.38f))
                    {
                        reachedLastSeen = true;
                        stateUntil = Mathf.Min(stateUntil, Time.time + 1.7f);
                    }
                    else if (reachedLastSeen) Face(Quaternion.Euler(0, 0, 110 * Time.fixedDeltaTime) * -transform.up);
                    break;
            }
        }

        private void Enter(Behavior behavior)
        {
            State = behavior;
            route = null;
            nextRoute = 0f;
            art.color = behavior == Behavior.Detect ? new Color(1f, 0.67f, 0.25f) : normalColor;
            switch (behavior)
            {
                case Behavior.Idle:
                    idleFacing = -transform.up;
                    stateUntil = Time.time + Random.Range(1.1f, 2.1f);
                    break;
                case Behavior.Wander:
                    destination = home + Random.insideUnitCircle.normalized * Random.Range(1.2f, 2.7f);
                    stateUntil = Time.time + 3.8f;
                    break;
                case Behavior.Detect:
                    stateUntil = Time.time + (runner ? 0.22f : 0.45f);
                    break;
                case Behavior.Attack:
                    nextAttack = Mathf.Max(nextAttack, Time.time + 0.25f);
                    break;
                case Behavior.Search:
                    reachedLastSeen = false;
                    stateUntil = Time.time + (tracker ? 6f : 4.5f);
                    break;
            }
        }

        private void DetectPlayer()
        {
            Enter(Behavior.Detect);
            // Nearby allies investigate this sighting without tracking the live player.
            foreach (ZombieController2D ally in transform.parent.GetComponentsInChildren<ZombieController2D>())
            {
                if (ally == this || ally.art == null || Vector2.Distance(body.position, ally.body.position) > 3.8f)
                    continue;
                if (ally.State != Behavior.Idle && ally.State != Behavior.Wander) continue;
                ally.lastSeen = lastSeen;
                ally.Enter(Behavior.Search);
            }
        }

        private bool Travel(Vector2 target, float speedScale, float arrival)
        {
            Vector2 position = body.position;
            if (Vector2.Distance(position, target) <= arrival) return true;
            if (WorldDecomposer2D.HasClearLine(position, target))
            {
                // Aim directly at the target on the last clear step.
                if (Vector2.Distance(position, target) <= world.NodeSize * 1.5f)
                {
                    Move(target, speedScale);
                    return false;
                }
            }
            if (Time.time >= nextRoute)
            {
                nextRoute = Time.time + 0.4f;
                world.FindPath(position, target, out route, tracker ? 1.6f : 1f);
                waypoint = 0;
            }
            if (route == null) return false;
            while (waypoint < route.Count && Vector2.Distance(position, route[waypoint]) <= 0.14f)
                waypoint++;
            if (waypoint < route.Count) Move(route[waypoint], speedScale);
            return false;
        }

        private void Move(Vector2 target, float speedScale)
        {
            Vector2 offset = target - body.position;
            Face(offset);
            body.MovePosition(Vector2.MoveTowards(body.position, target, speedScale * moveSpeed * Time.fixedDeltaTime));
        }

        private void Face(Vector2 direction)
        {
            if (direction.sqrMagnitude < 0.0001f) return;
            float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg + 90f;
            transform.rotation = Quaternion.RotateTowards(transform.rotation,
                Quaternion.Euler(0f, 0f, angle), 500f * Time.fixedDeltaTime);
        }

        public void TakeDamage(int amount)
        {
            if (health <= 0) return;
            health -= amount;
            if (health <= 0)
            {
                GameManager.Instance.RecordZombieDefeat();
                Destroy(gameObject);
            }
            else GameManager.Instance.ShowMessage($"Zombie hit. {health} health remaining.", 1.2f);
        }
    }
}
