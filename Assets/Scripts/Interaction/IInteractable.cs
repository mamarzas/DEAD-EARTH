using UnityEngine;

/// <summary>Contract for story props, signs, doors, and readable objects.</summary>
public interface IInteractable
{
    string GetPrompt();
    void Interact(GameObject actor);
}
