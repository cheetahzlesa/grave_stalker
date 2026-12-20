using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(SpriteRenderer))]
public class InteractiveChest : MonoBehaviour
{
    [SerializeField] private Sprite openSprite;
    [SerializeField] private SpriteRenderer shadowRenderer;
    [SerializeField] private Sprite openShadowSprite;

    public bool CanOpen => !isOpen && openSprite != null && isActiveAndEnabled;

    private bool isOpen;
    public int Coins { get; set; }

    public void Open(PlayerWallet wallet)
    {
        if (!CanOpen)
            return;

        GetComponent<SpriteRenderer>().sprite = openSprite;
        if (shadowRenderer != null && openShadowSprite != null)
            shadowRenderer.sprite = openShadowSprite;

        isOpen = true;
        if (wallet != null)
            wallet.AddCoins(Coins);
    }
}
