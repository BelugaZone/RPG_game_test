namespace RPG.Interaction
{
    public interface IInteractable
    {
        void Interact();
        string GetHint();
    }
    public struct InteractHintChanged { public string Hint; }
}
