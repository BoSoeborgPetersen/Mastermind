// Minimal replacements for the WinUI types used by the view models.

namespace Windows.UI
{
    public readonly record struct Color(string Name);
}

namespace Microsoft.UI.Xaml.Media
{
    public class SolidColorBrush(Color color)
    {
        public Color Color { get; } = color;
    }
}

namespace CommunityToolkit.WinUI.Helpers
{
    public static class ColorHelper
    {
        public static Color ToColor(this string name) => new(name);
    }
}
