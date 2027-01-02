using System.Collections;
using System.IO.Compression;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;
using Triforge.Api;

namespace HyruleBelow;

/// The tower as it is in one frame: what its parts, the floor he is on and the foes' own data say. The game's states hold the
/// game's memory and the saved climb; with this in them, too, a bug report plays the same climb again (Files.StateCame).
/// It reads the fields themselves: big pictures, listeners and rides are left out, and whatever is of a kind it does not know.
internal static class Snapshot
{
    /// Where it is kept in the file's data, only in states.
    public const string Key = "snapshot";

    private const int Version = 1;
    private const BindingFlags Own = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

    private enum Tag : byte { Null, Skip, Plain, Text, Again, Floor, Foe, Array, Many, Thing, Picture, Pixels, Actor }

    private const int Small = 128 * 128;   // pictures up to so many dots go along (a foe that falls, a piece of floor); bigger ones are made again

    private static readonly HashSet<Type> s_never =
    [
        typeof(Tower), typeof(Climb), typeof(FloorRecord), typeof(Builder), typeof(Plans), typeof(Scene), typeof(TowerView), typeof(TowerView.Level),
        typeof(Trip), typeof(Files), typeof(HeroPage), typeof(RoomDefinition), typeof(uint[]), typeof(StoreyDraw.Drawn), typeof(Pic), typeof(Show), typeof(BlowSigns),
        typeof(Crooked), typeof(GeraldCalls),   // (what is outside of the game's picture is in no replay)
    ];

    private static readonly string[] s_ofTower = ["_left", "_save", "_hurtAt", "_arriving", "_waits", "_beaten", "_held", "_pressed"];
    private static readonly string[] s_shownOfTower = ["Frame", "Height"];

    // the mod's own data on foes
    private static readonly object[] s_keys = [.. typeof(Snapshot).Assembly.GetTypes().Where(t => !t.ContainsGenericParameters)
        .SelectMany(t => t.GetFields(BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.DeclaredOnly))
        .Where(f => f.FieldType.IsGenericType && f.FieldType.GetGenericTypeDefinition() == typeof(PropertyKey<>)).OrderBy(f => f.DeclaringType.FullName + f.Name).Select(f => f.GetValue(null))];

    // which fields there are: a snapshot fits another version of the mod only when that has the same ones
    private static readonly Lazy<ulong> s_shape = new(() =>
    {
        ulong hash = 14695981039346656037;
        foreach (var type in typeof(Snapshot).Assembly.GetTypes().Where(t => !t.FullName.Contains('<') && !t.FullName.Contains(".Lab.")).OrderBy(t => t.FullName, StringComparer.Ordinal))
        {
            foreach (char c in type.FullName + string.Join(",", type.GetFields(Own).Where(f => !f.IsLiteral).Select(f => f.Name + ":" + f.FieldType)))
            {
                hash = (hash ^ c) * 1099511628211;
            }
        }
        return hash;
    });

    /// Null: he is on no floor now, nothing to be written down.
    public static string Take(Tower tower)
    {
        if (tower.Here is not { } floor || tower.Riding || tower.Shown != floor || tower.Bound != null || tower.Stage)
        {
            return null;
        }
        using var bytes = new MemoryStream();
        using (var to = new BinaryWriter(bytes, Encoding.UTF8, true))
        {
            to.Write(Version);
            to.Write(s_shape.Value);
            to.Write(floor.Number);
            var writer = new Writer(to);
            foreach (var (owner, field) in Roots(tower, floor))
            {
                writer.Put(field.GetValue(owner));
            }
            for (int slot = 0; slot < 16; slot++)
            {
                var foe = Foe(slot);
                foreach (object key in s_keys)
                {
                    writer.Put(foe == null ? null : Data(foe, key));
                }
            }
        }
        // (in one go: byte by byte the packing takes ten times as long)
        using var packed = new MemoryStream();
        using (var press = new BrotliStream(packed, CompressionLevel.Fastest, true))
        {
            press.Write(bytes.GetBuffer(), 0, (int)bytes.Length);
        }
        return Convert.ToBase64String(packed.GetBuffer(), 0, (int)packed.Length);
    }

#if LAB
    /// Every field for itself, to see which one is another.
    public static Dictionary<string, string> Fields(Tower tower)
    {
        var all = new Dictionary<string, string>();
        foreach (var (owner, field) in Roots(tower, tower.Here))
        {
            using var bytes = new MemoryStream();
            using (var to = new BinaryWriter(bytes, Encoding.UTF8, true))
            {
                new Writer(to).Put(field.GetValue(owner));
            }
            all[(owner?.GetType().Name ?? "Blows") + "." + field.Name] = Convert.ToHexString(bytes.ToArray());
        }
        return all;
    }
#endif

