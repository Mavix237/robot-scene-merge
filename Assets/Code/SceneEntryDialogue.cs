using UnityEngine;
using System.Collections;

// Attach to any always-active GameObject in DestructibleTest.
// Fires OuO's arrival line a moment after the scene loads.
public class SceneEntryDialogue : MonoBehaviour
{
    [Tooltip("Seconds to wait before OuO speaks — gives audio system time to settle after scene load.")]
    public float delay = 1.5f;

    IEnumerator Start()
    {
        yield return new WaitForSeconds(delay);

        if (NPCConversation.Instance != null && GameManager.Instance != null)
            NPCConversation.Instance.OnPhaseChanged(GameManager.Instance.currentPhase);
    }
}
