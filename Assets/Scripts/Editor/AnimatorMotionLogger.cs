using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

public class AnimatorMotionLogger
{
    [MenuItem("Tools/Log Selected Animator States & Motions")]
    private static void LogAnimatorStates()
    {
        // Get selected AnimatorController or object with Animator component
        AnimatorController controller = Selection.activeObject as AnimatorController;

        if (controller == null && Selection.activeGameObject != null)
        {
            var animator = Selection.activeGameObject.GetComponent<Animator>();
            if (animator != null)
                controller = animator.runtimeAnimatorController as AnimatorController;
        }

        if (controller == null)
        {
            Debug.LogError("Please select an Animator Controller asset or a GameObject with an Animator component in the Hierarchy/Project window.");
            return;
        }

        Debug.Log($"<color=cyan><b>=== States and Motions in [{controller.name}] ===</b></color>");

        foreach (var layer in controller.layers)
        {
            Debug.Log($"<b>Layer:</b> {layer.name}");
            ReadStateMachine(layer.stateMachine, "  ");
        }
    }

    private static void ReadStateMachine(AnimatorStateMachine stateMachine, string indent)
    {
        // Loop through all states in current state machine
        foreach (ChildAnimatorState childState in stateMachine.states)
        {
            AnimatorState state = childState.state;
            Motion motion = state.motion;

            string motionInfo = "None";
            if (motion != null)
            {
                if (motion is AnimationClip clip)
                {
                    motionInfo = $"Clip [Name: '{clip.name}', File: '{clip.name}.anim']";
                }
                else if (motion is BlendTree blendTree)
                {
                    motionInfo = $"BlendTree '{blendTree.name}' (Contains {blendTree.children.Length} motion targets)";
                }
            }

            Debug.Log($"{indent}• <b>State:</b> <color=yellow>\"{state.name}\"</color>  -->  <b>Motion:</b> {motionInfo}");
        }

        // Recursively check sub-state machines
        foreach (ChildAnimatorStateMachine subMachine in stateMachine.stateMachines)
        {
            Debug.Log($"{indent} [Sub-StateMachine: {subMachine.stateMachine.name}]");
            ReadStateMachine(subMachine.stateMachine, indent + "  ");
        }
    }
}