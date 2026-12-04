using UnityEditor;
using UnityEngine;

namespace Source.Editor
{
    public static class StoryContentSetupEditor
    {
        private const string StoryRoot = "Assets/GameData/Story";
        private const string CampaignFolder = StoryRoot + "/Campaigns";
        private const string ChapterFolder = StoryRoot + "/Chapters";
        private const string QuestFolder = StoryRoot + "/Quests";

        [MenuItem("Project Ayodhya/Create Story Data Folders")]
        public static void CreateStoryDataFolders()
        {
            EnsureFolder("Assets", "GameData");
            EnsureFolder("Assets/GameData", "Story");
            EnsureFolder(StoryRoot, "Campaigns");
            EnsureFolder(StoryRoot, "Chapters");
            EnsureFolder(StoryRoot, "Quests");
            AssetDatabase.Refresh();
            Debug.Log("Created story-data folders under Assets/GameData/Story.");
        }

        [MenuItem("Project Ayodhya/Create Sample Campaign Asset")]
        public static void CreateSampleCampaignAsset()
        {
            CreateStoryDataFolders();

            string campaignPath = CampaignFolder + "/RamayanaCampaign.asset";
            if (AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(campaignPath) != null)
            {
                EditorUtility.DisplayDialog("Campaign Exists", "RamayanaCampaign.asset already exists. Edit the existing asset instead of overwriting it.", "OK");
                return;
            }

            Source.Quests.CampaignDefinition campaign = ScriptableObject.CreateInstance<Source.Quests.CampaignDefinition>();
            AssetDatabase.CreateAsset(campaign, campaignPath);
            AssetDatabase.SaveAssets();
            Selection.activeObject = campaign;
            EditorGUIUtility.PingObject(campaign);
            Debug.Log("Created campaign asset: " + campaignPath + ". Add chapter assets after selecting the tradition and chapter outline.");
        }

        private static void EnsureFolder(string parentPath, string folderName)
        {
            string folderPath = parentPath + "/" + folderName;
            if (AssetDatabase.IsValidFolder(folderPath)) return;
            AssetDatabase.CreateFolder(parentPath, folderName);
        }
    }
}