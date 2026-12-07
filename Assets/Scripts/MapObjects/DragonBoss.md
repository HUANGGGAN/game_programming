# Variables
- Arena center
- Arena width

# Goal

Implement Dragon boss and its boss manager part.

- DragonBoss.cs
- BossManager.cs
- DragonBossSkills.cs

# Details

This is the third boss, and we will add the final one later.


## Boss Trigger

An Interactable Item "Entrance", with pop up hint text "確定進入？"

1. Once enter, unload the current map and load the {dragon boss arena map}, use loading menu if needed
2. Teleport player to {Player start position}, disable player's movement and attack, set camera to cover {camera.left/right} directly.
3. Wait until fully loaded.
4. Start shaking camera(medium) for 0.5s
5. Done shaking, let the dragon fly from {starting_point} to {turning_point}, then turn back and fly to {end_point}
6. Use roar skill(see Skills section).
7. Enable player's movement and attack, boss can start receiving attack and moving around.

## Quit Event

- Player dies
- Player transport to home
- Player return to main menu

Remember to restore boss state, use loading menu if needed.

## Boss dies

- Set the boss to red and fade away, while fading away, shake the boss(not the camera)
- Restore the camera
- Enable the loot chest
- Enable the portal to go back

## DragonBoss.cs and skills

### Skill: Roar

Configurable variables:
- Delay
- effect time
- CD time
- knockback force
- Roar Image


Go to the {arena center} and keep facing player(avoid jittering).
After reach the point, give a 1 sec delay

Roar, trigger ShockWave.cs(you can modify it if you want), and change the boss image to Roar Image for a short time. This object(and script) will be placed under dragon boss
Give player a slight knockback and effect ID:9 lv:1

#### Effect ID:9

I will provide a question mark image

Disoriented:
Disable opening inventory(can open pause menu)
WeaponPanel(weaponSlotPanelTransform in InventoryUIController.cs)
- Change the 3 weapon image to question mark
- Hide ammo count
- Hide MP cost
- Hide WeaponTypeText(attack type)
(only UI, it does not affect equipping weapons0)

ConsumablePanel(consumeableSlotPanelTransform in InventoryUIController.cs)
- Change the 3 consumable image to question mark
- Hide consumable count

Player's HP/MP bar and boss bar
- Change the fill amount randomly(not the HP/MP value, player can still die) every tick.


### Skill: Fire shield

Same as ApeBoss, the only different is it only receive frost attack(attack attribute=5). And change the boss bar to orange(make it configurable)

### Skill: Fire breath

Configurable variables:
- Duration



- effect time
- CD time
- knockback force