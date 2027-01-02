namespace HyruleBelow;

/// What stands over a guest's head now and then. Short: it is read while something happens.
internal static class Thoughts
{
    public static string Lawn(Visit v, House house, int floors, int door, Dice dice) => v.Kind switch
    {
        TemperKind.Tourist => One(dice, "Is this the front?", "Nice grass. Is it real?", "I have a day ticket. I think."),
        TemperKind.Hero => One(dice, "Which way to the danger?", "I brought my own sword.", $"{Floors(floors)}? A warm-up."),
        TemperKind.Hurried => One(dice, "Where are the stairs?", "I have four minutes.", "No tour. Stairs."),
        TemperKind.Collector => One(dice, "I heard there are pots.", "Big pockets. Just in case."),
        TemperKind.Scholar => One(dice, "Built by whom? When? Why?", "I have read the door. Twice."),
        TemperKind.Unlucky => One(dice, "I stepped on my hat.", "It is not going to rain. Right?"),
        TemperKind.Pupil => One(dice, "First! I am FIRST!", "Is there a hole? I want the hole.", "I have to go. Never mind."),
        TemperKind.Critic => One(dice, "I will be fair. At first.", "The lawn: short. Like my patience."),
        _ => One(dice, "So this is it. It looked bigger.", $"The paper says {house.Said / 100}.{house.Said / 10 % 10} stars."),
    };

    public static string AtDoor(Visit v, int door, bool dear, Dice dice) => door == 0 ? One(dice, "Free? What is wrong with it?", "Free. I like it already.") : dear ? One(dice, $"{door} rupees?! For a door?", $"{door}. I will remember that.") : One(dice, $"{door} rupees. Fine.", "Here. Keep the change. There is none.", "Do I get a receipt?");

    public static string TooDear(int door, Dice dice) => One(dice, $"{door} rupees? I will stay outside.", $"For {door} I can look at it from here.");

    public static string Floor(Visit v, Floor floor, Dice dice)
    {
        if (floor.Blue is not { } blue)
        {
            return floor.IsCalmRoof ? One(dice, "The top! It is windy.", "So this is up.", "There is a flag. Of course.") : null;
        }
        if (dice.Next(100) < 45)
        {
            string own = v.Kind switch
            {
                TemperKind.Tourist => blue.Shape == BlueShape.Platform ? "Oh. OH. The view." : blue.Things.Exists(t => t.What == Thing.Plant) ? "A plant! Like at home." : "Where is the window?",
                TemperKind.Hero => blue.Things.Exists(t => t.What is Thing.Captain or Thing.Boss) ? "Finally. Somebody big." : blue.Things.Exists(t => t.What == Thing.Foe) ? "Good. There is somebody." : "Nobody here? Cowards.",
                TemperKind.Hurried => One(dice, "Next.", "Stairs, stairs, stairs."),
                TemperKind.Collector => blue.Things.Exists(t => t.What == Thing.Chest) ? "A chest. MINE." : blue.Things.Exists(t => t.What == Thing.Pot) ? "Pots. So many pots." : "Nothing? Not even a pot?",
                TemperKind.Scholar => blue.Goal is Goal.Lamps or Goal.Switch ? "Ah. A question." : "Hm. And what is asked?",
                TemperKind.Unlucky => blue.Squares.Contains(Ground.Hole) ? "I see the hole. I SEE it." : "Something will happen. I know.",
                TemperKind.Pupil => blue.Squares.Contains(Ground.Hole) ? "A HOLE! Everybody! A hole!" : One(dice, "What does this do? Oops.", "Are we there?", "He pushed me!"),
                TemperKind.Critic => One(dice, "Who chose this carpet?", "Hm.", "I write that down."),
                _ => One(dice, "The paper did not mention this.", "Page two was about this floor."),
            };
            return own;
        }
        return blue.Machine switch
        {
            Trick.Crumble => "Is the floor supposed to do that?", Trick.Star => "I can see the sky. Down there.", Trick.Belts => "The floor is going somewhere.", Trick.Ice => "I can skate. I think.",
            Trick.Blocks => "Orange up, blue down. Or...", Trick.Edge => "Was that the wind?",
            _ => blue.Goal switch { Goal.Lamps => "Dark in here. On purpose?", Goal.Switch => "Something wants to be stepped on.", Goal.Key => "Locked. Naturally.", Goal.Open => "It is open. Suspicious.", _ => null },
        };
    }

