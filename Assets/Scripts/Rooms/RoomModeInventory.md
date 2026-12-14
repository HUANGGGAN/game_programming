In RoomMode, I am not going to let player manage their inventory.

To make things easy, we will set universal slot to 0.
As for swapping items, add a new SwappableItem.cs
If player has empty weapon slot, take it and equip that weapon.
If all weapon slot are full, swap the one that player is equipping, if somehow player does not equipped with any weapon, swap the first one.