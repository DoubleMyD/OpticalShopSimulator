using Blocks.Gameplay.Inventory;
using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(DeliverySpawner))]
public class DeliverySpawnerEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        serializedObject.ApplyModifiedProperties();

        var spawner = (DeliverySpawner)target;
        GUI.enabled = Application.isPlaying;
        if (GUILayout.Button("Force Spawn Delivery Box (Debug)"))
            spawner.ForceSpawnDeliveryBox();
        GUI.enabled = true;
    }
}