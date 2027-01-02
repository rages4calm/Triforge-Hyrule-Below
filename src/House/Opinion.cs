namespace HyruleBelow;

/// What a guest writes afterwards: the stars are counted from his diary, and the words are about what counted most.
internal static class Opinion
{
    private sealed record Point(float Stars, int Weight, string About, params string[] Words);

    /// What he says at the door, when the price on it is more than he likes to pay.
    public static bool IsDear(TemperKind kind, int door, int floors, int said) =>
        door > HouseBooks.Fair(floors, said) * (kind switch { TemperKind.Tourist or TemperKind.Critic => 2.2f, TemperKind.Hurried => 2.6f, TemperKind.Collector => 1.4f, _ => 1.8f });

    public static (int Stars, string Text) Of(Visit v, BlueFloor[] house, int said, Rng dice, HashSet<string> written = null)
    {
        written ??= new();
        var points = Points(v, house, said).ToList();
        float sum = 2.9f + points.Sum(p => p.Stars);
        int stars = Math.Clamp((int)MathF.Round(sum), 1, 5);
        if (v.Name == Guests.Furst)
        {
            return (Math.Min(stars, 4), dice.Of(["I was faster in mine. It was lower. Nobody asks that.", "Four stars would be five if it were mine. It was mine.", "The cardboard was better before.", "I held the record here. I hold it now. I was alone."]));
        }
        // what weighs most is said; what goes against the rest of it only when it weighs a lot
        var told = new List<string>();
        foreach (var point in points.Where(p => p.Words.Length > 0).OrderByDescending(p => p.Weight + dice.Below(3)).Take(2))
        {
            string line = string.Format(New(point.Words), v.FellFrom, v.HurtBy ?? "somebody", v.FaintedBy ?? "somebody", Math.Min(v.Top, house.Length), v.Falls, v.Door, v.Chests, v.Beaten);
            told.Add(char.ToUpperInvariant(line[0]) + line[1..]);
        }
        if (told.Count < 2 && dice.Chance(60) || told.Count == 0)
        {
            told.Add(New(Ends(v.Kind, stars)));
        }
        return (stars, string.Join(" ", told));

        // (one that is not in today's book yet, as long as there is one)
        string New(string[] words)
        {
            int first = dice.Below(words.Length);
            string chosen = Enumerable.Range(0, words.Length).Select(k => words[(first + k) % words.Length]).FirstOrDefault(w => !written.Contains(w)) ?? words[first];
            written.Add(chosen);
            return chosen;
        }
    }

