# How Hyrule Below is built

## Shared calls every part may use

- `Tower.Announce(string text)`: the lift's voice says this line; it goes to `Parts/Voice.cs`, which queues the lines, types them in a box of our own at the bottom, never shows two at once and waits while a text of the game is open. Lines are short and friendly, come once per tower and never in the middle of a fight.
- `Tower.FloorShown` (int): the floor the eye is at now, in falls and rides too, for the lift's display (0 is the courtyard).
