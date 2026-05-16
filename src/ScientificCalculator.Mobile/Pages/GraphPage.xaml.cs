using Calculator.Core;
using Microsoft.Extensions.DependencyInjection;
using ScientificCalculator.Mobile.ViewModels;

namespace ScientificCalculator.Mobile.Pages;

public partial class GraphPage : ContentPage
{
    private GraphViewModel ViewModel => (GraphViewModel)BindingContext;
    private bool disposed;
    private Point? lastSingleTouch;
    private Point? pinchStartCenter;
    private double? pinchStartDistance;
    private GraphViewport? pinchStartViewport;
    private readonly HashSet<Entry> graphFunctionEntries = [];

    public GraphPage()
    {
        InitializeComponent();
        BindingContext = Application.Current?.Handler?.MauiContext?.Services.GetService<GraphViewModel>()
            ?? throw new InvalidOperationException("GraphViewModel is not registered in the MAUI service provider.");
        GraphCanvas.Drawable = new GraphDrawable(ViewModel);
        GraphCanvas.SizeChanged += OnGraphCanvasSizeChanged;
#if ANDROID
        GraphCanvas.HandlerChanged += OnGraphCanvasHandlerChanged;
#endif
        ViewModel.PropertyChanged += OnViewModelPropertyChanged;
        ViewModel.RedrawRequested += OnViewModelRedrawRequested;
    }

    protected override void OnSizeAllocated(double width, double height)
    {
        base.OnSizeAllocated(width, height);
        if (width <= 0 || height <= 0)
        {
            return;
        }

        ApplyResponsiveLayout(width, height, width > height);
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        DisposeViewModel();
    }

    private void ApplyResponsiveLayout(double width, double height, bool isLandscape)
    {
        GraphLayout.RowDefinitions.Clear();
        GraphLayout.ColumnDefinitions.Clear();

        if (isLandscape)
        {
            SetLandscapeDensity(true);
            ArrangeExpressionPad(columns: 5);
            GraphLayout.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
            GraphLayout.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
            GraphLayout.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
            GraphLayout.RowDefinitions.Add(new RowDefinition(GridLength.Star));
            GraphLayout.RowDefinitions.Add(new RowDefinition(GridLength.Auto));

            GraphLayout.ColumnDefinitions.Add(new ColumnDefinition(new GridLength(0.45, GridUnitType.Star)));
            GraphLayout.ColumnDefinitions.Add(new ColumnDefinition(new GridLength(0.55, GridUnitType.Star)));

            Place(GraphHeaderPanel, 0, 0, 1, 2);
            Place(GraphFunctionList, 0, 0);
            Place(GraphActionPanel, 1, 0);
            Place(GraphTracePanel, 2, 0);
            Place(GraphTraceLabel, 4, 0);
            if (ViewModel.IsGraphExpressionPadVisible)
            {
                Place(GraphExpressionPad, 0, 1);
                Place(GraphCanvasBorder, 1, 1, 4);
                Place(GraphErrorLabel, 4, 0);
                Place(GraphRangePanel, 4, 0);
            }
            else
            {
                Place(GraphCanvasBorder, 0, 1, 5);
                Place(GraphExpressionPad, 0, 1);
                Place(GraphErrorLabel, 3, 0);
                Place(GraphRangePanel, 4, 0);
            }

            GraphFunctionList.HeightRequest = 150;
            var graphHeight = ViewModel.IsGraphExpressionPadVisible
                ? Math.Clamp(height - 340, 260, 420)
                : Math.Clamp(height - 160, 360, 640);
            GraphCanvasBorder.HeightRequest = graphHeight;
            GraphCanvas.HeightRequest = graphHeight;
            AttachGraphFunctionEntries();
            return;
        }

        SetLandscapeDensity(false);
        ArrangeExpressionPad(columns: 5);
        for (var i = 0; i < 9; i++)
        {
            GraphLayout.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
        }

        GraphLayout.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
        Place(GraphHeaderPanel, 0, 0);
        Place(GraphFunctionList, 1, 0);
        Place(GraphExpressionPad, 2, 0);
        Place(GraphActionPanel, 3, 0);
        Place(GraphErrorLabel, 4, 0);
        Place(GraphCanvasBorder, 5, 0);
        Place(GraphTraceLabel, 6, 0);
        Place(GraphTracePanel, 7, 0);
        Place(GraphRangePanel, 8, 0);

        GraphFunctionList.HeightRequest = 160;
        GraphCanvasBorder.HeightRequest = 420;
        GraphCanvas.HeightRequest = 420;
        AttachGraphFunctionEntries();
    }

