# Goal

Add another game mode, we already have
- Free mode(the one we implement with map objects)
- Tutorial mode(we specific storage/inventory slot...)

We will add a room mode, that restrict the maps into different rooms, with faster game pace.
Note that we will use the original map with the same chunks



# Rooms

A room will be surrounded by walls, with at least one portal inside.
A room has different state
- undiscovered
- discovered
- active
A room can be active only when player is inside.

## Portals
Player can teleport to a specific room by portal.
Each portal has an arrow pointed to the place. The arrow has 2 color
- blue: if the pointed room is discovered
- red: if the pointed room is undiscovered

A room object is interactable, I will place the arrow under it.
Show the hint and the arrow when player is nearby.
- Press {Interact} to teleport(use Chinese, and make it configurable)
- The arrow

When player tries to teleport, use a loading bar as Chest.cs does.(And use this time to load the next room)

## Normal room

### Undiscovered state
Portals and a RoomChest in the room is hidden.
When player first enter, each room will be assigned for waves of enemies.
The enemies will spawn in waves, each wave is assigned with a range of enemy points.

WaveSpawner:
Given
- navmesh surface(the global one)
- The area of the room(box collider 2d)
- Enemy points
- EnemySOs
It should spawn selected enemies in the area with points

For a undiscovered room, waves and the intervals between will be assigned.
First delay(make sure everything is loaded) -> First wave -> interval -> second wave -> interval -> ... -> Last wave

### Active state
When player enter an undiscovered room, start spawning the waves of enemies after the first delay

If player dies, reset the room to undiscovered and teleport the player back, do not create dead body here, but the death penalty is the same(player cannot take back the items and coins, but can turn off in pause menu)

If player kills all the enemies, set the room to discovered and reveal a RoomChest.cs.
Note that player can die even the room is not active(by effect), do not reset the room, instead, do normal death penalty and leave the room unchanged.

### Discovered state

Reveal the portals(can be more than one)

Enable the RoomChest, it act like a normal chest, but when opened, change the image to an opened image(I will attach it to the object).
After opened, the player can still interact with it to reset the room(with loading bar to avoid accident interact). When reset the room, set it to active state again and repeat the process(hide the portal and RoomChest), the main difference is, if player dies in active state, the room will reset to discovered state.

If player finish again, show the portal and the RoomChest with closed state(player can open it again for reward)

## Home(Special room)

Same as before, the region still gives the effect.
Discovered af first. Cannot be reset.

## Boss(Special room)
The bosses trigger condition is the same, but the room has the 3 added state.
The reward after boss' death is the same, but will not appear again if player reset the room, only the RoomChest will appear again.

# Merchant(In Home)
Create another ShopItemList for this mode.

# Tutorial
The tutorial now is only for free mode, for room mode, we will create them later.

# Save
The Scriptable object(GameDataManager handles them) should be separated just like free mode and tutorial mode.
To save progress, each room's state will be recorded

# Key binding

Disable teleporting by pressing P/8/9 for room mode.