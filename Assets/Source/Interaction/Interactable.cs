using UnityEngine;
using UnityEngine.Events;
using Source.Player;

namespace Source.Interaction
{
    public enum QuestObjectiveId
    {
        None,
        FollowForestTrail,
        InvestigateBlockedRoute,
        FindForestClue,
        ActivateAncientMechanism,
        DefeatForestHostile,
        ReachAncientLandmark,
        DiscoverHiddenViewpoint,
        DiscoverLoreObject,
        ExploreAyodhyaCourtyard,
        SpeakWithRoyalHousehold,
        CompleteArcheryPractice,
        ReceiveVishvamitraInvitation,
        InspectOptionalAyodhyaLore,
        ExploreMithilaCourtyard,
        SpeakWithMithilaCourt,
        CompletePinakaBowChallenge,
        ReceiveSitaBlessingAndUnion,
        HearSuccessionDecree,
        ConsoleSitaAndLakshmana,
        GatherExileProvisions,
        ClearExileForestTrail,
        ReachSarayuBorderCrossing,
        SettleInPanchavati,
        VisitForestSages,
        ExploreHiddenForestPath,
        DefendPanchavatiHermitage,
        ConfrontSurpanakha,
        InspectOptionalForestLore,
        HearGoldenDeerRequest,
        PursueGoldenDeer,
        WitnessSitaAbduction,
        ReturnToEmptyHermitage,
        FollowAbductionTrail,
        HearJatayuTestimony,
        ArriveInGoldenLanka,
        RecallDashananOrigins,
        FaceMountKailash,
        MasterChandrahasa,
        HearVibhishanaWarning,
        WitnessSitaHope,
        MeetHanumanAtPampa,
        FlyToRishyamukha,
        PledgeFriendship,
        ScoutKishkindha,
        SignalSugriva,
        BeginVanaraSearch,
        ClimbMahendra,
        LeapAcrossOcean,
        RideOceanWinds,
        BreakShadowSeals,
        LandAtLanka,
        EnterLankaUnseen,
        TraceAshokaClues,
        ReachVatikaGate,
        FindSitaInGarden,
        GiveRamasRing,
        ReceiveChudamani,
        ReportToRama,
        SupplySetu,
        ProtectSetu,
        AlignSetu,
        LeadSetu,
        HoldLankaLine,
        BreakLankaGuard,
        RescueVanaras,
        FellKumbhakarna,
        RepelIndrajit,
        SeekSanjeevani,
        ReachHealingPeak,
        GatherSanjeevani,
        ReturnBeforeDawn,
        ReviveLakshmana,
        DefendVanaraFront,
        BreakRavanaVolleys,
        RideIndrasChariot,
        ReleaseDivineArrow,
        EntrustLanka,
        EscapeRavanasCourt,
        SecureLankaRoofs,
        LeaveLankaWithMessage,
        ReuniteInAshoka,
        GuidePushpakHome,
        LightAyodhyaLamps,
        AcceptTheCrown,
        DefendAyodhyaRange = 100,
        SurviveForestAmbush = 101,
        WinMithilaTrial = 102,
        BreakExilePursuit = 103,
    }

    public enum InteractionType
    {
        Inspect,
        Activate,
        Collect
    }

    public enum InteractionAvailability
    {
        AlwaysAvailable,
        WhenObjectiveIsActive
    }

    public class Interactable : MonoBehaviour
    {
        public static event UnityAction<Interactable> OnInteracted;
        public static void RaiseInteracted(Interactable interactable) => OnInteracted?.Invoke(interactable);

        [Header("Interaction")]
        [SerializeField] private InteractionType _interactionType = InteractionType.Inspect;
        [SerializeField] private InteractionAvailability _availability = InteractionAvailability.AlwaysAvailable;
        [SerializeField] private QuestObjectiveId _objectiveId = QuestObjectiveId.None;
        [SerializeField] private string _interactionPrompt = "Interact";
        [SerializeField, TextArea] private string _interactionDescription;
        [SerializeField] private bool _canInteractMultipleTimes = true;
        [SerializeField] private bool _requiresAim = false;
        [SerializeField] private bool _autoCompleteObjectiveOnInteract = true;

