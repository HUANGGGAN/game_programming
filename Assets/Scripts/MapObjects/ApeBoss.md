## Goal

Implement ape boss just like what we did before(tree boss) 

- ApeBoss.cs
- BossManager.cs: You can reuse this for handling events

## Details

This is second boss(Wolf does not count), and we will add the third one later.



### Boss Trigger

Tree boss uses a boss trigger collider to detect player enter boss arena. We will do differently this time.

1. A interactble banana will be in the boss arena, nothing will happen before player tries to interact with it. The item should pop up hint text "?"

2. Player interact with it, disable the interaction to avoid repeat interaction. Enable SealDoor
3. Summon the CircleAttackIndicator(just like tree boss poke attack) at the banana
4. Fill the circle in 1 sec(make it configurable), meanwhile, the ape boss should jump from top to the banana's position.
5. Once the fillpart's scale reaches 1 and the ape punches the ground, shake the camera, request particle ID:5, disable the banana. If player is still in the circle, give effect ID:2 7seconds，knockback force 10, and remove half of the HP(but avoid death, remain 1HP)
6. Move the camera to cover from x=95 to 125.
7. Start routine done, the boss can now perform skills/attack and receive damage.

```
CircleAttackIndicator
CircleAttackIndicator/FillPart
```

### Quit Event

- Player dies
- Player transport to home
- Player return to main menu

Remember to restore boss state and the interactable banana.

### Boss dies

Same as Tree Boss
- Set the boss to red and fade away, while fading away, shake the boss(not the camera)
After that
- Restore the camera
- Disable SealDoor
- Enable the loot chest

### ApeBoss.cs

We will do this later, we will test the start routine first.
This is similar to TreeBoss.cs, but it can move