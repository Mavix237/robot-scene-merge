using UnityEngine;

// Attach to the OuO robot GameObject (same one with Animator).
// Drives the RobotAnim controller based on game/conversation state.
[RequireComponent(typeof(Animator))]
public class RobotAnimController : MonoBehaviour
{
    Animator anim;

    // These must match the parameter names you set in the Animator Controller
    static readonly int IsTalking = Animator.StringToHash("isTalking");
    static readonly int IsRunning = Animator.StringToHash("isRunning");

    void Awake()
    {
        anim = GetComponent<Animator>();
    }

    void Update()
    {
        bool talking = NPCConversation.Instance != null && NPCConversation.Instance.isSpeaking;
        anim.SetBool(IsTalking, talking);
    }

    // Call this from other scripts when OuO needs to run (e.g. toward portal)
    public void SetRunning(bool running)
    {
        anim.SetBool(IsRunning, running);
    }
}
