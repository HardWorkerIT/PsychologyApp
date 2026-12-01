using CommunityToolkit.Maui.Views;
using Microsoft.Maui.Devices;
using Microsoft.Maui.Controls.Shapes;
using PsychologyApp.Presentation.Shared.Common.Behaviors;
using PsychologyApp.Presentation.Shared.Common;
using PsychologyApp.Presentation.Shared.Common.Infrastructure;
using PsychologyApp.Presentation.Shared.Services.Dialogs;
using PsychologyApp.Presentation.Shared.Services.Security;

namespace PsychologyApp.Presentation.Shared.UI.Overlays;

public partial class AppOptionsSheetPopup : Popup
{
    private readonly HashSet<string> _selectedValues = new(StringComparer.Ordinal);
    // Preserve the saved order while the user edits the selection.
    private readonly List<string> _selectionOrder = [];
    private readonly Dictionary<string, CheckBox> _selectionCheckboxes = new(StringComparer.Ordinal);
    private readonly Dictionary<string, (Border Row, Border Radio, Border Dot)> _singleSelectionRows = new(StringComparer.Ordinal);
    private readonly HashSet<string> _expandedSections = new(StringComparer.Ordinal);
    private bool _isSingleSelectionConfirmation;
    private bool _isMultiSelect;
    private bool _isRestoringCheckbox;
    private bool _isClosing;
    private int _maximumSelectionCount;
    private string _selectionHint = string.Empty;
    private string _selectedItemHint = string.Empty;
    private string _selectionLimitMessage = string.Empty;
    private Func<int, string> _selectionSummaryFactory = _ => string.Empty;
    private string? _pendingValue;
    private Entry? _dialogInputEntry;
    private KeyboardResize? _keyboardResize;
    private bool _requiresPin;
    private bool _isDecisionSheet;
    private bool _usesCompactFinderRows;
    private bool? _dialogResult;

    public AppOptionsSheetPopup(
        string? title,
        string message,
        string acceptLabel,
        string? cancelLabel,
        AppDialogInput? input = null,
        bool isDestructive = false)
    {
        _isDecisionSheet = true;
        InitializeComponent();
        Configure(title ?? string.Empty, Array.Empty<DialogOptionItem>(), cancelLabel ?? string.Empty);

        TitleLabel.IsVisible = !string.IsNullOrWhiteSpace(title);
        AcceptLabel.Text = acceptLabel;
        AcceptHost.IsVisible = true;
        CancelHost.IsVisible = !string.IsNullOrWhiteSpace(cancelLabel);
        SemanticProperties.SetDescription(AcceptHost, acceptLabel);
        if (isDestructive)
        {
            AcceptLabel.Style = (Style)Microsoft.Maui.Controls.Application.Current!.Resources["AppDialogDestructiveActionLabelStyle"];
        }

        FooterActions.ColumnDefinitions.Clear();
        FooterActions.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
        if (CancelHost.IsVisible)
        {
            FooterActions.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
            Grid.SetColumn(AcceptHost, 0);
            Grid.SetColumn(CancelHost, 1);
            Grid.SetColumnSpan(AcceptHost, 1);
            Grid.SetColumnSpan(CancelHost, 1);
        }
        else
        {
            Grid.SetColumn(AcceptHost, 0);
            Grid.SetColumnSpan(AcceptHost, 1);
        }

        if (!string.IsNullOrWhiteSpace(message))
        {
            OptionsStack.Add(CreateMessageLabel(message));
        }

        if (input is not null)
        {
            _keyboardResize = new KeyboardResize();
            Unloaded += OnUnloaded;
            _requiresPin = input.IsPin;
            var entry = new Entry
            {
                IsPassword = input.IsPassword,
                Placeholder = input.Placeholder,
                Text = input.InitialText,
                MaxLength = _requiresPin ? AppPinPolicy.Length : input.MaxLength,
                ReturnType = ReturnType.Done,
                Style = (Style)Microsoft.Maui.Controls.Application.Current!.Resources["InputTextStyle"]
            };
            entry.Completed += OnInputCompleted;
            _dialogInputEntry = entry;
            if (_requiresPin)
            {
                SheetHost.SafeAreaEdges = Microsoft.Maui.SafeAreaEdges.All;
                entry.Keyboard = Keyboard.Numeric;
                entry.TextChanged += OnPinChanged;
                UpdatePinAcceptState();
            }
            OptionsStack.Add(new Border
            {
                Style = (Style)Microsoft.Maui.Controls.Application.Current!.Resources["InputBorderStyle"],
                Padding = new Thickness(10, 2),
                Margin = new Thickness(12, 8),
                Content = entry
            });
        }

        PreparePopupLayout();
    }

