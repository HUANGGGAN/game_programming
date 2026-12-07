# Goal

Implement dialogs for NPC's

# Detail

## Priority

Interactable items can trigger dialog, if there is a pending dialog, it overrides.
For example, merchant, you must finish the pending dialogs before trading.

If there are multiple pending dialogs, choose the smallest ID

## Question Mark

Image: Question Mark

If NPC has pending dialogs, create a child object(this does not happen often) to show the question mark above it.
The question mark image disappear when interact hint pops up.

## Dialog Format

int:ID // 0 preserved
list[] = {string:who, string:content}

For example:
ID:1
[{"Merchant", "To avoid lava, you need fire resistance potion."}, {"You", "Got it."}]

## Dialog Panel

When interact with interactable items with pending dialogs, show the dialog panel, and change state to Dialog state, and pause the game.

Then, show the first element of the dialog list.

```
DialogPanel
    Who(TMP)
    Content(TMP)
    Hint(TMP) // This always shows "按下{Interact}繼續"
```

If player press {Interact}, continue the next element.
If player press {Inventory}/{Pause}, exit.

## Done and Save

If player read all the element from a dialog, mark as read and save it to Tutorial Data.
If player exit from a dialog, they should read it again from the beginning.

Both return to previous state.(Normally Playing state)

## Enable a Dialog

All dialogs will be defined before game start, but the player can only read them when they are enabled.

## Testing

For testing, lets start with only one dialog.

When Main Game start, enable the dialog ID:1 for merchant, I will manually add the content.