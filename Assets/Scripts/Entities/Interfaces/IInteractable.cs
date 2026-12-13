using UnityEngine;

namespace ValetNgebut.Entities
{
    public interface IInteractable
    {
        bool CanInteract(PlayerInteractor interactor);
        string GetPromptText();
        void Interact(PlayerInteractor interactor);
        Transform Transform { get; }
    }
}
