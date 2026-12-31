using SQLitePCL;
using Action = app.goal.step.action.@this;
using Table = app.module.db.schema.table.@this;
using text = app.type.item.text.@this;

namespace app.module.db.code.sqlite;

public sealed partial class @this
{
    /// <summary>
    /// A database as a build knows it: made by the steps of its setup goal on an empty one in memory, and asked what a statement
    /// would do to it. It holds no row of a program, and nothing that is asked of it stays in it. With no setup goal it is
    /// somebody else's, whose tables nobody here knows: what the SQL names is there then, and which tables it touches isn't said.
    /// </summary>
    internal sealed class build : ISchema, IDisposable
    {
        // How long, in milliseconds, what a step of Setup says may take: on an empty database it takes none.
        private const int Patience = 5000;

        private readonly @this _database;
        // the name of the goal that sets it up; null when none does
        private readonly string? _setup;
        // the steps' actions it has done, and why the last of them took too long, when it did
        private readonly List<Action> _action = [];
        private Error? _slow;
        // its tables, and the columns each insert asked about names, until it is changed
        private List<Table>? _table;
        private readonly Dictionary<string, List<string>?> _named = [];

        /// <summary>An empty one, for the app of <paramref name="context"/>, that the goal <paramref name="setup"/> sets up.</summary>
        internal build(actor.context.@this context, id.@this id, string? setup)
        {
            _database = new(new medium.build(), context, id);
            _setup = setup;
        }

        /// <summary>Whether all it has done is the first of <paramref name="action"/>, so that it can go on from there.</summary>
        internal bool Begins(IReadOnlyList<Action> action)
            => _action.Count <= action.Count && !_action.Where((each, i) => !ReferenceEquals(each, action[i])).Any();

        /// <summary>Does those of <paramref name="action"/> it hasn't done. One that can't be done changes nothing: why is said
        /// where that step itself is asked about. After one that takes too long no more are done, and that is said of
        /// everything asked, since what it makes is missing.</summary>
        internal async Task Make(IReadOnlyList<Action> action, actor.context.@this context)
        {
            if (_action.Count == action.Count || _slow != null) return;
            _table = null;
            _named.Clear();
            foreach (var each in action.Skip(_action.Count).ToList())
            {
                _action.Add(each);
                if ((await each.Bind(context)).Handler is not ISetup setup || setup.Sql.HasVariable || await setup.Sql.Value() is not { } text
                    || _database.Changes(setup) is not { } change) continue;
                using var connection = await _database.connection.Take(context);
                if ((await Do(change, text, connection, true, context)).Error is not { Key: "SqlTooSlow" } slow) continue;
                _slow = new Error($"Step {each.Step?.Index} (\"{each.Step?.Text}\") of {_setup}: {slow.Message}", slow.Key, slow.Status);
                return;
            }
        }

        // Does `change` as `text` says it, within the time a step may take: kept, or undone.
        private async Task<data.@this> Do(change change, text text, connection.@this connection, bool isKept, actor.context.@this context)
        {
            using var limit = CancellationTokenSource.CreateLinkedTokenSource(context.CancellationToken);
            limit.CancelAfter(Patience);
            using var child = context.Child(context.Actor!, limit.Token);
            // a value for each name in it: nothing, since a build has none of the program's
            var value = (connection.Look(text, change.Allow, [], out _)?.Name ?? [])
                .Aggregate(new dict(context.App.type.list["dict"]), (all, name) => all.Set(name, (object?)null));
            data.@this done;
            try
            {
                done = await _database.Change(change, text, value, connection, [],
                    work => isKept ? connection.Write(work, child) : connection.Undone(work, child), child);
            }
            catch (global::app.error.AppException stopped) { done = context.Error(stopped.Error); }
            return done.Success || !limit.IsCancellationRequested || context.CancellationToken.IsCancellationRequested ? done
                : context.Error(new Error($"The SQL takes more than {Patience / 1000} seconds on an empty database, so it is not for a setup goal.", "SqlTooSlow", 408));
        }