    // {0} floor he fell from, {1} who hurt him most, {2} who had him, {3} his highest floor, {4} falls, {5} the price, {6} chests, {7} foes beaten
    private static IEnumerable<Point> Points(Visit v, BlueFloor[] house, int said)
    {
        var kind = v.Kind;
        var seen = house.Take(Math.Max(1, v.Top)).ToArray();
        int Count(Thing what) => seen.Sum(f => f.Things.Count(t => t.What == what));
        bool good = v.How == Leaves.Roof;

        // ---- how it ended
        switch (v.How)
        {
            case Leaves.Roof:
                yield return new(1.1f, 4, "roof", "Got to the top. Nobody clapped. I did.", "The roof is real. I stood on it.", "All the way up. Then there was a flag. Nice flag.", "I touched the flag. Is that allowed?", "The roof. It is where the house stops. Good idea.", "Top floor. I waved. A bird looked away.", "Went up, was up, came down. It works.");
                break;
            case Leaves.Fainted:
                yield return new(kind == TemperKind.Hero ? -.6f : kind == TemperKind.Unlucky ? -.5f : -1.2f, 9, "faint",
                    "Was carried out on floor {3}. The carpet is soft.", "{2} and I had words on floor {3}. He won.", "I remember floor {3}, {2} and then the lawn.", "Lay down on floor {3}. Not by choice. Blame {2}.");
                break;
            case Leaves.Enough:
                yield return new(-1.5f, 10, "enough", "Floor {3} and I did not understand each other.", "Stood on floor {3} until it was no longer funny.", "I asked floor {3} what it wants. No answer.", "Took the stairs down. They were the better ones.");
                break;
            case Leaves.Fell:
                yield return new(-1f, 9, "fell", "{4} falls. I know every floor twice now.", "Down is included. {4} times.", "I came to go up. The floor had other plans.");
                break;
            case Leaves.Broke:
                yield return new(-.3f, 6, "broke", "Ran out of rupees on floor {3}. The stairs want money too.", "My purse gave up before I did.", "I can tell you what floor {3} costs: everything I had.", "Turned my purse round on floor {3}. A button fell out. They do not take buttons.", "Came with money. Left with a view.");
                break;
            case Leaves.Closing:
                yield return new(-.5f, 6, "closing", "They turned the lights off. I was on floor {3}.", "Closing time on floor {3}. Somebody swept around me.");
                break;
        }

        // ---- how much house there is, for what people say of it
        if (good && house.Length <= 5)
        {
            yield return new(-.5f - Math.Max(0, said - 380) / 150f, said > 400 ? 6 : 3, "short", "{3} floors. I have that at home. In a cupboard.", "It was over before my shoes were warm.", "Nice. Short. Like my uncle.", "I looked for the rest of it. There is no rest of it.", "{3} floors. My dog has more stairs. He does not use them.", "I had packed for two days. I ate the second day on the roof.", "Is this the sample?");
        }
        else if (good && house.Length >= 12)
        {
            yield return new(.5f, 4, "tall", "{3} floors. My knees want a word with the builder.", "So high that I could see the next review coming.", "I went up before lunch. It is Thursday now.");
        }

        // ---- the day it was
        if (v.Umbrella > 0)
        {
            yield return v.Umbrella == 1 ? new(.15f, 3, "rain", "They lent me an umbrella. I still have it. Don't tell.", "It rained. They had umbrellas. That is all I ask.")
                : new(-.35f, 5, "rain", "Bought an umbrella to walk in through a door.", "The umbrella costs extra. The rain was free.");
        }
        if (v.Strikes)
        {
            yield return kind == TemperKind.Hero ? new(-.3f, 9, "strike", "I challenged a strike poster. It won.", "All opponents were on strike. I support them. I am also bored.")
                : new(.1f, 5, "strike", "They were on strike. Best service so far.", "Nobody bit me. They were all in the canteen.");
        }
        if (kind == TemperKind.Pupil)
        {
            yield return v.Falls > 0 ? new(.5f + .3f * Math.Min(3, v.Falls), 9, "pupil", "I fell {4} times!! Tim only once!!", "The hole is the best. The rest is stairs.", "You can FALL there. For free. Mama has to come too.")
                : v.Chests > 0 ? new(.6f, 7, "pupil", "I found a chest. It is mine. It is under my bed.", "There was treasure and Miss Ink said no.") : new(-.4f, 6, "pupil", "There was a lot of stairs. We have stairs at school.", "It was ok. I wanted to fall. I was not allowed.");
        }

        // ---- holes
        if (kind == TemperKind.Pupil)
        {
        }
        else if (v.SameHole > 0)
        {
            yield return new(kind == TemperKind.Unlucky ? .1f : -.3f, 9, "hole", "Fell into the same hole twice. The hole was polite.", "Floor {0} has a hole. I went back to check. It does.", "The hole on floor {0} knows my name now.");
        }
        else if (v.Falls > 0 && v.How != Leaves.Fell)
        {
            yield return new(kind == TemperKind.Unlucky ? .2f : -.2f * v.Falls, 4, "hole", "Fell from floor {0}. Landed on one I knew.", "The hole on floor {0} was where I wanted to stand.", "Floor {0} ended earlier than I thought.");
        }

        // ---- the price
        if (kind == TemperKind.Pupil)
        {
        }
        else if (v.Door == 0 && v.Top > 0)
        {
            yield return new(.4f, 3, "price", "It costs nothing. So I expected nothing. Fair.", "Free entry. I looked for the trick. There were several.");
        }
        else if (IsDear(kind, v.Door, house.Length, said))
        {
            yield return new(-.9f, 7, "price", "{5} rupees at the door. The door was the best part.", "{5} rupees. For that I can fall at home.", "I paid {5} rupees and brought my own feet.");
        }
        else if (v.Door * 2 < HouseBooks.Fair(house.Length, said) && v.Door > 0)
        {
            yield return new(.2f, 1, "price", "{5} rupees. I have fallen for more.");
        }

        // ---- who met him there
        if (v.Hurt > 40 && v.How != Leaves.Fainted)
        {
            yield return new(kind == TemperKind.Hero ? .3f : -.4f, 5, "hurt", "{1} greeted me personally. Several times.", "Please tell {1} that I am a guest.", "{1} has no manners. Good arm, though.");
        }
        if (kind == TemperKind.Hero)
        {
            yield return v.Strikes ? new(0, 0, "fights") : v.Beaten >= 2 + v.Top / 2 ? new(1f, 6, "fights", "{7} opponents. Two of them deserved it.", "Good fights. The furniture held.", "{7} beaten. I would do it again. They would not.")
                : new(-.7f, 6, "fights", "I came to fight. I climbed stairs.", "Nobody attacked me properly. Poor service.");
        }
        if (v.Hurt == 0 && v.Top > 2 && kind is TemperKind.Tourist or TemperKind.Critic)
        {
            yield return new(.3f, 2, "calm", "Nobody touched me. I was ready.");
        }

        // ---- what they came for
        if (kind == TemperKind.Tourist)
        {
            int nice = seen.Count(f => f.Shape == BlueShape.Platform) * 2 + Count(Thing.Bench) + Count(Thing.Plant) / 2;
            int plant = Array.FindIndex(seen, f => f.Things.Exists(t => t.What == Thing.Plant));
            List<string> views = ["The view! I told everybody. Twice.", "I looked down. Hyrule is still there. Good."];
            if (v.Sits > 0)
            {
                views.Add("Sat on a bench, looked at Hyrule. Hyrule looked small.");
            }
            if (plant >= 0)
            {
                views.Add($"A plant on floor {plant + 1}. I have a picture of it.");
            }
            yield return nice >= 3 ? new(.9f, 6, "view", views.ToArray())
                : new(-.4f, 5, "view", "I came for the view. There was a wall. Good wall.", "No bench. I stood the whole time. On purpose?");
        }
        if (kind == TemperKind.Hurried && v.Top > 0)
        {
            int each = v.Frames / v.Top;
            yield return each < 900 ? new(.9f, 6, "time", "Up in no time. I have no time. Perfect.", "Quick stairs. Quick review.", "In and out. As it should be.")
                : new(-.8f, 6, "time", "I had a meeting. HAD.", "Every floor wants something. I want the next floor.", "Too slow. I wrote this on the stairs.");
        }
        if (kind == TemperKind.Collector)
        {
            yield return v.Chests >= 2 ? new(.9f, 6, "chests", "{6} chests. I still hear them open.", "Took everything that was not nailed down.", "{6} chests. I said goodbye to each of them.")
                : v.Chests == 1 ? new(.2f, 4, "chests", "One chest. I opened it very slowly.") : new(-.8f, 6, "chests", "No chest. Not one. I checked the walls.", "I looked into every corner. Corners. That was all.");
        }
        if (kind == TemperKind.Scholar)
        {
            int think = seen.Count(f => f.Goal is Goal.Lamps or Goal.Switch or Goal.Key || f.Machine is Trick.Star or Trick.Blocks);
            yield return think >= 2 ? new(1f, 6, "riddles", "It made me think. I have notes.", "Finally a house with questions. I had answers with me.", "The answer was the stairs. It always is. Lovely.")
                : new(-.5f, 5, "riddles", "Nothing to think about. So I thought about leaving.", "I brought a book. I needed it.");
        }
        if (kind == TemperKind.Unlucky && v.Falls == 0 && v.Hurt < 8)
        {
            yield return new(1.2f, 9, "luck", "Nothing happened to me. NOTHING. I am still waiting.");
        }
        if (kind == TemperKind.Reader)
        {
            yield return said > 360 && !good ? new(-.5f, 5, "paper", "The paper said better things. The paper was not here.", "I had read about it. I should have read on.")
                : said < 300 && good ? new(.7f, 5, "paper", "The paper was wrong. It happens. I like it here.", "Worse reviews than it deserves. I counted the floors.") : new(.1f, 2, "paper", "Exactly as in the paper. Even the smell.");
        }
        if (kind == TemperKind.Critic)
        {
            int looks = seen.Select(f => (f.Shape, f.Look)).Distinct().Count(), machines = seen.Where(f => f.Machine != Trick.None).Select(f => f.Machine).Distinct().Count();
            yield return looks + machines >= 5 ? new(.7f, 6, "ideas", "Somebody had ideas here. I counted them. Enough.", "No two floors alike. I asked for the builder. He was hiding.")
                : new(-.6f, 6, "ideas", "I saw one idea. Then I saw it again upstairs.", "Floor {3} is floor 1 with more air.");
        }

        // ---- the house
        if (v.Kept > 0)
        {
            yield return new(-.4f, 6, "machine", "The machine kept my rupees. We both know why.");
        }
        else if (v.Drinks > 0)
        {
            yield return new(.3f, 3, "drink", "Good drink. Red. It tasted red.", "The machine gave me a drink. I did not expect that.");
        }
        if (v.Nights > 0)
        {
            yield return new(.5f, 4, "bed", "Slept four seconds. Best night in years.", "The bed is honest. The pillow is a brick.");
        }
        if (v.Songs > 0)
        {
            yield return new(.3f, 3, "song", "I chose the song. Everybody had to listen.", "The music followed me up the stairs. I let it.");
        }
        if (v.Sits > 0)
        {
            yield return new(.2f, 2, "bench", "There is a bench. I sat. That was good.");
        }
        if (v.Talks > 0)
        {
            yield return new(.3f, 4, "gerald", "A skeleton gave me advice. Good advice.", "The man at the desk is very thin. Feed him.");
        }
        if (v.Helped > 0)
        {
            yield return new(.5f, 6, "hand", "A hand came down and helped me. I have questions.", "Somebody up there likes me. I saw the sleeve.");
        }
        if (v.Teased > 0)
        {
            if (v.Kind is TemperKind.Hero or TemperKind.Pupil)
            {
                yield return v.Kind == TemperKind.Hero ? new(.4f, 6, "tease", "The ceiling fights, too. Respect.", "A glove came for me. We parted as equals.") : new(.5f, 6, "tease", "A big glove threw things at us. Best day ever.");
            }
            else
            {
                yield return new(-.4f - .15f * Math.Min(v.Teased - 1, 4), 7, "tease", "Something pushed me. It giggled.", "The house moved. I saw it. It knows that I saw it.", "A glove. Out of the ceiling. I want to speak to it.");
            }
        }
        if (v.Waited > 900 && v.How != Leaves.Enough)
        {
            yield return new(-.4f, 4, "lost", "Was lost for a while. Nobody looked for me.", "I walked in a circle. It was a nice circle.");
        }
    }

    private static string[] Ends(TemperKind kind, int stars) => kind switch
    {
        TemperKind.Pupil => ["Good.", "I am seven.", "The end."],
        TemperKind.Tourist => ["Will show pictures.", "My feet say one star less.", "The postcards are missing."],
        TemperKind.Hero => ["I left my name on a wall. Sorry.", "Ask for me if it gets worse."],
        TemperKind.Hurried => ["Bye.", "No time for more words."],
        TemperKind.Collector => ["I counted the pots. You should, too.", "The plant is not for sale. I asked."],
        TemperKind.Scholar => ["See my letter. Forty pages.", "Two spelling mistakes on one sign."],
        TemperKind.Unlucky => ["It was my fault. It usually is.", "I lost a shoe. Floor 2. Brown."],
        TemperKind.Critic => stars >= 4 ? ["I do not say this often. So I did not say it."] : ["I have seen worse. Yesterday.", "The door opens. That is something."],
        _ => stars >= 4 ? ["I will tell my neighbour. He reads, too."] : ["I am writing to the paper."],
    };
}
