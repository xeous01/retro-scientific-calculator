namespace Calculator.Core;

public sealed class HistoryPanelState
{
    public bool IsExpanded { get; private set; }

    public int SelectedIndex { get; private set; } = -1;

    public bool IsSelecting => SelectedIndex >= 0;

    public void Toggle()
    {
        IsExpanded = !IsExpanded;
    }

    public void Expand()
    {
        IsExpanded = true;
    }

    public void Collapse()
    {
        IsExpanded = false;
    }

    public void CollapseAfterSelection()
    {
        Collapse();
    }

    public void ToggleSelection(int itemCount)
    {
        SelectedIndex = IsSelecting || itemCount <= 0 ? -1 : 0;
    }

    public void SelectPrevious(int itemCount)
    {
        if (itemCount <= 0)
        {
            SelectedIndex = -1;
            return;
        }

        SelectedIndex = !IsSelecting ? 0 : (SelectedIndex - 1 + itemCount) % itemCount;
    }

    public void SelectNext(int itemCount)
    {
        if (itemCount <= 0)
        {
            SelectedIndex = -1;
            return;
        }

        SelectedIndex = !IsSelecting ? 0 : (SelectedIndex + 1) % itemCount;
    }

    public void ClearSelection()
    {
        SelectedIndex = -1;
    }
}
