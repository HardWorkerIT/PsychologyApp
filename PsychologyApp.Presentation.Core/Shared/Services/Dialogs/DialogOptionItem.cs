namespace PsychologyApp.Presentation.Shared.Services.Dialogs;

public readonly record struct DialogSelection<T>(T? Value, bool CancelledWithButton) where T : class;

public sealed record DialogOptionItem(
    string Value,
    string Title,
    string? Description = null,
    string? Detail = null,
    bool IsSectionHeader = false,
    string? IconName = null,
    IReadOnlyList<DialogOptionItem>? ExpandableOptions = null,
    int PreviewOptionCount = 0)
{
    public static DialogOptionItem SectionHeader(string title) => new(string.Empty, title, IsSectionHeader: true);

    public static DialogOptionItem ExpandableSection(
        string title,
        IReadOnlyList<DialogOptionItem> options,
        int previewOptionCount) =>
        new(string.Empty, title, IsSectionHeader: true, ExpandableOptions: options, PreviewOptionCount: previewOptionCount);

    public bool IsExpandableSection => ExpandableOptions is not null;
    public bool IsSelectable => !IsSectionHeader && !IsExpandableSection;
}
