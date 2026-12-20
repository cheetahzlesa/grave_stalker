using UnityEngine;

public static class PlayerUpgrades
{
    public enum Stat { Health, Defense, Attack, AttackSpeed, Speed }

    public static int Level(Stat stat) => Mathf.Max(0, PlayerPrefs.GetInt(Key(stat)));

    public static float Increase(Stat stat) => stat is Stat.AttackSpeed or Stat.Speed ? 0.1f : 1f;

    public static long Price(Stat stat)
    {
        long price = 5;
        int level = Level(stat);
        for (int i = 0; i < level && price <= int.MaxValue; i++)
            price = (price * 5 + 3) / 4; // Round up to a whole coin.
        return price;
    }

    public static bool TryBuy(Stat stat)
    {
        long price = Price(stat);
        if (price > int.MaxValue || !PlayerWallet.TryDebit((int)price))
            return false;

        PlayerPrefs.SetInt(Key(stat), Level(stat) + 1);
        PlayerPrefs.Save();
        return true;
    }

    public static void Reset()
    {
        foreach (Stat stat in System.Enum.GetValues(typeof(Stat)))
            PlayerPrefs.DeleteKey(Key(stat));
    }

    private static string Key(Stat stat) => $"GraveStalker.Upgrade.{stat}";
}
