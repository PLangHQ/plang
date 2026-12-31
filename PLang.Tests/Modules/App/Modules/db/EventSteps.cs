using PLang.Tests.Shared;
using static PLang.Tests.App.Modules.db.Program;
using StepDef = PLang.Tests.Shared.Make.StepDef;

namespace PLang.Tests.App.Modules.db;

/// <summary>The steps of events on tables, and what their goals say they were handed.</summary>
internal static class EventSteps
{
    /// <summary>The path of a moment of a table or of a column in it: the one place it is written.</summary>
    internal static string Moment(string table, string moment, string? column = null, string? source = null)
        => $"%!db{(source == null ? "" : $".source[\"{source}\"]")}.table[\"{table}\"]"
            + $"{(column == null ? "" : $".column[\"{column}\"]")}.on.{moment}%";

    /// <summary>Calls <paramref name="goal"/>, with what the event hands over in <c>%rows%</c>, when
    /// <paramref name="table"/>, or <paramref name="column"/> in it, has the <paramref name="moment"/>.</summary>
    internal static Func<Program, StepDef> Bind(string when, string moment, string table, string goal, string? column = null, string? source = null)
        => program => Make.Step($"{when} {moment} of {table} {column} {source}, call {goal}", Make.Action(program.Writer, "on", "event",
            ("Event", Moment(table, moment, column, source)), ("When", when), ("Action", Make.Call(program.Writer, goal, ("rows", "%!data%")))));

    internal static Func<Program, StepDef> After(string moment, string table, string goal, string? column = null, string? source = null)
        => Bind("after", moment, table, goal, column, source);

    internal static Func<Program, StepDef> Before(string moment, string table, string goal, string? column = null, string? source = null)
        => Bind("before", moment, table, goal, column, source);

    // where the goals of the events write what they were handed
    internal const string Seen = "create table seen(id integer primary key, line text)";

    /// <summary>A line in <c>seen</c>, on the data source of the step the event is for.</summary>
    internal static Func<Program, StepDef> Say(string line)
        => Insert("insert into seen(id, line) values (@id, @line)", ("line", line));

    /// <summary>The lines of <c>seen</c>, in the order written, with <c>;</c> between.</summary>
    internal static string Said(this Program program, string source = "data")
        => program.Ask(source, "select line from seen order by id").Replace(",", ";");

    /// <summary>A program with <c>seen</c> and the tables <paramref name="table"/> makes, and the goal <c>Changed</c>,
    /// which says <paramref name="says"/> of what it was handed.</summary>
    internal static async Task<Program> Watching(string says, params Func<Program, StepDef>[] table)
    {
        var program = new Program();
        await program.Goal("/Setup.goal", [Create(Seen), .. table]);
        await program.Goal("/Start.goal");
        await program.Goal("/Changed.goal", Say(says));
        await (await program.Start()).IsSuccess();
        return program;
    }

    /// <summary>Runs <paramref name="step"/>, each a step of one goal; they have to work.</summary>
    internal static async Task Does(this Program program, params Func<Program, StepDef>[] step)
        => await (await program.Run(step)).IsSuccess();
}
