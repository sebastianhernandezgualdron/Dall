using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;

namespace Dall.App.Controls;

public partial class RangeSlider : UserControl
{
    private const double ThumbWidth = 18.0;

    public static readonly StyledProperty<double> MinimumProperty =
        AvaloniaProperty.Register<RangeSlider, double>(nameof(Minimum), 0.0);

    public static readonly StyledProperty<double> MaximumProperty =
        AvaloniaProperty.Register<RangeSlider, double>(nameof(Maximum), 100.0);

    public static readonly StyledProperty<double> LowerValueProperty =
        AvaloniaProperty.Register<RangeSlider, double>(
            nameof(LowerValue),
            0.0,
            defaultBindingMode: Avalonia.Data.BindingMode.TwoWay);

    public static readonly StyledProperty<double> UpperValueProperty =
        AvaloniaProperty.Register<RangeSlider, double>(
            nameof(UpperValue),
            100.0,
            defaultBindingMode: Avalonia.Data.BindingMode.TwoWay);

    public static readonly StyledProperty<double> MinRangeProperty =
        AvaloniaProperty.Register<RangeSlider, double>(nameof(MinRange), 1.0);

    public double Minimum
    {
        get => GetValue(MinimumProperty);
        set => SetValue(MinimumProperty, value);
    }

    public double Maximum
    {
        get => GetValue(MaximumProperty);
        set => SetValue(MaximumProperty, value);
    }

    public double LowerValue
    {
        get => GetValue(LowerValueProperty);
        set => SetValue(LowerValueProperty, value);
    }

    public double UpperValue
    {
        get => GetValue(UpperValueProperty);
        set => SetValue(UpperValueProperty, value);
    }

    public double MinRange
    {
        get => GetValue(MinRangeProperty);
        set => SetValue(MinRangeProperty, value);
    }

    public RangeSlider()
    {
        InitializeComponent();

        LeftThumb.DragDelta += OnLeftThumbDragDelta;
        RightThumb.DragDelta += OnRightThumbDragDelta;
        ActiveRangeThumb.DragDelta += OnCenterDragDelta;
        TrackCanvas.PointerPressed += OnTrackPointerPressed;
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == MinimumProperty ||
            change.Property == MaximumProperty ||
            change.Property == LowerValueProperty ||
            change.Property == UpperValueProperty)
        {
            UpdatePositions();
        }
    }

    protected override void OnSizeChanged(SizeChangedEventArgs e)
    {
        base.OnSizeChanged(e);
        UpdatePositions();
    }

    protected override void OnLoaded(Avalonia.Interactivity.RoutedEventArgs e)
    {
        base.OnLoaded(e);
        UpdatePositions();
    }

    private void UpdatePositions()
    {
        if (TrackCanvas == null || LeftThumb == null || RightThumb == null || ActiveRangeThumb == null || BaseTrackBorder == null)
            return;

        var totalWidth = TrackCanvas.Bounds.Width;
        if (totalWidth <= ThumbWidth)
            return;

        var availableWidth = totalWidth - ThumbWidth;
        var range = Maximum - Minimum;
        if (range <= 0)
            return;

        var lowerVal = Math.Clamp(LowerValue, Minimum, Maximum);
        var upperVal = Math.Clamp(UpperValue, Minimum, Maximum);
        if (lowerVal > upperVal)
            lowerVal = upperVal;

        var lowerRatio = (lowerVal - Minimum) / range;
        var upperRatio = (upperVal - Minimum) / range;

        var lowerX = lowerRatio * availableWidth;
        var upperX = upperRatio * availableWidth;

        Canvas.SetLeft(BaseTrackBorder, ThumbWidth / 2);
        BaseTrackBorder.Width = availableWidth;

        Canvas.SetLeft(ActiveRangeThumb, lowerX + (ThumbWidth / 2));
        ActiveRangeThumb.Width = Math.Max(0, upperX - lowerX);

        Canvas.SetLeft(LeftThumb, lowerX);
        Canvas.SetLeft(RightThumb, upperX);
    }

    private void OnLeftThumbDragDelta(object? sender, VectorEventArgs e)
    {
        var availableWidth = TrackCanvas.Bounds.Width - ThumbWidth;
        var range = Maximum - Minimum;
        if (availableWidth <= 0 || range <= 0) return;

        var delta = (e.Vector.X / availableWidth) * range;
        var newVal = Math.Clamp(LowerValue + delta, Minimum, UpperValue - MinRange);
        LowerValue = Math.Round(newVal);
    }

    private void OnRightThumbDragDelta(object? sender, VectorEventArgs e)
    {
        var availableWidth = TrackCanvas.Bounds.Width - ThumbWidth;
        var range = Maximum - Minimum;
        if (availableWidth <= 0 || range <= 0) return;

        var delta = (e.Vector.X / availableWidth) * range;
        var newVal = Math.Clamp(UpperValue + delta, LowerValue + MinRange, Maximum);
        UpperValue = Math.Round(newVal);
    }

    private void OnCenterDragDelta(object? sender, VectorEventArgs e)
    {
        var availableWidth = TrackCanvas.Bounds.Width - ThumbWidth;
        var range = Maximum - Minimum;
        if (availableWidth <= 0 || range <= 0) return;

        var delta = (e.Vector.X / availableWidth) * range;
        var span = UpperValue - LowerValue;

        var newLower = LowerValue + delta;
        var newUpper = UpperValue + delta;

        if (newLower < Minimum)
        {
            newLower = Minimum;
            newUpper = newLower + span;
        }
        else if (newUpper > Maximum)
        {
            newUpper = Maximum;
            newLower = newUpper - span;
        }

        LowerValue = Math.Round(newLower);
        UpperValue = Math.Round(newUpper);
    }

    private void OnTrackPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        var pt = e.GetCurrentPoint(TrackCanvas);
        var availableWidth = TrackCanvas.Bounds.Width - ThumbWidth;
        var range = Maximum - Minimum;
        if (availableWidth <= 0 || range <= 0) return;

        var clickX = pt.Position.X - (ThumbWidth / 2);
        var ratio = Math.Clamp(clickX / availableWidth, 0.0, 1.0);
        var clickedValue = Minimum + (ratio * range);

        var distToLower = Math.Abs(clickedValue - LowerValue);
        var distToUpper = Math.Abs(clickedValue - UpperValue);

        if (distToLower < distToUpper)
        {
            LowerValue = Math.Round(Math.Min(clickedValue, UpperValue - MinRange));
        }
        else
        {
            UpperValue = Math.Round(Math.Max(clickedValue, LowerValue + MinRange));
        }
    }
}