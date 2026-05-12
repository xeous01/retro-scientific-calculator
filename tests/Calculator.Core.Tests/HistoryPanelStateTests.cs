using Calculator.Core;

namespace Calculator.Core.Tests;

public sealed class HistoryPanelStateTests
{
    [Fact]
    public void Toggle_expands_and_collapses_history_panel()
    {
        var state = new HistoryPanelState();

        state.Toggle();
        Assert.True(state.IsExpanded);

        state.Toggle();
        Assert.False(state.IsExpanded);
    }

    [Fact]
    public void Collapse_after_selection_returns_to_compact_state()
    {
        var state = new HistoryPanelState();
        state.Toggle();

        state.CollapseAfterSelection();

        Assert.False(state.IsExpanded);
    }

    [Fact]
    public void Expand_keeps_history_panel_open()
    {
        var state = new HistoryPanelState();

        state.Expand();
        Assert.True(state.IsExpanded);

        state.Expand();
        Assert.True(state.IsExpanded);
    }

    [Fact]
    public void Toggle_selection_starts_and_clears_history_selection()
    {
        var state = new HistoryPanelState();

        state.ToggleSelection(3);
        Assert.Equal(0, state.SelectedIndex);
        Assert.True(state.IsSelecting);

        state.ToggleSelection(3);
        Assert.Equal(-1, state.SelectedIndex);
        Assert.False(state.IsSelecting);
    }

    [Fact]
    public void Selection_navigation_wraps_through_history_items()
    {
        var state = new HistoryPanelState();

        state.SelectNext(3);
        Assert.Equal(0, state.SelectedIndex);

        state.SelectNext(3);
        Assert.Equal(1, state.SelectedIndex);

        state.SelectPrevious(3);
        Assert.Equal(0, state.SelectedIndex);

        state.SelectPrevious(3);
        Assert.Equal(2, state.SelectedIndex);
    }
}
