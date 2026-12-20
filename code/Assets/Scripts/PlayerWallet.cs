using UnityEngine;

[DisallowMultipleComponent]
public sealed class PlayerWallet : MonoBehaviour
{
    private const string CoinsKey = "GraveStalker.Coins";

    public static int SavedCoins => Mathf.Max(0, PlayerPrefs.GetInt(CoinsKey));
    public int Coins => SavedCoins;
    public long CoinsEarnedThisRun { get; private set; }

    public static void ResetBalance() => PlayerPrefs.DeleteKey(CoinsKey);

    public void AddCoins(int amount)
    {
        if (amount <= 0)
            return;

        int before = SavedCoins;
        int after = (int)System.Math.Min(int.MaxValue, (long)before + amount);
        CoinsEarnedThisRun += after - before;
        PlayerPrefs.SetInt(CoinsKey, after);
        PlayerPrefs.Save();
    }

    public bool TrySpendCoins(int amount)
    {
        if (!TryDebit(amount))
            return false;

        PlayerPrefs.Save();
        return true;
    }

    internal static bool TryDebit(int amount)
    {
        int balance = SavedCoins;
        if (amount < 0 || amount > balance)
            return false;

        PlayerPrefs.SetInt(CoinsKey, balance - amount);
        return true;
    }
}
