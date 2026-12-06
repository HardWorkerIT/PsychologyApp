namespace PsychologyApp.Presentation.Common;

public sealed class EntryDraft
{
    public Dictionary<string, string> Fields { get; set; } = new(StringComparer.Ordinal);

    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public int? StepIndex { get; set; }
}
