using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

// Membuat prefab dari setiap FBX di Assets/Models, memasang GrowthStageController,
// menormalisasi skala AR, dan menghubungkannya ke aset PlantData di Assets/Data.
public static class PlantARPrefabGenerator
{
    private const string ModelsFolder = "Assets/Models";
    private const string PrefabsFolder = "Assets/Prefabs";
    private const string DataFolder = "Assets/Data";
    private const float TargetMaxHeightMeters = 0.18f; // Tinggi ideal di atas marker 0.1 m

    [MenuItem("Tools/Plant AR/Generate Plant Prefabs", false, 2)]
    public static void GeneratePlantPrefabs()
    {
        if (!AssetDatabase.IsValidFolder(PrefabsFolder))
            AssetDatabase.CreateFolder("Assets", "Prefabs");

        // Muat semua PlantData berdasarkan id
        var dataById = new Dictionary<string, PlantData>(StringComparer.OrdinalIgnoreCase);
        foreach (string guid in AssetDatabase.FindAssets("t:PlantData", new[] { DataFolder }))
        {
            string dataPath = AssetDatabase.GUIDToAssetPath(guid);
            var data = AssetDatabase.LoadAssetAtPath<PlantData>(dataPath);
            if (data != null && !string.IsNullOrEmpty(data.id))
                dataById[data.id.Trim()] = data;
        }

        string[] modelGuids = AssetDatabase.FindAssets("t:Model", new[] { ModelsFolder });
        int createdCount = 0;
        int linkedCount = 0;

        foreach (string guid in modelGuids)
        {
            string fbxPath = AssetDatabase.GUIDToAssetPath(guid);
            if (!fbxPath.EndsWith(".fbx", StringComparison.OrdinalIgnoreCase)) continue;

            var fbxAsset = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
            if (fbxAsset == null) continue;

            string id = Path.GetFileNameWithoutExtension(fbxPath);
            string prefabPath = $"{PrefabsFolder}/{id}.prefab";

            GameObject root = new GameObject(id);
            try
            {
                GameObject modelInstance = (GameObject)PrefabUtility.InstantiatePrefab(fbxAsset);
                modelInstance.name = "Model";
                modelInstance.transform.SetParent(root.transform, false);

                // Unpack agar node tahap dapat diatur aktif/nonaktif dengan bersih di prefab.
                PrefabUtility.UnpackPrefabInstance(modelInstance, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);

                // Nonaktifkan objek animasi/helper terpisah agar tidak tumpang tindih dengan tahap 1-4.
                var stageObjects = FindAndConfigureStages(modelInstance.transform);

                // Perbaiki orientasi tahap yang tumbuh menyamping (+Z) agar tegak ke atas (+Y) tanpa memutar Soil.
                FixSidewaysStages(stageObjects);

                // Normalisasi skala Model agar muat proporsional di atas marker 10 cm.
                NormalizeModelScale(modelInstance.transform, stageObjects);

                var controller = root.AddComponent<GrowthStageController>();
                controller.SetStages(stageObjects, modelInstance.transform);

                GameObject savedPrefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
                createdCount++;

                if (dataById.TryGetValue(id, out var plantData))
                {
                    plantData.prefab = savedPrefab;
                    EditorUtility.SetDirty(plantData);
                    linkedCount++;
                }
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        string summary = $"Prefab tanaman selesai dibuat: {createdCount} prefab, terhubung ke {linkedCount} PlantData.";
        Debug.Log("[Plant AR] " + summary);
    }

    private static GameObject[] FindAndConfigureStages(Transform modelRoot)
    {
        var numbered = new SortedDictionary<int, GameObject>();
        var sizeStages = new GameObject[3]; // Fallback 3 tahap (Small, Medium, Large)

        for (int i = 0; i < modelRoot.childCount; i++)
        {
            Transform child = modelRoot.GetChild(i);
            string name = child.name;

            // Matikan node *_Growth / Anim_Root agar tidak bertumpuk dengan objek tahap.
            if (name.IndexOf("Growth", StringComparison.OrdinalIgnoreCase) >= 0 ||
                name.IndexOf("Anim", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                child.gameObject.SetActive(false);
                continue;
            }

            // Cocokkan pola Stage_1 / Stage1 / S1
            var match = Regex.Match(name, @"(?:Stage_?|S)(\d+)", RegexOptions.IgnoreCase);
            if (match.Success && int.TryParse(match.Groups[1].Value, out int stageNum) && stageNum >= 1 && stageNum <= 4)
            {
                numbered[stageNum] = child.gameObject;
                continue;
            }

            if (name.IndexOf("Small", StringComparison.OrdinalIgnoreCase) >= 0)
                sizeStages[0] = child.gameObject;
            else if (name.IndexOf("Medium", StringComparison.OrdinalIgnoreCase) >= 0)
                sizeStages[1] = child.gameObject;
            else if (name.Equals("MangoTree3D_PlantAR", StringComparison.OrdinalIgnoreCase) ||
                     name.IndexOf("Large", StringComparison.OrdinalIgnoreCase) >= 0)
                sizeStages[2] = child.gameObject;
        }

        if (numbered.Count > 0)
        {
            var result = new List<GameObject>();
            foreach (var kv in numbered)
            {
                kv.Value.transform.localPosition = new Vector3(0f, kv.Value.transform.localPosition.y, 0f);
                result.Add(kv.Value);
            }
            return result.ToArray();
        }

        var fallbackList = new List<GameObject>();
        foreach (var go in sizeStages)
        {
            if (go != null)
            {
                go.transform.localPosition = new Vector3(0f, go.transform.localPosition.y, 0f);
                fallbackList.Add(go);
            }
        }

        if (fallbackList.Count > 0)
            return fallbackList.ToArray();

        // Fallback terakhir: jadikan child pertama sebagai satu-satunya tahap.
        return modelRoot.childCount > 0 ? new[] { modelRoot.GetChild(0).gameObject } : Array.Empty<GameObject>();
    }

    private static void FixSidewaysStages(GameObject[] stageObjects)
    {
        foreach (var stage in stageObjects)
        {
            if (stage == null) continue;

            bool prevActive = stage.activeSelf;
            stage.SetActive(true);

            Bounds nonSoilBounds = CalculateNonSoilBounds(stage.transform, out bool hasNonSoil);
            if (hasNonSoil &&
                nonSoilBounds.size.z >= nonSoilBounds.size.y * 0.95f &&
                nonSoilBounds.center.z > Mathf.Abs(nonSoilBounds.center.y) * 2.0f)
            {
                for (int i = 0; i < stage.transform.childCount; i++)
                {
                    Transform child = stage.transform.GetChild(i);
                    if (child.name.IndexOf("Soil", StringComparison.OrdinalIgnoreCase) >= 0)
                        continue;

                    child.localRotation = child.localRotation * Quaternion.Euler(-90f, 0f, 0f);
                }
            }

            stage.SetActive(prevActive);
        }
    }

    private static Bounds CalculateNonSoilBounds(Transform stageRoot, out bool hasBounds)
    {
        Bounds bounds = new Bounds(stageRoot.position, Vector3.zero);
        hasBounds = false;

        for (int i = 0; i < stageRoot.childCount; i++)
        {
            Transform child = stageRoot.GetChild(i);
            if (child.name.IndexOf("Soil", StringComparison.OrdinalIgnoreCase) >= 0)
                continue;

            foreach (var r in child.GetComponentsInChildren<Renderer>(true))
            {
                if (!hasBounds)
                {
                    bounds = r.bounds;
                    hasBounds = true;
                }
                else
                {
                    bounds.Encapsulate(r.bounds);
                }
            }
        }

        return bounds;
    }

    private static void NormalizeModelScale(Transform modelTransform, GameObject[] stageObjects)
    {
        float maxHeight = 0f;
        foreach (var stage in stageObjects)
        {
            if (stage == null) continue;
            bool prevActive = stage.activeSelf;
            stage.SetActive(true);
            Bounds b = CalculateBounds(stage);
            if (b.size.y > maxHeight)
                maxHeight = b.size.y;
            stage.SetActive(prevActive);
        }

        if (maxHeight > 0.001f)
        {
            float uniformScale = TargetMaxHeightMeters / maxHeight;
            modelTransform.localScale = Vector3.one * uniformScale;
        }
    }

    private static Bounds CalculateBounds(GameObject root)
    {
        var renderers = root.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0)
            return new Bounds(root.transform.position, Vector3.zero);

        Bounds bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
            bounds.Encapsulate(renderers[i].bounds);
        return bounds;
    }
}
