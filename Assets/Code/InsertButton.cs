using UnityEngine;

// Attach to the InsertButton child GameObject on the shooter.
// ItemRaycast detects this and calls Press() when the player points and triggers.
[RequireComponent(typeof(Renderer))]
public class InsertButton : MonoBehaviour
{
    [Tooltip("Highlight color when player is pointing at the button")]
    public Color highlightColor = new Color(0f, 1f, 0.4f, 1f);

    ShooterStation station;
    Renderer rend;
    Color originalColor;

    void Awake()
    {
        station = GetComponentInParent<ShooterStation>();
        rend    = GetComponent<Renderer>();
        originalColor = rend.material.color;
    }

    public void SetHighlight(bool on)
    {
        rend.material.color = on ? highlightColor : originalColor;
    }

    public void Press()
    {
        if (station != null)
            station.ConfirmInsert();
    }
}
