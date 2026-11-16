#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using System.IO;

public class ParcoursModuleBuilder : EditorWindow
{
    [Header("Block Templates")]
    private GameObject standardBlockTemplate;
    private GameObject iceBlockTemplate;

    [Header("Physics Sync")]
    private float gravity = -28f;
    private float jumpHeight = 1.35f;

    [Header("Height Variation for the Next Module")]
    private float targetHeightOffset = 0f;

    [MenuItem("Parcours Tools/Module Spawner & Prefab Generator")]
    public static void ShowWindow()
    {
        ParcoursModuleBuilder window = GetWindow<ParcoursModuleBuilder>("Parcours Builder");
        window.minSize = new Vector2(360, 460);
    }

    private void OnGUI()
    {
        GUILayout.Label("1. Assign Your Blocks", EditorStyles.boldLabel);
        standardBlockTemplate = (GameObject)EditorGUILayout.ObjectField("Standard Block", standardBlockTemplate, typeof(GameObject), true);
        iceBlockTemplate = (GameObject)EditorGUILayout.ObjectField("Ice Block", iceBlockTemplate, typeof(GameObject), true);

        EditorGUILayout.Space(10);
        GUILayout.Label("2. Height Setup (Start -> Goal)", EditorStyles.boldLabel);
        targetHeightOffset = EditorGUILayout.Slider("Target Height Difference (m)", targetHeightOffset, -4.0f, 1.25f);

        EditorGUILayout.Space(10);
        GUILayout.Label("3. Spawn a Single Module in the Scene", EditorStyles.boldLabel);

        float v0y = Mathf.Sqrt(2f * Mathf.Abs(gravity) * jumpHeight);
        float airTime = CalculateAirTime(targetHeightOffset, v0y, gravity);

        
        float easyGap = Mathf.Max(0.5f, (4.5f * airTime) - 0.20f);
        float mediumGap = Mathf.Max(0.5f, (6.0f * airTime) - 0.15f);
        float hardChainGap = Mathf.Max(0.5f, (6.55f * airTime) + 0.10f);
        float iceGap = Mathf.Max(0.5f, (8.0f * airTime) - 0.10f);

        GUI.backgroundColor = new Color(0.4f, 1f, 0.4f);
        if (GUILayout.Button($"Spawn EASY Module (Walk | {easyGap:F2}m gap)", GUILayout.Height(32)))
        {
            SpawnModule("Module_Easy_Walk", standardBlockTemplate, standardBlockTemplate, easyGap, targetHeightOffset, false);
        }

        GUI.backgroundColor = new Color(1f, 0.9f, 0.3f);
        if (GUILayout.Button($"Spawn MEDIUM Module (Sprint 6.0 | {mediumGap:F2}m gap)", GUILayout.Height(32)))
        {
            SpawnModule("Module_Medium_Sprint", standardBlockTemplate, standardBlockTemplate, mediumGap, targetHeightOffset, false);
        }

        GUI.backgroundColor = new Color(1f, 0.4f, 0.4f);
        if (GUILayout.Button($"Spawn HARD Module (Only with 6.55 Chain | {hardChainGap:F2}m gap)", GUILayout.Height(32)))
        {
            SpawnModule("Module_Hard_ChainOnly", standardBlockTemplate, standardBlockTemplate, hardChainGap, targetHeightOffset, false);
        }

        GUI.backgroundColor = new Color(0.3f, 0.9f, 1f);
        if (GUILayout.Button($"Spawn ICE Module (8.0 Slide-Jump | {iceGap:F2}m gap)", GUILayout.Height(32)))
        {
            SpawnModule("Module_IceSlide_8", iceBlockTemplate != null ? iceBlockTemplate : standardBlockTemplate, standardBlockTemplate, iceGap, targetHeightOffset, true);
        }

        GUI.backgroundColor = Color.white;
        EditorGUILayout.Space(15);
        GUILayout.Label("4. Save All as Prefabs", EditorStyles.boldLabel);

        if (GUILayout.Button("Save All 4 Base Modules as Prefabs", GUILayout.Height(36)))
        {
            GenerateAllPrefabs();
        }
    }