    public AppOptionsSheetPopup(string title, IReadOnlyList<string> options, string cancelLabel)
        : this(title, options.Select(option => new DialogOptionItem(option, option)).ToArray(), cancelLabel)
    {
    }

    public AppOptionsSheetPopup(string title, IReadOnlyList<DialogOptionItem> options, string cancelLabel)
    {
        InitializeComponent();
        Configure(title, options, cancelLabel);
        PreparePopupLayout();
    }

    public AppOptionsSheetPopup(string title, string message, IReadOnlyList<string> options, string acceptLabel, string cancelLabel)
    {
        ArgumentNullException.ThrowIfNull(options);
        _isSingleSelectionConfirmation = true;
        InitializeComponent();
        AcceptLabel.Text = acceptLabel;
        AcceptHost.IsVisible = true;
        AcceptHost.IsEnabled = false;
        AcceptHost.Opacity = 0.5;
        SemanticProperties.SetDescription(AcceptHost, acceptLabel);
        Configure(title, options.Select(option => new DialogOptionItem(option, option)).ToArray(), cancelLabel);
        OptionsStack.Children.Insert(0, CreateMessageLabel(message));
        PreparePopupLayout();
    }

    private static Label CreateMessageLabel(string message) => new()
    {
        Text = message,
        Style = (Style)Microsoft.Maui.Controls.Application.Current!.Resources["AppDialogMessageStyle"],
        Margin = new Thickness(12, 8),
        LineBreakMode = LineBreakMode.WordWrap
    };

    public AppOptionsSheetPopup(
        string title,
        IReadOnlyList<DialogOptionItem> options,
        IReadOnlyCollection<string> selectedValues,
        int maximumSelectionCount,
        Func<int, string> selectionSummaryFactory,
        string selectionHint,
        string selectedItemHint,
        string selectionLimitMessage,
        string acceptLabel,
        string cancelLabel)
    {
        ArgumentNullException.ThrowIfNull(selectedValues);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(selectionSummaryFactory);
        if (maximumSelectionCount < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(maximumSelectionCount));
        }

        _isMultiSelect = true;
        _maximumSelectionCount = maximumSelectionCount;
        _selectionSummaryFactory = selectionSummaryFactory;
        _selectionHint = selectionHint;
        _selectedItemHint = selectedItemHint;
        _selectionLimitMessage = selectionLimitMessage;
        HashSet<string> availableValues = GetSelectableOptions(options)
            .Select(option => option.Value)
            .ToHashSet(StringComparer.Ordinal);
        foreach (string value in selectedValues)
        {
            if (_selectionOrder.Count >= maximumSelectionCount)
            {
                break;
            }

            if (availableValues.Contains(value) && _selectedValues.Add(value))
            {
                _selectionOrder.Add(value);
            }
        }

