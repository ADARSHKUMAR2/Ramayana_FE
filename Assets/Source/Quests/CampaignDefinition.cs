using UnityEngine;

namespace Source.Quests
{
    [CreateAssetMenu(fileName = "RamayanaCampaign", menuName = "Project Ayodhya/Story/Campaign Definition")]
    public class CampaignDefinition : ScriptableObject
    {
        [SerializeField] private string _campaignId = "project-ayodhya-main";
        [SerializeField] private string _title = "Project Ayodhya";
        [SerializeField, TextArea] private string _sourceTraditionNote;
        [SerializeField] private ChapterDefinition[] _chapters;

        public string CampaignId => _campaignId;
        public string Title => _title;
        public string SourceTraditionNote => _sourceTraditionNote;
        public ChapterDefinition[] Chapters => _chapters;
    }
}