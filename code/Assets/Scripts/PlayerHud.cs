using UnityEngine;
using UnityEngine.SceneManagement;

[DefaultExecutionOrder(-100)]
public sealed class PlayerHud : MonoBehaviour
{
    private const string PauseScene = "PauseMenu";
    private const float DeathReturnDelay = 3f;
    private const float CompletionReturnDelay = 5f;

    [SerializeField] private Transform player;
    private CharacterStats stats;
    private PlayerWallet wallet;
    private PlayerAttack playerAttack;
    private MapGenerator map;
    private float elapsed;
    private float previousTimeScale;
    private bool transitioning;
    private bool playerDied;
    private float returnAt = -1f;
    private GUIStyle resultStyle;
    private GUIStyle hudLabelStyle;
    private GUIStyle hudValueStyle;
    private GUIStyle pauseButtonStyle;
    private string runDate;

    public bool IsPaused { get; private set; }

    private void Awake()
    {
        runDate = System.DateTime.Now.ToString("yyyy-MM-dd HH:mm");
        map = GetComponent<MapGenerator>();
        if (player == null)
            return;

        stats = player.GetComponent<CharacterStats>();
        wallet = player.GetComponent<PlayerWallet>();
        playerAttack = player.GetComponent<PlayerAttack>();
    }

    private void Update()
    {
        if (!playerDied && !IsPaused && !transitioning && stats != null && stats.CurrentHealth == 0)
        {
            playerDied = true;
            returnAt = Time.unscaledTime + DeathReturnDelay;
            previousTimeScale = Time.timeScale;
            Time.timeScale = 0f;
        }

        if (playerDied)
        {
            if (!transitioning && Time.unscaledTime >= returnAt)
                LoadMainMenu();
            return;
        }

        if (!IsPaused && returnAt < 0f && AllGravesOpened())
            returnAt = Time.unscaledTime + CompletionReturnDelay;

        if (returnAt >= 0f && Time.unscaledTime >= returnAt && !transitioning)
            LoadMainMenu();

        if (returnAt < 0f && Input.GetKeyDown(KeyCode.Escape))
        {
            if (IsPaused)
                ResumeGame();
            else
                PauseGame();
        }

        if (!IsPaused)
            elapsed += Time.deltaTime;
    }

    private void PauseGame()
    {
        if (playerDied || returnAt >= 0f || IsPaused || transitioning || !Application.CanStreamedLevelBeLoaded(PauseScene))
            return;

        previousTimeScale = Time.timeScale;
        Time.timeScale = 0f;
        IsPaused = true;
        transitioning = true;
        SceneManager.LoadSceneAsync(PauseScene, LoadSceneMode.Additive).completed += _ => transitioning = false;
    }

    public void ResumeGame()
    {
        if (!IsPaused || transitioning)
            return;

        transitioning = true;
        SceneManager.UnloadSceneAsync(PauseScene).completed += _ =>
        {
            Time.timeScale = previousTimeScale;
            IsPaused = false;
            transitioning = false;
        };
    }

    public void ReturnToMainMenu()
    {
        if (!IsPaused || transitioning)
            return;

        LoadMainMenu();
    }

    private void LoadMainMenu()
    {
        if (transitioning)
            return;

        transitioning = true;
        if (map != null && map.IsGenerated)
        {
            var (opened, _) = GetGraveProgress();
            RunJournal.Record(new RunJournal.Entry
            {
                date = runDate,
                seconds = Mathf.FloorToInt(elapsed),
                coins = wallet != null ? wallet.CoinsEarnedThisRun : 0,
                gravesOpened = opened,
                enemiesKilled = playerAttack != null ? playerAttack.EnemiesKilled : 0
            });
        }
        // A single-scene load removes both gameplay and the additive pause menu.
        // OnDestroy restores the time scale as gameplay is unloaded.
        SceneManager.LoadSceneAsync(MenuScreen.MainMenuScene, LoadSceneMode.Single);
    }

    private bool AllGravesOpened()
    {
        var (opened, total) = GetGraveProgress();
        return total > 0 && opened == total;
    }

    private (int opened, int total) GetGraveProgress()
    {
        if (map == null || !map.IsGenerated)
            return (0, 0);

        int opened = 0;
        foreach (InteractiveGrave grave in map.Graves)
        {
            if (grave != null && grave.IsOpen)
                opened++;
        }

        return (opened, map.Graves.Count);
    }

    private void OnDestroy()
    {
        if (IsPaused || playerDied)
            Time.timeScale = previousTimeScale;
    }

