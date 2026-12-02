# Goal

Make a script for meteorite, registered in pool, with initial size = 0
Separate Explode logic from Bullet.cs

# Detail

I will create a asset from WandSO with attackMode 1, it should summon 1 meteorite fall on clicked position, and 4 other meteorite on random places

WandSO can only perform attackMode 0 now, attackMode 1 is for meteorite
(SO WandSO can have no BulletSO, check in PlayerShooter.cs)

## Meteorite.cs

Don't need collider, they only need to perform animation and trigger the explosion at the end of animation

Need Animation controller, I will create the animation clip by myself.

When summon, appear at the upper left of the target from the edge of screen. Then move toward the target(45 degree)


### Animation clip

When reach target, switch to ExplosionStage(animator.SetTrigger("Explode");), then set explosion at that place.
Return to the pool after explosion animation.

## Explosion

Separate the explosion logic from Bullet.cs to new script, as many object later need to request explosion.



# Goal

Write a Tornado.cs that pulls Enemy.cs to the center

Confugurable variables
- radius: 5
- duration: 4
- force: 2.5
- damage: 5
- damage_interval: 0.5

During the `duration`, pull all the enemies in the `radius` with `force` and give `damage` every `damage_interval` seconds.

For WandSO attackMode == 2

public bool CanHandle(WeaponSO weapon) => weapon is WandSO wand && wand.attackMode == 2;

Summon a tornado where player clicked.
I will provide 2 images, switch the tornado's icon between them every `damage_interval`