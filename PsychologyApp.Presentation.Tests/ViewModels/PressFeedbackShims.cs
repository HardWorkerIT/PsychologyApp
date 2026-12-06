// Minimal visual-tree stand-ins so TemplatePressFeedback can be compiled into the net11.0 test project and checked
// for the static-reference leak without a device. The real PressFeedbackOptions/VisualElementPressFeedback/
// VisualTreeSearch drag in the whole animation and gesture stack, so they are replaced by no-op equivalents here.
namespace Microsoft.Maui.Controls
{
    public class VisualElement
    {
        public object? Handler { get; set; }

#pragma warning disable CS0067 // The events exist only for TemplatePressFeedback to subscribe to; the test never raises them.
        public event EventHandler? HandlerChanged;

        public event EventHandler? Loaded;
#pragma warning restore CS0067

        public IList<VisualElement> Children { get; } = new List<VisualElement>();
    }

    public class Border : VisualElement;

    public class ContentView : VisualElement;
}

namespace PsychologyApp.Presentation.Shared.Common
{
    public sealed class PressFeedbackOptions
    {
        public bool HapticOnRelease { get; init; }
    }

    internal static class VisualElementPressFeedback
    {
        public static void Attach(VisualElement? view, PressFeedbackOptions? options = null)
        {
        }
    }

    internal static class VisualTreeSearch
    {
        public static T? FindFirst<T>(VisualElement root, Func<T, bool>? predicate = null)
            where T : class
        {
            foreach (VisualElement child in root.Children)
            {
                if (child is T match && (predicate is null || predicate(match)))
                {
                    return match;
                }
            }

            return null;
        }
    }
}
