using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;
using TMPro;
#if UNITY_ANDROID
using UnityEngine.Android;
#endif

// Attach to a GameObject that also has OVRSceneManager.
// 1. Requests USE_SCENE + Microphone permissions
// 2. Loads the room scan (triggers "please scan your room" here if needed)
// 3. Waits for room data to be ready, then loads MRTest
// Both MRTest and DestructibleTest will reload room data silently
// since permission is already granted and room is already scanned.
[RequireComponent(typeof(OVRSceneManager))]
public class StartupManager : MonoBehaviour
{
    [Tooltip("Scene to load once room data is ready")]
    public string nextScene = "MRTest";

    [Tooltip("Max seconds to wait for permissions before proceeding anyway")]
    public float permissionTimeout = 15f;

    [Tooltip("Optional status label in the scene")]
    public TextMeshPro statusText;

    OVRSceneManager sceneManager;
    bool roomLoaded = false;
    bool roomFailed = false;

    void Awake()
    {
        sceneManager = GetComponent<OVRSceneManager>();
        sceneManager.SceneModelLoadedSuccessfully += OnRoomLoaded;
        sceneManager.NoSceneModelToLoad            += OnRoomFailed;
        sceneManager.LoadSceneModelFailedPermissionNotGranted += OnRoomFailed;
    }

    void OnDestroy()
    {
        if (sceneManager == null) return;
        sceneManager.SceneModelLoadedSuccessfully -= OnRoomLoaded;
        sceneManager.NoSceneModelToLoad            -= OnRoomFailed;
        sceneManager.LoadSceneModelFailedPermissionNotGranted -= OnRoomFailed;
    }

    void OnRoomLoaded() { roomLoaded = true; }
    void OnRoomFailed() { roomFailed = true; }

    IEnumerator Start()
    {
        SetStatus("Setting up your space...");

#if UNITY_ANDROID
        // Step 1 — request permissions
        var needed = new System.Collections.Generic.List<string>();
        if (!Permission.HasUserAuthorizedPermission("com.oculus.permission.USE_SCENE"))
            needed.Add("com.oculus.permission.USE_SCENE");
        if (!Permission.HasUserAuthorizedPermission(Permission.Microphone))
            needed.Add(Permission.Microphone);

        if (needed.Count > 0)
            Permission.RequestUserPermissions(needed.ToArray());

        // Step 2 — wait for USE_SCENE permission (required for room load)
        float elapsed = 0f;
        while (!Permission.HasUserAuthorizedPermission("com.oculus.permission.USE_SCENE"))
        {
            elapsed += Time.deltaTime;
            if (elapsed >= permissionTimeout)
            {
                Debug.LogWarning("[Startup] USE_SCENE permission timed out — proceeding anyway.");
                break;
            }
            SetStatus("Please allow space permission to continue...");
            yield return null;
        }
#endif

        // Step 3 — trigger room scan / load room data
        SetStatus("Loading your room...");
        sceneManager.LoadSceneModel();

        // Step 4 — wait for room data (or failure)
        yield return new WaitUntil(() => roomLoaded || roomFailed);

        if (roomFailed)
            Debug.LogWarning("[Startup] Room model failed or not found — experience may be limited.");

        SetStatus("Ready!");
        yield return new WaitForSeconds(0.5f);

        SceneManager.LoadScene(nextScene);
    }

    void SetStatus(string msg)
    {
        Debug.Log("[Startup] " + msg);
        if (statusText != null) statusText.text = msg;
    }
}
