using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(CharacterStats), typeof(BoxCollider2D), typeof(Rigidbody2D))]
public sealed class EnemyCombat : MonoBehaviour
{
    [SerializeField] private Sprite[] attackFrames;
    [SerializeField] private float actionRadius = 3f;
    [SerializeField] private float attackReach = 1f;

    private readonly List<RaycastHit2D> hits = new();
    private CharacterStats stats;
    private CharacterStats player;
    private Collider2D playerCollider;
    private Rigidbody2D body;
    private BoxCollider2D hitbox;
    private SpriteRenderer sprite;
    private Sprite idleSprite;
    private MapGenerator map;
    private bool chasing;
    private bool swinging;
    private bool struck;
    private float attackStarted;
    private float attackDuration;
    private float nextAttack;
    private Vector2 attackDirection;
    private Vector2 waypoint;
    private bool hasWaypoint;
    private float nextRoute;

    private void Awake()
    {
        stats = GetComponent<CharacterStats>();
        body = GetComponent<Rigidbody2D>();
        hitbox = GetComponent<BoxCollider2D>();
        sprite = GetComponentInChildren<SpriteRenderer>();
        idleSprite = sprite.sprite;
    }

    private void Start()
    {
        if (map == null)
            map = FindAnyObjectByType<MapGenerator>();
        if (player == null)
            SetTarget(GameObject.FindWithTag("Player")?.transform);
    }

    public void BeginPursuit(MapGenerator level, Transform target)
    {
        map = level;
        SetTarget(target);
        chasing = true;
    }

    private void SetTarget(Transform target)
    {
        if (target == null)
            return;

        player = target.GetComponent<CharacterStats>();
        playerCollider = target.GetComponent<Collider2D>();
    }

    private void FixedUpdate()
    {
        body.linearVelocity = Vector2.zero;
        if (stats.CurrentHealth == 0 || player == null || player.CurrentHealth == 0)
            return;

        Vector2 origin = hitbox.bounds.center;
        Vector2 target = playerCollider != null ? playerCollider.bounds.center : player.transform.position;
        Vector2 delta = target - origin;
        if (!chasing)
            chasing = Mathf.Max(Mathf.Abs(delta.x), Mathf.Abs(delta.y)) <= actionRadius;
        if (!chasing)
            return;

        if (swinging)
        {
            UpdateSwing(origin);
            return;
        }

        Vector2 direction = delta.normalized;
        if (MeleeHit.FindTarget(transform, origin, direction, attackReach, hits) == player)
        {
            Face(direction.x);
            if (Time.time >= nextAttack)
            {
                attackDirection = direction;
                attackStarted = Time.time;
                float interval = 1f / stats.AttackSpeed;
                nextAttack = attackStarted + interval;
                attackDuration = Mathf.Min(0.45f, interval);
                swinging = true;
                struck = false;
                UpdateSwing(origin);
            }
            return;
        }

        MoveTowardsPlayer(target);
    }

    private void UpdateSwing(Vector2 origin)
    {
        float progress = (Time.time - attackStarted) / attackDuration;
        if (!struck && progress >= 0.5f)
        {
            struck = true;
            if (MeleeHit.FindTarget(transform, origin, attackDirection, attackReach, hits) == player)
                player.TakeDamage(stats.Attack);
        }

        if (progress >= 1f)
        {
            sprite.sprite = idleSprite;
            swinging = false;
        }
        else if (attackFrames != null && attackFrames.Length > 0)
        {
            int frame = Mathf.Min(attackFrames.Length - 1, (int)(progress * attackFrames.Length));
            sprite.sprite = attackFrames[frame];
        }
    }

    private void MoveTowardsPlayer(Vector2 target)
    {
        if (map == null)
        {
            waypoint = target;
            hasWaypoint = true;
        }
        else if (Time.time >= nextRoute)
        {
            var current = map.tileMap.WorldToCell(body.position);
            // Finish crossing into the next tile before choosing a new turn.
            if (!hasWaypoint || current != map.tileMap.WorldToCell(waypoint) ||
                (body.position - waypoint).sqrMagnitude <= 0.0025f)
            {
                hasWaypoint = map.TryGetEnemyWaypoint(body.position, target, out waypoint);
                nextRoute = Time.time + 0.2f;
            }
        }

        if (!hasWaypoint)
            return;

        Vector2 next = Vector2.MoveTowards(body.position, waypoint, stats.Speed * Time.fixedDeltaTime);
        Vector2 step = next - body.position;
        Face(step.x);
        body.linearVelocity = step / Time.fixedDeltaTime;
    }

    private void Face(float x)
    {
        if (Mathf.Abs(x) > 0.001f)
            sprite.flipX = x < 0f;
    }
}
