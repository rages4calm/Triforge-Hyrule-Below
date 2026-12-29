namespace HyruleBelow;

/// Everything Hortensia Furst says, writes and shouts. One trait makes all of it: everything they do is a record, a defeat too.
/// {0} is a number that goes with the line (mostly the floor).
internal static class RivalLines
{
    public static readonly string[] Meets =
    [
        "Furst. Hortensia Furst. First by name, first by floor.",
        "I hold ninety-one records. This tower is the ninety-second. You may watch.",
        "And you are? No, let me guess. Second.",
        "Do go on. I climb better with somebody behind me.",
    ];

    // at the stairs, as Link comes in sight
    public static readonly string[] Calls =
    [
        "First!", "Can't stop. Winning.", "This floor is finished. I signed it.", "Was that you breathing?", "You have a lovely pace. For a visitor.",
        "I left the light on for you. You're welcome.", "Do keep up. Or don't. Don't is fine.", "Stairs are for guests. I am a professional.",
    ];

    // the same, once Link has pulled them out of a chest
    public static readonly string[] KindCalls = ["Come on, slowcoach! ...Please.", "There you are. I was not waiting. I was counting.", "Mind the third step. That is a gift.", "After me! It's a habit. Sorry."];

    /// On the flags. Rows of a board, broken by |.
    public static readonly string[] Flags =
    [
        "I was here first.|Nice floor. 4 of 5.|-H. Furst", "First!|You may walk on it now.|-H. Furst", "Record: loudest sneeze|on floor {0}.|-H. Furst", "Floor {0}: 3 of 5.|Too many stairs.|I took none. -H. Furst",
        "This flag is the best|thing on this floor.|-H. Furst", "Somebody ate my last flag.|First to say ouch: him.|-H. Furst", "Please turn back.|It would help me a lot.|-H. Furst", "5 of 5. There was a chair.|There is no chair now.|-H. Furst",
        "First to read this: me.|I also wrote it.|-H. Furst", "Reserved.|-H. Furst|(first of that name)",
    ];

    public static readonly string[] KindFlags =
    [
        "Dear second: floor {0}|is better with company.|-H. Furst", "I saved you the nice corner.|I only sat in it once.|-H. Furst", "Still coming? Good.|I mean: what a pity.|-H. Furst", "You are here! So am I.|A little further up.|-H. Furst",
    ];

    // on the way down past a floor
    public static readonly string[] Falls =
    [
        "First past floor {0}! Downwards!", "This is on purpose!", "Hold my place!", "I forgot the kettle!", "New record! Don't clap!", "My sponsor makes short ropes!", "Lovely view! All sides!",
    ];

    // the same, under the tent
    public static readonly string[] Glides = ["Safety first! And I am first!", "I also own a tent!", "Slowest fall ever! Write it down!", "Nobody panic! That is my job!"];

    public static readonly string[] Owes =
    [
        "I.O.U. one treasure. Only a spare. Yours are still shut. -H. Furst",
        "I.O.U. another one. My signature is worth more than both. -H. Furst",
    ];

    public static readonly string[] Pays = ["My debt, with interest. First person to pay for anything up here.", "And the other one. Now we are even. I dislike even."];

    /// Said once each in a climb, the first that is true. Who asks for them knows what the key means (Rival.Rest.cs).
    public static readonly (string When, string Text)[] States =
    [
        ("desk", "You got past the Front Desk? I am still in the queue."),
        ("vacuum", "You beat a vacuum cleaner. My compliments to the carpet."),
        ("hen", "Mother Cluck? I ordered breakfast there. Once."),
        ("disco", "The Saturday Knight? I danced. I came first. There was no contest."),
        ("audit", "Count Taxula wanted half my records. I gave him the bottom half."),
        ("breath", "One life? Then I shall whisper. ...Boo."),
        ("breath", "I checked all my knots today. Then I checked yours. You have none."),
        ("breath", "I hold my breath, too. Out of politeness. It is not going well."),
        ("hard", "Hard climb, isn't it? Something bit my kettle."),
        ("hard", "First to cry on floor {0}. It was the altitude."),
        ("hard", "The rats here have rats. I asked for the easy side."),
        ("puzzle", "I solved the last riddle. By leaving."),
        ("puzzle", "A tip for riddles: the answer is usually heavy."),
        ("puzzle", "One statue lies, they say. I told them all about my records. They all went quiet."),
        ("puzzle", "First to solve it? No. First to blame it."),
        ("walk", "No hurry? How restful. I am winning by sitting down."),
        ("falls0", "Not one fall yet? You are missing half the view."),
        ("falls9", "{0} falls! I have none. What you saw was a rehearsal."),
        ("falls3", "You have fallen {0} times. I have never fallen. Do not ask the clouds."),
        ("losses3", "Out of hearts {0} times? I would start a collection."),
        ("pots", "The sweeper showed me his list. You are all of page one."),
        ("umbrella", "An umbrella? How sweet. I own a tent."),
        ("behind", "I let you pass. New record: politest climb."),
        ("ahead", "I have been here since breakfast. Somebody else's breakfast."),
        ("ninety", "Floor ninety. My old record was sixty-four. Do not tell the medals."),
        ("kind", "Forty-one times I sat in a garden like this. The tea was never for two."),
        ("kind", "A record is only lonely until somebody breaks it. ...Who said that?"),
        ("last", "I took the bed by the window. They are all by the window."),
        ("last", "I made two cups. The second one is for the second one."),
    ];

