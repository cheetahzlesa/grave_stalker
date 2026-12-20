using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class MenuScreen : MonoBehaviour
{
    private enum ScreenType { MainMenu, LevelSelection, Upgrades, Journal, Controls }

    public const string MainMenuScene = "MainMenu";
    private const string LevelSelectionScene = "LevelSelection";
    private const string UpgradesScene = "Upgrades";
    private const string LevelOneScene = "Level 1";
    private const string JournalScene = "Journal";
    private const string ControlsScene = "Controls";

    [SerializeField] private ScreenType screen;
    [SerializeField] private CharacterStats playerBaseStats;
    private bool loading;
    private bool confirmingReset;
    private GUIStyle titleStyle;
    private IReadOnlyList<RunJournal.Entry> runs;
    private Vector2 journalScroll;

    private void Awake()
    {
        if (screen == ScreenType.Journal)
            runs = RunJournal.Read();
    }

    private void Update()
    {
        if (!Input.GetKeyDown(KeyCode.Escape))
            return;

        if (confirmingReset)
            confirmingReset = false;
        else if (screen != ScreenType.MainMenu)
            OpenScene(MainMenuScene);
    }

    private void OnGUI()
    {
        if (titleStyle == null)
            titleStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 32,
                fontStyle = FontStyle.Bold
            };

        float width = Mathf.Min(320f, Screen.width - 24f);
        float left = (Screen.width - width) / 2f;
        float top = (Screen.height - (screen == ScreenType.MainMenu && !confirmingReset ? 398f : 174f)) / 2f;
        var title = new Rect(left, top, width, 54f);
        var first = new Rect(left, top + 74f, width, 44f);
        var second = new Rect(left, top + 130f, width, 44f);

        bool wasEnabled = GUI.enabled;
        GUI.enabled = wasEnabled && !loading;
        switch (screen)
        {
            case ScreenType.MainMenu:
                if (confirmingReset)
                {
                    GUI.Label(title, "Reset Progress?", titleStyle);
                    GUI.Box(new Rect(left, top + 44f, width, 28f), "Clear coins, upgrades, and run history?");
                    if (GUI.Button(first, "Yes, Reset Progress"))
                    {
                        PlayerUpgrades.Reset();
                        PlayerWallet.ResetBalance();
                        RunJournal.Reset();
                        PlayerPrefs.Save();
                        confirmingReset = false;
                    }
                    if (GUI.Button(second, "Cancel"))
                        confirmingReset = false;
                    break;
                }

                GUI.Label(title, "GraveStalker", titleStyle);
                if (GUI.Button(first, "Level Selection"))
                    OpenScene(LevelSelectionScene);
                if (GUI.Button(second, "Upgrades"))
                    OpenScene(UpgradesScene);
                if (GUI.Button(new Rect(left, top + 186f, width, 44f), "Journal"))
                    OpenScene(JournalScene);
                if (GUI.Button(new Rect(left, top + 242f, width, 44f), "Controls"))
                    OpenScene(ControlsScene);
                if (GUI.Button(new Rect(left, top + 298f, width, 44f), "Reset Progress"))
                    confirmingReset = true;
                if (GUI.Button(new Rect(left, top + 354f, width, 44f), "Quit"))
                    QuitGame();
                break;
            case ScreenType.LevelSelection:
                GUI.Label(title, "Level Selection", titleStyle);
                if (GUI.Button(first, "Level 1: Graveyard"))
                    OpenScene(LevelOneScene);
                if (GUI.Button(second, "Back to Main Menu"))
                    OpenScene(MainMenuScene);
                break;
            case ScreenType.Upgrades:
                DrawUpgrades();
                break;
            case ScreenType.Journal:
                DrawJournal();
                break;
            case ScreenType.Controls:
                DrawControls();
                break;
        }
        GUI.enabled = wasEnabled;
    }

    private void DrawControls()
    {
        float width = Mathf.Min(440f, Screen.width - 24f);
        float left = (Screen.width - width) / 2f;
        float top = Mathf.Max(8f, (Screen.height - 288f) / 2f);
        GUI.Label(new Rect(left, top, width, 50f), "Controls", titleStyle);
        DrawControlRow(left, top + 58f, width, "Move", "W / A / S / D");
        DrawControlRow(left, top + 102f, width, "Open a nearby chest or grave", "E");
        DrawControlRow(left, top + 146f, width, "Attack", "Space");
        DrawControlRow(left, top + 190f, width, "Pause / Resume", "Esc");

        if (GUI.Button(new Rect(left, top + 244f, width, 44f), "Back to Main Menu"))
            OpenScene(MainMenuScene);
    }

    private static void DrawControlRow(float x, float y, float width, string action, string key)
    {
        GUI.Box(new Rect(x, y, width * 0.68f - 3f, 38f), action);
        GUI.Box(new Rect(x + width * 0.68f, y, width * 0.32f, 38f), key);
    }

    private void DrawJournal()
    {
        const float rowHeight = 32f;
        float width = Mathf.Min(760f, Screen.width - 24f);
        float height = Mathf.Min(440f, Screen.height - 24f);
        float left = (Screen.width - width) / 2f;
        float top = (Screen.height - height) / 2f;
        float innerWidth = width - 18f;
        GUI.Label(new Rect(left, top, width, 48f), "Journal", titleStyle);
        DrawJournalRow(left, top + 54f, innerWidth, "Run Date", "Time", "Coins", "Graves Opened", "Enemies Killed");

        var viewport = new Rect(left, top + 86f, width, Mathf.Max(rowHeight, height - 140f));
        if (runs.Count == 0)
        {
            GUI.Box(new Rect(left, viewport.y, innerWidth, rowHeight), "No runs recorded yet.");
        }
        else
        {
            journalScroll = GUI.BeginScrollView(viewport, journalScroll,
                new Rect(0f, 0f, innerWidth, runs.Count * rowHeight), false, true);
            for (int i = 0; i < runs.Count; i++)
            {
                RunJournal.Entry entry = runs[i];
                DrawJournalRow(0f, i * rowHeight, innerWidth, entry.date,
                    $"{entry.seconds / 60:00}:{entry.seconds % 60:00}", entry.coins.ToString(),
                    entry.gravesOpened.ToString(), entry.enemiesKilled.ToString());
            }
            GUI.EndScrollView();
        }

        if (GUI.Button(new Rect(left, top + height - 42f, width, 42f), "Back to Main Menu"))
            OpenScene(MainMenuScene);
    }

    private static void DrawJournalRow(float x, float y, float width, string date, string time,
        string coins, string graves, string enemies)
    {
        GUI.Box(new Rect(x, y, width * 0.30f, 30f), date);
        GUI.Box(new Rect(x + width * 0.30f, y, width * 0.14f, 30f), time);
        GUI.Box(new Rect(x + width * 0.44f, y, width * 0.14f, 30f), coins);
        GUI.Box(new Rect(x + width * 0.58f, y, width * 0.21f, 30f), graves);
        GUI.Box(new Rect(x + width * 0.79f, y, width * 0.21f, 30f), enemies);
    }

    private void DrawUpgrades()
    {
        float width = Mathf.Min(620f, Screen.width - 24f);
        float left = (Screen.width - width) / 2f;
        float top = Mathf.Max(8f, (Screen.height - 350f) / 2f);
        GUI.Label(new Rect(left, top, width, 48f), "Upgrades", titleStyle);
        GUI.Box(new Rect(left, top + 50f, width, 28f), $"Coins: {PlayerWallet.SavedCoins}");

        float tableTop = top + 86f;
        DrawUpgradeCells(left, tableTop, width, "Property", "Current", "Increase", "Price");
        if (playerBaseStats != null)
        {
            DrawUpgradeRow(left, tableTop + 29f, width, "Max Health", PlayerUpgrades.Stat.Health, playerBaseStats.MaxHealth);
            DrawUpgradeRow(left, tableTop + 61f, width, "Max Defense", PlayerUpgrades.Stat.Defense, playerBaseStats.MaxDefense);
            DrawUpgradeRow(left, tableTop + 93f, width, "Attack", PlayerUpgrades.Stat.Attack, playerBaseStats.Attack);
            DrawUpgradeRow(left, tableTop + 125f, width, "Attack Speed", PlayerUpgrades.Stat.AttackSpeed, playerBaseStats.AttackSpeed);
            DrawUpgradeRow(left, tableTop + 157f, width, "Player Speed", PlayerUpgrades.Stat.Speed, playerBaseStats.Speed);
        }

        if (GUI.Button(new Rect(left, tableTop + 204f, width, 38f), "Back to Main Menu"))
            OpenScene(MainMenuScene);
    }

    private static void DrawUpgradeCells(float x, float y, float width, string property, string current, string increase, string price)
    {
        GUI.Box(new Rect(x, y, width * 0.32f, 28f), property);
        GUI.Box(new Rect(x + width * 0.32f, y, width * 0.17f, 28f), current);
        GUI.Box(new Rect(x + width * 0.49f, y, width * 0.17f, 28f), increase);
        GUI.Box(new Rect(x + width * 0.66f, y, width * 0.16f, 28f), price);
    }

    private static void DrawUpgradeRow(float x, float y, float width, string label, PlayerUpgrades.Stat stat, float baseValue)
    {
        float increase = PlayerUpgrades.Increase(stat);
        float current = baseValue + increase * PlayerUpgrades.Level(stat);
        long price = PlayerUpgrades.Price(stat);
        DrawUpgradeCells(x, y, width, label, $"{current:0.##}", $"+{increase:0.##}", price.ToString());

        bool wasEnabled = GUI.enabled;
        GUI.enabled = wasEnabled && PlayerWallet.SavedCoins >= price;
        if (GUI.Button(new Rect(x + width * 0.82f + 4f, y, width * 0.18f - 4f, 28f), "Buy"))
            PlayerUpgrades.TryBuy(stat);
        GUI.enabled = wasEnabled;
    }

    private static void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private void OpenScene(string scene)
    {
        if (loading)
            return;

        loading = true;
        SceneManager.LoadSceneAsync(scene, LoadSceneMode.Single);
    }
}
