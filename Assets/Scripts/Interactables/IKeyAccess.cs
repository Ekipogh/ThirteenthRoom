public interface IKeyAccess
{
    string InteractionName { get; }
    bool CanAccess(PlayerInventory inventory);
    bool TryUnlock(PlayerInventory inventory);
}
