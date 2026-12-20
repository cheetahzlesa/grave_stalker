using UnityEngine;

public sealed class PauseMenu : MonoBehaviour
{
    private PlayerHud hud;

    private void Awake()
    {
        hud = FindAnyObjectByType<PlayerHud>();
    }

    private void OnGUI()
    {
        if (hud == null || !hud.IsPaused)
            return;

        int previousDepth = GUI.depth;
        GUI.depth = -10;
        Color previousColor = GUI.color;
        GUI.color = new Color(0f, 0f, 0f, 0.65f);
        GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);
        GUI.color = previousColor;

        float width = Mathf.Min(280f, Screen.width - 24f);
        var panel = new Rect((Screen.width - width) / 2f, (Screen.height - 164f) / 2f, width, 164f);
        GUI.Box(panel, "Paused");
        if (GUI.Button(new Rect(panel.x + 16f, panel.y + 44f, width - 32f, 36f), "Return to Game"))
            hud.ResumeGame();

        if (GUI.Button(new Rect(panel.x + 16f, panel.y + 94f, width - 32f, 36f), "Return to Main Menu"))
            hud.ReturnToMainMenu();
        GUI.depth = previousDepth;
    }
}
