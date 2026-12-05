using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// A ScrollRect whose mouse wheel scrolling glides to its target instead of jumping, so a high scroll sensitivity
/// stays easy to follow. Each wheel notch adds to the target, so fast wheel spins build up smoothly.
/// Dragging and the scrollbar behave exactly like a normal ScrollRect.
/// </summary>
public class F_GUI_SmoothScrollRect : ScrollRect
{
    [Header("Constants Public")]
    // Default glide speed; higher reaches the target faster (exponential ease, per second)
    public const float scrollSmoothSpeedDefault = 14f;

    [Header("Constants Private")]
    // Normalised distance from the target at which the glide snaps and stops
    private const float scrollSmoothSnapDistance = 0.0005f;

    [Header("Scroll Settings")]
    public float scrollSmoothSpeed = scrollSmoothSpeedDefault;

    [Header("Privates")]
    private bool scrollSmoothIsActive;
    private float scrollSmoothTarget;

    /// <summary>Moves the glide target by the wheel delta instead of jumping the content.</summary>
    public override void OnScroll(PointerEventData data)
    {
        float scrollableHeight = content != null ? content.rect.height - viewRect.rect.height : 0f;
        if (!IsActive() || !vertical || horizontal || scrollableHeight <= 0f)
        {
            base.OnScroll(data);
            return;
        }

        float scrollAmount = Mathf.Abs(data.scrollDelta.x) > Mathf.Abs(data.scrollDelta.y) ? data.scrollDelta.x : data.scrollDelta.y;
        if (!scrollSmoothIsActive)
        {
            scrollSmoothTarget = verticalNormalizedPosition;
        }

        scrollSmoothTarget = Mathf.Clamp01(scrollSmoothTarget + scrollAmount * scrollSensitivity / scrollableHeight);
        scrollSmoothIsActive = true;
        StopMovement();
    }

    /// <summary>Hands control back to the pointer when the content is dragged.</summary>
    public override void OnBeginDrag(PointerEventData eventData)
    {
        scrollSmoothIsActive = false;
        base.OnBeginDrag(eventData);
    }

    protected override void LateUpdate()
    {
        base.LateUpdate();
        if (!scrollSmoothIsActive)
        {
            return;
        }

        float glideBlend = 1f - Mathf.Exp(-scrollSmoothSpeed * Time.unscaledDeltaTime);
        float glidePosition = Mathf.Lerp(verticalNormalizedPosition, scrollSmoothTarget, glideBlend);
        if (Mathf.Abs(glidePosition - scrollSmoothTarget) <= scrollSmoothSnapDistance)
        {
            glidePosition = scrollSmoothTarget;
            scrollSmoothIsActive = false;
        }

        verticalNormalizedPosition = glidePosition;
    }

    protected override void OnDisable()
    {
        scrollSmoothIsActive = false;
        base.OnDisable();
    }
}
