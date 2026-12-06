using System.Runtime.CompilerServices;

namespace PsychologyApp.Presentation.Shared.Common;

public static class TemplatePressFeedback
{
    private static readonly ConditionalWeakTable<ContentView, PressFeedbackOptions> ContentViewOptions = new();

    public static void Attach(ContentView contentView, PressFeedbackOptions? options = null)
    {
        if (options is not null)
        {
            ContentViewOptions.AddOrUpdate(contentView, options);
        }

        contentView.HandlerChanged += OnHandlerChanged;
        contentView.Loaded += OnLoaded;

        if (contentView.Handler is not null)
        {
            TryAttach(contentView);
        }
    }

    private static void OnHandlerChanged(object? sender, EventArgs e)
    {
        if (sender is ContentView view)
        {
            TryAttach(view);
        }
    }

    private static void OnLoaded(object? sender, EventArgs e)
    {
        if (sender is ContentView view)
        {
            TryAttach(view);
        }
    }

    // VisualElementPressFeedback.Attach is idempotent, so re-attaching an already attached target is a no-op. The duplicate
    // HashSet that used to guard this rooted every border for the life of the process (a recycled list item was never collected).
    private static void TryAttach(ContentView contentView)
    {
        VisualElement? target = FindPressTarget(contentView);
        if (target is null)
        {
            return;
        }

        ContentViewOptions.TryGetValue(contentView, out PressFeedbackOptions? options);
        VisualElementPressFeedback.Attach(target, options);
    }

    private static VisualElement? FindPressTarget(VisualElement root)
    {
        if (root is Border border)
        {
            return border;
        }

        return VisualTreeSearch.FindFirst<Border>(root) ?? root;
    }
}
