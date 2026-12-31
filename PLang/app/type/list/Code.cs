using System.Reflection;
using app.Attributes;

namespace app.type.list;

/// <summary>
/// Code partial of <see cref="@this"/> — the facts the code's classes give, read once per code: what every list made
/// from the same code reads alike. A list born from another takes its facts whole; the entries, kinds and readers it
/// makes from them are its own.
/// </summary>
public sealed partial class @this
{
    // The facts of the code this list's types are made from.
    internal readonly Code code;

    /// <summary>The facts of a code: each assembly's classes read once, and each class's declared statics.</summary>
    internal sealed class Code
    {
        private readonly System.Collections.Concurrent.ConcurrentDictionary<Assembly, Lazy<Library>> _library = new();
        private readonly System.Collections.Concurrent.ConcurrentDictionary<System.Type, Class> _class;

        /// <summary>A code no class is read of yet.</summary>
        internal Code() => _class = new();

        /// <summary>One about to read <paramref name="count"/> classes, more or less: it has room for them from the start,
        /// where one that grows into them copies every entry at each doubling.</summary>
        internal Code(int count) => _class = new(-1, count);

        /// <summary>The facts <paramref name="assembly"/>'s classes give, read on the first ask.</summary>
        internal Library this[Assembly assembly]
            => _library.GetOrAdd(assembly, each => new Lazy<Library>(() => new Library(each))).Value;

        /// <summary>What <paramref name="clr"/> declares of itself, read on the first ask.</summary>
        internal Class this[System.Type clr] => _class.GetOrAdd(clr, each => new Class(each));
    }

    /// <summary>What a class declares of itself: its aliases, the C# shapes it owns, whether plang keeps it for
    /// itself, and what it offers.</summary>
    internal sealed class Class
    {
        internal IReadOnlyList<string> Alias { get; }
        internal IReadOnlyList<global::app.type.convert.OwnedClr> Owned { get; }
        internal bool Internal { get; }
        internal IReadOnlyList<global::app.type.item.@this>? Offer { get; }

        internal Class(System.Type clr)
        {
            Alias = Static<IReadOnlyList<string>>("Alias") ?? [];
            Owned = Static<IReadOnlyList<global::app.type.convert.OwnedClr>>("OwnedClrTypes") ?? [];
            // declared by the class itself: a base that is internal (reference) leaves its subclasses (file, url) named
            Internal = clr.GetProperty("Internal", BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly)
                ?.GetValue(null) is true;
            Offer = Static<IReadOnlyList<global::app.type.item.@this>>("Offer");
            _clr = clr;

            T? Static<T>(string member) where T : class
                => clr.GetProperty(member, BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy)
                    ?.GetValue(null) as T;
        }

        private readonly System.Type _clr;
        private System.Type? _setting;
        private bool _settingRead;

        /// <summary>The class of this class's settings, as it names it (<c>goal.list : ISetting&lt;goal.list.setting&gt;</c>,
        /// <c>module : ISetting&lt;setting.module&gt;</c>): the most derived one, when a subclass names its own beside its
        /// base's (the json kind's beside a kind's); null when it names none. Worked out the first time it is asked, once
        /// per code.</summary>
        internal System.Type? Setting
        {
            get
            {
                if (System.Threading.Volatile.Read(ref _settingRead)) return _setting;
                var named = _clr.GetInterfaces()
                    .Where(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(global::app.type.item.setting.ISetting<>))
                    .Select(i => i.GetGenericArguments()[0]).ToList();
                _setting = named.FirstOrDefault(setting => named.All(other => other.IsAssignableFrom(setting)));
                System.Threading.Volatile.Write(ref _settingRead, true);
                return _setting;
            }
        }

        private string? _path;

        /// <summary>For a class of options, the path it is read by: its namespace — a module's through the registry
        /// (<c>app.module.llm.setting</c>, <c>%!app.module["llm"].setting%</c>), a type's where types are
        /// (<c>app.type.item.size.setting</c> is <c>app.type.size.setting</c>), a class declared inside what it configures
        /// through its owner (<c>app.module.llm.decider.setting</c>). Worked out once per code.</summary>
        internal string Path
        {
            get
            {
                if (_path != null) return _path;
                // where the class is declared, then that as it is read
                var path = _clr is { DeclaringType: { } owner } ? $"{_clr.Namespace}.{owner.Name}.{_clr.Name}" : _clr.Namespace!;
                const string at = "app.type.item.";
                return _path = path.StartsWith(at) ? "app.type." + path[at.Length..] : path;
            }
        }

