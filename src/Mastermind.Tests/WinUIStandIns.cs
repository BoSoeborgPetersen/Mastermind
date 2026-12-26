// Minimal replacements for the WinUI types used by the view models.

namespace Microsoft.UI.Xaml.Media
{
    public record Brush(string Name);
}

namespace Microsoft.UI.Xaml.Markup
{
    public static class XamlBindingHelper
    {
        public static object ConvertValue(Type type, object value) => new Media.Brush((string)value);
    }
}
