Implement MeleeSO attack type 3.(or you can use wand attack mode 4, i'm not sure which one is better)

Record a kill_count(regular enemy) when using this weapon to kill enemies.
This weapon is a melee weapon(a Scythe), however, it consumes HP rather than MP.
Make the MPcost text red for this weapon.

Make a configurable kill_count_needed in specialAttackID:2, default 7
When equipping the weapon, show a charge bar just like ChargeSO, but it is not a charge weapon, it use the bar to show current kill_count.

when kill_count > kill_count_needed, fire a special bullet when using special attack(right click) and reset kill_count to 0.

For the special bullet, increase the scale, transparancy(fade away in 1 second, make it configurable), and collider during flying. The lifetime of the bullet will be 1 sec too.
It will not blocked by bullet blocker tag obstacle.

Regular enemies touches the bullet will die in the same way as WandSO attack mode 4.(So a Ghost pool is needed). For Bosses, give them 80 damage(make it configurable too)

Create a script for the bullet too.
