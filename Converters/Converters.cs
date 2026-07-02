using System.Globalization;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;

namespace SoundMgr.Converters;

[ValueConversion(typeof(bool), typeof(Visibility))]
public class BoolToVisibilityConverter : IValueConverter
{
    public object Convert(object value, Type t, object p, CultureInfo c)
        => value is true ? Visibility.Visible : Visibility.Collapsed;
    public object ConvertBack(object value, Type t, object p, CultureInfo c)
        => value is Visibility.Visible;
}

[ValueConversion(typeof(bool), typeof(Visibility))]
public class InverseBoolToVisibilityConverter : IValueConverter
{
    public object Convert(object value, Type t, object p, CultureInfo c)
        => value is true ? Visibility.Collapsed : Visibility.Visible;
    public object ConvertBack(object value, Type t, object p, CultureInfo c)
        => value is Visibility.Collapsed;
}

[ValueConversion(typeof(bool), typeof(string))]
public class MuteButtonTextConverter : IValueConverter
{
    public object Convert(object value, Type t, object p, CultureInfo c)
        => value is true ? "🔇" : "🔊";
    public object ConvertBack(object value, Type t, object p, CultureInfo c)
        => Binding.DoNothing;
}

[ValueConversion(typeof(float), typeof(string))]
public class VolumePercentConverter : IValueConverter
{
    public object Convert(object value, Type t, object p, CultureInfo c)
        => value is float f ? $"{(int)(f * 100)}%" : "0%";
    public object ConvertBack(object value, Type t, object p, CultureInfo c)
        => Binding.DoNothing;
}

[ValueConversion(typeof(float), typeof(double))]
public class PeakToWidthConverter : IValueConverter
{
    public object Convert(object value, Type t, object p, CultureInfo c)
    {
        double maxWidth = p is string s && double.TryParse(s, out var w) ? w : 200.0;
        return value is float f ? Math.Clamp(f, 0, 1) * maxWidth : 0.0;
    }
    public object ConvertBack(object value, Type t, object p, CultureInfo c) => 0f;
}

[ValueConversion(typeof(float), typeof(Brush))]
public class PeakColorConverter : IValueConverter
{
    public object Convert(object value, Type t, object p, CultureInfo c)
    {
        float peak = value is float f ? f : 0;
        return peak switch
        {
            > 0.85f => new SolidColorBrush(Color.FromRgb(244, 67, 54)),   
            > 0.6f  => new SolidColorBrush(Color.FromRgb(255, 193, 7)),   
            _       => new SolidColorBrush(Color.FromRgb(76, 175, 80)),   
        };
    }
    public object ConvertBack(object value, Type t, object p, CultureInfo c) => 0f;
}

[ValueConversion(typeof(bool), typeof(string))]
public class DefaultLabelConverter : IValueConverter
{
    public object Convert(object value, Type t, object p, CultureInfo c)
        => value is true ? "★ Default" : "Set Default";
    public object ConvertBack(object value, Type t, object p, CultureInfo c) => Binding.DoNothing;
}

[ValueConversion(typeof(bool), typeof(string))]
public class HfpModeConverter : IValueConverter
{
    public object Convert(object value, Type t, object p, CultureInfo c)
        => value is true ? "📞 Headset Mode (HFP+Mic)" : "🎵 Headphone Mode (A2DP)";
    public object ConvertBack(object value, Type t, object p, CultureInfo c) => Binding.DoNothing;
}

[ValueConversion(typeof(bool), typeof(bool))]
public class InverseBoolConverter : IValueConverter
{
    public object Convert(object value, Type t, object p, CultureInfo c) => value is not true;
    public object ConvertBack(object value, Type t, object p, CultureInfo c) => value is not true;
}

[ValueConversion(typeof(bool), typeof(string))]
public class GuardLabelConverter : IValueConverter
{
    public object Convert(object value, Type t, object p, CultureInfo c)
        => value is true ? "🔒 Guarded" : "🔓 Guard";
    public object ConvertBack(object value, Type t, object p, CultureInfo c) => Binding.DoNothing;
}
