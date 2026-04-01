using UnityEngine;

// Attach to the laser shooter GameObject in MRTest.
// Detects when the player brings a debris item close,
// triggers OuO's reaction, and on correct battery shows
// an insert button that loads the combat scene.
public class ShooterStation : MonoBehaviour
{
    [Header("References")]
    [Tooltip("The ItemRaycast on the player's hand anchor")]
    public ItemRaycast playerHand;

    [Tooltip("Child GameObject that appears when correct battery is near (default off)")]
    public GameObject insertButton;

    [Tooltip("Name of the combat scene to load")]
    public string combatSceneName = "DestructibleTest";

    [Header("Settings")]
    [Tooltip("How close the player must be to trigger OuO's reaction")]
    public float reactionRadius = 0.8f;

    [Tooltip("Seconds between repeated wrong-item reactions so OuO doesn't spam")]
    public float reactionCooldown = 4f;

    // Internal state
    bool correctItemNear = false;
    bool hasReactedToCurrentItem = false;
    DebrisItem lastReactedItem = null;
    float cooldownTimer = 0f;

    void Update()
    {
        cooldownTimer -= Time.deltaTime;

        if (playerHand == null) return;
        DebrisItem held = playerHand.HeldItem;

        // Player walked away or dropped item — reset
        if (held == null)
        {
            ResetState();
            return;
        }

        float dist = Vector3.Distance(transform.position,
                                      playerHand.transform.position);

        if (dist > reactionRadius)
        {
            // Too far — reset so OuO reacts again if they come back with same item
            if (hasReactedToCurrentItem && held != lastReactedItem)
                ResetState();
            return;
        }

        // Player is close with an item
        if (!hasReactedToCurrentItem || held != lastReactedItem)
        {
            if (cooldownTimer <= 0f)
            {
                TriggerReaction(held);
            }
        }

        // Show insert button only when correct battery is near
        if (correctItemNear && insertButton != null && !insertButton.activeSelf)
            insertButton.SetActive(true);

        // Confirmation is handled by InsertButton + ItemRaycast
    }

    void TriggerReaction(DebrisItem item)
    {
        hasReactedToCurrentItem = true;
        lastReactedItem = item;
        cooldownTimer = reactionCooldown;

        correctItemNear = item.isCorrectItem;

        if (NPCConversation.Instance != null)
            NPCConversation.Instance.ReactToItem(item);

        if (!item.isCorrectItem && insertButton != null)
            insertButton.SetActive(false);
    }

    public void ConfirmInsert()
    {
        if (insertButton != null)
            insertButton.SetActive(false);

        GameManager.Instance.SetPhase(GameManager.GamePhase.Phase4_Combat);

        if (VRTransitionManager.Instance != null)
            VRTransitionManager.Instance.LoadScene(combatSceneName);
        else
        {
            // Fallback: load directly if VRTransitionManager isn't present
            UnityEngine.SceneManagement.SceneManager.LoadScene(combatSceneName);
        }
    }

    void ResetState()
    {
        hasReactedToCurrentItem = false;
        lastReactedItem = null;
        correctItemNear = false;
        if (insertButton != null)
            insertButton.SetActive(false);
    }
}
