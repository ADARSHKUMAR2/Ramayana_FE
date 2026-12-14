using System;
using UnityEngine;

namespace Source.Interaction
{
    /// <summary>
    /// Extends DialogueSequenceInteractable with an interactive 2-option dialogue choice
    /// after the opening lines, feeding tailored response lines before completing the dialogue.
    /// </summary>
    public class DialogueChoiceInteractable : DialogueSequenceInteractable
    {
        public static event Action<
            string,
            string[],
            string,
            string[],
            string,
            string[],
            Action<int>,
            Action> OnDialogueWithChoicesRequested;

        [Header("Dialogue Choices")]
        [SerializeField] private string _choiceALabel = "Honor Duty With Calm Resolve";
        [SerializeField, TextArea(2, 4)] private string[] _choiceAResponseLines;
        [SerializeField] private string _choiceBLabel = "Ask of Ayodhya's Future";
        [SerializeField, TextArea(2, 4)] private string[] _choiceBResponseLines;
        [SerializeField] private string _choiceAToast;
        [SerializeField] private string _choiceBToast;

        public int SelectedChoiceIndex { get; private set; } = -1;

        protected override void OnInteractionPerformed(GameObject interactor)
        {
            if (OnDialogueWithChoicesRequested != null &&
                !string.IsNullOrWhiteSpace(_choiceALabel) &&
                !string.IsNullOrWhiteSpace(_choiceBLabel))
            {
                MarkLastInteractor(interactor);
                OnDialogueWithChoicesRequested.Invoke(
                    SpeakerName,
                    DialogueLines,
                    _choiceALabel,
                    _choiceAResponseLines,
                    _choiceBLabel,
                    _choiceBResponseLines,
                    OnChoiceSelected,
                    NotifyDialogueSequenceFinished);
                return;
            }

            base.OnInteractionPerformed(interactor);
        }

        private void OnChoiceSelected(int choiceIndex)
        {
            SelectedChoiceIndex = choiceIndex;
            string toast = choiceIndex == 0 ? _choiceAToast : _choiceBToast;
            if (!string.IsNullOrWhiteSpace(toast))
            {
                InteractableVfxFeedback.PublishStatusMessage(toast);
            }
        }
    }
}
