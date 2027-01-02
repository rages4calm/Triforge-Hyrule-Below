using Triforge.Api;

namespace HyruleBelow;

/// Where something may stand (or lie) that is in nobody's way: bare, firm floor with room around it, away from the stairs,
/// the chests, the riddle and the foes. Asked for at the end of a floor's plan (Part.Plan), so it changes nothing of it.
internal static class Quiet
{
    /// left, right, up, down: so many bare tiles around its two by two. near: as near as may be to one of these (tiles), but
    /// not closer than five; empty: anywhere. solid: so many tiles
    /// beside each other are shut there (two high; 0: he may walk over it): then no way gets narrow. Null: no such place.
    public static (int X, int Y)? Place(Floor floor, string purpose, int left, int right, int up, int down, IReadOnlyList<(int X, int Y)> near, int solid = 0)
    {
        var s = floor.Storey;
        var reach = LootPlaces.Reach(s);
        var calm = s.Winds.Count == 0 ? null : s.Winds.Select(s.Lee).ToList();
        var others = floor.Plan.Loot.Select(l => (X: l.X / 8, Y: l.Y / 8)).Concat(floor.Plan.Foes.Select(f => (X: f.X / 8, Y: f.Y / 8)))
            .Concat(s.Chests).Concat(s.Finds.Select(f => (f.X, f.Y))).Concat(s.Stars).Concat(s.Ferries.SelectMany(f => new[] { f.From, f.To })).ToList();
        if (s.Again != null)
        {
            others.AddRange(s.Again.Places);
        }
        if (Tower.Now.Part<Goals>().SetupOf(floor) is { } set)
        {
            others.AddRange(set.Lamps.Concat(set.Plates).Append(set.Key).Append(set.Target).Append(set.Block ?? (0, 0)));
        }
        var places = new List<(int X, int Y, int Far)>();
        for (int y = Storeys.Top + 11; y < 58; y++)
        {
            for (int x = 6; x < 58; x++)
            {
                if (Math.Abs(x - s.Down.X) + Math.Abs(y - s.Down.Y) < 14 || s.HasUp && Math.Abs(x - s.Up.X) + Math.Abs(y - s.Up.Y) < 14
                    || !Bare(x, y) || others.Exists(p => Math.Abs(p.X - x) + Math.Abs(p.Y - y) < 7))
                {
                    continue;
                }
                int far = near.Count == 0 ? 0 : near.Min(p => Math.Abs(p.X - x) + Math.Abs(p.Y - y));
                if (near.Count == 0 || far >= 5)
                {
                    places.Add((x, y, far));
                }
            }
        }
        if (places.Count == 0)
        {
            return null;
        }
        var best = places.OrderBy(p => p.Far).ThenBy(p => p.Y).ThenBy(p => p.X).ToList();
        var r = floor.Random(purpose);
        int first = near.Count == 0 ? best.Count : Math.Min(12, best.Count);
        for (int k = 0; k < 40 && best.Count > 0; k++)
        {
            int n = r.Below(Math.Clamp(first - k, 1, best.Count));
            var one = best[n];
            best.RemoveAt(n);
            if (solid == 0 || IsHarmless(s, one.X, one.Y, solid))
            {
                return (one.X, one.Y);
            }
        }
        return null;

        bool Bare(int x, int y)
        {
            for (int j = y - up; j < y + 2 + down; j++)
            {
                for (int i = x - left; i < x + 2 + right; i++)
                {
                    int t = j * 64 + i;
                    if (s.At(i, j) != Storey.Floor || s.Body.Contains(t) || s.Rim.Contains(t) || s.Solid.Contains(t) || s.Kind[t] != 0 || s.Seam.ContainsKey(t)
                        || calm != null && !calm.TrueForAll(c => c[t]))
                    {
                        return false;
                    }
                }
            }
            return reach[(y + 2) * 64 + x];
        }
    }

    // no way is narrower with it than without, and nobody is shut in
    private static bool IsHarmless(Storey s, int x, int y, int wide)
    {
        s.Whole(out _);
        int rooms = s.Rooms(), pockets = s.Pockets();
        var mine = Enumerable.Range(0, wide * 2).Select(k => (y + k / wide) * 64 + x + k % wide).Where(s.Solid.Add).ToList();
        bool good = s.Whole(out _) && s.Rooms() <= rooms && s.Pockets() <= pockets;
        s.Solid.ExceptWith(mine);
        s.Whole(out _);
        return good;
    }

    /// Somebody who means him harm is within so many pixels of Link.
    public static bool IsFight(int far)
    {
        foreach (var foe in Game.Actors.Sprites)
        {
            if (foe.Exists && foe.IsAlive && foe.Kind is ActorKind.Enemy or ActorKind.Boss && Math.Abs(foe.X - Game.Link.X) < far && Math.Abs(foe.Y - Game.Link.Y) < far)
            {
                return true;
            }
        }
        return false;
    }

    /// Something else has the player's eyes and buttons now.
    public static bool IsBusy()
    {
        var tower = Tower.Now;
        return tower.Part<Gifts>().IsOffering || tower.Part<HeroPage>().IsOpen || tower.Part<Knock>().IsOpen || tower.Part<FirstEnding>().IsShown || tower.Part<Garden>().IsBusy || tower.Part<BossRush>().IsShowing || tower.Part<GuestTower>().IsShowing || tower.Part<BossTips>().IsOpen;
    }
}
