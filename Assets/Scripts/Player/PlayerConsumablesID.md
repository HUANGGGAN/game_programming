# old ID effect
1: +20HP
2: +50HP
3: restore all HP
4: +30MP
5: +70MP
6: restore all MP
7: clear all positive ID effect
8: clear all positive ID effect and +20HP +20MP
9: clear all positive ID effect and set HP and MP to full
10: effect {ID:-1, lv:1, 60s}
11: effect {ID:-1, lv:2, 60s}
12: effect {ID:-1, lv:4, 60s}
13: effect {ID:-5, lv:1, 60s}
14: effect {ID:-5, lv:2, 60s}
15: effect {ID:-5, lv:4, 60s}

# rearrange and change
1/2/3 -> 101/102/103
4/5/6 -> 201/202/203
7/8/9 -> 301/302/303, and clear all positive ID "except 4"
10/11/12 -> 401/402/403
13/14/15 -> 501/502/503

Add:
- 311: Clear and avoid any positive ID(except 4) for 10s
- 321: Clear and avoid any positive ID(except 4) for 60s + Restore all HP/MP