# Goal

Implement other stages in tutorial.

When a tutorial stage done and showing doneText, make the panel be in front of other panel in the finishing stage.

Note that the stage fully start(start detect the condition) when the panel reaches {shownY}

## Helper function

Add a configurable list of {id, InventorySlotData} to the manager.
EnsureItem(id), Give the item to player if tutorial inventory does not have that item.



#### ID:3

On Request: Call EnsureItem(3)

- Title Text: Equip
- Content: Equip your weapon by pressing {Weapon1} / {Weapon2} / {Weapon3} or scrolling.
- TutorialImage: Empty

Condition: Use monitor(just like movement detection) to detect weather player is equipping any weapon

#### ID:4

On Request: Enable an enemy(I will do this manually), call EnsureItem(3)

- Title Text: Kill the slime
- Content: Left click to attack.
- TutorialImage: Empty

Condition: Make a new script TutorialEnemy that finish an ID when Die.

#### ID:5

On Request: Enable a chest(I will do this manually), make sure TutorialPickableItem can be placed in the chest.

- Title Text: Open the chest
- Content: Open the chest by pressing {Interact}, you can still moving around while opening the chest.
- TutorialImage: Empty

Condition: The TutorialPickableItem will finish ID:5

#### ID:6

On Request: Call EnsureItem(6)

- Title Text: Reload
- Content: Press {Reload} to reload
- TutorialImage: Empty

Condition: Use monitor. If any GunSO has ammo count greater than 0

#### ID:7

On Request: Enable an enemy(I will do this manually), call EnsureItem(6)

- Title Text: Kill the wolf
- Content: Test your new gun, some weapons consume your MP
- TutorialImage: Empty

Condition: The enemy will finish ID:7

#### ID:8

On Request: Set player's HP/MP to maxHealth-20 and maxMP-30, EnsureItem(8), EnsureItem(9)

- Title Text: Potion
- Content: Open you inventory by pressing {Inventory}, drag the potion to the hotbar. Use the potion by pressing {Consumable1} / {Consumable2} / {Consumable3}
- TutorialImage: Empty

Condition: Use monitor. No consumable item left in Tutorial inventory(even if player discard them).

#### ID:9

On Request: Clear tutorial inventory, call EnsureItem(10), EnsureItem(11), enable an enemy

- Title Text: Weakness
- Content: Enemies have weaknesses, try both weapon on this slime
- TutorialImage: Empty

Condition: The enemy will finish ID:9


#### ID:10

On Request: Clear tutorial inventory, call EnsureItem(12), set money to 200, Enable merchant

- Title Text: Merchant
- Content: You can buy items or salvage weapons from the merchant. Try salvage those wooden clubs and get a new weapon
- TutorialImage: Empty

Condition: Player get the item from EnsureItem(13)

#### ID:11

On Request: Call EnsureItem(13)

- Title Text: Attack Mode
- Content: Some weapons have multiple attack mode, switch them by pressing {ChangeAttackMode}
- TutorialImage: Empty

Condition: Use monitor. Equipped weapon has attack mode 1.

#### ID:12

On Request: Enable an enemy

- Title Text: Finish the lava guard
- Content: Use anything you learned!
- TutorialImage: Empty

Condition: The enemy will finish ID:12


## Other

Note that we will use salvage as decomposite in the text. But you can keep "decomposite" elsewhere