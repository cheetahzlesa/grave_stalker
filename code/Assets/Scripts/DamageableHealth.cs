using UnityEngine;

[DisallowMultipleComponent]
public class DamageableHealth : MonoBehaviour
{
    [SerializeField, Min(1)] private int maxHealth = 1;
    [SerializeField] private bool destroyOnDeath = true;
    [SerializeField, Min(0)] private int coinsOnDeath;

    public int MaxHealth => maxHealth;
    public int CoinsOnDeath => coinsOnDeath;
    public int CurrentHealth { get; private set; }

    protected void IncreaseMaxHealth(int amount) => maxHealth += amount;

    protected virtual void Awake()
    {
        CurrentHealth = maxHealth;
    }

    public virtual void TakeDamage(int damage)
    {
        if (damage <= 0 || CurrentHealth == 0)
            return;

        CurrentHealth = Mathf.Max(0, CurrentHealth - damage);
        if (CurrentHealth == 0 && destroyOnDeath)
            Destroy(gameObject);
    }
}
