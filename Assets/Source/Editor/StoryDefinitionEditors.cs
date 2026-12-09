using UnityEditor;
using UnityEngine;
using Source.Quests;

namespace Source.Editor
{
    [CustomEditor(typeof(CampaignDefinition))]
    public class CampaignDefinitionEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            EditorGUILayout.PropertyField(serializedObject.FindProperty("_campaignId"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("_completionSummary"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("_title"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("_sourceTraditionNote"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("_chapters"), true);
            serializedObject.ApplyModifiedProperties();
        }
    }

    [CustomEditor(typeof(ChapterDefinition))]
    public class ChapterDefinitionEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            EditorGUILayout.PropertyField(serializedObject.FindProperty("_chapterId"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("_chapterNumber"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("_title"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("_synopsis"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("_completionSummary"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("_chapterImage"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("_mainQuests"), true);
            EditorGUILayout.PropertyField(serializedObject.FindProperty("_optionalQuests"), true);
            serializedObject.ApplyModifiedProperties();
        }
    }

    [CustomEditor(typeof(QuestDefinition))]
    public class QuestDefinitionEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            EditorGUILayout.PropertyField(serializedObject.FindProperty("_questId"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("_title"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("_summary"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("_sceneName"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("_objectives"), true);
            EditorGUILayout.PropertyField(serializedObject.FindProperty("_prerequisiteQuests"), true);
            serializedObject.ApplyModifiedProperties();
        }
    }
}