    private void SetLandscapeDensity(bool isLandscape)
    {
        GraphLayout.Padding = isLandscape ? new Thickness(12, 8) : new Thickness(18);
        GraphLayout.RowSpacing = isLandscape ? 6 : 10;
        GraphLayout.ColumnSpacing = isLandscape ? 12 : 14;
        GraphFunctionList.Spacing = isLandscape ? 2 : 4;
        GraphTracePanel.RowSpacing = isLandscape ? 4 : 8;
        GraphExpressionPad.RowSpacing = isLandscape ? 3 : 4;
        GraphExpressionPad.ColumnSpacing = isLandscape ? 3 : 4;
        SetButtonDensity(GraphActionPanel, isLandscape ? 42 : -1, isLandscape ? 12 : 14);
        SetButtonDensity(GraphTracePanel, isLandscape ? 38 : -1, isLandscape ? 11 : 12);
        SetButtonDensity(GraphExpressionPad, isLandscape ? 34 : 38, isLandscape ? 13 : 14);
        GraphTracePanel.HeightRequest = isLandscape ? 84 : -1;
        GraphActionPanel.HeightRequest = isLandscape ? 42 : -1;
        GraphTraceXEntry.HeightRequest = isLandscape ? 36 : -1;
        GraphTraceXEntry.WidthRequest = isLandscape ? 104 : 120;
        GraphTraceXEntry.FontSize = isLandscape ? 12 : 14;
        GraphCanvasBorder.VerticalOptions = isLandscape ? LayoutOptions.Start : LayoutOptions.Fill;
        GraphExpressionPad.ZIndex = isLandscape ? 10 : 0;
        GraphExpressionPad.VerticalOptions = isLandscape ? LayoutOptions.Start : LayoutOptions.Fill;
        GraphExpressionPad.Margin = isLandscape ? new Thickness(14, 0) : Thickness.Zero;
    }

    private void ArrangeExpressionPad(int columns)
    {
        GraphExpressionPad.ColumnDefinitions.Clear();
        GraphExpressionPad.RowDefinitions.Clear();
        for (var i = 0; i < columns; i++)
        {
            GraphExpressionPad.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
        }

        var rows = (int)Math.Ceiling(GraphExpressionPad.Children.Count / (double)columns);
        for (var i = 0; i < rows; i++)
        {
            GraphExpressionPad.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
        }

        for (var i = 0; i < GraphExpressionPad.Children.Count; i++)
        {
            if (GraphExpressionPad.Children[i] is not View child)
            {
                continue;
            }

            Place(child, i / columns, i % columns);
        }
    }

    private static void SetButtonDensity(IElement root, double height, double fontSize)
    {
        foreach (var button in EnumerateVisualTree(root).OfType<Button>())
        {
            button.HeightRequest = height;
            button.MinimumHeightRequest = height > 0 ? height : 0;
            button.FontSize = fontSize;
            button.Padding = height > 0 ? new Thickness(6, 0) : new Thickness(8, 4);
        }
    }

    private static IEnumerable<IElement> EnumerateVisualTree(IElement root)
    {
        yield return root;
        if (root is not Layout layout)
        {
            yield break;
        }

        foreach (var child in layout.Children)
        {
            foreach (var descendant in EnumerateVisualTree(child))
            {
                yield return descendant;
            }
        }
    }

    private static void Place(View view, int row, int column, int rowSpan = 1, int columnSpan = 1)
    {
        Grid.SetRow(view, row);
        Grid.SetColumn(view, column);
        Grid.SetRowSpan(view, rowSpan);
        Grid.SetColumnSpan(view, columnSpan);
    }

    private void OnCanvasStartInteraction(object? sender, TouchEventArgs e)
    {
        SetGraphTouchActive(true);
        ViewModel.Resize(GraphCanvas.Width, GraphCanvas.Height);

        if (e.Touches.Length >= 2)
        {
            StartPinch(GetTouchCenter(e), GetTouchDistance(e));
            return;
        }

        if (e.Touches.Length != 1)
        {
            return;
        }

        lastSingleTouch = e.Touches[0];
    }

