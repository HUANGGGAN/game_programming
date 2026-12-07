# Goal

Implement attack animation for Rabbit.cs

# Detail

The rabbit itself is a normal enemy, so there is no specific script for it.
Now we need to implement the animation.

You can think the rabbit as a human(shape).

## Images

- Rabbit Front
- Rabbit Back

- Hammer Front 1
- Hammer Front 2
- Hammer Front 3
- Hammer Back 1
- Hammer Back 2
- Hammer Back 3

## Facing

Face the player based on y-position

## Weapon Holder

There is no rotation.

The weapon is held on right hand.(So the weapon is on the left side when the rabbit shows the front image, right side when back image.)

## Animation

Attach a weapon holder under the Rabbit object.
By default, the weapon is shown as Hammer Front/Back 1

The weapon should change from 1->2->3 in EnemySO's attack duration.

## Other

The attack logic remains the same, only the animation is needed.