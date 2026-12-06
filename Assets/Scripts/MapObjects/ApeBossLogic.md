# Boss Logic
The Boss will do as follow:

1. Start Routine(done in manager)
2. Choose next skill
3. Reposition
4. Back to 2


## Choose next skill

Boss has 3 skills


### Skill: Jump attack

Configurable variables
- CD time
- Preferred distance
- delay(the time for circle attack indicator to fill)
- shake amount
- damage
- knockback force
- effect(give to player)
- jump_image


1. Aim the player's position, wait for circle attack indicator(prefab)
2. Jump to that place and hit the ground(shake), while in the air, change the sprite to jump_image
3. Leave a puddle there(prefab), the region is marked as IceWater
4. If player is hit by the jump attack(still in the circle, use collider), give damage/knockback/effect

#### IceWater region

Same as water, but also give player effect ID:5 lv:3 2sec

#### Puddle

A game object with collider.
The puddle to freeze into ice ground again.

I will give you two images
PuddlePhase1, when appear, change to phase 2 after 20 seconds(make it configurable)
PuddlePhase2, the region effect is the same, disappear after 20 seconds

### Skill: Spin attack and throw

Configurable variables
- CD time
- Preferred distance
- Center and radius for positioning
- moving speed
- duration
- damage
- knockback force
- spin_image
- throw_image
- EnemyBulletSO

1. The arena is almost a circle, I will give you the center and radius
2. The ape grab a huge ice and start spinning, during spinning, change the sprite to spin_image, the player get damage/knockback if touch the collider.
(Need to change the collider for spinning)
3. During spinning, the ape should move around the arena, it randomly choose a point on the given circle first, then move to that speed.
4. Once reach the circle and the skill is still performing, pick another point on the opposite side of the circle
5. When the spinning phase ends, change the sprite to throw_image, and fire a bullet(the huge ice itself) to player.
6. Done.

### Skill: Ice Shield

Configurable variables
- CD time
- Health bar color
- Shield HP

Under the Ape Boss.
Has a collider(isTrigger=true)
A script EnergyShieldGlow.cs, template only, you can modify it, and remove "fillRenderer"

When the ice shield is on, change the boss bar color to cyan, and show Shield HP.
During Ice Shield, the boss' HP will not drop.
The shield should block any non-fire(attack attribute=1) bullet, and allow other bullets to pass through.

The shield should flash in different way
- Normal glowing
- Receive non-fire attack(block)
- Receive fire attack
- Destroyed

Once the Shield break, restore boss bar.


### Normal Attack: Throw

Configurable variables
- EnemyBulletSO

Throw an ice to player(fire bullet), before throwing, use attack indicator(I will place it under the boss) just like normal enemies.


## Reposition

When doing reposition:

If too far: 
Try to move into the preferred distance ring.

If too near:
Same as too far, but don't be too sensitive to make sure player can do melee attack

In range:
Do some normal attack between repositioning.


### Movement

#### Normal movement
Nothing special here

#### Jump
- For fast moving: If too far from preferred distance, do some hops to speed up
- To distract player, make player hard to aim: when in range, the boss can still jumping around, even jumping over the player to reach the opposite side. Make sure to avoid jumping to a near distance, as it may look weird.


## Damage

Same as Tree Boss, effect level will be capped at level 3
Ape Boss has resistance ID:2,5(make it configurable)
Boss speed will not be changed by effect.

When hit, do flash red as normal

# BossManager.cs

Add a BossImage field, change the image to the boss player is fighting now