    /// The floor it was taken on; null: it is of another version, or none.
    public static int? FloorOf(string text)
    {
        try
        {
            using var from = Open(text);
            return from == null ? null : from.ReadInt32();
        }
        catch (Exception)
        {
            return null;
        }
    }

    private static BinaryReader Open(string text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return null;
        }
        var from = new BinaryReader(new BrotliStream(new MemoryStream(Convert.FromBase64String(text)), CompressionMode.Decompress));
        return from.ReadInt32() == Version && from.ReadUInt64() == s_shape.Value ? from : null;
    }

    /// All of it as it was. The climb runs, and he stands on that floor.
    public static void Restore(Tower tower, string text)
    {
        using var from = Open(text);
        var floor = tower[from.ReadInt32()];
        var reader = new Reader(from, tower);
        foreach (var (owner, field) in Roots(tower, floor))
        {
            object was = field.GetValue(owner);
            object now = reader.Get(field.FieldType, was);
            if (now != Reader.Skipped && !ReferenceEquals(now, was))
            {
                field.SetValue(owner, now);
            }
        }
        for (int slot = 0; slot < 16; slot++)
        {
            var foe = Foe(slot);
            foreach (object key in s_keys)
            {
                object value = reader.Get(key.GetType().GetGenericArguments()[0], null);
                if (foe != null && value != null && value != Reader.Skipped)
                {
                    typeof(PropertyBag).GetMethod(nameof(PropertyBag.Set)).MakeGenericMethod(key.GetType().GetGenericArguments()).Invoke(foe.Properties, [key, value]);
                }
            }
        }
    }

    private static object Data(Sprite foe, object key) => typeof(PropertyBag).GetMethod(nameof(PropertyBag.Get)).MakeGenericMethod(key.GetType().GetGenericArguments()).Invoke(foe.Properties, [key]);

    private static Sprite Foe(int slot) => Game.Actors.Sprites.FirstOrDefault(s => s.Slot == slot && s.Exists);

    // every field it begins with, always in the same order
    private static IEnumerable<(object Owner, FieldInfo Field)> Roots(Tower tower, Floor floor)
    {
        foreach (string name in s_ofTower)
        {
            yield return (tower, typeof(Tower).GetField(name, Own));
        }
        foreach (string name in s_shownOfTower)
        {
            yield return (tower, typeof(Tower).GetField($"<{name}>k__BackingField", Own));
        }
        foreach (var part in Parts.All.Where(p => !s_never.Contains(p.GetType()) && p.GetType().Namespace == typeof(Snapshot).Namespace))
        {
            foreach (var field in Fields(part.GetType()))
            {
                yield return (part, field);
            }
        }
        foreach (var field in typeof(Blows).GetFields(BindingFlags.Static | BindingFlags.NonPublic).Where(f => !f.IsInitOnly && !f.IsLiteral && !typeof(Delegate).IsAssignableFrom(f.FieldType)))
        {
            yield return (null, field);
        }
        yield return (null, typeof(Blows).GetField("s_button", BindingFlags.Static | BindingFlags.NonPublic));
        yield return (floor, typeof(Floor).GetField("_changed", Own));
        yield return (floor, typeof(Floor).GetField("<Plan>k__BackingField", Own));
        yield return (floor, typeof(Floor).GetField("<Storey>k__BackingField", Own));
        if (floor.Platform != null)
        {
            foreach (var field in Fields(typeof(Platform)))
            {
                yield return (floor.Platform, field);
            }
        }
    }

    private static IEnumerable<FieldInfo> Fields(Type type)
    {
        for (; type != null && type != typeof(object) && type != typeof(ValueType); type = type.BaseType)
        {
            foreach (var field in type.GetFields(Own).Where(f => !f.IsLiteral))
            {
                yield return field;
            }
        }
    }

    private static bool IsPlain(Type type) => type.IsPrimitive || type.IsEnum;

    private static bool IsMine(Type type) => type.Assembly == typeof(Snapshot).Assembly || type.IsGenericType && type.FullName.StartsWith("System.ValueTuple`");

    private static bool IsMany(Type type) => type.IsGenericType && type.GetGenericTypeDefinition() is var kind
        && (kind == typeof(List<>) || kind == typeof(HashSet<>) || kind == typeof(Queue<>) || kind == typeof(Dictionary<,>));

    private static bool Never(Type type) => s_never.Contains(type) || typeof(Delegate).IsAssignableFrom(type) || typeof(Trip).IsAssignableFrom(type);

    // a row or a list of things of a kind it does not know (pictures kept for later) stays as it is, or it would come back empty
    private static bool Held(Type type)
    {
        var inner = type.IsArray ? [type.GetElementType()] : IsMany(type) || type.FullName?.StartsWith("System.ValueTuple`") == true ? type.GetGenericArguments() : Type.EmptyTypes;
        return inner.All(t => Nullable.GetUnderlyingType(t) is { } bare ? Held(bare)
            : IsPlain(t) || t == typeof(string) || t == typeof(Floor) || t == typeof(Sprite) || type.IsArray && t == typeof(ModImage) || !Never(t) && (t.IsArray || IsMany(t) || IsMine(t)) && Held(t));
    }

    private sealed class Writer(BinaryWriter to)
    {
        private readonly Dictionary<object, int> _known = new(ReferenceEqualityComparer.Instance);

        public void Put(object value)
        {
            var type = value?.GetType();
            if (value == null)
            {
                to.Write((byte)Tag.Null);
            }
            else if (IsPlain(type))
            {
                to.Write((byte)Tag.Plain);
                Plain(value, type);
            }
            else if (value is string text)
            {
                to.Write((byte)Tag.Text);
                to.Write(text);
            }
            else if (value is Floor floor)
            {
                to.Write((byte)Tag.Floor);
                to.Write(floor.Number);
            }
            else if (value is Sprite foe)
            {
                to.Write((byte)(foe.Exists && Foe(foe.Slot) == foe ? Tag.Foe : Tag.Null));
                if (foe.Exists && Foe(foe.Slot) == foe)
                {
                    to.Write(foe.Slot);
                }
            }
            else if ((value is ModImage || value is uint[] || value is ActorPicture) && _known.TryGetValue(value, out int seen))
            {
                to.Write((byte)Tag.Again);
                to.Write(seen);
            }
            else if (value is ModImage image && image.Width * image.Height <= Small)
            {
                _known[value] = _known.Count;
                to.Write((byte)Tag.Picture);
                to.Write(image.Width);
                to.Write(image.Height);
                to.Write(image.FrameWidth);
                to.Write(image.FrameHeight);
                to.Write(MemoryMarshal.AsBytes(image.GetPixels().AsSpan()));
            }
            else if (value is uint[] { Length: <= Small } pixels)
            {
                _known[value] = _known.Count;
                to.Write((byte)Tag.Pixels);
                to.Write(pixels.Length);
                to.Write(MemoryMarshal.AsBytes(pixels.AsSpan()));
            }
            else if (value is ActorPicture actor)
            {
                _known[value] = _known.Count;
                to.Write((byte)Tag.Actor);
                to.Write(actor.OffsetX);
                to.Write(actor.OffsetY);
                Put(actor.Image);
            }
            else if (Never(type) || !type.IsArray && !IsMany(type) && !IsMine(type) || !Held(type) || value is Part)
            {
                to.Write((byte)Tag.Skip);
            }
            else if (!type.IsValueType && _known.TryGetValue(value, out int number))
            {
                to.Write((byte)Tag.Again);
                to.Write(number);
            }
            else
            {
                if (!type.IsValueType)
                {
                    _known[value] = _known.Count;
                }
                if (value is Array array)
                {
                    to.Write((byte)Tag.Array);
                    to.Write((byte)array.Rank);
                    for (int k = 0; k < array.Rank; k++)
                    {
                        to.Write(array.GetLength(k));
                    }
                    Items(array, type.GetElementType(), array.Length);
                }
                else if (IsMany(type))
                {
                    to.Write((byte)Tag.Many);
                    int count = (int)type.GetProperty("Count").GetValue(value);
                    to.Write(count);
                    if (value is IDictionary pairs)
                    {
                        foreach (DictionaryEntry pair in pairs)
                        {
                            Put(pair.Key);
                            Put(pair.Value);
                        }
                    }
                    else
                    {
                        Items((IEnumerable)value, type.GetGenericArguments()[0], count);
                    }
                }
                else
                {
                    to.Write((byte)Tag.Thing);
                    to.Write(type.IsGenericType ? "" : type.FullName);
                    foreach (var field in Fields(type))
                    {
                        Put(field.GetValue(value));
                    }
                }
            }
        }

        // (numbers in a row without a word before each)
        private void Items(IEnumerable all, Type type, int count)
        {
            foreach (object item in all)
            {
                if (IsPlain(type))
                {
                    Plain(item, type);
                }
                else
                {
                    Put(item);
                }
            }
        }

        private void Plain(object value, Type type)
        {
            switch (Type.GetTypeCode(type))
            {
                case TypeCode.Boolean: to.Write((bool)value); break;
                case TypeCode.Byte: to.Write((byte)value); break;
                case TypeCode.Single: to.Write((float)value); break;
                case TypeCode.Double: to.Write((double)value); break;
                case TypeCode.Char: to.Write((ushort)(char)value); break;
                case TypeCode.UInt64: to.Write((ulong)value); break;
                default: to.Write(Convert.ToInt64(value)); break;
            }
        }
    }

    private sealed class Reader(BinaryReader from, Tower tower)
    {
        public static readonly object Skipped = new();

        private readonly List<object> _known = new();

        // was: what stands there now; a thing of the same kind is filled again, so that everybody who knows it still does
        public object Get(Type type, object was)
        {
            var bare = Nullable.GetUnderlyingType(type) ?? type;
            switch ((Tag)from.ReadByte())
            {
                case Tag.Null: return null;
                case Tag.Skip: return Skipped;
                case Tag.Plain: return Plain(bare);
                case Tag.Text: return from.ReadString();
                case Tag.Again: return _known[from.ReadInt32()];
                case Tag.Floor: return tower[from.ReadInt32()];
                case Tag.Foe: return Foe(from.ReadInt32());
                case Tag.Array: return Row(bare, was as Array);
                case Tag.Many: return Many(bare, was);
                case Tag.Picture: return Picture();
                case Tag.Pixels:
                    var pixels = Dots(from.ReadInt32());
                    _known.Add(pixels);
                    return pixels;
                case Tag.Actor: return Actor();
                default: return Thing(bare, was);
            }
        }

        private uint[] Dots(int count)
        {
            var dots = new uint[count];
            from.BaseStream.ReadExactly(MemoryMarshal.AsBytes(dots.AsSpan()));
            return dots;
        }

        private ModImage Picture()
        {
            int w = from.ReadInt32(), h = from.ReadInt32(), frameW = from.ReadInt32(), frameH = from.ReadInt32();
            var image = new ModImage(w, h, Dots(w * h), frameW, frameH);
            _known.Add(image);
            return image;
        }

        private ActorPicture Actor()
        {
            int at = _known.Count;
            _known.Add(null);
            int x = from.ReadInt32(), y = from.ReadInt32();
            var actor = new ActorPicture(Get(typeof(ModImage), null) as ModImage, x, y);
            _known[at] = actor;
            return actor;
        }

        private object Row(Type type, Array was)
        {
            int[] sizes = [.. Enumerable.Range(0, from.ReadByte()).Select(_ => from.ReadInt32())];
            var item = type.GetElementType();
            var array = was != null && was.Rank == sizes.Length && Enumerable.Range(0, sizes.Length).All(k => was.GetLength(k) == sizes[k]) ? was : Array.CreateInstance(item, sizes);
            _known.Add(array);
            var at = new int[sizes.Length];
            for (int n = 0; n < array.Length; n++)
            {
                for (int k = sizes.Length - 1, left = n; k >= 0; k--)
                {
                    at[k] = left % sizes[k];
                    left /= sizes[k];
                }
                object value = IsPlain(item) ? Plain(item) : Get(item, array.GetValue(at));
                if (value != Skipped)
                {
                    array.SetValue(value, at);
                }
            }
            return array;
        }

        private object Many(Type type, object was)
        {
            object all = was?.GetType() == type ? was : Activator.CreateInstance(type);
            _known.Add(all);
            object[] before = all is IList list ? [.. list.Cast<object>()] : [];   // (somebody may know the things in it)
            int count = from.ReadInt32();
            type.GetMethod("Clear").Invoke(all, null);
            var kinds = type.GetGenericArguments();
            var add = type.GetMethod(type.GetGenericTypeDefinition() == typeof(Queue<>) ? "Enqueue" : "Add", kinds);
            for (int k = 0; k < count; k++)
            {
                var values = new object[kinds.Length];
                for (int i = 0; i < kinds.Length; i++)
                {
                    values[i] = kinds.Length == 1 && IsPlain(kinds[i]) ? Plain(kinds[i]) : Get(kinds[i], k < before.Length ? before[k] : null);
                    values[i] = values[i] == Skipped ? null : values[i];
                }
                if (values.Length == 1 || values[0] != null)
                {
                    add.Invoke(all, values);
                }
            }
            return all;
        }

        private object Thing(Type type, object was)
        {
            string name = from.ReadString();
            type = name == "" ? type : typeof(Snapshot).Assembly.GetType(name);
            object thing = !type.IsValueType && was?.GetType() == type ? was : RuntimeHelpers.GetUninitializedObject(type);
            if (!type.IsValueType)
            {
                _known.Add(thing);
            }
            foreach (var field in Fields(type))
            {
                object before = field.GetValue(thing), value = Get(field.FieldType, before);
                if (value != Skipped && !ReferenceEquals(value, before))
                {
                    field.SetValue(thing, value);
                }
            }
            return thing;
        }

        private object Plain(Type type)
        {
            object value = Type.GetTypeCode(type) switch
            {
                TypeCode.Boolean => from.ReadBoolean(),
                TypeCode.Byte => from.ReadByte(),
                TypeCode.Single => from.ReadSingle(),
                TypeCode.Double => from.ReadDouble(),
                TypeCode.Char => (char)from.ReadUInt16(),
                TypeCode.UInt64 => from.ReadUInt64(),
                var kind => Convert.ChangeType(from.ReadInt64(), kind),
            };
            return type.IsEnum ? Enum.ToObject(type, value) : value;
        }
    }
}
