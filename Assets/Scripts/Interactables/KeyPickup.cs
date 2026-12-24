public class KeyPickup : ItemPickup, ITargetable
{
    public string TargetID { get; set; }
    public string TargetLabel { get; set; }

    protected override string InventoryDetail => TargetLabel;

    public override string GetInteractionPrompt(PlayerInteractor playerInteractor)
    {
        return string.IsNullOrWhiteSpace(TargetLabel)
            ? base.GetInteractionPrompt(playerInteractor)
            : $"Press E to pick up key for {TargetLabel}";
    }
}