    private GameObject SpawnModule(string moduleName, GameObject startTemplate, GameObject endTemplate, float edgeToEdgeGap, float heightDiff, bool isIceStart)
    {
        GameObject root = new GameObject(moduleName);
        Undo.RegisterCreatedObjectUndo(root, "Create Parcours Module");

        if (SceneView.lastActiveSceneView != null)
        {
            Transform camTransform = SceneView.lastActiveSceneView.camera.transform;
            root.transform.position = camTransform.position + camTransform.forward * 6f;
            root.transform.position = new Vector3(
                Mathf.Round(root.transform.position.x),
                Mathf.Round(root.transform.position.y),
                Mathf.Round(root.transform.position.z)
            );
        }

        GameObject startBlock = CreateBlockInstance(startTemplate, "Start_Platform", root.transform);
        GameObject endBlock = CreateBlockInstance(endTemplate, "Target_Platform", root.transform);

        startBlock.transform.localPosition = Vector3.zero;

        Vector3 startEdge = IceJumpGizmo.CalculateExactFrontEdge(startBlock.transform);
        float endHalfLength = GetForwardHalfExtent(endBlock, 1.5f);

        float centerToCenterZ = startEdge.z + edgeToEdgeGap + endHalfLength;
        endBlock.transform.localPosition = new Vector3(0f, heightDiff, centerToCenterZ);

        if (isIceStart && startBlock.GetComponent<IceSurface>() == null)
        {
            startBlock.AddComponent<IceSurface>();
        }

        IceJumpGizmo gizmo = startBlock.GetComponent<IceJumpGizmo>();
        if (gizmo == null) gizmo = startBlock.AddComponent<IceJumpGizmo>();

        gizmo.SetLaunchOffset(startEdge);
        gizmo.SetLaunchWorldRotation(startBlock.transform.rotation);

        Selection.activeGameObject = root;
        return root;
    }

    private GameObject CreateBlockInstance(GameObject template, string name, Transform parent)
    {
        GameObject obj;
        if (template != null)
        {
            obj = Instantiate(template, parent);
            obj.name = name;
        }
        else
        {
            obj = GameObject.CreatePrimitive(PrimitiveType.Cube);
            obj.name = name;
            obj.transform.SetParent(parent);
            obj.transform.localScale = new Vector3(2.5f, 1f, 2.5f);
        }
        return obj;
    }

    private float GetForwardHalfExtent(GameObject obj, float fallbackHalfSize)
    {
        Renderer[] renderers = obj.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0) return fallbackHalfSize;

        Bounds combinedBounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
        {
            combinedBounds.Encapsulate(renderers[i].bounds);
        }
        return combinedBounds.extents.z;
    }

    private float CalculateAirTime(float deltaY, float v0y, float g)
    {
        float a = 0.5f * g;
        float b = v0y;
        float c = -deltaY;
        float disc = (b * b) - (4f * a * c);
        if (disc < 0f) return 0.3f;

        float t1 = (-b + Mathf.Sqrt(disc)) / (2f * a);
        float t2 = (-b - Mathf.Sqrt(disc)) / (2f * a);
        return Mathf.Max(t1, t2);
    }

    private void GenerateAllPrefabs()
    {
        string folderPath = "Assets/Prefabs/ParcoursModules";
        if (!Directory.Exists(folderPath))
        {
            Directory.CreateDirectory(folderPath);
        }

        float v0y = Mathf.Sqrt(2f * Mathf.Abs(gravity) * jumpHeight);
        float airTime = CalculateAirTime(0f, v0y, gravity);

        SaveAsPrefab("Module_Easy_Walk", standardBlockTemplate, standardBlockTemplate, (4.5f * airTime) - 0.20f, 0f, false, folderPath);
        SaveAsPrefab("Module_Medium_Sprint", standardBlockTemplate, standardBlockTemplate, (6.0f * airTime) - 0.15f, 0f, false, folderPath);
        SaveAsPrefab("Module_Hard_ChainOnly", standardBlockTemplate, standardBlockTemplate, (6.55f * airTime) + 0.10f, 0f, false, folderPath);
        SaveAsPrefab("Module_IceSlide_8", iceBlockTemplate != null ? iceBlockTemplate : standardBlockTemplate, standardBlockTemplate, (8.0f * airTime) - 0.10f, 0f, true, folderPath);

        AssetDatabase.Refresh();
        Debug.Log("Alle 4 Parcours-Module gespeichert!");
    }

    private void SaveAsPrefab(string name, GameObject start, GameObject end, float gap, float height, bool isIce, string folder)
    {
        GameObject tempObj = SpawnModule(name, start, end, gap, height, isIce);
        tempObj.transform.position = Vector3.zero;
        string localPath = $"{folder}/{name}.prefab";
        localPath = AssetDatabase.GenerateUniqueAssetPath(localPath);
        PrefabUtility.SaveAsPrefabAsset(tempObj, localPath);
        DestroyImmediate(tempObj);
    }
}
#endif