    private void OnGUI()
    {
        float scale = Mathf.Clamp(Mathf.Min(Screen.width / 960f, Screen.height / 540f), 0.65f, 1.65f);
        float margin = 16f * scale;
        float rowHeight = 32f * scale;
        float width = 218f * scale;
        float padding = 10f * scale;
        PrepareHudStyles(scale);

        int seconds = Mathf.FloorToInt(elapsed);
        int coins = wallet != null ? wallet.Coins : 0;
        int health = stats != null ? stats.CurrentHealth : 0;
        int defense = stats != null ? stats.CurrentDefense : 0;
        var (opened, total) = GetGraveProgress();

        var objectives = new Rect(margin, margin, width, rowHeight * 3f + padding * 2f);
        DrawHudPanel(objectives, new Color(0.94f, 0.78f, 0.38f));
        DrawHudRow(objectives, 0, rowHeight, padding, "Time", $"{seconds / 60:00}:{seconds % 60:00}", Color.white);
        DrawHudRow(objectives, 1, rowHeight, padding, "Coins", coins.ToString(), new Color(1f, 0.85f, 0.48f));
        DrawHudRow(objectives, 2, rowHeight, padding, "Graves", $"{opened} / {total}", Color.white);

        float vitalsHeight = rowHeight * 2f + padding * 2f;
        var vitals = new Rect(Screen.width - width - margin, Screen.height - vitalsHeight - margin, width, vitalsHeight);
        DrawHudPanel(vitals, new Color(0.52f, 0.8f, 1f));
        DrawHudRow(vitals, 0, rowHeight, padding, "Health", $"{health} / {(stats != null ? stats.MaxHealth : 0)}",
            new Color(1f, 0.65f, 0.65f));
        DrawHudRow(vitals, 1, rowHeight, padding, "Defense", $"{defense} / {(stats != null ? stats.MaxDefense : 0)}",
            new Color(0.68f, 0.86f, 1f));

        if (playerDied || returnAt >= 0f)
        {
            resultStyle ??= new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontStyle = FontStyle.Bold,
                fontSize = 64,
                richText = true
            };
            Color previousColor = GUI.color;
            Color previousContentColor = GUI.contentColor;
            GUI.color = Color.white;
            GUI.contentColor = Color.white;
            string message = playerDied ? "<color=#FF3030>YOU DIED</color>" :
                $"<color=#FFFFFF>{Mathf.Max(1, Mathf.CeilToInt(returnAt - Time.unscaledTime))}</color>";
            GUI.Label(new Rect(0f, 0f, Screen.width, Screen.height), message, resultStyle);
            GUI.contentColor = previousContentColor;
            GUI.color = previousColor;
        }
        else if (!IsPaused)
        {
            float buttonWidth = 100f * scale;
            var button = new Rect(Screen.width - buttonWidth - margin, margin, buttonWidth, 44f * scale);
            DrawHudPanel(button, new Color(0.94f, 0.78f, 0.38f));
            if (GUI.Button(button, new GUIContent("Pause", "Pause (Esc)"), pauseButtonStyle))
                PauseGame();
        }
    }

    private void PrepareHudStyles(float scale)
    {
        hudLabelStyle ??= new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleLeft,
            fontStyle = FontStyle.Bold,
            normal = { textColor = new Color(0.9f, 0.92f, 0.94f) }
        };
        hudValueStyle ??= new GUIStyle(hudLabelStyle) { alignment = TextAnchor.MiddleRight };
        pauseButtonStyle ??= new GUIStyle(hudLabelStyle) { alignment = TextAnchor.MiddleCenter };
        pauseButtonStyle.hover.textColor = new Color(1f, 0.85f, 0.48f);
        hudLabelStyle.fontSize = pauseButtonStyle.fontSize = Mathf.RoundToInt(17f * scale);
        hudValueStyle.fontSize = Mathf.RoundToInt(21f * scale);
    }

    private static void DrawHudPanel(Rect panel, Color accent)
    {
        if (Event.current.type != EventType.Repaint)
            return;

        Color previous = GUI.color;
        GUI.color = new Color(0.04f, 0.06f, 0.08f, 0.96f);
        GUI.DrawTexture(panel, Texture2D.whiteTexture);
        GUI.color = accent;
        GUI.DrawTexture(new Rect(panel.x, panel.y, 3f, panel.height), Texture2D.whiteTexture);
        GUI.color = previous;
    }

    private void DrawHudRow(Rect panel, int row, float height, float padding, string label, string value, Color valueColor)
    {
        var bounds = new Rect(panel.x + padding, panel.y + padding + row * height, panel.width - 2f * padding, height);
        GUI.Label(bounds, label, hudLabelStyle);
        hudValueStyle.normal.textColor = valueColor;
        GUI.Label(bounds, value, hudValueStyle);
    }
}
