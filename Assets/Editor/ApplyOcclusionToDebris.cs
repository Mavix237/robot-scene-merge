using UnityEngine;
using UnityEditor;

public static class ApplyOcclusionToDebris
{
    [MenuItem("OuO Tools/Apply Occlusion Material to All Debris Items")]
    static void Apply()
    {
        Material occMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Code/Occ.mat");
        if (occMat == null)
        {
            Debug.LogError("Could not find Occ.mat at Assets/Code/Occ.mat");
            return;
        }

        DebrisItem[] items = Object.FindObjectsOfType<DebrisItem>(includeInactive: true);
        if (items.Length == 0)
        {
            Debug.LogWarning("No DebrisItem components found in the scene.");
            return;
        }

        int count = 0;
        foreach (DebrisItem item in items)
        {
            Renderer[] renderers = item.GetComponentsInChildren<Renderer>(includeInactive: true);
            foreach (Renderer r in renderers)
            {
                // Add Occ.mat as an extra material slot if not already present
                Material[] mats = r.sharedMaterials;
                bool alreadyApplied = System.Array.Exists(mats, m => m == occMat);
                if (alreadyApplied) continue;

                Material[] newMats = new Material[mats.Length + 1];
                mats.CopyTo(newMats, 0);
                newMats[mats.Length] = occMat;
                r.sharedMaterials = newMats;

                EditorUtility.SetDirty(r.gameObject);
                count++;
            }
        }

        Debug.Log($"Applied Occ.mat to {count} renderer(s) across {items.Length} DebrisItem(s).");
    }

    [MenuItem("OuO Tools/Remove Occlusion Material from All Debris Items")]
    static void Remove()
    {
        Material occMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Code/Occ.mat");
        if (occMat == null) return;

        DebrisItem[] items = Object.FindObjectsOfType<DebrisItem>(includeInactive: true);
        int count = 0;
        foreach (DebrisItem item in items)
        {
            Renderer[] renderers = item.GetComponentsInChildren<Renderer>(includeInactive: true);
            foreach (Renderer r in renderers)
            {
                Material[] mats = r.sharedMaterials;
                var newMats = System.Array.FindAll(mats, m => m != occMat);
                if (newMats.Length == mats.Length) continue;

                r.sharedMaterials = newMats;
                EditorUtility.SetDirty(r.gameObject);
                count++;
            }
        }

        Debug.Log($"Removed Occ.mat from {count} renderer(s).");
    }
}
