using System.Windows.Input;
using PsychologyApp.Presentation.Entities.Technique;

namespace PsychologyApp.Presentation.Features.RunTechniqueSession;

/// <summary>
/// The built-in practices split into the sections of the catalog (body, thoughts, heart, action), each under its own heading, in a fixed order.
/// A folded section keeps its heading and its count but holds no cards. A section with no practices is not shown; a practice that belongs to no
/// group is kept, under no heading, after the sections, so none can vanish.
/// </summary>
public static class TechniqueSections
{
    private static readonly TechniqueFlavor[] Order = [TechniqueFlavor.Body, TechniqueFlavor.Mind, TechniqueFlavor.Heart, TechniqueFlavor.Action];

    /// <summary>
    /// Shuffles practices within each flavor, then interleaves the flavors in a randomized round-robin order.
    /// This keeps the All catalog visibly varied even when one flavor has many more practices than another.
    /// </summary>
    internal static TechniqueItem[] MixForAll(IReadOnlyList<TechniqueItem> items, Random random)
    {
        ArgumentNullException.ThrowIfNull(random);

        Dictionary<TechniqueFlavor, List<TechniqueItem>> byFlavor = [];
        foreach (TechniqueItem item in items)
        {
            TechniqueFlavor flavor = TechniqueFlavors.Parse(item.Flavor);
            if (!byFlavor.TryGetValue(flavor, out List<TechniqueItem>? practices))
            {
                practices = [];
                byFlavor.Add(flavor, practices);
            }

            practices.Add(item);
        }

        TechniqueFlavor[] flavorOrder = [.. byFlavor.Keys];
        Shuffle(flavorOrder, random);
        foreach (List<TechniqueItem> practices in byFlavor.Values)
        {
            Shuffle(practices, random);
        }

        List<TechniqueItem> mixed = new(items.Count);
        int round = 0;
        bool addedInRound;
        do
        {
            addedInRound = false;
            foreach (TechniqueFlavor flavor in flavorOrder)
            {
                List<TechniqueItem> practices = byFlavor[flavor];
                if (round >= practices.Count)
                {
                    continue;
                }

                mixed.Add(practices[round]);
                addedInRound = true;
            }

            round++;
        }
        while (addedInRound);

        return [.. mixed];
    }

    public static IReadOnlyList<TechniqueGroup> Build(
        IReadOnlyList<TechniqueItem> items,
        Func<TechniqueFlavor, string> titleOf,
        IReadOnlySet<string>? collapsed = null,
        Func<string, ICommand>? toggleFor = null)
    {
        List<TechniqueGroup> sections = [];
        foreach (TechniqueFlavor flavor in Order)
        {
            TechniqueItem[] inSection = [.. items.Where(item => TechniqueFlavors.Parse(item.Flavor) == flavor)];
            if (inSection.Length == 0)
            {
                continue;
            }

            string key = flavor.ToString();
            bool folded = collapsed?.Contains(key) == true;
            sections.Add(new TechniqueGroup(titleOf(flavor), folded ? [] : inSection)
            {
                Key = key,
                IsCollapsed = folded,
                TotalCount = inSection.Length,
                ToggleCommand = toggleFor?.Invoke(key)
            });
        }

        TechniqueItem[] ungrouped = [.. items.Where(item => TechniqueFlavors.Parse(item.Flavor) == TechniqueFlavor.None)];
        if (ungrouped.Length > 0)
        {
            sections.Add(new TechniqueGroup(string.Empty, ungrouped));
        }

        return sections;
    }

    private static void Shuffle<T>(IList<T> items, Random random)
    {
        for (int index = items.Count - 1; index > 0; index--)
        {
            int other = random.Next(index + 1);
            (items[index], items[other]) = (items[other], items[index]);
        }
    }
}
