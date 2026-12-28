using System;

[Flags]
public enum ItemCategory
{
    None = 0,
    TaskItem = 1 << 0,
    KeyItem = 1 << 1,
    Consumable = 1 << 2,
    Valuable = 1 << 3,
    Document = 1 << 4,
    Any = ~0
}