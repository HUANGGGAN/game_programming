Implement a Compendium

```
CompendiumButton -> Open CompendiumPanel
CompendiumPanel
... // ScrollView stuff
    SlotGrid
        ItemDisplay // created when start, I will give you prefab
            ItemFrame
                ItemImage
            ItemName
        Button
        ...
    CloseButton
```


Create a CompendiumManager.cs, I will attach all weapons to it.
For each WeaponSO, create a ItemDisplay, set ItemImage to the weapon's icon, ItemName to the name, and change the text color based on rarity(make it configurable)

When hover on the ItemDisplay, show the DescriptionPanel if the description of the Weapon is not empty.(So I think we need script here)