        public async Task<IReadOnlyList<Table>> Table(actor.context.@this context)
        {
            if (_table != null) return _table;
            using var connection = await _database.connection.Take(context);
            return _table = await new schema.@this(connection, context).Table();
        }

        public async Task<touch.@this> Touch(ISql action)
        {
            var context = action.Context;
            var change = _database.Changes(action);
            var write = _database.Writes(action);
            if ((change?.Allow ?? write?.Allow ?? _database.Reads(action)) is not { } allow) return new() { IsKnown = false };
            if (_slow != null) return new() { Error = _slow };

            var text = (await action.Sql.Value())!;
            var sql = new sqlite.sql.@this(text.RawText!);
            var table = await Table(context);
            using var connection = await _database.connection.Take(context);

            var act = new List<allow.act.@this>();
            var (statement, fault) = _setup == null
                ? await new schema.@this(connection, context).Look(text, allow, _database._create.Allow, _database._alter.Allow)
                : (connection.Look(text, allow, act, out var stopped), stopped);
            var error = change != null ? (await Do(change, text, connection, false, context)).Error
                : fault?.Error ?? (statement != null ? write?.Refused(statement) : null);
            if (error != null) return new() { Error = Unfit(error, fault?.Message, sql, table) };
            if (sql.Join is { } join)
                return new() { Error = new Error($"A join with {join} doesn't say which columns it goes by, and SQLite doesn't tell which it reads. "
                    + "Write them after on: join orders on orders.user = users.id.", "JoinRefused", 400) };
            // what is there already is left as it is, as when Setup runs
            if (statement == null) return new() { Table = _setup == null ? null : [] };

            if (sql.In is { } list)
                return new() { Error = new Error($"in ({list}) finds only a row that is the same as {list}, whatever is in it. A list is one value, "
                    + $"and is read as: in (select value from json_each({list})). One value is compared with =.", "SqlListUnread", 400) };
            var value = Key(action.Value, context);
            var field = Key((action as IRow)?.Field, context);
            if (Unnamed(action, statement, write?.IsNew == true, value, field) is { } unnamed) return new() { Error = unnamed };

            // a change of the tables touches the rows of none
            if (change != null) return new() { Text = [.. sql.Text] };
            if (_setup == null) return new() { Table = null, Text = [.. sql.Text] };

            var insert = act.Find(each => each is { Code: raw.SQLITE_INSERT, Trigger: null }).First is { } name ? Find(name) : null;
            if ((insert == null ? [] : await Insert(text, sql, allow, insert, connection, context)) is not { } column)
                return new() { Table = null, Text = [.. sql.Text] };
            if (write is { IsSeeking: true } && insert != null && value != null && field != null
                && !value.Concat(field).Contains("id", StringComparer.OrdinalIgnoreCase)
                && !await new schema.@this(connection, context).IsUnique(insert.Name, column))
                return new() { Error = new Error($"Nothing the SQL names is unique in {insert.Name}, so an upsert can't find the row that is there: "
                    + $"each run would add a new row. Name a column that is unique, make one unique in Setup, or give the row's id. {insert.Sentence}.", "NothingUnique", 400) };

            return new() { Table = [.. table.Where(each => act.Any(one => Is(one, each))).Select(each => Touched(each, each == insert ? column : null, act))],
                Text = [.. sql.Text] };

            Table? Find(string name) => table.FirstOrDefault(each => string.Equals(each.Name, name, StringComparison.OrdinalIgnoreCase));
        }

        // `error` with what the writer of the SQL needs to write it right: what SQLite said, which here holds nobody's values but
        // the SQL's own, and what the tables that stand in it have, or which tables there are when one isn't.
        private Error Unfit(Error error, string? message, sql.@this sql, IReadOnlyList<Table> table)
        {
            if (error.Key != "SqlInvalid" || message == null) return error;
            if (_setup == null) return new Error($"The database can't run this SQL: {message}.", error.Key, error.Status);
            var named = table.Where(each => sql.Has(each.Name)).ToList();
            var words = named.Count > 0 && !message.StartsWith("no such table", StringComparison.Ordinal)
                ? string.Join("; ", named.Select(each => each.Sentence))
                : table.Count == 0 ? "there is no table yet" : $"the tables are {string.Join(", ", table.Select(each => each.Name))}";
            return new Error($"The database can't run this SQL: {message}. By {_setup}, {words}.", error.Key, error.Status);
        }

