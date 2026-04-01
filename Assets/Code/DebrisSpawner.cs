using UnityEngine;
using System.Collections;
using System.Collections.Generic;

// Attach to a GameObject that also has OVRSceneManager.
// Spawns debris prefabs on real-world horizontal surfaces after the room model loads.
// Falls back to fixed positions around a reference transform if room scan fails.
[RequireComponent(typeof(OVRSceneManager))]
public class DebrisSpawner : MonoBehaviour
{
    [Header("Debris Prefabs (Phase 1)")]
    [Tooltip("Assign all debris item prefabs here. One will be the battery (isCorrectItem = true), rest are decoys.")]
    public GameObject[] phase1Prefabs;

    [Header("Spawn Settings")]
    public float minSurfaceHeight = 0.4f;
    public float maxSurfaceHeight = 1.3f;
    public float edgeMargin       = 0.15f;
    public float itemSpacing      = 0.4f;
    public float surfaceOffset    = 0.06f;

    [Header("Fallback Spawn (used if room scan fails)")]
    [Tooltip("Items will spawn around this transform (drag OuO here). If empty, uses this object's position.")]
    public Transform fallbackCenter;
    [Tooltip("Radius around fallbackCenter to scatter items at floor level")]
    public float fallbackRadius = 0.8f;

    [Header("Startup Status")]
    [Tooltip("Drag the Status TextMeshPro here to show setup messages before gameplay begins")]
    public TMPro.TextMeshPro statusText;

    OVRSceneManager sceneManager;
    readonly List<Vector3> spawnedPositions = new List<Vector3>();
    readonly List<GameObject> spawnedItems  = new List<GameObject>();

    void Awake()
    {
        sceneManager = GetComponent<OVRSceneManager>();
        sceneManager.SceneModelLoadedSuccessfully            += OnSceneLoaded;
        sceneManager.NoSceneModelToLoad                      += OnNoSceneModel;
        sceneManager.LoadSceneModelFailedPermissionNotGranted += OnPermissionNotGranted;

        Debug.Log("[DebrisSpawner] Awake — sceneManager found: " + (sceneManager != null));
        Debug.Log("[DebrisSpawner] phase1Prefabs count: " + (phase1Prefabs != null ? phase1Prefabs.Length : 0));
    }

    IEnumerator Start()
    {
        SetStatus("Setting up your space...");
        Debug.Log("[DebrisSpawner] Start — waiting for USE_SCENE permission...");

#if UNITY_ANDROID
        float timeout = 15f;
        float elapsed = 0f;
        while (!UnityEngine.Android.Permission.HasUserAuthorizedPermission("com.oculus.permission.USE_SCENE"))
        {
            elapsed += Time.deltaTime;
            if (elapsed >= timeout)
            {
                Debug.LogWarning("[DebrisSpawner] USE_SCENE permission not granted after 15s — using fallback spawn.");
                SetStatus("");
                SpawnFallback();
                yield break;
            }
            SetStatus("Please allow space permission to continue...");
            yield return null;
        }

        Debug.Log("[DebrisSpawner] USE_SCENE permission granted.");
#endif

        SetStatus("Loading your room...");
        Debug.Log("[DebrisSpawner] Calling LoadSceneModel...");
        sceneManager.LoadSceneModel();
    }

    void OnPermissionNotGranted()
    {
        Debug.LogWarning("[DebrisSpawner] LoadSceneModel failed — permission not granted. Using fallback spawn.");
        SetStatus("");
        SpawnFallback();
    }

    void OnNoSceneModel()
    {
        Debug.LogWarning("[DebrisSpawner] No room scan found on device. Using fallback spawn. " +
                         "To fix: Quest Settings > Physical Space > Space Setup.");
        SetStatus("");
        SpawnFallback();
    }

    void OnSceneLoaded()
    {
        Debug.Log("[DebrisSpawner] Room model loaded successfully.");
        SetStatus("");
        StartCoroutine(SpawnPhase1());
    }

    void OnDestroy()
    {
        if (sceneManager == null) return;
        sceneManager.SceneModelLoadedSuccessfully            -= OnSceneLoaded;
        sceneManager.NoSceneModelToLoad                      -= OnNoSceneModel;
        sceneManager.LoadSceneModelFailedPermissionNotGranted -= OnPermissionNotGranted;
    }

    IEnumerator SpawnPhase1()
    {
        yield return null;
        yield return null;

        if (phase1Prefabs == null || phase1Prefabs.Length == 0)
        {
            Debug.LogError("[DebrisSpawner] phase1Prefabs is empty! Assign prefabs in Inspector.");
            yield break;
        }

        var surfaces = GatherHorizontalSurfaces();
        Debug.Log($"[DebrisSpawner] Found {surfaces.Count} valid surface(s) in room scan.");

        if (surfaces.Count == 0)
        {
            Debug.LogWarning("[DebrisSpawner] No usable surfaces found — using fallback spawn.");
            SpawnFallback();
            yield break;
        }

        Debug.Log($"[DebrisSpawner] Placing {phase1Prefabs.Length} item(s) on surfaces.");
        spawnedPositions.Clear();

        foreach (GameObject prefab in phase1Prefabs)
        {
            if (prefab == null) { Debug.LogWarning("[DebrisSpawner] Null prefab slot — skipping."); continue; }
            bool placed = TryPlaceItem(prefab, surfaces);
            Debug.Log($"[DebrisSpawner] '{prefab.name}' placed: {placed}");
        }
    }

