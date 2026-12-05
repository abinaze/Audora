using Audora.App.Infrastructure;

namespace Audora.App.ViewModels;

/// <summary>One button of a small choice, such as Off / During calls / Always. The active one is highlighted.</summary>
public sealed class ChoiceChip : ObservableObject
{
    private bool _isActive;

    public ChoiceChip(object key, string label, string toolTip)
    {
        Key = key;
        Label = label;
        ToolTip = toolTip;
    }

    public object Key { get; }

    public string Label { get; }

    public string ToolTip { get; }

    public bool IsActive
    {
        get => _isActive;
        set => Set(ref _isActive, value);
    }
}
