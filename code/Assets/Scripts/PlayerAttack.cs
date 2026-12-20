using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(Animator), typeof(CharacterStats))]
public class PlayerAttack : MonoBehaviour
{
    [SerializeField, Min(0.01f)] private float reach = 1f;

    private static readonly int Direction = Animator.StringToHash("Direction");
    private readonly List<RaycastHit2D> hits = new List<RaycastHit2D>();
    private Animator animator;
    private CharacterStats stats;
    private PlayerWallet wallet;
    private Collider2D bodyCollider;
    private float nextAttackTime;
    private readonly List<(Vector3 position, int amount, float start)> damageNumbers = new();
    private GUIStyle damageStyle;
    private const float NumberLifetime = 0.75f;
    public int EnemiesKilled { get; private set; }

    private void Awake()
    {
        animator = GetComponent<Animator>();
        stats = GetComponent<CharacterStats>();
        wallet = GetComponent<PlayerWallet>();
        bodyCollider = GetComponent<Collider2D>();
    }

    private void LateUpdate()
    {
        damageNumbers.RemoveAll(number => Time.time - number.start >= NumberLifetime);
        if (Time.timeScale == 0f || stats.CurrentHealth == 0 ||
            !Input.GetKeyDown(KeyCode.Space) || Time.time < nextAttackTime)
            return;

        nextAttackTime = Time.time + 1f / stats.AttackSpeed;
        Vector2 facing = animator.GetInteger(Direction) switch
        {
            1 => Vector2.up,
            2 => Vector2.right,
            3 => Vector2.left,
            _ => Vector2.down
        };
        Vector2 origin = bodyCollider != null ? bodyCollider.bounds.center : transform.position;
        var target = MeleeHit.FindTarget(transform, origin, facing, reach, hits);
        if (target == null)
            return;

        int healthBefore = target.CurrentHealth;
        int coinReward = target.CoinsOnDeath;
        var character = target as CharacterStats;
        int defenseBefore = character != null ? character.CurrentDefense : 0;
        Vector3 position = target.transform.position;
        target.TakeDamage(stats.Attack);
        if (healthBefore > 0 && target.CurrentHealth == 0)
        {
            if (target.TryGetComponent<EnemyCombat>(out _))
                EnemiesKilled++;
            if (wallet != null)
                wallet.AddCoins(coinReward);
        }
        int damage = healthBefore - target.CurrentHealth + defenseBefore -
            (character != null ? character.CurrentDefense : 0);
        if (damage > 0)
            damageNumbers.Add((position, damage, Time.time));
    }

    private void OnGUI()
    {
        if (Event.current.type != EventType.Repaint || Time.timeScale == 0f || damageNumbers.Count == 0)
            return;

        Camera camera = GetComponentInChildren<Camera>();
        if (camera == null || !camera.isActiveAndEnabled)
            camera = Camera.main;
        if (camera == null)
            return;

        damageStyle ??= new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize = 28,
            fontStyle = FontStyle.Bold,
            normal = { textColor = Color.white }
        };
        foreach (var number in damageNumbers)
        {
            float rise = 0.55f + 0.65f * (Time.time - number.start) / NumberLifetime;
            Vector3 screen = camera.WorldToScreenPoint(number.position + Vector3.up * rise);
            if (screen.z > 0f)
                GUI.Label(new Rect(screen.x - 45f, Screen.height - screen.y - 21f, 90f, 42f),
                    number.amount.ToString(), damageStyle);
        }
    }
}
