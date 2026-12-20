using UnityEngine;

public class CharacterStats : DamageableHealth
{
    [SerializeField, Min(0)] private int maxDefense = 2;
    [SerializeField, Min(1)] private int attack = 1;
    [SerializeField, Min(0.01f)] private float attackSpeed = 1f;
    [SerializeField, Min(0f)] private float speed = 3f;

    private const float DefenseRecoveryDelay = 3f;
    private const float DefenseRecoveryInterval = 2f;
    private float nextDefenseRecoveryTime;

    public int MaxDefense => maxDefense;
    public int CurrentDefense { get; private set; }
    public int Attack => attack;
    public float AttackSpeed => attackSpeed;
    public float Speed => speed;

    protected override void Awake()
    {
        if (TryGetComponent<PlayerWallet>(out _))
        {
            IncreaseMaxHealth(PlayerUpgrades.Level(PlayerUpgrades.Stat.Health));
            maxDefense += PlayerUpgrades.Level(PlayerUpgrades.Stat.Defense);
            attack += PlayerUpgrades.Level(PlayerUpgrades.Stat.Attack);
            attackSpeed += PlayerUpgrades.Level(PlayerUpgrades.Stat.AttackSpeed) * PlayerUpgrades.Increase(PlayerUpgrades.Stat.AttackSpeed);
            speed += PlayerUpgrades.Level(PlayerUpgrades.Stat.Speed) * PlayerUpgrades.Increase(PlayerUpgrades.Stat.Speed);
        }

        base.Awake();
        CurrentDefense = maxDefense;
    }

    public override void TakeDamage(int damage)
    {
        if (damage <= 0 || CurrentHealth == 0)
            return;

        nextDefenseRecoveryTime = Time.time + DefenseRecoveryDelay;
        int absorbed = Mathf.Min(CurrentDefense, damage);
        CurrentDefense -= absorbed;
        base.TakeDamage(damage - absorbed);
    }

    private void Update()
    {
        while (CurrentHealth > 0 && CurrentDefense < maxDefense && Time.time >= nextDefenseRecoveryTime)
        {
            CurrentDefense++;
            nextDefenseRecoveryTime += DefenseRecoveryInterval;
        }
    }
}
