#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
using System.IO;

public class EnemyAnimatorBuilder : EditorWindow
{
    private AnimationClip idleClip;
    private AnimationClip runClip;
    private AnimationClip attackClip;
    private AnimationClip deathClip;
    private string controllerName = "Enemy_Forest_Controller";

    [MenuItem("Tools/Build Enemy Animator Controller")]
    public static void ShowWindow()
    {
        GetWindow<EnemyAnimatorBuilder>("Enemy Animator Builder");
    }

    private void OnGUI()
    {
        GUILayout.Label("1. Animations-Clips aus dem Asset-Pack reinziehen", EditorStyles.boldLabel);
        EditorGUILayout.Space(4);

        idleClip = (AnimationClip)EditorGUILayout.ObjectField("Idle Animation", idleClip, typeof(AnimationClip), false);
        runClip = (AnimationClip)EditorGUILayout.ObjectField("Run Animation", runClip, typeof(AnimationClip), false);
        attackClip = (AnimationClip)EditorGUILayout.ObjectField("Attack Animation", attackClip, typeof(AnimationClip), false);
        deathClip = (AnimationClip)EditorGUILayout.ObjectField("Death Animation", deathClip, typeof(AnimationClip), false);

        EditorGUILayout.Space(10);
        controllerName = EditorGUILayout.TextField("Dateiname", controllerName);

        EditorGUILayout.Space(12);
        GUI.backgroundColor = new Color(0.3f, 1f, 0.4f);
        if (GUILayout.Button("Animator Controller jetzt generieren", GUILayout.Height(35)))
        {
            BuildController();
        }
        GUI.backgroundColor = Color.white;
    }

    private void BuildController()
    {
        if (idleClip == null || runClip == null || attackClip == null || deathClip == null)
        {
            EditorUtility.DisplayDialog("Fehlende Clips", "Bitte ziehe alle 4 Animationen (Idle, Run, Attack, Death) in die Slots.", "OK");
            return;
        }

        
        SetLoopTime(idleClip, true);
        SetLoopTime(runClip, true);
        SetLoopTime(attackClip, false);
        SetLoopTime(deathClip, false);

        string folderPath = "Assets/Animations";
        if (!Directory.Exists(folderPath))
        {
            Directory.CreateDirectory(folderPath);
        }

        string assetPath = $"{folderPath}/{controllerName}.controller";
        AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(assetPath);

        
        controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
        controller.AddParameter("Attack", AnimatorControllerParameterType.Trigger);
        controller.AddParameter("Die", AnimatorControllerParameterType.Trigger);

        AnimatorStateMachine sm = controller.layers[0].stateMachine;

        
        AnimatorState idleState = sm.AddState("Idle", new Vector3(300, 50, 0));
        idleState.motion = idleClip;
        sm.defaultState = idleState;

        AnimatorState runState = sm.AddState("Run", new Vector3(580, 50, 0));
        runState.motion = runClip;

        AnimatorState attackState = sm.AddState("Attack", new Vector3(440, 170, 0));
        attackState.motion = attackClip;

        AnimatorState deathState = sm.AddState("Death", new Vector3(440, 280, 0));
        deathState.motion = deathClip;

        
        AnimatorStateTransition toRun = idleState.AddTransition(runState);
        toRun.AddCondition(AnimatorConditionMode.Greater, 0.1f, "Speed");
        toRun.hasExitTime = false;
        toRun.duration = 0.12f;

        AnimatorStateTransition toIdle = runState.AddTransition(idleState);
        toIdle.AddCondition(AnimatorConditionMode.Less, 0.1f, "Speed");
        toIdle.hasExitTime = false;
        toIdle.duration = 0.15f;

        
        AnimatorStateTransition toAttack = sm.AddAnyStateTransition(attackState);
        toAttack.AddCondition(AnimatorConditionMode.If, 0, "Attack");
        toAttack.hasExitTime = false;
        toAttack.duration = 0.08f;
        toAttack.canTransitionToSelf = false;

        AnimatorStateTransition attackToIdle = attackState.AddTransition(idleState);
        attackToIdle.hasExitTime = true;
        attackToIdle.exitTime = 0.9f;
        attackToIdle.duration = 0.12f;

        
        AnimatorStateTransition toDeath = sm.AddAnyStateTransition(deathState);
        toDeath.AddCondition(AnimatorConditionMode.If, 0, "Die");
        toDeath.hasExitTime = false;
        toDeath.duration = 0.08f;
        toDeath.canTransitionToSelf = false;

        EditorUtility.SetDirty(controller);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Selection.activeObject = controller;
        EditorUtility.DisplayDialog("Fertig!", $"Der Animator Controller wurde unter '{assetPath}' erstellt!", "Super");
    }

    private void SetLoopTime(AnimationClip clip, bool loop)
    {
        string path = AssetDatabase.GetAssetPath(clip);
        ModelImporter importer = AssetImporter.GetAtPath(path) as ModelImporter;
        if (importer != null)
        {
            ModelImporterClipAnimation[] animations = importer.defaultClipAnimations;
            bool changed = false;
            for (int i = 0; i < animations.Length; i++)
            {
                if (animations[i].name == clip.name && animations[i].loopTime != loop)
                {
                    animations[i].loopTime = loop;
                    changed = true;
                }
            }
            if (changed)
            {
                importer.clipAnimations = animations;
                importer.SaveAndReimport();
            }
        }
    }
}
#endif