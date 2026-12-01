using UnityEngine;

public class GhostHitFeedback : MonoBehaviour
{
    [Header("References")]
    public Renderer ghostRenderer;

    [Header("Hit Feedback")]
    public Color damageColor = Color.white;
    public Color blockedColor = Color.cyan;

    [Min(0.01f)]
    public float flashDuration = 0.15f;

    private MaterialPropertyBlock propertyBlock;
    private float flashTimer;
    private bool isFlashing;

    private static readonly int BaseColorID =
        Shader.PropertyToID("_BaseColor");

    private static readonly int ColorID =
        Shader.PropertyToID("_Color");

    void Awake()
    {
        if (ghostRenderer == null)
        {
            ghostRenderer =
                GetComponentInChildren<Renderer>();
        }

        propertyBlock = new MaterialPropertyBlock();
    }

    void Update()
    {
        if (!isFlashing) return;

        flashTimer -= Time.deltaTime;

        if (flashTimer <= 0f)
        {
            ResetFlash();
        }
    }

    public void PlayHitFeedback(bool damageDealt)
    {
        if (ghostRenderer == null) return;

        Color flashColor = damageDealt
            ? damageColor
            : blockedColor;

        ghostRenderer.GetPropertyBlock(propertyBlock);

        propertyBlock.SetColor(BaseColorID, flashColor);
        propertyBlock.SetColor(ColorID, flashColor);

        ghostRenderer.SetPropertyBlock(propertyBlock);

        flashTimer = flashDuration;
        isFlashing = true;
    }

    void ResetFlash()
    {
        if (ghostRenderer != null)
        {
            ghostRenderer.SetPropertyBlock(null);
        }

        isFlashing = false;
    }

    void OnDisable()
    {
        ResetFlash();
    }
}