        /// <summary>For a class of options, the paths it is read by: its <see cref="Path"/>, it without <c>app.</c>
        /// (<c>app.channel.setting</c>, <c>channel.setting</c>), and a module's by its module's name alone
        /// (<c>app.module.llm.setting</c>, <c>llm.setting</c>: <c>%!llm%</c> reads the module llm) — the last the
        /// shortest.</summary>
        internal IReadOnlyList<string> Paths => _paths ??= Read();
        private IReadOnlyList<string>? _paths;

        // the class's path, then each shorter way it is read
        private IReadOnlyList<string> Read()
        {
            const string app = "app.";
            const string module = "app.module.";
            var paths = new List<string> { Path };
            if (Path.StartsWith(app, StringComparison.OrdinalIgnoreCase)) paths.Add(Path[app.Length..]);
            if (Path.StartsWith(module, StringComparison.OrdinalIgnoreCase)) paths.Add(Path[module.Length..]);
            return paths;
        }

        /// <summary>The word a class of options goes by where a step names it — its shortest path
        /// (<c>signing.setting</c>, <c>goal.list.setting</c>); null for a class that is no class of options.</summary>
        internal string? Word => typeof(global::app.type.item.setting.@this).IsAssignableFrom(_clr)
            && _clr != typeof(global::app.type.item.setting.@this) ? Paths[^1] : null;

        /// <summary>For a class of options, its options: the public settable properties it and its bases above the setting
        /// declare (the setting's own members are not options), read once per code; none for any other class. An option
        /// named as what a setting answers before its options (its <c>Path</c>, its <c>Type</c>) could never be read: such
        /// a class is refused here, the first time its options are read.</summary>
        internal IReadOnlyList<PropertyInfo> Options => _options ??= Declared();
        private PropertyInfo[]? _options;

        // The options the class declares, each checked against what a setting answers first
        private PropertyInfo[] Declared()
        {
            if (!typeof(global::app.type.item.setting.@this).IsAssignableFrom(_clr)) return [];
            var options = new List<PropertyInfo>();
            for (var declaring = _clr; declaring != null && declaring != typeof(global::app.type.item.setting.@this); declaring = declaring.BaseType)
                options.AddRange(declaring.GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
                    .Where(option => option.SetMethod?.IsPublic == true));
            if (options.FirstOrDefault(option => option.Name.Equals(nameof(global::app.type.item.setting.@this.Path), StringComparison.OrdinalIgnoreCase)
                    || option.Name.Equals(nameof(global::app.type.item.setting.@this.Type), StringComparison.OrdinalIgnoreCase)) is { } shadowed)
                throw new InvalidOperationException(
                    $"{_clr.FullName}.{shadowed.Name}: a setting answers its own {shadowed.Name} before its options, so an option of that name could never be read — name it otherwise");
            return [.. options];
        }

        private (PropertyInfo Member, global::app.module.DefaultAttribute? Declared, Lazy<ConstructorInfo?> Empty)[]? _defaults;

        /// <summary>For a class of options, each public settable plang-valued member with its declared default, and —
        /// when it declares none and can't be null — the constructor its empty value is born by: what a value left out
        /// is given. Read once per code.</summary>
        internal IReadOnlyList<(PropertyInfo Member, global::app.module.DefaultAttribute? Declared, Lazy<ConstructorInfo?> Empty)> Defaults
            => _defaults ??= Members();

        // The members a value of this class left out may be given, as the class declares them. The constructor is looked
        // for by whoever finds the member null: most hold a value from birth, and whether one may be null costs more to
        // read than all else here.
        private (PropertyInfo, global::app.module.DefaultAttribute?, Lazy<ConstructorInfo?>)[] Members()
        {
            const BindingFlags any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            return _clr.GetProperties(BindingFlags.Public | BindingFlags.Instance)
                .Where(member => member.SetMethod?.IsPublic == true && typeof(global::app.type.item.@this).IsAssignableFrom(member.PropertyType))
                .Select(member => (member,
                    member.IsDefined(typeof(global::app.module.DefaultAttribute), inherit: false)
                        ? member.GetCustomAttribute<global::app.module.DefaultAttribute>() : null,
                    new Lazy<ConstructorInfo?>(() => new NullabilityInfoContext().Create(member).WriteState != NullabilityState.Nullable
                        ? member.PropertyType.GetConstructor(any, [typeof(global::app.type.@this)]) : null)))
                .ToArray();
        }
    }

    /// <summary>The facts an assembly's classes give: each read once from its classes, in the order they come.</summary>
    internal sealed class Library
    {
        /// <summary>Every class the assembly holds.</summary>
        internal System.Type[] Classes { get; }

