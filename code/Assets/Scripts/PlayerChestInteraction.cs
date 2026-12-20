using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(Collider2D))]
public class PlayerChestInteraction : MonoBehaviour
{
    [SerializeField, Min(0f)] private float interactionGap = 0.12f;

    private Collider2D playerCollider;
    private PlayerWallet wallet;
    private string inscription;
    private float inscriptionEndsAt;

    private void Awake()
    {
        playerCollider = GetComponent<Collider2D>();
        wallet = GetComponent<PlayerWallet>();
    }

    private void Update()
    {
        if (Time.timeScale == 0f || !Input.GetKeyDown(KeyCode.E))
            return;

        Bounds playerBounds = playerCollider.bounds;
        Vector2 searchSize = (Vector2)playerBounds.size + Vector2.one * (2f * interactionGap);
        InteractiveChest nearestChest = null;
        InteractiveGrave nearestGrave = null;
        float nearestDistance = float.PositiveInfinity;

        foreach (Collider2D hit in Physics2D.OverlapBoxAll(playerBounds.center, searchSize, 0f))
        {
            if (hit == playerCollider)
                continue;

            var chest = hit.GetComponentInParent<InteractiveChest>();
            var grave = hit.GetComponentInParent<InteractiveGrave>();
            bool canOpen = chest != null && chest.CanOpen;
            if (!canOpen && (grave == null || !grave.isActiveAndEnabled))
                continue;

            ColliderDistance2D gap = playerCollider.Distance(hit);
            if (!gap.isValid || gap.distance > interactionGap || gap.distance >= nearestDistance)
                continue;

            nearestChest = canOpen ? chest : null;
            nearestGrave = grave;
            nearestDistance = gap.distance;
        }

        if (nearestChest != null)
        {
            inscription = null;
            nearestChest.Open(wallet);
        }
        else if (nearestGrave != null)
        {
            inscription = nearestGrave.Open()
                ? nearestGrave.Inscription
                : "No room beside this grave. Clear a tile and try again.";
            inscriptionEndsAt = Time.unscaledTime + 4f;
        }
    }

    private void OnGUI()
    {
        if (string.IsNullOrEmpty(inscription) || Time.unscaledTime >= inscriptionEndsAt)
            return;

        float width = Mathf.Min(420f, Screen.width - 24f);
        GUI.Box(new Rect((Screen.width - width) / 2f, Screen.height - 90f, width, 64f), inscription);
    }
}
