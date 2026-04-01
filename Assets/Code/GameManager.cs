using UnityEngine;
#if UNITY_ANDROID
using UnityEngine.Android;
#endif

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    public enum GamePhase
    {
        Phase1_BatterySearch,
        Phase2_VRExploration,
        Phase3_WeaponSearch,
        Phase4_Combat,
        Phase5_Victory
    }

    public GamePhase currentPhase = GamePhase.Phase1_BatterySearch;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        RequestPermissions();
    }

    void Start()
    {
        SuppressBoundary(true);
    }

    public void SuppressBoundary(bool suppress)
    {
        if (OVRManager.instance != null)
            OVRManager.instance.shouldBoundaryVisibilityBeSuppressed = suppress;
    }

    void RequestPermissions()
    {
#if UNITY_ANDROID
        var permissionsNeeded = new System.Collections.Generic.List<string>();

        if (!Permission.HasUserAuthorizedPermission("com.oculus.permission.USE_SCENE"))
            permissionsNeeded.Add("com.oculus.permission.USE_SCENE");

        if (!Permission.HasUserAuthorizedPermission(Permission.Microphone))
            permissionsNeeded.Add(Permission.Microphone);

        if (permissionsNeeded.Count > 0)
            Permission.RequestUserPermissions(permissionsNeeded.ToArray());
#endif
    }

    public void SetPhase(GamePhase newPhase)
    {
        currentPhase = newPhase;
        Debug.Log("Phase changed to: " + newPhase);

        if (NPCConversation.Instance != null)
            NPCConversation.Instance.OnPhaseChanged(newPhase);
    }
}