        InitializeComponent();
        AcceptLabel.Text = acceptLabel;
        AcceptHost.IsVisible = true;
        Grid.SetColumn(CancelHost, 1);
        Configure(title, options, cancelLabel);
        PreparePopupLayout();
    }

    private void Configure(string title, IReadOnlyList<DialogOptionItem> options, string cancelLabel)
    {
        _usesCompactFinderRows = options.Any(option => option.IsExpandableSection);
        TitleLabel.Text = title;
        CancelLabel.Text = cancelLabel;
        SemanticProperties.SetDescription(CancelHost, cancelLabel);
        SelectionSummaryLabel.IsVisible = _isMultiSelect;
        UpdateSelectionSummary();
        if (_isSingleSelectionConfirmation)
        {
            CancelHost.IsVisible = !string.IsNullOrWhiteSpace(cancelLabel);
            AcceptHost.IsVisible = true;
        }
        else if (!_isMultiSelect)
        {
            Grid.SetColumn(CancelHost, 0);
            Grid.SetColumnSpan(CancelHost, 2);
        }
        else
        {
            SemanticProperties.SetDescription(AcceptHost, AcceptLabel.Text);
        }

        RenderOptions(options);
    }

    private void PreparePopupLayout()
    {
        ApplyHostSize();
        Loaded += OnLoaded;
    }

    private void RenderOptions(IReadOnlyList<DialogOptionItem> options)
    {
        for (int index = 0; index < options.Count; index++)
        {
            DialogOptionItem option = options[index];
            if (option.IsExpandableSection)
            {
                AddExpandableSection(option, options);
                continue;
            }

            if (option.IsSectionHeader)
            {
                OptionsStack.Add(new Label
                {
                    Text = option.Title,
                    Style = (Style)Microsoft.Maui.Controls.Application.Current!.Resources["CaptionStyle"],
                    FontFamily = (string)Microsoft.Maui.Controls.Application.Current!.Resources["SemiBoldFontFamily"],
                    Margin = new Thickness(12, index == 0 ? 8 : 14, 12, 4),
                    InputTransparent = true
                });
                continue;
            }

            if (index > 0 && !options[index - 1].IsSectionHeader &&
                (HasSupportingText(option) || !string.IsNullOrWhiteSpace(option.IconName)))
            {
                OptionsStack.Add(new BoxView
                {
                    Style = (Style)Microsoft.Maui.Controls.Application.Current!.Resources["AppDialogDividerStyle"],
                    Margin = new Thickness(12, 2)
                });
            }

            AddOptionRow(option);
            if (_usesCompactFinderRows && index + 1 < options.Count && options[index + 1].IsSelectable)
            {
                AddFinderDivider();
            }
        }
    }

    private static IEnumerable<DialogOptionItem> GetSelectableOptions(IEnumerable<DialogOptionItem> options)
    {
        foreach (DialogOptionItem option in options)
        {
            if (option.IsExpandableSection)
            {
                foreach (DialogOptionItem child in GetSelectableOptions(option.ExpandableOptions!))
                {
                    yield return child;
                }
            }
            else if (option.IsSelectable)
            {
                yield return option;
            }
        }
    }

    private void AddExpandableSection(DialogOptionItem section, IReadOnlyList<DialogOptionItem> options)
    {
        bool expanded = _expandedSections.Contains(section.Title);
        var header = new Border
        {
            BackgroundColor = Colors.Transparent,
            Stroke = Colors.Transparent,
            MinimumHeightRequest = 48,
            Padding = new Thickness(12, 4),
            Content = new Grid
            {
                ColumnDefinitions =
                [
                    new ColumnDefinition(GridLength.Star),
                    new ColumnDefinition(GridLength.Auto)
                ],
                ColumnSpacing = 8,
                VerticalOptions = LayoutOptions.Center
            }
        };
        var content = (Grid)header.Content;
        IReadOnlyList<DialogOptionItem> children = section.ExpandableOptions!;
        int previewCount = Math.Clamp(section.PreviewOptionCount, 0, children.Count);
        int hiddenCount = children.Count - previewCount;
        string headerTitle = expanded || hiddenCount == 0
            ? section.Title
            : $"{section.Title} · {AppStrings.PracticeFinderHiddenOptions(hiddenCount)}";
        content.Add(new Label
        {
            Text = headerTitle,
            Style = (Style)Microsoft.Maui.Controls.Application.Current!.Resources["CaptionStyle"],
            FontFamily = (string)Microsoft.Maui.Controls.Application.Current.Resources["SemiBoldFontFamily"],
            VerticalTextAlignment = TextAlignment.Center,
            InputTransparent = true
        }, 0, 0);
        var chevron = new PsychologyApp.Presentation.Shared.UI.Components.MaterialIconView
        {
            IconName = expanded ? "ExpandLess" : "ExpandMore",
            IconSize = 22,
            WidthRequest = 32,
            HeightRequest = 32,
            InputTransparent = true
        };
        ResourceDictionary resources = Microsoft.Maui.Controls.Application.Current!.Resources;
        chevron.SetAppThemeColor(
            PsychologyApp.Presentation.Shared.UI.Components.MaterialIconView.IconColorProperty,
            (Color)resources["TextSecondaryLight"],
            (Color)resources["TextSecondaryDark"]);
        content.Add(chevron, 1, 0);
        SemanticProperties.SetDescription(header, headerTitle);
        SemanticProperties.SetHint(header, AppStrings.NextStepToggleHint);
        header.Behaviors.Add(new PressFeedbackBehavior());
        var tap = new TapGestureRecognizer();
        tap.Tapped += (_, _) =>
        {
            if (expanded)
            {
                _expandedSections.Remove(section.Title);
            }
            else
            {
                _expandedSections.Clear();
                _expandedSections.Add(section.Title);
            }

            OptionsStack.Clear();
            RenderOptions(options);
        };
        header.GestureRecognizers.Add(tap);
        OptionsStack.Add(header);

        int visibleCount = expanded ? children.Count : previewCount;
        for (int index = 0; index < visibleCount; index++)
        {
            AddOptionRow(children[index]);
            if (index + 1 < visibleCount)
            {
                AddFinderDivider();
            }
        }
    }

    private void AddFinderDivider() => OptionsStack.Add(new BoxView
    {
        Style = (Style)Microsoft.Maui.Controls.Application.Current!.Resources["AppDialogDividerStyle"],
        Margin = new Thickness(12, 0)
    });

    public string? SelectedValue { get; private set; }
    public IReadOnlyList<string>? SelectedValues { get; private set; }
    public bool CancelledWithButton { get; private set; }
    public bool? DialogResult => _dialogResult;
    public string InputText => _dialogInputEntry?.Text ?? string.Empty;

    private void OnLoaded(object? sender, EventArgs e)
    {
        _keyboardResize?.Enable();
        UiAnimations.AnimateToastPopInAsync(SheetCardHost, slideOffset: 12).FireAndForget();
        if (_dialogInputEntry is { IsPassword: false } entry)
        {
            entry.Focus();
            entry.CursorPosition = entry.Text?.Length ?? 0;
        }
    }

    private void OnUnloaded(object? sender, EventArgs e) => _keyboardResize?.Restore();

    private void ApplyHostSize()
    {
        // Use the MAUI window (usable area), not raw display pixels — full display
        // height pushes the bottom Auto row under the system gesture/nav inset.
        if (GetUsableWindowSize() is (double width, double height))
        {
            SheetHost.WidthRequest = width;
            if (_keyboardResize is null)
            {
                SheetHost.HeightRequest = height;
            }
            OptionsScroll.MaximumHeightRequest = GetOptionsMaximumHeight(height);
            return;
        }

        DisplayInfo display = DeviceDisplay.MainDisplayInfo;
        SheetHost.WidthRequest = display.Width / display.Density;
        if (_keyboardResize is null)
        {
            SheetHost.HeightRequest = display.Height / display.Density;
        }
        OptionsScroll.MaximumHeightRequest = GetOptionsMaximumHeight(display.Height / display.Density);
    }

    private static double GetOptionsMaximumHeight(double windowHeight) =>
        Math.Max(96, Math.Min(520, windowHeight - 180));

    private static (double Width, double Height)? GetUsableWindowSize()
    {
        Window? window = Microsoft.Maui.Controls.Application.Current?.Windows.FirstOrDefault();
        if (window is null || window.Width <= 0 || window.Height <= 0)
        {
            return null;
        }

        return (window.Width, window.Height);
    }

    private void AddOptionRow(DialogOptionItem option)
    {
        bool hasSupportingText = HasSupportingText(option);
        var row = new Border
        {
            BackgroundColor = Colors.Transparent,
            Stroke = Colors.Transparent,
            MinimumHeightRequest = _isMultiSelect ? (hasSupportingText ? 68 : 56) : (hasSupportingText ? 68 : 48),
            Padding = new Thickness(12, _isMultiSelect || hasSupportingText ? 8 : 4),
        };

        if (_isSingleSelectionConfirmation)
        {
            var content = new Grid
            {
                ColumnDefinitions =
                [
                    new ColumnDefinition(GridLength.Star),
                    new ColumnDefinition(GridLength.Auto)
                ],
                ColumnSpacing = 10,
                VerticalOptions = LayoutOptions.Center
            };
            content.Add(new Label
            {
                Text = option.Title,
                Style = (Style)Microsoft.Maui.Controls.Application.Current!.Resources["BodyStyle"],
                HorizontalTextAlignment = TextAlignment.Start,
                VerticalTextAlignment = TextAlignment.Center,
                LineBreakMode = LineBreakMode.WordWrap,
                InputTransparent = true
            }, 0, 0);

            var dot = new Border
            {
                IsVisible = false,
                StrokeThickness = 0,
                StrokeShape = new RoundRectangle { CornerRadius = 8 }
            };
            dot.SetDynamicResource(Border.BackgroundColorProperty, "PrimaryFill");

            var radio = new Border
            {
                WidthRequest = 22,
                HeightRequest = 22,
                Padding = 4,
                StrokeThickness = 2,
                StrokeShape = new RoundRectangle { CornerRadius = 12 },
                VerticalOptions = LayoutOptions.Center,
                Content = dot
            };
            content.Add(radio, 1, 0);
            row.Content = content;
            row.Padding = new Thickness(12, 8);
            row.MinimumHeightRequest = 56;
            SemanticProperties.SetDescription(row, option.Title);
            SetSingleSelectionAppearance(row, radio, dot, selected: false);
            row.Behaviors.Add(new PressFeedbackBehavior());
            string captured = option.Value;
            var tap = new TapGestureRecognizer();
            tap.Tapped += (_, _) => StageSingleSelection(captured);
            row.GestureRecognizers.Add(tap);
            _singleSelectionRows[option.Value] = (row, radio, dot);
        }
        else if (_usesCompactFinderRows && !_isMultiSelect && !hasSupportingText)
        {
            var content = new Grid
            {
                ColumnDefinitions =
                [
                    new ColumnDefinition(GridLength.Star),
                    new ColumnDefinition(GridLength.Auto)
                ],
                ColumnSpacing = 8,
                VerticalOptions = LayoutOptions.Center
            };
            content.Add(new Label
            {
                Text = option.Title,
                Style = (Style)Microsoft.Maui.Controls.Application.Current!.Resources["BodyStyle"],
                HorizontalTextAlignment = TextAlignment.Start,
                VerticalTextAlignment = TextAlignment.Center,
                LineBreakMode = LineBreakMode.WordWrap,
                InputTransparent = true
            }, 0, 0);
            var chevron = new PsychologyApp.Presentation.Shared.UI.Components.MaterialIconView
            {
                IconName = "ChevronRight",
                IconSize = 18,
                WidthRequest = 28,
                HeightRequest = 28,
                InputTransparent = true
            };
            ResourceDictionary resources = Microsoft.Maui.Controls.Application.Current!.Resources;
            chevron.SetAppThemeColor(
                PsychologyApp.Presentation.Shared.UI.Components.MaterialIconView.IconColorProperty,
                (Color)resources["TextSecondaryLight"],
                (Color)resources["TextSecondaryDark"]);
            content.Add(chevron, 1, 0);
            row.Content = content;
            row.Padding = new Thickness(12, 4);
            row.MinimumHeightRequest = 48;
        }
        else if (_isMultiSelect)
        {
            var content = new Grid
            {
                ColumnDefinitions =
                [
                    new ColumnDefinition(GridLength.Star),
                    new ColumnDefinition(GridLength.Auto)
                ],
                ColumnSpacing = 12,
                VerticalOptions = LayoutOptions.Center
            };
            var labels = new VerticalStackLayout
            {
                Spacing = 2,
                VerticalOptions = LayoutOptions.Center,
                HorizontalOptions = LayoutOptions.Fill
            };
            labels.Add(new Label
            {
                Text = option.Title,
                Style = (Style)Microsoft.Maui.Controls.Application.Current!.Resources["AppDialogPrimaryActionLabelStyle"],
                HorizontalTextAlignment = TextAlignment.Start,
                LineBreakMode = LineBreakMode.WordWrap,
                InputTransparent = true
            });
            if (!string.IsNullOrWhiteSpace(option.Description))
            {
                labels.Add(new Label
                {
                    Text = option.Description,
                    Style = (Style)Microsoft.Maui.Controls.Application.Current!.Resources["CaptionStyle"],
                    LineBreakMode = LineBreakMode.WordWrap,
                    InputTransparent = true
                });
            }

            if (!string.IsNullOrWhiteSpace(option.Detail))
            {
                labels.Add(new Label
                {
                    Text = option.Detail,
                    Style = (Style)Microsoft.Maui.Controls.Application.Current!.Resources["CaptionStyle"],
                    LineBreakMode = LineBreakMode.WordWrap,
                    InputTransparent = true
                });
            }

            content.Add(labels, 0, 0);
            labels.Behaviors.Add(new PressFeedbackBehavior());
            bool selected = _selectedValues.Contains(option.Value);
            var checkbox = new CheckBox
            {
                IsChecked = selected,
                WidthRequest = 48,
                HeightRequest = 48,
                HorizontalOptions = LayoutOptions.End,
                VerticalOptions = LayoutOptions.Center
            };
            checkbox.SetDynamicResource(CheckBox.ColorProperty, "Primary");
            string description = string.Join(". ", new[] { option.Title, option.Description, option.Detail }
                .Where(value => !string.IsNullOrWhiteSpace(value)));
            SemanticProperties.SetDescription(checkbox, description);
            SemanticProperties.SetHint(checkbox, selected ? _selectedItemHint : _selectionHint);
            checkbox.CheckedChanged += (_, args) => OnOptionCheckedChanged(option.Value, args.Value);
            content.Add(checkbox, 1, 0);
            row.Content = content;
            _selectionCheckboxes[option.Value] = checkbox;

            var labelTap = new TapGestureRecognizer();
            labelTap.Tapped += (_, _) => ToggleOption(option.Value);
            labels.GestureRecognizers.Add(labelTap);
        }
        else if (!hasSupportingText && !string.IsNullOrWhiteSpace(option.IconName))
        {
            var content = new Grid
            {
                ColumnDefinitions = [new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Star)],
                ColumnSpacing = 12,
                VerticalOptions = LayoutOptions.Center
            };
            var icon = new PsychologyApp.Presentation.Shared.UI.Components.MaterialIconView
            {
                IconName = option.IconName,
                IconSize = 20,
                HorizontalOptions = LayoutOptions.Center,
                VerticalOptions = LayoutOptions.Center,
                InputTransparent = true
            };
            icon.SetDynamicResource(
                PsychologyApp.Presentation.Shared.UI.Components.MaterialIconView.IconColorProperty,
                "Primary");
            var iconTile = new Border
            {
                Style = (Style)Microsoft.Maui.Controls.Application.Current!.Resources["IconTileStyle"],
                WidthRequest = 36,
                HeightRequest = 36,
                InputTransparent = true,
                Content = icon
            };
            content.Add(iconTile, 0, 0);
            content.Add(new Label
            {
                Text = option.Title,
                Style = (Style)Microsoft.Maui.Controls.Application.Current!.Resources["BodyStyle"],
                InputTransparent = true,
                VerticalTextAlignment = TextAlignment.Center,
                LineBreakMode = LineBreakMode.WordWrap
            }, 1, 0);
            row.Content = content;
            row.Padding = new Thickness(12, 6);
            row.MinimumHeightRequest = 52;
        }
        else if (!hasSupportingText)
        {
            row.Content = new Label
            {
                Text = option.Title,
                Style = (Style)Microsoft.Maui.Controls.Application.Current!.Resources["AppDialogActionLabelStyle"],
                InputTransparent = true,
                HorizontalTextAlignment = TextAlignment.Center,
                HorizontalOptions = LayoutOptions.Fill,
                VerticalTextAlignment = TextAlignment.Center,
                VerticalOptions = LayoutOptions.Center,
                LineBreakMode = LineBreakMode.WordWrap,
            };
        }
        else
        {
            var content = new Grid
            {
                ColumnDefinitions =
                [
                    new ColumnDefinition(GridLength.Star),
                    new ColumnDefinition(GridLength.Auto)
                ],
                RowDefinitions =
                [
                    new RowDefinition(GridLength.Auto),
                    new RowDefinition(GridLength.Auto)
                ],
                ColumnSpacing = 12,
                RowSpacing = 2
            };
            content.Add(new Label
            {
                Text = option.Title,
                Style = (Style)Microsoft.Maui.Controls.Application.Current!.Resources["AppDialogPrimaryActionLabelStyle"],
                HorizontalTextAlignment = TextAlignment.Start,
                HorizontalOptions = LayoutOptions.Fill,
                LineBreakMode = LineBreakMode.WordWrap,
                InputTransparent = true
            }, 0, 0);
            if (!string.IsNullOrWhiteSpace(option.Detail))
            {
                var detail = new Label
                {
                    Text = option.Detail,
                    Style = (Style)Microsoft.Maui.Controls.Application.Current!.Resources["CaptionStyle"],
                    HorizontalTextAlignment = TextAlignment.End,
                    VerticalTextAlignment = TextAlignment.Center,
                    InputTransparent = true
                };
                content.Add(detail, 1, 0);
            }

            if (!string.IsNullOrWhiteSpace(option.Description))
            {
                var description = new Label
                {
                    Text = option.Description,
                    Style = (Style)Microsoft.Maui.Controls.Application.Current!.Resources["CaptionStyle"],
                    HorizontalOptions = LayoutOptions.Fill,
                    LineBreakMode = LineBreakMode.WordWrap,
                    InputTransparent = true
                };
                Grid.SetColumnSpan(description, 2);
                content.Add(description, 0, 1);
            }

            row.Content = content;
        }

        if (!_isMultiSelect && !_isSingleSelectionConfirmation)
        {
            row.Behaviors.Add(new PressFeedbackBehavior());
            SemanticProperties.SetDescription(row, string.Join(". ", new[] { option.Title, option.Description, option.Detail }
                .Where(value => !string.IsNullOrWhiteSpace(value))));
            string captured = option.Value;
            var tap = new TapGestureRecognizer();
            tap.Tapped += (_, _) => SelectOption(captured);
            row.GestureRecognizers.Add(tap);
        }

        OptionsStack.Add(row);
    }

    private static bool HasSupportingText(DialogOptionItem option) =>
        !string.IsNullOrWhiteSpace(option.Description) || !string.IsNullOrWhiteSpace(option.Detail);

    private void SelectOption(string value)
    {
        if (_isClosing)
        {
            return;
        }

        SelectedValue = value;
        ClosePopup();
    }

    private void StageSingleSelection(string value)
    {
        if (_isClosing || !_isSingleSelectionConfirmation)
        {
            return;
        }

        _pendingValue = value;
        AcceptHost.IsEnabled = true;
        AcceptHost.Opacity = 1;
        foreach (var (optionValue, (row, radio, dot)) in _singleSelectionRows)
        {
            SetSingleSelectionAppearance(row, radio, dot, string.Equals(optionValue, value, StringComparison.Ordinal));
        }
    }

    private static void SetSingleSelectionAppearance(Border row, Border radio, Border dot, bool selected)
    {
        ResourceDictionary resources = Microsoft.Maui.Controls.Application.Current!.Resources;
        radio.Stroke = selected ? (Color)resources["PrimaryFill"] : (Color)resources["Gray500"];
        row.SetAppThemeColor(Border.BackgroundColorProperty,
            selected ? (Color)resources["PrimaryTint"] : Colors.Transparent,
            selected ? (Color)resources["PrimaryTintDark"] : Colors.Transparent);
        dot.IsVisible = selected;
        SemanticProperties.SetHint(row, selected ? AppStrings.SettingsOptionSelected : AppStrings.SettingsOptionSelectHint);
    }

    private void ToggleOption(string value)
    {
        if (_selectionCheckboxes.TryGetValue(value, out CheckBox? checkbox) && checkbox is not null)
        {
            checkbox.IsChecked = !checkbox.IsChecked;
        }
    }

    private void OnOptionCheckedChanged(string value, bool isChecked)
    {
        if (_isRestoringCheckbox)
        {
            return;
        }

        if (isChecked)
        {
            if (_selectedValues.Contains(value))
            {
                return;
            }

            if (_selectedValues.Count >= _maximumSelectionCount)
            {
                if (_selectionCheckboxes.TryGetValue(value, out CheckBox? checkbox) && checkbox is not null)
                {
                    try
                    {
                        _isRestoringCheckbox = true;
                        checkbox.IsChecked = false;
                    }
                    finally
                    {
                        _isRestoringCheckbox = false;
                    }
                }

                SelectionLimitLabel.Text = _selectionLimitMessage;
                SelectionLimitLabel.IsVisible = true;
                return;
            }

            _selectedValues.Add(value);
            _selectionOrder.Add(value);
        }
        else
        {
            _selectedValues.Remove(value);
            _selectionOrder.Remove(value);
        }

        UpdateOptionSelection(value, isChecked);
        SelectionLimitLabel.IsVisible = false;
    }

    private void UpdateOptionSelection(string value, bool isSelected)
    {
        if (_selectionCheckboxes.TryGetValue(value, out CheckBox? checkbox) && checkbox is not null)
        {
            SemanticProperties.SetHint(checkbox, isSelected ? _selectedItemHint : _selectionHint);
        }

        UpdateSelectionSummary();
    }

    private void UpdateSelectionSummary() =>
        SelectionSummaryLabel.Text = _selectionSummaryFactory(_selectedValues.Count);

    private void OnAcceptTapped(object? sender, TappedEventArgs e)
    {
        if (_isClosing)
        {
            return;
        }

        if (_isDecisionSheet)
        {
            TryAcceptInput();
            return;
        }

        if (_isMultiSelect)
        {
            SelectedValues = _selectionOrder.ToArray();
            ClosePopup();
            return;
        }

        if (_isSingleSelectionConfirmation)
        {
            SelectedValue = _pendingValue;
            ClosePopup();
        }
    }

    private void OnInputCompleted(object? sender, EventArgs e)
    {
        TryAcceptInput();
    }

    private void TryAcceptInput()
    {
        if (_isClosing || (_requiresPin && !AppPinPolicy.IsValid(_dialogInputEntry?.Text)))
        {
            return;
        }

        _dialogResult = true;
        ClosePopup();
    }

    private void OnPinChanged(object? sender, TextChangedEventArgs e)
    {
        if (sender is Entry entry && e.NewTextValue is { } text && text.Any(ch => !char.IsAsciiDigit(ch)))
        {
            entry.Text = new string(text.Where(char.IsAsciiDigit).ToArray());
        }

        UpdatePinAcceptState();
    }

    private void UpdatePinAcceptState()
    {
        bool valid = AppPinPolicy.IsValid(_dialogInputEntry?.Text);
        AcceptHost.IsEnabled = valid;
        AcceptHost.Opacity = valid ? 1 : 0.5;
    }

    private void OnCancelTapped(object? sender, TappedEventArgs e)
    {
        if (_isClosing)
        {
            return;
        }

        CancelledWithButton = true;
        if (_isDecisionSheet)
        {
            _dialogResult = false;
        }

        ClosePopup();
    }

    private void OnDismissTapped(object? sender, TappedEventArgs e)
    {
        if (_isDecisionSheet)
        {
            _dialogResult = false;
        }

        ClosePopup();
    }

    private void ClosePopup()
    {
        if (_isClosing)
        {
            return;
        }

        _isClosing = true;
        SafeAsync.Run(async () =>
        {
            try
            {
                await UiAnimations.AnimateToastPopOutAsync(SheetCardHost, slideOffset: 12);
            }
            finally
            {
                await CloseAsync();
            }
        });
    }
}
