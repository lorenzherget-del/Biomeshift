#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using System.IO;

public class TreeMaterialMatcher : EditorWindow
{
    [MenuItem("Parcours Tools/Match LowPoly Tree Colors to Terrain")]
    public static void AutoFixTerrainTrees()
    {
        
        Color targetFoliageColor = new Color(0.36f, 0.50f, 0.24f, 1.0f); 
        Color targetTrunkColor   = new Color(0.38f, 0.27f, 0.18f, 1.0f); 

        string customMatFolder = "Assets/LowPolyTrees/CustomTreeMaterials";
        if (!Directory.Exists(customMatFolder))
        {
            Directory.CreateDirectory(customMatFolder);
        }

        int modifiedTrees = 0;

        
        Terrain[] terrains = Object.FindObjectsByType<Terrain>(FindObjectsSortMode.None);
        foreach (Terrain terrain in terrains)
        {
            if (terrain.terrainData == null) continue;

            TreePrototype[] prototypes = terrain.terrainData.treePrototypes;
            for (int i = 0; i < prototypes.Length; i++)
            {
                GameObject treePrefab = prototypes[i].prefab;
                if (treePrefab == null) continue;

                
                string assetPath = AssetDatabase.GetAssetPath(treePrefab);
                if (assetPath.EndsWith(".fbx", System.StringComparison.OrdinalIgnoreCase) ||
                    assetPath.EndsWith(".obj", System.StringComparison.OrdinalIgnoreCase))
                {
                    string prefabPath = $"{customMatFolder}/{treePrefab.name}_TerrainPrefab.prefab";
                    GameObject existingPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
                    if (existingPrefab == null)
                    {
                        GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(treePrefab);
                        existingPrefab = PrefabUtility.SaveAsPrefabAsset(instance, prefabPath);
                        Object.DestroyImmediate(instance);
                    }
                    treePrefab = existingPrefab;
                    prototypes[i].prefab = treePrefab;
                }

                
                Renderer[] renderers = treePrefab.GetComponentsInChildren<Renderer>(true);
                foreach (Renderer rend in renderers)
                {
                    Material[] sharedMats = rend.sharedMaterials;
                    bool changedMatArray = false;

                    for (int m = 0; m < sharedMats.Length; m++)
                    {
                        Material origMat = sharedMats[m];
                        if (origMat == null) continue;

                        string matPath = AssetDatabase.GetAssetPath(origMat);
                        Material editableMat = origMat;

                        
                        if (!matPath.EndsWith(".mat", System.StringComparison.OrdinalIgnoreCase))
                        {
                            string newMatPath = $"{customMatFolder}/{origMat.name}_Adjusted.mat";
                            editableMat = AssetDatabase.LoadAssetAtPath<Material>(newMatPath);
                            if (editableMat == null)
                            {
                                editableMat = new Material(origMat);
                                AssetDatabase.CreateAsset(editableMat, newMatPath);
                            }
                            sharedMats[m] = editableMat;
                            changedMatArray = true;
                        }

                        
                        TintTreeMaterial(editableMat, targetFoliageColor, targetTrunkColor);
                    }

                    if (changedMatArray)
                    {
                        rend.sharedMaterials = sharedMats;
                        EditorUtility.SetDirty(rend);
                    }
                }

                PrefabUtility.SavePrefabAsset(treePrefab);
                modifiedTrees++;
            }

            
            terrain.terrainData.treePrototypes = prototypes;
            terrain.terrainData.RefreshPrototypes();
            EditorUtility.SetDirty(terrain.terrainData);
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        SceneView.RepaintAll();

        Debug.Log($"Terrain updated: {modifiedTrees} tree types were recolored and updated.");
    }

    private static void TintTreeMaterial(Material mat, Color foliageCol, Color trunkCol)
    {
        string matName = mat.name.ToLower();
        Color oldColor = mat.HasProperty("_BaseColor") ? mat.GetColor("_BaseColor") : 
                        (mat.HasProperty("_Color") ? mat.GetColor("_Color") : Color.white);

        
        bool isTrunk = matName.Contains("bark") || matName.Contains("trunk") || matName.Contains("wood") ||
                       matName.Contains("branch") ||
                       (oldColor.r > oldColor.g + 0.05f);

        Color finalColor = isTrunk ? trunkCol : foliageCol;

        
        Texture mainTex = mat.HasProperty("_BaseMap") ? mat.GetTexture("_BaseMap") : mat.mainTexture;
        if (mainTex != null)
        {
            finalColor = isTrunk ? new Color(0.65f, 0.50f, 0.38f, 1f) : new Color(0.55f, 0.72f, 0.38f, 1f);
        }

        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", finalColor);
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", finalColor);
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.05f);
        if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", 0.05f);

        EditorUtility.SetDirty(mat);
    }
}
#endif