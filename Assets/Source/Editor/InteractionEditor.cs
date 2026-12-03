using UnityEditor;
using UnityEngine;
using Source.Interaction;

namespace Source.Editor
{
    [CustomEditor(typeof(Interactable))]
    public class InteractableEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            serializedObject.Update();

            EditorGUILayout.PropertyField(serializedObject.FindProperty("_interactionType"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("_objectiveId"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("_interactionPrompt"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("_interactionDescription"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("_canInteractMultipleTimes"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("_requiresAim"));
            EditorGUILayout.Space();
            EditorGUILayout.PropertyField(serializedObject.FindProperty("_highlightMaterial"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("_highlightDuration"));

            serializedObject.ApplyModifiedProperties();
        }
    }
}