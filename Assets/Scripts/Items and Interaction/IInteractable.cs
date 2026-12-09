namespace DungeonGame
{
    public interface IInteractable
    {
        string GetInteractionPrompt(DungeonPlayer player);

        bool Interact(DungeonPlayer player);
    }
}