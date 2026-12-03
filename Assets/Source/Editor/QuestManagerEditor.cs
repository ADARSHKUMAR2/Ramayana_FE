using UnityEditor;
using UnityEngine;
using Source.Quests;

namespace Source.Editor
{
    [CustomEditor(typeof(QuestManager))]
    public class QuestManagerEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            serializedObject.Update();

            EditorGUILayout.PropertyField(serializedObject.FindProperty("_questTitle"));

            SerializedProperty objectivesProperty = serializedObject.FindProperty("_objectives");
            EditorGUILayout.PropertyField(objectivesProperty, true);
            serializedObject.ApplyModifiedProperties();
        }
    }
}