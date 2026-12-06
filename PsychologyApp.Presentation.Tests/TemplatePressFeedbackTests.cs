using System.Runtime.CompilerServices;
using Xunit;

namespace PsychologyApp.Presentation.Tests;

public sealed class TemplatePressFeedbackTests
{
    [Fact]
    public void Attach_does_not_root_the_press_target()
    {
        WeakReference target = AttachThenDropView();

        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();

        // A recycled list item must be collectable: a static HashSet of targets used to keep it alive for the whole process.
        Assert.False(target.IsAlive);
    }

    // Separate, non-inlined frame so the view and its border are unreachable once it returns.
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference AttachThenDropView()
    {
        ContentView view = new() { Handler = new object() };
        Border border = new();
        view.Children.Add(border);
        WeakReference weak = new(border);

        TemplatePressFeedback.Attach(view);
        return weak;
    }
}
