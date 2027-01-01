# Hyrule Below 2.0: Under New Management

What is new in 2.0 and how the pieces fit. The rest of the game is in `DESIGN.md`, the code's contract in `ARCHITECTURE.md`. Tone as always: dry, polite, short, funny because it is true.

## The shared frame (already there)

| File | What |
|---|---|
| `Floors/Specials.cs` | which floor is special (climbs with `Rules` 5; older climbs keep their floors exactly) |
| `Core/Crew.cs` | the Links who climb. Whoever looks for Link by himself asks here |
| `Blue/Blueprint.cs` | a tower somebody built: plain data |
| `Climb.Blue` | the code of such a tower; null: the hundred floors of the seed |
| `Mode.Landlord`, `Mode.Guest` | the two new ways to play |
| `Parts/Repeat, Stolen, Haunted, LightsOut, Crooked, GeraldCalls, Companions, GuestTower, Landlord, Visitors, Hand` | empty parts, already in the list |

## 1. The landlord (Mode.Landlord)

He does not climb it, he runs it. A house begins with the lawn and room for three floors, later up to twenty.

**A day.** Morning: he walks his own house as Link, free to try every floor; the plan table (a button, and a desk on the lawn) opens the building page for the floor he is on. He opens the door. Day: one to four visitors climb, real Links played by the computer, with the game's own fights and falls. He watches from above (the view goes back until the whole floor is seen), follows whom he likes, runs the clock faster, and has the tower's hand (see 3) with a few small helps and nuisances. Evening: the till, the reviews, what Gerald thinks, how many stars, and what Hortensia's house next door did today.

**Building.** A floor is 12 x 10 squares of 32 x 32 pixels inside an outline (hall, octagon, twin, cross, ring, platform), in the look of one of the ten blocks, with one goal for its stairs and room for **one machine** (crumbling stones, star, belts, ice, blocks, wind): a house rule, and it keeps every floor readable. Things stand on half squares. Everything costs rupees, foes want wages every day. What is not allowed cannot be put down, and says why in one short line. The page works with a controller alone, with the keyboard and with the mouse.

**Fair.** Nobody may be charged for a floor that cannot be done. The inspector proves that the stairs can be reached and the goal can be met (`Storey.Explore` and the tricks' own proofs); a floor that fails is closed, and he says what is wrong.

**Visitors** have a name, a colour, a temper and a purse: the tourist (slow, looks at the view), the hero (fights everything), the one in a hurry (skips everything), the collector (every pot, every chest), the scholar (loves riddles), the unlucky one (finds every hole), the critic (counts threefold), the one who read about it in the paper. They pay at the door, for every floor and at the machines. What they write in the evening comes from what really happened to them: "Fell into the same hole twice. The hole was polite. Three stars."

**The long game.** Stars bring more and richer visitors and open more things to build. Exact Change comes for an audit, the Cleaning Staff wants a rise, Hortensia buys the house across the lawn and steals visitors with coupons. It is won when the house has twenty floors and five stars and she sells him hers; then he may go on for ever.

## 2. Two to four Links in one tower

The whole tower is played by one to four Links: players of this device, on other devices of the same network, and those the computer plays.

- Everybody stays together: who takes the stairs takes all along.
- **A hole.** As long as somebody stands, nobody is lost: who falls is fished out by Gerald after some seconds, one heart poorer, beside the others. When all of them fall within that time, all fall, down to the next floor, as one alone does. Falling stays the way to what lies below: together.
- **No hearts left.** He lies there and gets up again after some seconds, three times between two gardens; then he watches until the next garden. All of them down: lost, as alone.
- One level, one bag of gifts, one purse. The gifts' cards: the players take turns, and it says whose turn it is.
- Bosses go for the nearest one and take half as many blows again for each further player; the big ones aim at everybody in turn.
- Rides, the great fall and both endings show all of them.
- Climbs with company are marked and stay off the online boards.

## 3. The tower's hand

A player may be the tower instead of a Link: in the courtyard and in every garden stands the landlord's chair. Who sits down has a hand over the floor and a purse of trouble that fills with time and with every blow that hits: loosen a square (a second of warning), drop a pot, turn the belts round, blow, call a hen, wake a foe, put out the lamps. At the next garden he may get up and somebody else sits down. In the landlord's own house the same hand also helps: a rope, a fairy, a sign.

## 4. A tower for friends

A finished house becomes a code: a long one for the clipboard (everything is in it, no network), and, for who turned the online part on, a short one of seven letters. A new file asks for it, and the friend climbs it: with the builder's name on the roof, and a review to leave.

## 5. The same floor three times (Special.Repeat: 23, 43, 63, 83)

A bell, and plates that have to be held all at once. He rings, he has half a minute, he stands on one, the time is over, everything is as it was, and he begins again beside himself: his earlier self walks where he walked and strikes where he struck. His blows hit, everybody. 23: two takes. 43: three. 63: with foes. 83: the first one does not like the third one.

## 6. Stolen Hyrule (Special.Stolen: 12, 32, 52, 72, 92)

Somebody has taken a piece of Hyrule upstairs: a corner of Kakariko, the graveyard, the Lost Woods; from 52 on of the Dark World. Trees, houses, fences, stones and water as they are outside, blended into the tower's own walls. Far below, in the land, the place is missing: a neat square hole, with a sign. Its people ask politely when they will be brought back.

## 7. Furniture and lamps (Special.Haunted, Special.LightsOut)

Haunted: pots, bushes and stones lift off, shake, and come at him, one after another; a blow in time sends them back. Lights out: some foes are only there in the light, of his lamp, of a torch, of fire; out of it one sees eyes at most.

## 8. Out of the picture

With his leave only (Gerald asks once; Options has the switch). A blow of the Lift, of the Cleaning Staff or of his own shadow makes the game's picture hang crooked, and the next one sets it straight, or does not. Gerald rings from a small window of his own on the desktop: for a laugh, never for anything that counts.
