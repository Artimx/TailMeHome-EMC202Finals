using UnityEngine;

public class TailEventIndicator : MonoBehaviour
{
    [Header("Pop Animation")]
    [SerializeField] private float popDuration = 0.22f;
    [SerializeField] private float startScale = 0.2f;
    [SerializeField] private float peakScale = 1.12f;

    private SpriteRenderer spriteRenderer;
    private Vector3 restingScale;
    private float popStartTime;
    private bool isPopping;

    private void Start()
    {
        // BillboardToCamera has detached the object and restored its world
        // scale by this point, so this is the size the pop should settle at.
        restingScale = transform.localScale;
    }

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();

        if (spriteRenderer == null)
        {
            Debug.LogError(
                "TailEventIndicator needs a SpriteRenderer on the same GameObject."
            );
            enabled = false;
            return;
        }

        Hide();
    }

    public void Show()
    {
        if (spriteRenderer == null)
            return;

        // Covers events that might call Show before Start has run.
        if (restingScale == Vector3.zero)
            restingScale = transform.localScale;

        spriteRenderer.enabled = true;
        popStartTime = Time.unscaledTime;
        isPopping = true;
        transform.localScale = restingScale * startScale;
    }

    public void Hide()
    {
        isPopping = false;

        if (restingScale != Vector3.zero)
            transform.localScale = restingScale;

        if (spriteRenderer != null)
            spriteRenderer.enabled = false;
    }

    private void Update()
    {
        if (!isPopping)
            return;

        float duration = Mathf.Max(popDuration, 0.01f);
        float progress = (Time.unscaledTime - popStartTime) / duration;

        if (progress >= 1f)
        {
            transform.localScale = restingScale;
            isPopping = false;
            return;
        }

        float scale;
        if (progress < 0.65f)
        {
            float grow = Mathf.SmoothStep(0f, 1f, progress / 0.65f);
            scale = Mathf.Lerp(startScale, peakScale, grow);
        }
        else
        {
            float settle = Mathf.SmoothStep(0f, 1f, (progress - 0.65f) / 0.35f);
            scale = Mathf.Lerp(peakScale, 1f, settle);
        }

        transform.localScale = restingScale * scale;
    }
}
