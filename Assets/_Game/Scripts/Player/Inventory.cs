using System.Collections.Generic;
using System.Linq;

// ─────────────────────────────────────────────
//  Inventory — slot-based item storage
// ─────────────────────────────────────────────
public class Inventory
{
    public int  MaxSlots  { get; private set; }
    public int  UsedSlots => _items.Count;
    public bool IsFull    => UsedSlots >= MaxSlots;

    private readonly List<Item> _items = new();

    public Inventory(int maxSlots = 20) => MaxSlots = maxSlots;

    public bool AddItem(Item item)
    {
        if (IsFull) return false;
        _items.Add(item);
        return true;
    }

    public bool RemoveItem(Item item) => _items.Remove(item);

    public List<Item> GetAllItems() => new(_items);

    public List<Item> GetItemsOfType(string itemTypeId) =>
        _items.Where(i => i.Type?.ItemTypeId == itemTypeId).ToList();

    public Item FindItem(string itemId) =>
        _items.FirstOrDefault(i => i.ItemId == itemId);

    public void ExpandSlots(int extra) => MaxSlots += extra;
}
