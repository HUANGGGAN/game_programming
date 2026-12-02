# Goal

Update EffectRuntime.cs

- Add new effects
- Update old effects

# Details

Old:
- 1: Fire
- 2: Faint
- 3: Bleed

New:
- 5: Freeze
- 6: Shock
- 7: HP stealing
- 8: MP stealing

## 1: Fire
When apply fire successfully, clear out freeze effect.

## 5: Freeze

When apply freeze sucessfully, clear out fire effect.

Damage:
Same as fire and bleed

Speed:
Slow down target's speed, when holding level:x freeze, multiply speed by $\frac{2}{2+x}$
Level:4 above will stop the target totally.

## 6: Shock

Damage:
Same as fire

Speed:
multiply speed by $\frac{3}{3+\text{level}}$
Won't stop target totally

## 7,8: HP,MP stealing

This won't apply on target directly(the duration will be 0)
But when successfully apply, add HP/MP to attacker by $\text{level}*5$


# resistance
In EffectRuntime.cs, add resistance for each ID, for simple implementation, we will use negative ID

We will use ID:1(Fire) as example, ID:-1 will be Fire Resistance

For example ID:-1 will block ID:1 with same or lower level
Applying ID:-1 will clear ID:1 with same or lower level

If ID:1(Fire) has higher level than ID:-1, they can coexist

# PlayerConsumable.cs

Let ID:4 be ID:-1 30 sec, ID:5 be ID:-5 30 sec

# Goal

Update EffectRuntime.md

- Set Tick() to operate 2 times per second
- Effect level raise if same effect applied


## Detail

### Tick speed

Every effectable object call Tick() on each Update(), find a way to make Tick() run exact effect and countdown every 0.5 sec

### Count

Currently if target been applied a same effect, we do
- Check level, a higher level override lower one
- Time override if applied time is longer

Now change it to
- For each level, handle the countdown separately(so target can have same effect but different level at the same time)
- Only run the effect with highest level
- If applied same effect with same level, increase the effect's level by 1 with same remaining time.

For example:

Case 1. Target can have Fire(lv1, 10s) and Fire(lv2, 5s) at the same time, only Fire(lv2) will do damage on the target. After 5 second, only Fire(lv1, 5s) left

Case 2. Target have Fire(lv2, 7s) and is about to be applied with Fire(lv2, 10s), same effect with same level, turn it into Fire(lv(2+1), max(7,10)s)

Case 3. Target have Fire(lv1, 3s) and Fire(lv2, 7s) and is about to be applied with Fire(lv1, 10s), first, 2 Fire(lv1) become Fire(lv2, 10s). Then, 2 Fire(lv2) merges and become Fire(lv3, 10s)