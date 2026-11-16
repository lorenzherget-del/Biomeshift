#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
using System.IO;

public class PlayerAnimatorBuilder : EditorWindow
{
    private AnimationClip idleClip;
    private AnimationClip runClip;
    private AnimationClip jumpClip;
    private AnimationClip attackClip; 

    [MenuItem("Tools/Build Player Animator Controller")]
    public static void ShowWindow()
    {
        GetWindow<PlayerAnimatorBuilder>("Player Animator Builder");
    }

    private void OnGUI()
    {
        GUILayout.Label("Stein-Charakter Clips reinziehen", EditorStyles.boldLabel);
        EditorGUILayout.Space(4);

        idleClip = (AnimationClip)EditorGUILayout.ObjectField("Idle (Pflicht)", idleClip, typeof(AnimationClip), false);
        runClip = (AnimationClip)EditorGUILayout.ObjectField("Run (Pflicht)", runClip, typeof(AnimationClip), false);
        jumpClip = (AnimationClip)EditorGUILayout.ObjectField("Jump (Pflicht)", jumpClip, typeof(AnimationClip), false);
        attackClip = (AnimationClip)EditorGUILayout.ObjectField("Attack (Optional)", attackClip, typeof(AnimationClip), false);

        EditorGUILayout.Space(12);
        GUI.backgroundColor = new Color(0.3f, 0.85f, 1f);
        if (GUILayout.Button("Player Animator Controller generieren", GUILayout.Height(35)))
        {
            BuildController();
        }
        GUI.backgroundColor = Color.white;
    }

    private void BuildController()
    {
        if (idleClip == null || runClip == null || jumpClip == null)
        {
            EditorUtility.DisplayDialog("Fehlende Clips", "Bitte weise mindestens Idle, Run und Jump zu.", "OK");
            return;
        }

        string folderPath = "Assets/Animations";
        if (!Directory.Exists(folderPath)) Directory.CreateDirectory(folderPath);

        string assetPath = $"{folderPath}/Player_Rock_Controller.controller";
        AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(assetPath);

        controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
        controller.AddParameter("IsGrounded", AnimatorControllerParameterType.Bool);
        controller.AddParameter("Attack", AnimatorControllerParameterType.Trigger);

        AnimatorStateMachine sm = controller.layers[0].stateMachine;

        AnimatorState idleState = sm.AddState("Idle", new Vector3(280, 50, 0));
        idleState.motion = idleClip;
        sm.defaultState = idleState;

        AnimatorState runState = sm.AddState("Run", new Vector3(560, 50, 0));
        runState.motion = runClip;

        AnimatorState jumpState = sm.AddState("Jump", new Vector3(420, -70, 0));
        jumpState.motion = jumpClip;

        
        AnimatorStateTransition toRun = idleState.AddTransition(runState);
        toRun.AddCondition(AnimatorConditionMode.Greater, 0.1f, "Speed");
        toRun.hasExitTime = false;
        toRun.duration = 0.1f;

        AnimatorStateTransition toIdle = runState.AddTransition(idleState);
        toIdle.AddCondition(AnimatorConditionMode.Less, 0.1f, "Speed");
        toIdle.hasExitTime = false;
        toIdle.duration = 0.12f;

        
        AnimatorStateTransition toJump = sm.AddAnyStateTransition(jumpState);
        toJump.AddCondition(AnimatorConditionMode.IfNot, 0, "IsGrounded");
        toJump.hasExitTime = false;
        toJump.duration = 0.08f;
        toJump.canTransitionToSelf = false;

        
        AnimatorStateTransition jumpToIdle = jumpState.AddTransition(idleState);
        jumpToIdle.AddCondition(AnimatorConditionMode.If, 0, "IsGrounded");
        jumpToIdle.AddCondition(AnimatorConditionMode.Less, 0.1f, "Speed");
        jumpToIdle.hasExitTime = false;
        jumpToIdle.duration = 0.08f;

        AnimatorStateTransition jumpToRun = jumpState.AddTransition(runState);
        jumpToRun.AddCondition(AnimatorConditionMode.If, 0, "IsGrounded");
        jumpToRun.AddCondition(AnimatorConditionMode.Greater, 0.1f, "Speed");
        jumpToRun.hasExitTime = false;
        jumpToRun.duration = 0.08f;

        
        if (attackClip != null)
        {
            AnimatorState attackState = sm.AddState("Attack", new Vector3(420, 170, 0));
            attackState.motion = attackClip;

            AnimatorStateTransition toAttack = sm.AddAnyStateTransition(attackState);
            toAttack.AddCondition(AnimatorConditionMode.If, 0, "Attack");
            toAttack.hasExitTime = false;
            toAttack.duration = 0.06f;
            toAttack.canTransitionToSelf = false;

            AnimatorStateTransition attackToIdle = attackState.AddTransition(idleState);
            attackToIdle.hasExitTime = true;
            attackToIdle.exitTime = 0.85f;
            attackToIdle.duration = 0.1f;
        }

        EditorUtility.SetDirty(controller);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Selection.activeObject = controller;
        EditorUtility.DisplayDialog("Fertig!", $"Player-Controller erstellt unter:\n{assetPath}", "Top");
    }
}
#endif