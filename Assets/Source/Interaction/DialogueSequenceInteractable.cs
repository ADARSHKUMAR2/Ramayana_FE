using System;
using UnityEngine;
using UnityEngine.Events;

namespace Source.Interaction
{
    public class DialogueSequenceInteractable : Interactable
    {
        public static event UnityAction<string, string[], Action> OnDialogueRequested;
        public static event UnityAction<DialogueSequenceInteractable> OnDialogueSequenceCompleted;

        [Header("Dialogue Content")]
        [SerializeField] private string _speakerName = "Elder";
        [SerializeField, TextArea(2, 4)] private string[] _dialogueLines;
        [SerializeField] private string _stepId;
        [SerializeField] private bool _completeObjectiveWhenFinished;
        [SerializeField] private bool _isOptionalLoreCard;

        public string SpeakerName => _speakerName;
        public string[] DialogueLines => _dialogueLines;
        public string StepId => _stepId;
        public bool CompleteObjectiveWhenFinished => _completeObjectiveWhenFinished;
        public bool IsOptionalLoreCard => _isOptionalLoreCard;

        protected override void OnInteractionPerformed(GameObject interactor)
        {
            base.OnInteractionPerformed(interactor);

            if (_dialogueLines == null || _dialogueLines.Length == 0)
            {
                NotifyFinished();
                return;
            }

            if (OnDialogueRequested != null)
            {
                OnDialogueRequested.Invoke(_speakerName, _dialogueLines, NotifyFinished);
                return;
            }

            NotifyFinished();
        }

        private void NotifyFinished()
        {
            OnDialogueSequenceCompleted?.Invoke(this);
        }
    }
}
