# Saved objects

These 8 SO are what we only saved now.
- GameplaySaveSO
- TutorialSO
- DecompositionInventorySO
- InventorySO
- PlayerData
- TutorialDecompositionInventorySO
- TutorialInventorySO
- TutorialPlayerData

Before we mentioned:

### Player state
- Handle quitting during boss fight, simply end the boss fight
- Player's position, player will respawn at home(we will do this first)

This remains the same.


### Map changable objects
- Puzzles
- PickableItems or Chests
- Boss defeated

We will make a MapObjectLoadManager.cs to manage them.

### Anything in Pool
For other Enemy or DropItems in pool, let them disappear

This remains the same.

# Map Objects

## (Trap)PickableItems

For those initially in map_0_0, I will assign them PickableItemID
- Picked up
- Hasn't picked up

## DroppedItem.cs

This will be handled by DroppedItemPool.cs, let them disappear.

## (Trap)Chests

I will assign all of them with an unique chestID

- Locked
- Closed
- Opened(will be destroyed now)

## Other

We will stop here and check first, as other puzzle or boss have manager to deal with.