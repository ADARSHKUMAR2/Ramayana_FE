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
            EditorGUILayout.PropertyField(serializedObject.FindProperty("_questDefinition"));

            SerializedProperty objectivesProperty = serializedObject.FindProperty("_objectives");
            EditorGUILayout.PropertyField(objectivesProperty, true);
            serializedObject.ApplyModifiedProperties();

            QuestManager[] questManagers = FindObjectsByType<QuestManager>(FindObjectsSortMode.None);
            if (questManagers.Length > 1)
            {
                EditorGUILayout.HelpBox(
                    "Multiple QuestManagers are in loaded scenes. Current progression gating is designed for one active QuestManager per scene; interactions may be observed by each manager.",
                    MessageType.Warning);
            }
        }
    }
}