    public static string Fell(Visit v, Dice dice) => v.Kind == TemperKind.Pupil ? One(dice, "AGAIN!", "Wheee.", "Did you see that? Did you?", "I was faster than you!") : v.SameHole > 0 ? One(dice, "The SAME hole.", "Hello again, hole.", "We have to stop meeting like this.") : v.Kind == TemperKind.Unlucky ? One(dice, "There it is.", "I knew it. I knew it.") : One(dice, "That was not the stairs.", "Nobody saw that.", "I was here before. Hello.", "Down. Good. Also a direction.");

    public static string Hurts(Visit v, string who, Dice dice) => v.Kind == TemperKind.Hero ? One(dice, "Ha! Again!", "That tickled.") : One(dice, "Ow.", $"{who} bit me. I think.", "I am a GUEST.", "Is that in the price?");

    // a big glove has just done something beside him
    public static string Hand(Visit v, HandAct act, Dice dice) => act switch
    {
        HandAct.Fairy => One(dice, "Was that on the ticket?", "Oh. Thank you, ceiling."),
        HandAct.Rope => One(dice, "A rope. So they know.", "A rope? What for? WHAT FOR?"),
        HandAct.Sign => One(dice, "A sign. It was not there before.", "I can read. Look: reading."),
        HandAct.Light => One(dice, "Ah. So THAT is what it looks like.", "A lamp. From above. Normal."),
        HandAct.Gerald => One(dice, "Excuse me. You are in the way. Sir?", "He sweeps where I stand."),
        HandAct.Hen => v.Kind == TemperKind.Hero ? One(dice, "No. Not that. Anything but that.") : v.Kind == TemperKind.Pupil ? One(dice, "A HEN! Can I keep it?") : One(dice, "That hen looks at me.", "Is the hen from here?"),
        HandAct.Pot => v.Kind == TemperKind.Pupil ? One(dice, "AGAIN! Throw it again!") : v.Kind == TemperKind.Hero ? One(dice, "Missed.", "Is that all?") : One(dice, "That was a POT.", "It rains flowers. With the pot.", "Who throws here?"),
        HandAct.Loosen => One(dice, "The floor coughed.", "That square was a floor a moment ago."),
        HandAct.Machine => One(dice, "Who touched that?", "It went by itself. I saw it."),
        HandAct.Lamps => One(dice, "Hello? HELLO?", "Somebody has saved on oil."),
        HandAct.Door => One(dice, "It was open. I saw it. It was OPEN.", "The door does not like me."),
        HandAct.Foe => v.Kind == TemperKind.Hero ? One(dice, "For me? You should not have.") : One(dice, "Was he here before?", "There were fewer of them."),
        _ => null,
    };

    public static string Chest(Dice dice) => One(dice, "For me? Thank you.", "Finders, keepers.", "It was open. Now it is.");

    public static string Lost(Visit v, Dice dice) => One(dice, "I was here before.", "Left. No. Left.", "Is there somebody I can ask?", "The stairs are hiding.", "I am not lost. I am thorough.");

    public static string Goes(Visit v, Leaves how, Dice dice) => how switch
    {
        Leaves.Roof => One(dice, "I did it. Who do I tell?", "Up. All of it.", "That was worth the feet."),
        Leaves.Fainted => One(dice, "Tell my mother I was brave.", "I will lie down for a moment."),
        Leaves.Enough => One(dice, "That is enough.", "I am going home. By the stairs.", "You win, house."),
        Leaves.Fell => One(dice, "No more holes today.", "I get it. Down. Fine."),
        Leaves.Broke => One(dice, "My purse is empty. Like floor one.", "I cannot pay for the next one."),
        _ => One(dice, "Closing already?"),
    };

    private static string Floors(int n) => n == 1 ? "One floor" : n + " floors";

    private static string One(Dice dice, params string[] of) => of[dice.Next(of.Length)];
}
