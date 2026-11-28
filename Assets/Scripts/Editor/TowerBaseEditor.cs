using UnityEngine;
using UnityEditor;

[CustomEditor(typeof(TowerBase), true)]
public class TowerBaseEditor : Editor
{
    public override void OnInspectorGUI()
    {
        serializedObject.Update();

        DrawDefaultInspector();

        TowerBase tower = (TowerBase)target;
        EditorGUILayout.Space();
        EditorGUILayout.HelpBox($"Calculated Attack Cooldown: {tower.AttackCooldown:F2}s per attack", MessageType.Info);

        serializedObject.ApplyModifiedProperties();
    }
}
