using Triforge.Api;

namespace HyruleBelow;

internal static partial class StolenPlaces
{
    public static readonly StolenPlace[] All =
    [
        // ---- the Light World
        new()
        {
            Name = "market", Label = "1 x village square. Used.", Sum = 0xe29f7c0b,
            Cut = "19,115,24,17|C8,143,24,2>0,15|C8,118,1,4>0,2|C8,128,1,9>0,6|C8,120,1,1>0,15|C17,119,1,3>23,2|C17,127,1,10>23,5|C17,128,1,1>23,15",
            Foes = [SpriteId.Rat, SpriteId.Keese, SpriteId.GreenKnifeSoldier, SpriteId.GreenSwordSoldier, SpriteId.BlueSwordSoldier, SpriteId.BlueArcher],
            Residents =
            [
                new(SpriteId.KakarikoAdult, 0, ["Good day. When will we be brought back?", "I only went out for bread.", "The weathercock points down now. I think he's right."], "Quiet again. Now would be a good moment to carry us down."),
                new(SpriteId.YoungSnitchLady, 2, ["Guards! Oh, it's you. Do you know who is in charge of bringing things back?", "My house is down there. My garden is up here.", "We used to have a view of a wall. This is better. Don't tell them."], "You could put in a word for us. At the bottom, please."),
            ],
        },
        new()
        {
            Name = "yards", Label = "2 x back yard, with fence.", Sum = 0x2390dfa6,
            Cut = "20,128,24,17|C35,128,10,15>14,0|C8,143,24,2>0,15",
            Foes = [SpriteId.Rat, SpriteId.Rope, SpriteId.GreenKnifeSoldier, SpriteId.GreenSwordSoldier, SpriteId.BlueArcher],
            Residents =
            [
                new(SpriteId.SweepingLady, 0, ["I swept, I looked up, and there was a ceiling.", "When we go back, will it be before supper?", "The dust up here is older than mine."], "Clean. If somebody carries us down now, please keep it level."),
                new(SpriteId.QuarrelingBrothers, 0, ["My brother and I share this yard. He is in the half down there.", "I won the argument. I had not planned to win it like this.", "Ask whether they bring back both halves at once."], "Tell my brother I said hello. From above."),
            ],
        },
        new()
        {
            Name = "graves", Label = "1 x graveyard. Occupied.", Sum = 0x0e2d88d8,
            Cut = "133,72,24,16|C131,72,1,14>0,0|F138,79>1,9,1,2|F71,69>12,4,2,1|F134,73>0,14,5,2",
            Foes = [SpriteId.Poe, SpriteId.Keese, SpriteId.Rope, SpriteId.Rat, SpriteId.Stalfos],
            Residents =
            [
                new(SpriteId.LostOldMan, 0, ["I only came to bring flowers. That was Tuesday.", "They were promised eternal rest. Nobody said where.", "Would you ask when it goes back? I don't like to push."], "Now it is as quiet as it says on the stones."),
            ],
        },
        new()
        {
            Name = "wood", Label = "1 x forest. Lost.", Sum = 0x2179a2d0,
            Cut = "28,31,24,17|F39,34>0,0,9,12|F39,34>9,9,11,3|C34,32,4,5>6,1|F39,34>21,11,3,1|C40,35,4,5>0,1|C40,35,4,5>0,6|C40,35,4,5>20,1|C40,35,4,5>20,6|C40,35,4,5>0,12|C40,35,4,5>4,12|C40,35,4,5>8,12|C40,35,4,5>12,12|C40,35,4,5>16,12|C40,35,4,5>20,12",
            Foes = [SpriteId.Rope, SpriteId.Keese, SpriteId.MiniMoldorm, SpriteId.GreenSwordSoldier, SpriteId.BlueArcher],
            Residents =
            [
                new(SpriteId.Thief, 0, ["For once it wasn't me.", "I steal purses. Somebody here thinks bigger.", "If you bring it back, I was never here. I'd say that anyway."], "You cleared the whole wood? I'd have taken the back way."),
                new(SpriteId.LostWoodsSquirrel, 0, ["(It looks at you as if you had signed for this.)", "(It has counted the trees. There are fewer.)"], "(It would like to go home now.)"),
            ],
        },
        new()
        {
            Name = "grove", Label = "10 trees. 1 stump, free.", Sum = 0x3cc54721,
            Cut = "68,99,24,17|F71,69>0,0,3,17|F71,69>3,13,5,4|C18,147,1,7>0,0|C18,147,1,7>0,7|C18,148,1,3>0,14|C157,91,5,1>1,16|C158,91,2,1>6,16|C158,91,4,1>13,16|C158,91,4,1>17,16|C158,91,2,1>21,16",
            Foes = [SpriteId.Rat, SpriteId.Popo, SpriteId.Keese, SpriteId.GreenKnifeSoldier, SpriteId.GreenSwordSoldier, SpriteId.BlueSwordSoldier],
            Residents =
            [
                new(SpriteId.HauntedGroveRabbit, 1, ["(It asks politely when the grove goes back. You can tell by the ears.)", "(It has dug a hole. There was a ceiling in it.)"], "(It is ready to be carried.)"),
                new(SpriteId.FluteKid, 0, ["I was sitting on a stump. Then the stump went up.", "It sounds nice up here. It echoes.", "When do we go back? I have a concert."], "Listen. Nobody left. I could play until they fetch us."),
            ],
        },
        new()
        {
            Name = "pond", Label = "1 x pond. Keep upright.", Sum = 0x080f4990,
            Cut = "69,69,24,17|F71,69>0,0,1,8|F71,69>1,0,1,1|F71,69>18,8,6,6|F71,69>20,0,4,4|C18,147,1,7>23,0|C18,147,1,7>23,7|C18,148,1,3>23,14|C157,91,5,1>1,16|C158,91,2,1>6,16|C158,91,4,1>15,16|C158,91,4,1>19,16",
            Foes = [SpriteId.Popo, SpriteId.Popo2, SpriteId.Rope, SpriteId.Keese, SpriteId.GreenSwordSoldier],
            Residents =
            [
                new(SpriteId.TroughBoy, 0, ["They carried it up full. Not a drop spilled. You have to admire that.", "The fish have not noticed. Please don't tell them.", "Do you know when it goes back? It rains through to floor nine."], "All quiet. Whoever carries us down: both hands, please."),
            ],
        },
        new()
        {
            Name = "shore", Label = "1 x lake, one side only.", Sum = 0xae81a13d,
            Cut = "170,192,24,17|C170,208,1,3>0,0|C170,208,1,3>0,3|C170,208,1,3>0,6|C170,208,1,3>0,9|C170,208,1,3>0,12",
            Foes = [SpriteId.Popo, SpriteId.Popo2, SpriteId.Rope, SpriteId.Blob, SpriteId.BlueSwordSoldier],
            Residents =
            [
                new(SpriteId.RunningMan, 2, ["I ran along the shore. Then the shore ran along with me.", "I have been round four times. It is always this wall.", "When do we go back? I am in training."], "No foes, no wind. My best time so far."),
                new(SpriteId.BottleVendor, 0, ["A lake with only one side. I can't sell that.", "Genuine lake water. From up here.", "Ask them about delivery. The other way, I mean."], "Business was better with monsters. They drink."),
            ],
        },
        new()
        {
            Name = "desert", Label = "1 x desert. Sand may be missing.", Sum = 0x18b93744,
            Cut = "33,212,24,17|F40,218>0,0,1,2|F40,218>21,0,3,4|F40,218>5,16,2,1|F40,218>11,14,2,1|C8,212,1,17>0,0|C60,221,1,9>23,0|C60,221,1,8>23,9|C26,250,8,2>1,15|C26,250,8,2>9,15|C26,250,6,2>17,15",
            Foes = [SpriteId.Leever, SpriteId.Geldman, SpriteId.Vulture, SpriteId.Popo2],
            Residents =
            [
                new(SpriteId.Elder, 0, ["Forty years I lived in the desert to be alone. Now there are stairs.", "Somebody below me is sweeping. He says it is my sand.", "I am in no hurry. But when does it go back?"], "Peace at last. I had that before, and without a lid."),
            ],
        },
        new()
        {
            Name = "boulders", Label = "1 x mountain, top part.", Sum = 0x770a70b5,
            Cut = "140,44,24,14|F71,69>22,6,2,3|C18,147,1,4>0,0|C18,147,1,3>0,9|C18,147,1,6>23,6",
            Foes = [SpriteId.Tektite, SpriteId.Keese, SpriteId.HardhatBeetle, SpriteId.Stal],
            Residents =
            [
                new(SpriteId.LostOldMan, 0, ["I climbed this mountain for an hour. I could have waited here.", "A mountain indoors. My knees don't know what to think.", "Would you lead me down? Or the mountain? One of us has to."], "Thank you. Nothing rolls any more, except my eyes."),
            ],
        },
        new()
        {
            Name = "witch", Label = "1 x hut, witch included.", Sum = 0xb3cecdb9,
            Cut = "192,76,24,16|C193,76,2,2>7,0|F71,69>0,6,2,5|C18,147,1,7>0,0|C18,147,1,6>0,7",
            Foes = [SpriteId.Popo, SpriteId.Keese, SpriteId.Rat, SpriteId.Rope, SpriteId.BlueSwordSoldier],
            Residents =
            [
                new(SpriteId.Witch, 0, ["I stirred to the left. They say that was it. It was not.", "A soup does not care how high it stands. I do.", "When you see who did this: I need a toad."], "No foes left? Pity. They were in the recipe."),
                new(SpriteId.PotionShop, 0, ["Customers used to find us by the smell. Now they find us by the hole.", "We are closed. Until we are back where we are.", "Who pays for the trip down? We have it in writing. It says \"no\"."], "We would be ready to travel. The soup wouldn't."),
            ],
        },
        new()
        {
            Name = "ruins", Label = "1 x swamp. This side wet.", Sum = 0x39c1798b,
            Cut = "132,204,24,17",
            Foes = [SpriteId.Popo, SpriteId.Popo2, SpriteId.Blob, SpriteId.Rat, SpriteId.Rope, SpriteId.BlueSwordSoldier],
            Residents =
            [
                new(SpriteId.OldSnitchLady, 2, ["My feet were wet before. That is the one thing they kept.", "It drips on the floor below. I heard a complaint.", "Do they bring swamps back? People never ask for them."], "Now it is only wet. That is how I like it."),
            ],
        },
        new()
        {
            Name = "church", Label = "1 x church garden. Say thank you.", Sum = 0x2e8b44b7,
            Cut = "107,76,24,17|C18,147,1,7>0,10|C18,147,1,7>23,0|C18,147,1,7>23,7|C18,148,1,2>23,14",
            Foes = [SpriteId.Popo, SpriteId.Keese, SpriteId.Rat, SpriteId.GreenKnifeSoldier, SpriteId.GreenSwordSoldier],
            Residents =
            [
                new(SpriteId.UncleAndPriest, 2, ["I prayed that we come closer to heaven. I should have been more exact.", "The church is still down there. I can hear the bell. From above.", "When you meet whoever did this: he may keep the hedge."], "Bless you. And now, if you have a moment: the garden."),
                new(SpriteId.OldSnitchLady, 2, ["We were going to have a service at noon. Which way is noon here?", "I water the flowers. It rains on somebody.", "Ask him when we go back. He only says \"in due time\"."], "So well behaved. Are you married?"),
            ],
        },
        new()
        {
            Name = "garden", Label = "1 x castle garden. Do not mow.", Sum = 0x99945d29,
            Cut = "119,115,24,17|F71,69>0,0,2,16|C122,115,2,5>0,0|C122,115,2,5>0,5|C122,115,2,5>0,10|F71,69>23,0,1,16|C18,147,1,7>23,0|C18,147,1,7>23,7|C18,148,1,2>23,14|C134,131,8,1>5,16|C134,131,1,1>23,16",
            Foes = [SpriteId.Rat, SpriteId.GreenKnifeSoldier, SpriteId.GreenSwordSoldier, SpriteId.BlueSwordSoldier, SpriteId.BlueArcher],
            Residents =
            [
                new(SpriteId.MazeGameLady, 2, ["Thirty years I cut these hedges. One night, and somebody cuts round them.", "Please stay on the path. It is all we have left of it.", "When will it be brought back? I have to water it. From below, if need be."], "Thank you. You trod on two tulips."),
                new(SpriteId.TutorialGuard, 0, ["I guard this garden. Nobody has told me to stop.", "I did see somebody carry it away. He had a receipt.", "If the king asks: it was like this when I got here."], "I would have helped. But I am guarding."),
            ],
        },
        new()
        {
            Name = "hill", Label = "1 x hill. Trees sold separately.", Sum = 0x6cb672c3,
            Cut = "84,70,24,17|F71,69>0,0,5,3|F71,69>0,3,4,1|F71,69>0,4,3,4|F71,69>0,8,1,9|C18,147,1,7>0,0|C18,147,1,7>0,7|C18,148,1,3>0,14|C157,91,5,1>1,16|C158,91,4,1>6,16|C158,91,4,1>10,16|C158,91,4,1>14,16",
            Foes = [SpriteId.Popo, SpriteId.Keese, SpriteId.Rope, SpriteId.Tektite, SpriteId.GreenSwordSoldier],
            Residents =
            [
                new(SpriteId.MazeGameGuy, 0, ["I came up the hill for the view. I can't complain.", "There were two trees here. I don't ask.", "When does it go back? My lunch is at the foot of it."], "Nobody on the hill. Just like at home."),
            ],
        },
        new()
        {
            Name = "bridge", Label = "1 x bridge, with some river.", Sum = 0x25741598,
            Cut = "164,98,24,17|C163,98,1,17>0,0|C157,91,5,1>1,16|C158,91,4,1>6,16|C157,91,4,1>19,16|C187,98,1,7>23,0|C187,98,1,7>23,7|C187,98,1,3>23,14",
            Foes = [SpriteId.Popo, SpriteId.Popo2, SpriteId.Rope, SpriteId.Rat, SpriteId.BlueSwordSoldier, SpriteId.BlueArcher],
            Residents =
            [
                new(SpriteId.Hobo, 0, ["I live under this bridge. The floor below says so too.", "I only woke up when the river stopped going anywhere.", "When they bring it back: I sleep on the left side."], "Finally quiet. Shut the door when you go up."),
            ],
        },

        // ---- the Dark World
        new()
        {
            Name = "mire", Dark = true, Label = "1 x mire. No returns.", Sum = 0x661a91ee,
            Cut = "16,236,24,17|C26,197,12,2>0,0|C26,197,12,2>12,0|F37,212>23,8,1,2|F37,212>23,12,1,2|F37,212>22,8,1,2|F37,212>22,12,1,2|F37,212>0,2,2,4",
            Foes = [SpriteId.Blob, SpriteId.Keese, SpriteId.Ropa, SpriteId.Popo2, SpriteId.Gibdo],
            Residents =
            [
                new(SpriteId.Shopkeeper, 0, ["It rains here every day. Since we are indoors, nobody believes me.", "I went to the mire to be left alone. So did somebody with a shovel.", "No hurry about bringing it back. But I left a light on."], "Dry underfoot it isn't. But safe. Thank you."),
            ],
        },
        new()
        {
            Name = "dgraves", Dark = true, Label = "1 x graveyard. Other side.", Sum = 0xa9c59edc,
            Cut = "133,72,24,16|C131,72,1,14>0,0|F71,69>1,8,1,3|F71,69>10,4,2,1|F147,83>16,11,2,2|F134,73>0,14,5,2",
            Foes = [SpriteId.Poe, SpriteId.Keese, SpriteId.Stal, SpriteId.Stalfos, SpriteId.Gibdo],
            Residents =
            [
                new(SpriteId.DarkWorldStoryteller, 2, ["I haunt this place. I had not agreed to haunt a tower.", "There are rules about moving graves. I am the rules. Nobody asked.", "When does it go back? I have all the time. I ask for the others."], "Peace. I give it a week."),
            ],
        },
        new()
        {
            Name = "pegs", Dark = true, Label = "12 x rock. Heavy.", Sum = 0x65b5dbc4,
            Cut = "161,140,24,17",
            Foes = [SpriteId.Ropa, SpriteId.Snapdragon, SpriteId.Hinox, SpriteId.Popo2, SpriteId.Keese],
            Residents =
            [
                new(SpriteId.DiggingGameGuy, 1, ["Somebody dug this up in one piece. I have a shovel, and I have my pride.", "Eighty rupees and you may dig. Mind the ceiling below.", "If you bring it back, I know where the hole is. I measured it."], "All gone. And nobody paid for digging."),
                new(SpriteId.BullyAndPinkBall, 0, ["I used to be kicked about down there. Here nobody kicks me. Is that bad?", "He can't find me up here. Take your time with the bringing back.", "Well, all right. One day. When?"], "You are very good at this. You would not kick me, would you?"),
            ],
        },
        new()
        {
            Name = "skull", Dark = true, Label = "1 x forest, with bones.", Sum = 0xadbce9ac,
            Cut = "29,32,24,17|F38,33>0,0,1,4|F38,33>21,1,3,10|C49,47,5,2>14,15|F38,33>20,10,2,2|F38,33>10,12,2,2",
            Foes = [SpriteId.MiniMoldorm, SpriteId.Keese, SpriteId.Ropa, SpriteId.Stalfos, SpriteId.Snapdragon, SpriteId.Gibdo],
            Residents =
            [
                new(SpriteId.FortuneTeller, 0, ["I saw it coming. I did not see it going up.", "You will climb. You will fall. Ten rupees. No, leave it.", "You will ask when we go back. No, that was me."], "I see a quiet evening. It is free of charge."),
            ],
        },
        new()
        {
            Name = "dmarket", Dark = true, Label = "1 x village. As seen.", Sum = 0xa3e72412,
            Cut = "19,115,24,17|C8,143,24,2>0,15|C8,118,1,4>0,2|C8,128,1,9>0,6|C8,120,1,1>0,15|C17,119,1,3>23,2|C17,127,1,10>23,5|C17,128,1,1>23,15",
            Foes = [SpriteId.Rat, SpriteId.Keese, SpriteId.BlueZazak, SpriteId.RedZazak, SpriteId.Hinox, SpriteId.Ropa],
            Residents =
            [
                new(SpriteId.BombShopGuy, 0, ["I sell bombs. Up here people ask me not to.", "We are outcasts. Now we are also out of reach.", "Bring us back? You would be the first who wants us there."], "You did that without a bomb? I'll take it personally."),
                new(SpriteId.Drunkard, 0, ["Everything went up and then it stopped. So it was not me.", "I have been higher.", "When it goes back, wake me. Or don't."], "Was there a fight? I thought that was the bar."),
            ],
        },
        new()
        {
            Name = "dyards", Dark = true, Label = "2 x ruin. Was like that.", Sum = 0x6350f6d7,
            Cut = "20,128,24,17|C35,128,10,15>14,0|C8,143,24,2>0,15",
            Foes = [SpriteId.Rope, SpriteId.Rat, SpriteId.Keese, SpriteId.Snapdragon, SpriteId.Ropa, SpriteId.BlueZazak],
            Residents =
            [
                new(SpriteId.ArcheryGameGuy, 0, ["I had a shooting range. Now I have a tower. It is harder to miss.", "They broke nothing. There was nothing left to break.", "Ask about going back. I have a customer. I had one."], "Good aim. I'd have given you a prize. It is down there."),
                new(SpriteId.HauntedGroveOstrich, 0, ["(It put its head in the sand. It came out one floor below.)", "(It wants to know when. It can't say what.)"], "(It is satisfied. As far as one can tell.)"),
            ],
        },
        new()
        {
            Name = "dpond", Dark = true, Label = "1 x pond. Do not drink.", Sum = 0x080f4990,
            Cut = "69,69,24,17|F71,69>0,0,1,8|F71,69>1,0,1,1|F71,69>18,8,6,6|F71,69>20,0,4,4|C18,147,1,7>23,0|C18,147,1,7>23,7|C18,148,1,3>23,14|C157,91,5,1>1,16|C158,91,2,1>6,16|C158,91,4,1>15,16|C158,91,4,1>19,16",
            Foes = [SpriteId.Popo2, SpriteId.Ropa, SpriteId.Hinox, SpriteId.Keese, SpriteId.Snapdragon],
            Residents =
            [
                new(SpriteId.Smithy, 1, ["I am lost. I was lost before. Now I am lost higher.", "My partner is down there. He says I am late.", "When does this go back? Only the day. I don't need the hour."], "Good work with that sword. Who made it? Don't say it."),
                new(SpriteId.HauntedGroveRabbit, 1, ["(It was somebody else in the other world. It won't say who.)", "(It looks down, then at you, then down.)"], "(It nods. That is a lot, for a rabbit.)"),
            ],
        },
        new()
        {
            Name = "dboulders", Dark = true, Label = "1 x mountain. Mind the edge.", Sum = 0xe73dd0c7,
            Cut = "140,44,24,14|C18,147,1,4>0,0|C18,147,1,3>0,9|C18,147,1,6>23,6",
            Foes = [SpriteId.Stal, SpriteId.Tektite, SpriteId.HardhatBeetle, SpriteId.Keese, SpriteId.Lynel],
            Residents =
            [
                new(SpriteId.Shopkeeper, 0, ["A shop on a mountain. In a tower. My rent is now a riddle.", "I had a cave. The cave stayed.", "Will it be brought back with me on it? I ask for the insurance."], "No customers, no monsters. A normal day."),
            ],
        },
        new()
        {
            Name = "dgrove", Dark = true, Label = "8 trees. Bark worse than bite.", Sum = 0xb74ad8ce,
            Cut = "68,99,24,17|F71,69>0,0,3,17|F71,69>3,13,5,4|C18,147,1,7>0,0|C18,147,1,7>0,7|C18,148,1,3>0,14|F71,69>12,12,11,5|C157,91,5,1>1,16|C158,91,2,1>6,16|C158,91,4,1>13,16|C158,91,4,1>17,16|C158,91,2,1>21,16",
            Foes = [SpriteId.Ropa, SpriteId.Keese, SpriteId.Snapdragon, SpriteId.Rope, SpriteId.Hinox],
            Residents =
            [
                new(SpriteId.HauntedGroveBird, 0, ["(It sings. It sounds like a letter to somebody in charge.)", "(It has built a nest here. It asks whether that was hasty.)"], "(It would fly home. But its tree is here.)"),
            ],
        },
        new()
        {
            Name = "dbridge", Dark = true, Label = "1 x bridge. Was like that.", Sum = 0x3cf279c6,
            Cut = "164,98,24,17|C163,98,1,17>0,0|C157,91,5,1>1,16|C158,91,4,1>6,16|C157,91,4,1>19,16|C187,98,1,7>23,0|C187,98,1,7>23,7|C187,98,1,3>23,14",
            Foes = [SpriteId.Rope, SpriteId.Popo2, SpriteId.Ropa, SpriteId.Hinox, SpriteId.Keese],
            Residents =
            [
                new(SpriteId.Drunkard, 1, ["I crossed this bridge yesterday. I don't remember the middle.", "First somebody stole half a bridge. Then somebody stole the rest, and the river.", "When they bring it back: could they bring the middle too?"], "No monsters, no bridge. It gets quieter and quieter."),
            ],
        },
        new()
        {
            Name = "dhill", Dark = true, Label = "1 x hill. Skulls to match.", Sum = 0x8df4fea5,
            Cut = "84,70,24,17|F71,69>0,0,5,3|F71,69>0,3,4,1|F71,69>0,4,3,4|F71,69>0,8,1,9|C18,147,1,7>0,0|C18,147,1,7>0,7|C18,148,1,3>0,14|C157,91,5,1>1,16|C158,91,4,1>6,16|C158,91,4,1>10,16|C158,91,4,1>14,16|C158,91,4,1>18,16|C158,91,1,1>22,16|C18,147,1,5>23,12",
            Foes = [SpriteId.Ropa, SpriteId.Hinox, SpriteId.Snapdragon, SpriteId.Keese, SpriteId.Stal],
            Residents =
            [
                new(SpriteId.HauntedGroveRabbit, 1, ["(It was on its way up the hill. The hill was faster.)", "(It asks about the way home. Mostly with its nose.)"], "(It points down. Then it shrugs.)"),
            ],
        },
        new()
        {
            Name = "dchurch", Dark = true, Label = "1 x chapel garden. Out of order.", Sum = 0x29b99d1e,
            Cut = "107,76,24,17|C18,147,1,7>0,10|C18,147,1,7>23,0|C18,147,1,7>23,7|C18,148,1,2>23,14|F71,69>6,0,10,1",
            Foes = [SpriteId.Poe, SpriteId.Keese, SpriteId.Stalfos, SpriteId.Stal, SpriteId.BlueZazak],
            Residents =
            [
                new(SpriteId.DarkWorldStoryteller, 2, ["I look after the angels. They have not moved since. I think they are sulking.", "Nobody has prayed here for years. On the floor above they do, all night.", "Is there a form for being brought back? There is always a form."], "Holy quiet. Well. Quiet."),
            ],
        },
    ];
}