        [Header("Visual Feedback")]
        [SerializeField] private Material _highlightMaterial;
        [SerializeField] private float _highlightDuration = 0.3f;

        public InteractionType Type => _interactionType;
        public InteractionAvailability Availability => _availability;
        public QuestObjectiveId ObjectiveId => _objectiveId;
        public string Prompt => _interactionPrompt;
        public string Description => _interactionDescription;
        public bool CanInteractMultipleTimes => _canInteractMultipleTimes;
        public bool RequiresAim => _requiresAim;
        public bool AutoCompleteObjectiveOnInteract => _autoCompleteObjectiveOnInteract;
        public bool HasBeenInteracted { get; private set; }
        public bool IsQuestAvailable { get; private set; }

        private Collider _colliderComponent;
        private Material[] _originalMaterials;
        private Renderer _rendererComponent;

        private void Awake()
        {
            _colliderComponent = GetComponent<SphereCollider>();
            if (_colliderComponent == null)
            {
                _colliderComponent = gameObject.AddComponent<SphereCollider>();
            }

            _colliderComponent.isTrigger = true;
            _rendererComponent = GetComponentInChildren<Renderer>();
            if (_rendererComponent != null)
            {
                _originalMaterials = _rendererComponent.materials;
            }

            IsQuestAvailable = _availability == InteractionAvailability.AlwaysAvailable;
        }

        protected void ConfigureOptionalInteraction(string prompt, string description)
        {
            _interactionPrompt = prompt;
            _interactionDescription = description;
            _autoCompleteObjectiveOnInteract = false;
        }

        public virtual bool CanInteract(GameObject interactor)
        {
            if (_availability == InteractionAvailability.WhenObjectiveIsActive && !IsQuestAvailable) return false;
            if (!_canInteractMultipleTimes && HasBeenInteracted) return false;
            if (_requiresAim && !IsPlayerAiming(interactor)) return false;
            return true;
        }

        public void SetQuestAvailability(bool isAvailable)
        {
            IsQuestAvailable = _availability == InteractionAvailability.AlwaysAvailable || isAvailable;
        }

        public void Interact(GameObject interactor)
        {
            if (!CanInteract(interactor))
            {
                // Debug.LogWarning("[Interactable] Interaction rejected for '" + name + "'. It may already have been used or require aiming.", this);
                return;
            }

            HasBeenInteracted = true;
            // Debug.Log("[Interactable] '" + name + "' interacted with. Type: " + _interactionType + ", objective: " + _objectiveId + ".", this);
            OnInteractionPerformed(interactor);
            RaiseInteracted(this);

            if (!_canInteractMultipleTimes)
            {
                _colliderComponent.enabled = false;
                Debug.Log("[Interactable] '" + name + "' disabled after one-time interaction.", this);
            }
        }

        private void OnValidate()
        {
            Collider collider = GetComponent<SphereCollider>();
            if (collider != null) collider.isTrigger = true;
        }

        protected virtual void OnInteractionPerformed(GameObject interactor)
        {
            if (_highlightMaterial != null && _rendererComponent != null)
            {
                Material[] highlighted = new Material[_originalMaterials.Length];
                for (int i = 0; i < highlighted.Length; i++) highlighted[i] = _highlightMaterial;
                _rendererComponent.materials = highlighted;
                Invoke(nameof(RestoreOriginalMaterials), _highlightDuration);
            }
        }

        private void RestoreOriginalMaterials()
        {
            if (_rendererComponent != null && _originalMaterials != null)
            {
                _rendererComponent.materials = _originalMaterials;
            }
        }

        private bool IsPlayerAiming(GameObject interactor)
        {
            IPlayerAimingState aimingState = interactor.GetComponentInChildren<IPlayerAimingState>();
            return aimingState != null && aimingState.IsAiming;
        }

    }
}
