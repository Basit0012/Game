namespace EndlessHallway.Interaction
{
    /// <summary>
    /// Contract for world objects the player can inspect or activate with the Interact key.
    /// </summary>
    public interface IInteractable
    {
        string PromptText { get; }
        void Interact();
    }
}
