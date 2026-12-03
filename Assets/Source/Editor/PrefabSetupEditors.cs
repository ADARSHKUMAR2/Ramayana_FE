using UnityEditor;
using UnityEngine;
using Source.Interaction;
using Source.Quests;

namespace Source.Editor
{
    public static class InteractionPrefabSetup
    {
        [MenuItem("Project Ayodhya/Create Interactable Prefab")]
        public static void CreateInteractablePrefab()
        {
            GameObject interactable = GameObject.CreatePrimitive(PrimitiveType.Cube);
            interactable.name = "Interactable_Prefab";

            interactable.AddComponent<Interactable>();
            SphereCollider interactionCollider = interactable.AddComponent<SphereCollider>();
            interactionCollider.radius = 2.5f;
            interactionCollider.isTrigger = true;

            string interactablePath = "Assets/Prefabs/Interactables/Interactable_Prefab.prefab";
            EnsurePrefabFolder();
            PrefabUtility.SaveAsPrefabAsset(interactable, interactablePath);
            Object.DestroyImmediate(interactable);
            Debug.Log("Interactable prefab created at " + interactablePath);
        }

        [MenuItem("Project Ayodhya/Create QuestManager Prefab")]
        public static void CreateQuestManagerPrefab()
        {
            GameObject questManager = new GameObject("QuestManager_Prefab");

            questManager.AddComponent<QuestManager>();

            string questManagerPath = "Assets/Prefabs/Interactables/QuestManager_Prefab.prefab";
            EnsurePrefabFolder();
            PrefabUtility.SaveAsPrefabAsset(questManager, questManagerPath);
            Object.DestroyImmediate(questManager);
            Debug.Log("QuestManager prefab created at " + questManagerPath);
        }

        private static void EnsurePrefabFolder()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Prefabs/Interactables"))
            {
                AssetDatabase.CreateFolder("Assets/Prefabs", "Interactables");
            }
        }
    }
}