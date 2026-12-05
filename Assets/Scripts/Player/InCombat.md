In Player.cs, add a inCombat checker

if Player is in Home region, set inCombat to false
else if Player is fighting boss, set inCombat to true
else if player 1. hasn't attack and 2. no enemies around in screen in 5 seconds(make it configurable) set inCombat to false, otherwise true.


When inCombat is false, give player effect ID:4, level:1(haven't use yet) and it won't count down. When true, remove this effect immediately.

Effect ID:4, restore {level} MP per tick(0.5 second).
