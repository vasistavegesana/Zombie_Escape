using UnityEngine;
using System.Collections.Generic;

namespace ZombieEscape
{
    [RequireComponent(typeof(Rigidbody2D), typeof(CircleCollider2D))]
    public class ZombieController2D : MonoBehaviour
    {
        [SerializeField] private float chaseRange = 7f;
        [SerializeField] private float moveSpeed = 2.25f;
        [SerializeField] private float attackRange = 1.15f;
        [SerializeField] private float attackCooldown = 1.1f;
        [SerializeField] private int health = 3;

        private Rigidbody2D body;
        private Transform player;
        private WorldDecomposer2D world;
        private readonly List<Vector2> currentPath = new List<Vector2>();
        private int waypointIndex;
        private Vector2Int lastTargetCell = new Vector2Int(int.MinValue, int.MinValue);
        private float nextAttackTime;
        private float nextPathUpdateTime;

        private const float RepathInterval = 0.35f;
        private const float WaypointRadius = 0.18f;
        private const float ArrivalRadius = 0.7f;

        public void Configure(float speed)
        {
            moveSpeed = speed;
        }

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            body.gravityScale = 0f;
            body.freezeRotation = true;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        }

        private void Start()
        {
            PlayerController2D controller = FindFirstObjectByType<PlayerController2D>();
            if (controller != null)
            {
                player = controller.transform;
            }
            world = FindFirstObjectByType<WorldDecomposer2D>();
        }

        private void FixedUpdate()
        {
            if (player == null || GameManager.Instance == null || !GameManager.Instance.IsGameplayActive)
            {
                return;
            }

            Vector2 offset = (Vector2)player.position - body.position;
            float distance = offset.magnitude;

            if (distance <= attackRange)
            {
                currentPath.Clear();
                TryAttackPlayer();
                return;
            }

            if (distance > chaseRange || world == null)
            {
                currentPath.Clear();
                return;
            }

            Vector2Int targetCell = world.GetCell(player.position);
            if (targetCell != lastTargetCell || Time.time >= nextPathUpdateTime)
            {
                RecalculatePath(targetCell);
            }

            FollowPath();
        }

        private void OnCollisionStay2D(Collision2D collision)
        {
            if (collision.collider.GetComponent<PlayerController2D>() != null)
            {
                TryAttackPlayer();
            }
        }

        private void TryAttackPlayer()
        {
            if (GameManager.Instance == null || !GameManager.Instance.IsGameplayActive || Time.time < nextAttackTime)
            {
                return;
            }

            nextAttackTime = Time.time + attackCooldown;
            GameManager.Instance.DamagePlayer(1);
        }

        private void RecalculatePath(Vector2Int targetCell)
        {
            nextPathUpdateTime = Time.time + RepathInterval;
            lastTargetCell = targetCell;
            currentPath.Clear();
            waypointIndex = 0;

            if (world.FindPath(body.position, player.position, out List<Vector2> path) && path != null)
            {
                currentPath.AddRange(path);
                // The first point is the cell containing this zombie; skip it to
                // avoid a needless small movement back toward the cell center.
                if (currentPath.Count > 1) waypointIndex = 1;
            }
        }

        private void FollowPath()
        {
            while (waypointIndex < currentPath.Count &&
                   Vector2.Distance(body.position, currentPath[waypointIndex]) <= WaypointRadius)
            {
                waypointIndex++;
            }

            if (waypointIndex >= currentPath.Count) return;

            Vector2 toWaypoint = currentPath[waypointIndex] - body.position;
            float distance = toWaypoint.magnitude;
            if (distance <= 0.001f) return;

            // Kinematic arrive: reduce speed as the zombie approaches each A* node.
            float speed = moveSpeed * Mathf.Clamp01(distance / ArrivalRadius);
            Vector2 step = toWaypoint / distance * Mathf.Min(speed * Time.fixedDeltaTime, distance);
            body.MovePosition(body.position + step);
            transform.up = -toWaypoint.normalized;
        }

        private void OnEnable()
        {
            currentPath.Clear();
            lastTargetCell = new Vector2Int(int.MinValue, int.MinValue);
        }

        public void TakeDamage(int amount)
        {
            health -= amount;
            if (health <= 0)
            {
                GameManager.Instance.RecordZombieDefeat();
                Destroy(gameObject);
                return;
            }

            GameManager.Instance.ShowMessage($"Zombie hit. {health} health remaining.", 1.2f);
        }
    }
}
