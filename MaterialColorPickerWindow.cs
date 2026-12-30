using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace ProjectStudio;

public sealed class MaterialColorPickerWindow : Window
{
    private readonly Slider redSlider;
    private readonly Slider greenSlider;
    private readonly Slider blueSlider;
    private readonly Slider alphaSlider;
    private readonly Border preview;

    public Color SelectedColor { get; private set; }

    public MaterialColorPickerWindow(Color initialColor)
    {
        Title = "Choose Material Color";
        Width = 360;
        Height = 390;
        MinWidth = 320;
        MinHeight = 350;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        ResizeMode = ResizeMode.NoResize;
        Background = new SolidColorBrush(Color.FromRgb(35, 39, 48));
        Foreground = Brushes.White;

        SelectedColor = initialColor;

        var panel = new StackPanel { Margin = new Thickness(16) };

        preview = new Border
        {
            Height = 55,
            Margin = new Thickness(0, 0, 0, 14),
            BorderBrush = Brushes.Gray,
            BorderThickness = new Thickness(1),
            Background = new SolidColorBrush(initialColor)
        };
        panel.Children.Add(preview);

        redSlider = AddChannel(panel, "Red", initialColor.R);
        greenSlider = AddChannel(panel, "Green", initialColor.G);
        blueSlider = AddChannel(panel, "Blue", initialColor.B);
        alphaSlider = AddChannel(panel, "Alpha", initialColor.A);

        var buttons = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right,
            Margin = new Thickness(0, 18, 0, 0)
        };

        var cancel = new Button
        {
            Content = "Cancel",
            MinWidth = 85,
            Padding = new Thickness(10, 5, 10, 5),
            Margin = new Thickness(0, 0, 8, 0)
        };
        cancel.Click += (_, _) => DialogResult = false;

        var ok = new Button
        {
            Content = "OK",
            MinWidth = 85,
            Padding = new Thickness(10, 5, 10, 5),
            IsDefault = true
        };
        ok.Click += (_, _) =>
        {
            UpdateSelectedColor();
            DialogResult = true;
        };

        buttons.Children.Add(cancel);
        buttons.Children.Add(ok);
        panel.Children.Add(buttons);

        Content = panel;

        redSlider.ValueChanged += ChannelChanged;
        greenSlider.ValueChanged += ChannelChanged;
        blueSlider.ValueChanged += ChannelChanged;
        alphaSlider.ValueChanged += ChannelChanged;

        UpdateSelectedColor();
    }

    private static Slider AddChannel(Panel panel, string name, byte value)
    {
        panel.Children.Add(new TextBlock
        {
            Text = name,
            Margin = new Thickness(0, 5, 0, 2),
            Foreground = Brushes.White
        });

        var slider = new Slider
        {
            Minimum = 0,
            Maximum = 255,
            Value = value,
            TickFrequency = 1,
            IsSnapToTickEnabled = false
        };

        panel.Children.Add(slider);
        return slider;
    }

    private void ChannelChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        UpdateSelectedColor();
    }

    private void UpdateSelectedColor()
    {
        SelectedColor = Color.FromArgb(
            (byte)Math.Round(alphaSlider.Value),
            (byte)Math.Round(redSlider.Value),
            (byte)Math.Round(greenSlider.Value),
            (byte)Math.Round(blueSlider.Value));

        preview.Background = new SolidColorBrush(SelectedColor);
    }
}
