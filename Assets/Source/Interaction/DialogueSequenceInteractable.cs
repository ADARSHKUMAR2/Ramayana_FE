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
        [SerializeField] private DialogueSequenceInteractable _nextDialogueOnComplete;

        private GameObject _lastInteractor;

        public string SpeakerName => _speakerName;
        public string[] DialogueLines => _dialogueLines;
        public string StepId => _stepId;
        public bool CompleteObjectiveWhenFinished => _completeObjectiveWhenFinished;
        public bool IsOptionalLoreCard => _isOptionalLoreCard;

        protected void MarkLastInteractor(GameObject interactor)
        {
            _lastInteractor = interactor;
        }

        protected void NotifyDialogueSequenceFinished()
        {
            NotifyFinished();
        }

        protected override void OnInteractionPerformed(GameObject interactor)
        {
            base.OnInteractionPerformed(interactor);
            _lastInteractor = interactor;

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

        public Action<Action> BeforeCompletion { get; set; }

        private void NotifyFinished()
        {
            if (BeforeCompletion != null) BeforeCompletion(CompleteDialogue);
            else CompleteDialogue();
        }

        private void CompleteDialogue()
        {
            OnDialogueSequenceCompleted?.Invoke(this);

            if (_nextDialogueOnComplete != null && _nextDialogueOnComplete.CanInteract(_lastInteractor))
            {
                _nextDialogueOnComplete.Interact(_lastInteractor);
            }
        }
    }
}