    private void OnCanvasDragInteraction(object? sender, TouchEventArgs e)
    {
        ViewModel.Resize(GraphCanvas.Width, GraphCanvas.Height);
        if (e.Touches.Length >= 2)
        {
            var center = GetTouchCenter(e);
            var distance = GetTouchDistance(e);
            if (pinchStartCenter is null || pinchStartDistance is null || pinchStartViewport is null)
            {
                StartPinch(center, distance);
                return;
            }

            ApplyPinchZoom(distance);
            return;
        }

        ResetPinch();

        if (e.Touches.Length != 1)
        {
            return;
        }

        var touch = e.Touches[0];
        if (lastSingleTouch is not null)
        {
            ViewModel.Pan(touch.X - lastSingleTouch.Value.X, touch.Y - lastSingleTouch.Value.Y);
        }

        lastSingleTouch = touch;
    }

    private void OnCanvasEndInteraction(object? sender, TouchEventArgs e)
    {
        SetGraphTouchActive(false);
        lastSingleTouch = null;
        ResetPinch();
    }

    private static Point? GetTouchCenter(TouchEventArgs e)
    {
        if (e.Touches.Length < 2)
        {
            return null;
        }

        return new Point(e.Touches.Average(point => point.X), e.Touches.Average(point => point.Y));
    }

    private static double? GetTouchDistance(TouchEventArgs e)
    {
        if (e.Touches.Length < 2)
        {
            return null;
        }

        var dx = e.Touches[0].X - e.Touches[1].X;
        var dy = e.Touches[0].Y - e.Touches[1].Y;
        return Math.Sqrt(dx * dx + dy * dy);
    }

    private void StartPinch(Point? center, double? distance)
    {
        if (center is null || distance is null || distance <= 0)
        {
            return;
        }

        lastSingleTouch = null;
        pinchStartCenter = center;
        pinchStartDistance = distance;
        pinchStartViewport = ViewModel.Viewport;
    }

    private void ApplyPinchZoom(double? distance)
    {
        if (distance is null || distance <= 0 || pinchStartCenter is null || pinchStartDistance is null || pinchStartViewport is null)
        {
            return;
        }

        ViewModel.ZoomAtFromViewport(
            pinchStartViewport,
            pinchStartCenter.Value.X,
            pinchStartCenter.Value.Y,
            distance.Value / pinchStartDistance.Value);
    }

    private void ResetPinch()
    {
        pinchStartCenter = null;
        pinchStartDistance = null;
        pinchStartViewport = null;
    }

    private void SetGraphTouchActive(bool isActive)
    {
#if ANDROID
        if (GraphCanvas.Handler?.PlatformView is Android.Views.View canvasView)
        {
            canvasView.Parent?.RequestDisallowInterceptTouchEvent(isActive);
        }

        if (GraphScrollView.Handler?.PlatformView is Android.Views.View scrollView)
        {
            scrollView.Parent?.RequestDisallowInterceptTouchEvent(isActive);
        }
#endif
    }

