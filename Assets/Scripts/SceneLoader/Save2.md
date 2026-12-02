Continue from Save.md, for other map objects

## IceLakeManager.cs

It manage FrozenEnemies1-6 and InvisibleWall1-3, remembering FrozenEnemies is still alive is enough(no need to remember remaining HP)(and decide whether to disable the InvisibleWall or EnemyGroup1-6 based on alived FrozenEnemies)

## Choose.cs

There will be two normal pickable item under Choose.cs, when one of the item is picked up and notify Choose.cs, it should mark the other one as picked.

## IceStatuePuzzle.cs

The manager of IceStatue.cs, itself contains the stage

## TreeBoss.cs

BossManager.cs knows whether the boss is defeated.
The Treasure(Reward) is enabled when boss defeated(it is disabled at first)

For the Treasure(it is a normal chest now)
- Hidden // Boss still alive
- Locked // Boss defeated, player hasn't unlock it
- Closed // Boss defeated, player unlocked it but hasn't open it
- Opened // Player opened it.