    // Spawns items in a circle around fallbackCenter at floor level
    void SpawnFallback()
    {
        if (phase1Prefabs == null || phase1Prefabs.Length == 0)
        {
            Debug.LogError("[DebrisSpawner] phase1Prefabs is empty! Cannot spawn fallback items.");
            return;
        }

        Vector3 center = fallbackCenter != null
            ? fallbackCenter.position
            : transform.position;

        // Put items at floor level (y = 0) or slightly above center's y
        float floorY = center.y - 0.8f;

        Debug.Log($"[DebrisSpawner] Fallback spawning {phase1Prefabs.Length} item(s) around {center}");

        for (int i = 0; i < phase1Prefabs.Length; i++)
        {
            if (phase1Prefabs[i] == null) continue;

            float angle    = i * (360f / phase1Prefabs.Length);
            float rad      = angle * Mathf.Deg2Rad;
            Vector3 offset = new Vector3(Mathf.Cos(rad), 0f, Mathf.Sin(rad)) * fallbackRadius;
            Vector3 pos    = new Vector3(center.x + offset.x, floorY, center.z + offset.z);

            Quaternion rot     = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
            GameObject spawned = Instantiate(phase1Prefabs[i], pos, rot);
            spawnedItems.Add(spawned);

            Debug.Log($"[DebrisSpawner] Fallback placed '{phase1Prefabs[i].name}' at {pos}");
        }
    }

    List<OVRScenePlane> GatherHorizontalSurfaces()
    {
        var result  = new List<OVRScenePlane>();
        var anchors = FindObjectsByType<OVRSceneAnchor>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);

        Debug.Log($"[DebrisSpawner] Found {anchors.Length} scene anchor(s) total.");

        foreach (var anchor in anchors)
        {
            var classification = anchor.GetComponent<OVRSemanticClassification>();
            if (classification == null) continue;

            bool isUsable = classification.Contains(OVRSceneManager.Classification.Floor)
                         || classification.Contains(OVRSceneManager.Classification.Table)
                         || classification.Contains(OVRSceneManager.Classification.Desk)
                         || classification.Contains(OVRSceneManager.Classification.Couch)
                         || classification.Contains(OVRSceneManager.Classification.Other);

            if (!isUsable) continue;

            var plane = anchor.GetComponent<OVRScenePlane>();
            if (plane == null) continue;

            float height = anchor.transform.position.y;
            Debug.Log($"[DebrisSpawner] Surface '{string.Join(",", classification.Labels)}' at height {height:F2}m");

            if (height < minSurfaceHeight || height > maxSurfaceHeight)
            {
                Debug.Log($"[DebrisSpawner]  → Skipped (outside range {minSurfaceHeight}–{maxSurfaceHeight}m)");
                continue;
            }

            result.Add(plane);
        }

        return result;
    }

    bool TryPlaceItem(GameObject prefab, List<OVRScenePlane> surfaces)
    {
        for (int attempt = 0; attempt < 40; attempt++)
        {
            OVRScenePlane plane = surfaces[Random.Range(0, surfaces.Count)];

            float halfW = plane.Width  * 0.5f - edgeMargin;
            float halfH = plane.Height * 0.5f - edgeMargin;
            if (halfW <= 0 || halfH <= 0) continue;

            float   localX   = Random.Range(-halfW, halfW);
            float   localY   = Random.Range(-halfH, halfH);
            Vector3 worldPos = plane.transform.TransformPoint(new Vector3(localX, localY, 0f));
            worldPos += plane.transform.forward * surfaceOffset;

            bool tooClose = false;
            foreach (Vector3 existing in spawnedPositions)
                if (Vector3.Distance(worldPos, existing) < itemSpacing) { tooClose = true; break; }

            if (tooClose) continue;

            Quaternion rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
            GameObject spawned  = Instantiate(prefab, worldPos, rotation);
            spawnedItems.Add(spawned);
            spawnedPositions.Add(worldPos);
            return true;
        }
        return false;
    }

    void SetStatus(string msg)
    {
        if (statusText != null) statusText.text = msg;
        if (!string.IsNullOrEmpty(msg)) Debug.Log("[DebrisSpawner] " + msg);
    }

    public void ClearSpawnedItems()
    {
        foreach (GameObject item in spawnedItems)
            if (item != null) Destroy(item);
        spawnedItems.Clear();
        spawnedPositions.Clear();
    }
}