    private void OnViewModelPropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs args)
    {
        if (args.PropertyName is nameof(GraphViewModel.Series)
            or nameof(GraphViewModel.Viewport)
            or nameof(GraphViewModel.IsTraceVisible)
            or nameof(GraphViewModel.IsTraceOverlayEnabled)
            or nameof(GraphViewModel.TraceText)
            or nameof(GraphViewModel.TraceScreenX)
            or nameof(GraphViewModel.TraceScreenY))
        {
            GraphCanvas.Invalidate();
        }

        if (args.PropertyName == nameof(GraphViewModel.IsGraphExpressionPadVisible)
            && !ViewModel.IsGraphExpressionPadVisible)
        {
            UnfocusGraphExpressionEntries();
        }

        if (args.PropertyName == nameof(GraphViewModel.IsGraphExpressionPadVisible)
            && Width > 0
            && Height > 0)
        {
            ApplyResponsiveLayout(Width, Height, Width > Height);
        }
    }

    private void OnViewModelRedrawRequested(object? sender, EventArgs args)
    {
        GraphCanvas.Invalidate();
    }

    private void OnGraphCanvasSizeChanged(object? sender, EventArgs args)
    {
        ViewModel.Resize(GraphCanvas.Width, GraphCanvas.Height);
        GraphCanvas.Invalidate();
    }

    private void OnGraphFunctionEntryFocused(object? sender, FocusEventArgs e)
    {
        if (sender is Entry entry)
        {
            ActivateGraphExpressionEntry(entry);
        }
    }

    private void OnGraphFunctionEntryLoaded(object? sender, EventArgs e)
    {
        if (sender is Entry entry)
        {
            TrackGraphFunctionEntry(entry);
        }
    }

    private void AttachGraphFunctionEntries()
    {
        foreach (var entry in EnumerateVisualTree(GraphFunctionList)
                     .OfType<Entry>()
                     .Where(entry => entry.AutomationId == "Graph_FunctionEntry"))
        {
            TrackGraphFunctionEntry(entry);
        }
    }

    private void TrackGraphFunctionEntry(Entry entry)
    {
        graphFunctionEntries.Add(entry);
        entry.Focused -= OnGraphFunctionEntryFocused;
        entry.Focused += OnGraphFunctionEntryFocused;
#if ANDROID
        entry.HandlerChanged -= OnGraphFunctionEntryHandlerChanged;
        entry.HandlerChanged += OnGraphFunctionEntryHandlerChanged;
        ConfigureAndroidGraphFunctionEntry(entry);
#endif
    }

    private void ActivateGraphExpressionEntry(Entry entry)
    {
        if (entry.BindingContext is not GraphFunctionInput function)
        {
            return;
        }

        function.CursorPosition = entry.CursorPosition;
        function.SelectionLength = entry.SelectionLength;
        ViewModel.FocusGraphExpression(function);
        GraphExpressionPad.IsVisible = true;
        if (Width > 0 && Height > 0)
        {
            ApplyResponsiveLayout(Width, Height, Width > Height);
        }
#if ANDROID
        HideAndroidSoftKeyboard(entry);
#endif
    }

    private void UnfocusGraphExpressionEntries()
    {
        GraphExpressionPad.IsVisible = false;
        UnfocusEntries(GraphFunctionList);
#if ANDROID
        if (Handler?.MauiContext?.Context is Android.Content.Context context)
        {
            var inputMethodManager = context.GetSystemService(Android.Content.Context.InputMethodService) as Android.Views.InputMethods.InputMethodManager;
            if (GraphCanvas.Handler?.PlatformView is Android.Views.View canvasView)
            {
                inputMethodManager?.HideSoftInputFromWindow(canvasView.WindowToken, Android.Views.InputMethods.HideSoftInputFlags.None);
            }
        }
#endif
    }

    private static void UnfocusEntries(IView view)
    {
        if (view is Entry entry)
        {
            entry.Unfocus();
        }

        if (view is not IVisualTreeElement visualTreeElement)
        {
            return;
        }

        foreach (var child in visualTreeElement.GetVisualChildren().OfType<IView>())
        {
            UnfocusEntries(child);
        }
    }

#if ANDROID
    private void OnGraphFunctionEntryHandlerChanged(object? sender, EventArgs e)
    {
        if (sender is Entry entry)
        {
            ConfigureAndroidGraphFunctionEntry(entry);
        }
    }

    private void ConfigureAndroidGraphFunctionEntry(Entry entry)
    {
        if (entry.Handler?.PlatformView is not Android.Widget.EditText editText)
        {
            return;
        }

        editText.ShowSoftInputOnFocus = false;
        editText.FocusChange -= OnAndroidGraphFunctionEntryFocusChanged;
        editText.FocusChange += OnAndroidGraphFunctionEntryFocusChanged;
    }

    private void OnAndroidGraphFunctionEntryFocusChanged(object? sender, Android.Views.View.FocusChangeEventArgs e)
    {
        if (!e.HasFocus || sender is not Android.Widget.EditText editText)
        {
            return;
        }

        var entry = graphFunctionEntries.FirstOrDefault(candidate => candidate.Handler?.PlatformView == editText);
        if (entry is not null)
        {
            MainThread.BeginInvokeOnMainThread(() => ActivateGraphExpressionEntry(entry));
        }
    }

    private static void HideAndroidSoftKeyboard(Entry entry)
    {
        if (entry.Handler?.PlatformView is not Android.Widget.EditText editText)
        {
            return;
        }

        editText.ShowSoftInputOnFocus = false;
        var inputMethodManager = editText.Context?.GetSystemService(Android.Content.Context.InputMethodService) as Android.Views.InputMethods.InputMethodManager;
        inputMethodManager?.HideSoftInputFromWindow(editText.WindowToken, Android.Views.InputMethods.HideSoftInputFlags.None);
    }
#endif

    private void DisposeViewModel()
    {
        if (disposed)
        {
            return;
        }

        disposed = true;
#if ANDROID
        GraphCanvas.HandlerChanged -= OnGraphCanvasHandlerChanged;
        foreach (var entry in graphFunctionEntries)
        {
            entry.HandlerChanged -= OnGraphFunctionEntryHandlerChanged;
            if (entry.Handler?.PlatformView is Android.Widget.EditText editText)
            {
                editText.FocusChange -= OnAndroidGraphFunctionEntryFocusChanged;
            }
        }

        graphFunctionEntries.Clear();
        if (GraphCanvas.Handler?.PlatformView is Android.Views.View canvasView)
        {
            canvasView.SetOnTouchListener(null);
        }
#endif
        GraphCanvas.SizeChanged -= OnGraphCanvasSizeChanged;
        ViewModel.PropertyChanged -= OnViewModelPropertyChanged;
        ViewModel.RedrawRequested -= OnViewModelRedrawRequested;
        ViewModel.Dispose();
    }