        /// <summary>Each class that is a type of its own, with the name it goes by.</summary>
        internal IReadOnlyList<(string Name, System.Type Clr)> Item { get; }

        /// <summary>Each kind class born from the entry it is a kind of, with that type's name.</summary>
        internal IReadOnlyList<KindClass> Kind { get; }

        /// <summary>Each class the second pass marks: the formats it declares, whether it is the list, whether it is a
        /// closed set.</summary>
        internal IReadOnlyList<Mark> Marks { get; }

        /// <summary>Each class that is a kind of a family, with its family, its kind and the reader it ships.</summary>
        internal IReadOnlyList<Subclass> Subclasses { get; }

        /// <summary>The token readers it ships under a serializer folder: the type they read, the kind each names.</summary>
        internal IReadOnlyList<Token> Tokens { get; }

        internal Library(Assembly assembly)
        {
            Classes = assembly.GetTypes();
            // each class's family read once: what names it (a family's kind is no type of its own) and what makes it a
            // subclass kind
            var item = new List<(string, System.Type)>();
            var subclasses = new List<Subclass>();
            var readers = Shipped;
            foreach (var t in Classes)
            {
                var member = global::app.type.item.@this.FamilyOf(t);
                var family = member is { } of ? global::app.type.item.@this.NameOf(of.Family) : null;
                if (NameOf(t, family) is { } name) item.Add((name, t));
                // a class under a family that has kinds ([Kinds]) is one of its kinds by its own name — but a class named
                // as its family (a typed list, a class of settings: the family holds those its own way)
                if (member is { } kind && family != null && kind.Kind != family && t is { IsAbstract: false, ContainsGenericParameters: false })
                    subclasses.Add(new Subclass(t, family, kind.Kind,
                        // the kind object is a kind<family> typed to the family; the value class stays a family subclass
                        typeof(global::app.type.kind.subclass.@this<>).MakeGenericType(kind.Family),
                        readers.GetValueOrDefault($"{t.Namespace}.serializer")));
            }
            Item = item;
            Subclasses = subclasses;
            Kind = Classes
                .Where(t => typeof(global::app.type.kind.@this).IsAssignableFrom(t) && t is { IsAbstract: false, ContainsGenericParameters: false }
                    && t.GetConstructor([typeof(global::app.type.@this)]) != null)
                .Select(t => Owner(t) is { } owner ? new KindClass(t, owner) : null).OfType<KindClass>().ToList();
            // a Mark is asked of every class (a value: nothing made for one with none), kept for one that has one
            Marks = Classes.Select(t => new Mark(t)).Where(mark => mark.Codec != null || mark.List || mark.Choice).ToList();
            Tokens = Readers(assembly);

            // the type a kind class is a kind of: the T of the kind<T> it derives from, by its name; none for a class
            // that is no kind<T>
            static string? Owner(System.Type clr)
            {
                for (var parent = clr.BaseType; parent != null; parent = parent.BaseType)
                    if (parent.IsGenericType && parent.GetGenericTypeDefinition() == typeof(global::app.type.kind.@this<>))
                        return global::app.type.item.@this.NameOf(parent.GetGenericArguments()[0]);
                return null;
            }
        }

        // The token readers the assembly ships, by their serializer namespace — a subclass kind's own reader is the one in
        // its serializer namespace.
        private Dictionary<string, System.Type> Shipped
            => Classes.Where(r => r.Namespace is { } ns && ns.EndsWith(".serializer", StringComparison.Ordinal)
                    && typeof(global::app.type.reader.ITypeReader).IsAssignableFrom(r)
                    && r is { IsAbstract: false } && r.GetConstructor(System.Type.EmptyTypes) != null)
                .GroupBy(r => r.Namespace!).ToDictionary(group => group.Key, group => group.First());

