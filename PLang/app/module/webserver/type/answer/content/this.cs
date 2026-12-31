namespace app.module.webserver.type.answer.content;

/// <summary>What an answer's content is, as its header says it: the mime of its <paramref name="Kind"/>, and utf-8 where
/// it is text.</summary>
internal readonly record struct @this(global::app.type.kind.@this? Kind)
{
    private string Mime => Kind?.Mime is [var mime, ..] ? mime : "application/octet-stream";

    /// <summary>Whether it is characters: a text kind's, and any xml's (an svg is a picture written in them).</summary>
    internal bool IsText => Kind?.IsText == true || Mime.EndsWith("+xml", System.StringComparison.OrdinalIgnoreCase);

    public override string ToString() => IsText ? $"{Mime}; charset=utf-8" : Mime;
}