    public static readonly string[] Chats =
    [
        "The rope? It is tied to a cloud. Please don't look into it.",
        "My sponsor makes ropes. Short ones. It explains a lot.",
        "My other sponsor is a soup. We do not talk about the soup.",
        "Half of this rucksack is medals. The other half is polish.",
        "There is a ladder in here somewhere. Under the piano.",
        "First to have tea on floor {0}. Also second. It was a good pot.",
        "I have named this garden after me. You may use it.",
        "People ask why I climb. They ask from below. That is why.",
        "The air is thin up here. I told it so. It was flattered.",
        "Do you know what comes after first? Neither do I.",
        "I was a twin, you know. By four minutes. I won.",
        "The nose? It arrives before I do. We share the prize.",
        "I climb on the outside. The inside is for furniture.",
        "I could be at the top by now. I simply enjoy the applause. ...You could start.",
        "My mother is very proud. She said so first.",
    ];

    public const string Enough = "That is all for this floor. The good stories are further up.";

    // {0}: the floor. In the order of the races.
    public static readonly string[] Offers =
    [
        "First to set foot on floor {0}? I bet forty rupees on me.", "First to floor {0}. If I lose, I pay you a potion. I never bought one yet.",
        "First to floor {0}. If I lose, I eat my hat. It is a very good hat.", "First to floor {0}, for a hundred. This time I shall try.",
    ];
    public static readonly string[] Deals = ["Ready, steady... I went at \"ready\".", "On your marks. I am already past mine.", "Done! The hat is not worried.", "May the first one win!"];

    public static readonly string[] Lost =
    [
        "Fastest second place in history. Another record! ...Here. Forty.", "The potion. A present. From me, to not me.", "I said I would eat it. I never said I would enjoy it.", "A hundred. Count it. I did, twice, slowly.",
    ];
    public static readonly string[] LostNoBottle = ["No empty bottle? Then sixty rupees. Potions stain."];
    public static readonly string[] Ate = ["Wool. With a hint of goggles. First ever to finish a whole one... nearly.", "Sixty rupees, too. For the pudding."];
    public static readonly string[] Won =
    [
        "First! You were second. Out of two. That is also last.", "I waited. I knitted. I finished the scarf.", "The hat sends its regards.", "You ran well. I saw it all from above.",
    ];

    // Link falls out of a fight into a garden, and they are there
    public static readonly string[] Comforts =
    [
        "I saw that. Everybody saw that. Nine of ten, for style.", "The ground again? You two should talk.", "I kept your place up there. I sat in it.", "Up you get. I cannot be ahead of nobody.",
    ];

    public static readonly string[] Ouches =
    [
        "Ow! First person to hit me on floor {0}. I shall note it.", "That is a sponsored knee.", "My scarf is insured. Against you.", "Is this how you knock?", "Second \"ow\" today. The first was a door.", "The kettle takes that personally.", "Missed! ...Let me have this.",
    ];

    public static readonly string[] Stuck = ["Hello? This is not what it looks like.", "I am inspecting it. Thoroughly. From inside.", "First person ever in this chest! Now pull, please."];
    public static readonly string[] Pulls = ["Other way!", "Careful! Medals!", "That is my good leg!", "Hnnng!", "Are you using both hands?"];
    public static readonly string[] Freed =
    [
        "First person ever rescued on floor {0}. ...Thank you.", "That was my first one of those, too.", "Forty-one climbs, and I never got past this chest. It says \"treasure\". I believed it.",
        "There were fifty rupees in it. And me. You take the fifty.", "Go ahead. I am right behind you. Don't get used to it.",
    ];

    public static readonly string[] Podium = ["You are late for the ceremony. Place two is free. I kept it warm.", "Second! Out of two! The crowd goes mild!", "The pot came third. It was close. Well, the pot was close.", "Silver suits you. It really does. Don't tell gold."];
    public static readonly string[] PodiumShared = ["You won more races than I did. So I have repainted the 2. Come up.", "First! Both of us! I checked, there is no rule.", "Mine is still higher. I had to keep something.", "The pot came third. It has taken it badly."];

    public static readonly string[] Last =
    [
        "I went up and had a look. He looks like you. Only ruder.", "I could go first. I always go first. It is very quiet up there, being first.", "So: after you. ...There. First time I ever said that.", "Go on. I hold the stairs. And if you fall, wave. I shall be passing.",
    ];

    public static readonly string[] Lawn =
    [
        "First to congratulate you! I ran.", "So I came second. One can see the first one from here. It's a nice view.", "Same time tomorrow? I hear it has a cellar.",
    ];

    // the lift's voice
    public static readonly string[] Passes =
    [
        "Hortensia has passed you. Hortensia would like you to know.", "Hortensia is ahead of you. There was a small ceremony.", "You have been overtaken on the outside. Really outside.", "Hortensia leads again. She asked us to say it slowly.",
        "Hortensia has passed you. She waved. With a flag.", "Hortensia is ahead. We are sorry. She is standing right here.",
    ];
    public static readonly string[] Passed =
    [
        "You have passed Hortensia. She calls it a rest.", "You are ahead. Hortensia has filed a protest.", "You have passed Hortensia. She says the tower moved.", "You lead. Please don't look smug. That is her job.", "You have passed Hortensia. She was tying a shoe. All day.",
    ];
    public const string There = "Hortensia has reached floor {0}. She has started her speech.";
    public const string WonRace = "Floor {0}. You are first. Hortensia is looking for another word for it.";
    public const string LostRace = "Floor {0}. Hortensia was here first. She has left a small plaque.";

    public static IEnumerable<string> All() => new[] { Meets, Calls, KindCalls, Flags, KindFlags, Falls, Glides, Owes, Pays, Chats, Offers, Deals, Lost, LostNoBottle, Ate, Won, Comforts, Ouches, Stuck, Pulls, Freed, Podium, PodiumShared, Last, Lawn, Passes, Passed }
        .SelectMany(l => l).Concat(States.Select(s => s.Text)).Append(Enough).Append(There).Append(WonRace).Append(LostRace);
}