        // The readers the assembly ships under a serializer folder (<the type's namespace>.serializer), each under the
        // name its type goes by (its word, else its namespace): a module's serializer folder reads the one type the
        // module declares by its word ([PlangType("ask")] in app.module.output); a folder with no such type registers
        // under its last segment.
        private List<Token> Readers(Assembly assembly)
        {
            var classes = Classes;
            var typed = new List<Token>();
            // the word each namespace declares its one item type by ([PlangType]); none when it declares none, or more
            var words = classes.Where(t => t.Namespace != null && typeof(global::app.type.item.@this).IsAssignableFrom(t))
                .GroupBy(t => t.Namespace!)
                .ToDictionary(group => group.Key, group => group
                    .Select(t => t.GetCustomAttribute<PlangTypeAttribute>(inherit: false)?.Name)
                    .Where(w => !string.IsNullOrEmpty(w)).Distinct().ToList() is [var one] ? one : null);
            foreach (var type in classes)
            {
                if (!type.IsClass || string.IsNullOrEmpty(type.Namespace)) continue;
                if (!type.Namespace!.EndsWith(".serializer", StringComparison.Ordinal)) continue;
                var ns = type.Namespace;
                var head = ns[..ns.LastIndexOf(".serializer", StringComparison.Ordinal)];
                var lastDot = head.LastIndexOf('.');
                var typeName = global::app.type.item.@this.NameOf(assembly, head) ?? words.GetValueOrDefault(head)
                    ?? head[(lastDot + 1)..].TrimStart('@');

                // The typed (ITypeReader) pull reader — an instance class whose own Kind names the (type, kind) variant.
                if (!type.IsAbstract && !type.IsGenericTypeDefinition
                    && typeof(global::app.type.reader.ITypeReader).IsAssignableFrom(type)
                    && type.GetConstructor(System.Type.EmptyTypes) is { } ctor)
                    typed.Add(new Token(typeName, ctor));
            }
            return typed;
        }
    }

    /// <summary>A kind class the startup scan holds, born from the entry of the type it is a kind of (its owner, by
    /// name).</summary>
    internal sealed record KindClass(System.Type Clr, string Owner);

    /// <summary>A token reader a serializer folder ships — the name of the type it reads, and the reader, made once per
    /// code: it holds nothing of an app's, so every list holds the same one. Its kind is the one it names.</summary>
    internal sealed class Token
    {
        internal string Name { get; }
        internal global::app.type.reader.ITypeReader Reader { get; }

        internal Token(string name, ConstructorInfo made)
        {
            Name = name;
            Reader = (global::app.type.reader.ITypeReader)made.Invoke(null);
        }

        public void Deconstruct(out string name, out global::app.type.reader.ITypeReader reader) => (name, reader) = (Name, Reader);
    }


    /// <summary>A class the second pass marks: each format it declares (written by its own encode, read by its own
    /// decode when it has one), whether it is the list (whose element kinds are made as a list names its element),
    /// whether it is marked a choice ([Choice]). A value, asked of every class: one with no mark costs nothing kept.</summary>
    internal readonly struct Mark
    {
        internal System.Type Clr { get; }
        internal Codec? Codec { get; }
        internal bool List { get; }
        internal bool Choice { get; }

        internal Mark(System.Type t)
        {
            Clr = t;
            if (t.IsDefined(typeof(FormatAttribute), inherit: false)) Codec = new Codec(t);
            List = t == typeof(global::app.type.item.list.@this);
            Choice = t.IsDefined(typeof(ChoiceAttribute), inherit: false);
        }
    }

    /// <summary>The formats a class declares — each a kind&lt;declaring-type&gt; of one concrete class over it — and
    /// its encode and decode, each bound once into a delegate (no reflection per write or read).</summary>
    internal sealed class Codec
    {
        internal FormatAttribute[] Attribute { get; }
        internal System.Type Kind { get; }
        internal global::app.type.kind.@this.Encoder? Encode { get; }
        internal global::app.type.kind.@this.Decoder? Decode { get; }

        internal Codec(System.Type clr)
        {
            Attribute = clr.GetCustomAttributes<FormatAttribute>(inherit: false).ToArray();
            Kind = typeof(global::app.type.kind.format.@this<>).MakeGenericType(clr);
            Encode = clr.GetInterfaces().Any(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(global::app.type.item.IEncode<>))
                ? (global::app.type.kind.@this.Encoder)typeof(Codec).GetMethod(nameof(Bound), BindingFlags.NonPublic | BindingFlags.Static)!
                    .MakeGenericMethod(clr).Invoke(null, null)!
                : null;
            Decode = clr.GetInterfaces().Any(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(global::app.type.item.IDecode<>))
                ? (global::app.type.kind.@this.Decoder)typeof(Codec).GetMethod(nameof(Reading), BindingFlags.NonPublic | BindingFlags.Static)!
                    .MakeGenericMethod(clr).Invoke(null, null)!
                : null;
        }

        private static global::app.type.kind.@this.Encoder Bound<T>() where T : global::app.type.item.@this, global::app.type.item.IEncode<T>
            => T.Encode;

        private static global::app.type.kind.@this.Decoder Reading<T>() where T : global::app.type.item.@this, global::app.type.item.IDecode<T>
            => T.Decode;
    }

    /// <summary>A class that is a kind of a family: the family's name, its kind's name, the kind class over the family,
    /// and the reader it ships, when it ships one.</summary>
    internal sealed record Subclass(System.Type Clr, string Family, string Kind, System.Type Type, System.Type? Reader);
}
