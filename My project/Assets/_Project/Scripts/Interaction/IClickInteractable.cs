namespace EndlessHallway.Interaction
{
    /// <summary>
    /// Marker for interactables that also answer a left mouse click while the player looks at them,
    /// as well as the Interact key. Others stay key-only, so a stray click never opens a door.
    /// </summary>
    public interface IClickInteractable : IInteractable
    {
    }
}
