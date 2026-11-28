using System.Windows;
using System.Windows.Controls;

namespace ArchASIOControl;

public partial class MainWindow : Window
{
    private const string DefaultLabel = "Windows default";
    private const string OffLabel = "Off";

    private FlexAsioConfig _config = FlexAsioConfig.Defaults;
    private bool _loading = true;
    private bool _updatingBufferSlider;

    public MainWindow()
    {
        InitializeComponent();
        Refresh();
    }

    // Re-read the file and the device list whenever the window is brought back to the front,
    // so edits made elsewhere and plugged-in or removed devices show up.
    private void Window_Activated(object? sender, EventArgs e) => Refresh();

    private void Refresh()
    {
        _loading = true;
        try
        {
            FlexAsioConfig.SeedDefaultsIfMissing();
            var outputs = Devices.Outputs();
            var inputs = Devices.Inputs();
            var config = FlexAsioConfig.Load();

            var output = DeviceNames.Heal(config.OutputDevice, outputs);
            var input = DeviceNames.Heal(config.InputDevice, inputs);
            var buffer = FlexAsioConfig.NormalizeBufferSize(config.BufferSizeSamples);
            if (output != config.OutputDevice || input != config.InputDevice || buffer != config.BufferSizeSamples)
            {
                config = config with { OutputDevice = output, InputDevice = input, BufferSizeSamples = buffer };
                config.Save();
            }
            _config = config;

            OutputBox.ItemsSource = outputs.Prepend(DefaultLabel).ToList();
            OutputBox.SelectedItem = config.OutputDevice ?? DefaultLabel;

            InputBox.ItemsSource = inputs.Prepend(DefaultLabel).Prepend(OffLabel).ToList();
            InputBox.SelectedItem = !config.InputEnabled ? OffLabel : config.InputDevice ?? DefaultLabel;

            SharedRadio.IsChecked = !config.ExclusiveMode;
            ExclusiveRadio.IsChecked = config.ExclusiveMode;

            var presetRadios = BufferPanel.Children.OfType<RadioButton>()
                .Where(radio => radio != CustomBufferRadio)
                .ToList();
            var isPresetBuffer = presetRadios
                .Any(radio => radio.Tag is string tag
                    && int.TryParse(tag, out var samples)
                    && samples == config.BufferSizeSamples);
            foreach (var radio in presetRadios)
                radio.IsChecked = radio.Tag is string tag
                    && int.TryParse(tag, out var samples)
                    && samples == config.BufferSizeSamples;
            CustomBufferRadio.IsChecked = !isPresetBuffer;
            SetBufferSliderValue(Array.IndexOf(FlexAsioConfig.ValidBufferSizes, config.BufferSizeSamples));
            CustomBufferPanel.Visibility = isPresetBuffer ? Visibility.Collapsed : Visibility.Visible;
        }
        finally
        {
            _loading = false;
        }
    }

    private void Apply(Func<FlexAsioConfig, FlexAsioConfig> change)
    {
        _config = change(_config);
        _config.Save();
    }

    private void OutputBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_loading || OutputBox.SelectedItem is not string selected) return;
        Apply(c => c with { OutputDevice = selected == DefaultLabel ? null : selected });
    }

    private void InputBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_loading || InputBox.SelectedItem is not string selected) return;
        Apply(c => selected switch
        {
            OffLabel => c with { InputEnabled = false, InputDevice = null },
            DefaultLabel => c with { InputEnabled = true, InputDevice = null },
            _ => c with { InputEnabled = true, InputDevice = selected },
        });
    }

    private void Mode_Checked(object sender, RoutedEventArgs e)
    {
        if (_loading) return;
        Apply(c => c with { ExclusiveMode = ExclusiveRadio.IsChecked == true });
    }

    private void Buffer_Checked(object sender, RoutedEventArgs e)
    {
        if (_loading) return;
        if (sender == CustomBufferRadio)
        {
            SetBufferSliderValue(Array.IndexOf(FlexAsioConfig.ValidBufferSizes, _config.BufferSizeSamples));
            CustomBufferPanel.Visibility = Visibility.Visible;
            return;
        }

        var samples = int.Parse((string)((RadioButton)sender).Tag);
        Apply(c => c with { BufferSizeSamples = samples });
        CustomBufferPanel.Visibility = Visibility.Collapsed;
    }

    private void BufferSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_loading || _updatingBufferSlider) return;
        var index = (int)Math.Round(BufferSlider.Value);
        Apply(c => c with { BufferSizeSamples = FlexAsioConfig.ValidBufferSizes[index] });
        BufferValueText.Text = _config.BufferSizeSamples.ToString();
    }

    private void SetBufferSliderValue(int index)
    {
        _updatingBufferSlider = true;
        try
        {
            BufferSlider.Value = index;
            BufferValueText.Text = FlexAsioConfig.ValidBufferSizes[index].ToString();
        }
        finally
        {
            _updatingBufferSlider = false;
        }
    }
}
