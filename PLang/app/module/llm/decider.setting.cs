namespace app.module.llm;

public partial class decider
{
    /// <summary>
    /// The decider's own settings — <c>%!app.module.llm.decider.setting%</c>: where its questions go, the key they go
    /// with and the model that answers them. <c>save %!app.module.llm.decider.setting%</c> keeps them on the actor's row.
    /// </summary>
    // A nested settings class (declared inside the decider it configures): it says its own name —
    // the owner rule's — so discovery's existing gate admits it and it never collides with llm's own setting.
    [global::app.Attributes.PlangType("app.module.llm.decider.setting")]
    public sealed class setting : global::app.type.item.setting.@this, global::app.module.llm.setting.IKey
    {
        /// <summary>Born holding its type — the app's list hands it its own class — and the environment's key, if any.</summary>
        public setting(global::app.type.@this type) : base(type)
            => Key = new(System.Environment.GetEnvironmentVariable("TYPESAFE_API_KEY") ?? "",
                new global::app.type.@this(typeof(global::app.type.item.sensitive.@this)));

        /// <summary>A settings class is a type but never LLM vocabulary — kept out of the catalog.</summary>
        public static bool Internal => true;

        /// <summary>The key the decider is asked with — <c>%!app.module.llm.decider.setting.key%</c>; when none is saved, the
        /// <c>TYPESAFE_API_KEY</c> environment variable's. A secret: written out it is <c>****</c>, and its setting
        /// written whole leaves it out.</summary>
        [Out, Store, Sensitive] public global::app.type.item.sensitive.@this Key { get; set; }

        /// <summary>What a build asks for when no key is held.</summary>
        global::app.type.item.text.@this global::app.module.llm.setting.IKey.Question
            => "Building needs a TypeSafe key for the decider. Paste it:";

        /// <summary>No key, and no one gave one.</summary>
        global::app.error.@this global::app.module.llm.setting.IKey.Missing => new(
            "Building needs a TypeSafe key for the decider, and no one gave one: set %!app.module.llm.decider.setting.key% or the TYPESAFE_API_KEY environment variable.",
            "MissingDeciderKey", 401);

        /// <summary>Where the decider is asked — when none is saved, the <c>TYPESAFE_ENDPOINT</c> environment
        /// variable's, else the typesafe service's.</summary>
        [Out, Store] public global::app.type.item.text.@this Endpoint { get; set; }
            = System.Environment.GetEnvironmentVariable("TYPESAFE_ENDPOINT") is { Length: > 0 } endpoint
                ? endpoint : "https://api.typesafe.ai/v1/systemone";

        /// <summary>The model the decider asks with — <c>%!app.module.llm.decider.setting.model%</c>; llm's own is
        /// another service's.</summary>
        [Out, Store] public global::app.type.item.text.@this Model { get; set; } = "jev-latest";
    }
}