#if ANDROID
    private void OnGraphCanvasHandlerChanged(object? sender, EventArgs e)
    {
        if (GraphCanvas.Handler?.PlatformView is Android.Views.View canvasView)
        {
            canvasView.SetOnTouchListener(new GraphCanvasTouchListener(this));
        }
    }

    private sealed class GraphCanvasTouchListener(GraphPage page) : Java.Lang.Object, Android.Views.View.IOnTouchListener
    {
        public bool OnTouch(Android.Views.View? view, Android.Views.MotionEvent? e)
        {
            if (view is null || e is null)
            {
                return false;
            }

            page.ResizeToCanvas();
            switch (e.ActionMasked)
            {
                case Android.Views.MotionEventActions.Down:
                case Android.Views.MotionEventActions.PointerDown:
                    view.Parent?.RequestDisallowInterceptTouchEvent(true);
                    page.StartAndroidTouch(e);
                    return true;
                case Android.Views.MotionEventActions.Move:
                    page.DragAndroidTouch(e);
                    return true;
                case Android.Views.MotionEventActions.Up:
                case Android.Views.MotionEventActions.PointerUp:
                case Android.Views.MotionEventActions.Cancel:
                    view.Parent?.RequestDisallowInterceptTouchEvent(false);
                    page.EndAndroidTouch();
                    return true;
                default:
                    return true;
            }
        }
    }

    private void StartAndroidTouch(Android.Views.MotionEvent e)
    {
        if (e.PointerCount >= 2)
        {
            StartPinch(GetAndroidTouchCenter(e), GetAndroidTouchDistance(e));
            return;
        }

        var touch = GetAndroidTouchPoint(e, 0);
        lastSingleTouch = touch;
    }

    private void DragAndroidTouch(Android.Views.MotionEvent e)
    {
        if (e.PointerCount >= 2)
        {
            var center = GetAndroidTouchCenter(e);
            var distance = GetAndroidTouchDistance(e);
            if (pinchStartCenter is null || pinchStartDistance is null || pinchStartViewport is null)
            {
                StartPinch(center, distance);
                return;
            }

            ApplyPinchZoom(distance);
            return;
        }

        var touch = GetAndroidTouchPoint(e, 0);
        if (lastSingleTouch is not null)
        {
            ViewModel.Pan(touch.X - lastSingleTouch.Value.X, touch.Y - lastSingleTouch.Value.Y);
        }

        lastSingleTouch = touch;
    }

    private void EndAndroidTouch()
    {
        lastSingleTouch = null;
        ResetPinch();
    }

    private void ResizeToCanvas()
    {
        ViewModel.Resize(GraphCanvas.Width, GraphCanvas.Height);
    }

    private Point? GetAndroidTouchCenter(Android.Views.MotionEvent e)
    {
        if (e.PointerCount < 2)
        {
            return null;
        }

        var first = GetAndroidTouchPoint(e, 0);
        var second = GetAndroidTouchPoint(e, 1);
        return new Point((first.X + second.X) / 2d, (first.Y + second.Y) / 2d);
    }

    private double? GetAndroidTouchDistance(Android.Views.MotionEvent e)
    {
        if (e.PointerCount < 2)
        {
            return null;
        }

        var first = GetAndroidTouchPoint(e, 0);
        var second = GetAndroidTouchPoint(e, 1);
        var dx = first.X - second.X;
        var dy = first.Y - second.Y;
        return Math.Sqrt(dx * dx + dy * dy);
    }

    private Point GetAndroidTouchPoint(Android.Views.MotionEvent e, int pointerIndex)
    {
        var x = e.GetX(pointerIndex);
        var y = e.GetY(pointerIndex);
        if (GraphCanvas.Handler?.PlatformView is Android.Views.View canvasView
            && canvasView.Width > 0
            && canvasView.Height > 0
            && GraphCanvas.Width > 0
            && GraphCanvas.Height > 0)
        {
            x *= (float)(GraphCanvas.Width / canvasView.Width);
            y *= (float)(GraphCanvas.Height / canvasView.Height);
        }

        return new Point(x, y);
    }
#endif
}