        // The names the step gives a value in `property`; none when it is left out, and null when a variable gives them all.
        // They are read as they are written: a build has no value for a variable among them, so none is asked for.
        private List<string>? Key(data.@this<dict>? property, actor.context.@this context)
            => property is not { IsInitialized: true } ? [] : property.IsVariable ? null
                : [.. ((dict)(property.Peek() is global::app.type.item.source unread ? unread.Read(context) : property.Peek())).KeyNames];

        // What is wrong between the names `statement` has and the ones the step gives, in `value` and in `field`; null when
        // nothing is. Null for either is a variable, which may hold any name.
        private Error? Unnamed(ISql action, statement.@this statement, bool isNew, List<string>? value, List<string>? field)
        {
            foreach (var (property, names) in new[] { ("Value", value), ("Field", field) })
                if (names?.Find(name => !statement.Has(name)) is { } unread)
                    return new Error($"{property} has {unread}, and the SQL has no @{unread}: what the step says of it isn't in the SQL. "
                        + $"Write @{unread} where it belongs, or leave it out of {property} when the step doesn't say it.", property + "Unread", 400);
            // rows with no field said are a warning, so what the SQL would take from them isn't missing here
            var isUnsaid = action is IRow { Row.IsInitialized: true } && field is { Count: 0 };
            if (value == null || field == null || isUnsaid) return null;
            return statement.Name.FirstOrDefault(name => !value.Concat(field).Contains(name, StringComparer.OrdinalIgnoreCase)
                    && !(isNew && string.Equals(name, "id", StringComparison.OrdinalIgnoreCase))) is { } missing
                ? new Error($"The SQL has @{missing}, and no value is given for it.", "SqlValueMissing", 400) : null;
        }

        // The columns the insert `text` names of `table`; every one when it names none, and null when the database can't say.
        private async Task<List<string>?> Insert(text text, sql.@this sql, allow.@this allow, Table table, connection.@this connection, actor.context.@this context)
        {
            var key = $"{allow.Name} {text.RawText}";
            if (_named.TryGetValue(key, out var column)) return column;
            // one whose name stands nowhere in the SQL isn't named, so it needn't be tried
            column = await new schema.@this(connection, context).Named(text, allow, _database._alter.Allow, _database._drop.Allow, table.Name,
                [.. table.Column.Select(each => each.Name).Where(sql.Has)]);
            return _named[key] = column is { Count: 0 } ? [.. table.Column.Select(each => each.Name)] : column;
        }

        // What `act`, all a statement does, comes to for `table`; `insert` is what it names there for a row of its own. A
        // trigger's insert says no column, so it is every one.
        private touch.table.@this Touched(Table table, List<string>? insert, List<allow.act.@this> act)
        {
            var its = act.Where(one => Is(one, table)).ToLookup(one => one.Code, one => one.Second);
            var every = table.Column.Select(column => column.Name).ToList();
            return new(table)
            {
                // a read that names no column counts the rows
                Read = its.Contains(raw.SQLITE_READ) ? Column(raw.SQLITE_READ) : null,
                Insert = its.Contains(raw.SQLITE_INSERT) ? insert ?? every : null,
                Update = its.Contains(raw.SQLITE_UPDATE) ? Column(raw.SQLITE_UPDATE) : null,
                Delete = its.Contains(raw.SQLITE_DELETE) ? every : null,
            };

            List<string> Column(int code) => [.. its[code].Where(name => !string.IsNullOrEmpty(name)).Select(name => name!).Distinct(StringComparer.OrdinalIgnoreCase)];
        }

        private bool Is(allow.act.@this act, Table table)
            => act.Code is raw.SQLITE_READ or raw.SQLITE_INSERT or raw.SQLITE_UPDATE or raw.SQLITE_DELETE
               && string.Equals(act.First, table.Name, StringComparison.OrdinalIgnoreCase);

        public void Dispose() => _database.Dispose();
    }
}
