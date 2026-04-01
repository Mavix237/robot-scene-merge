using UnityEngine;

// Attach to every debris item in the MR scene.
// Interacted with via ItemRaycast — player points and presses trigger.
public class DebrisItem : MonoBehaviour
{
    [Header("Item Config")]
    public bool isCorrectItem = false;
    public string itemType = "unknown";         // "battery", "remote", "flashlight", etc.

    [Header("OuO Reaction")]
    [TextArea] public string inspectionReaction = "";  // fallback line if GPT is unavailable

    bool hasBeenInteracted = false;

    // Called by ItemRaycast when player pulls trigger while pointing at this item
    public void Interact()
    {
        if (hasBeenInteracted) return;
        hasBeenInteracted = true;
        // OuO reacts when item is brought to the shooter, not on pickup.
        // Phase advance is also handled by ShooterStation.
    }
}
