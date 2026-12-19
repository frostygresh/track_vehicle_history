using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Media;
using System;
using System.Globalization;
using Windows.UI;

namespace Track_Vechicle_History.Converters
{
    /// <summary>
    /// Utility helpers for parsing hex color strings into WinUI <see cref="Color"/> and <see cref="SolidColorBrush"/> instances.
    /// </summary>
    public static class UiColorHelper
    {
        /// <summary>
        /// Parses a 6-digit RGB hex string (with or without leading <c>#</c>) into a <see cref="Color"/> with the requested opacity.
        /// </summary>
        /// <param name="hex">The hex color string (e.g., <c>"#2563EB"</c>).</param>
        /// <param name="alpha">Alpha channel value from <c>0</c> (transparent) to <c>255</c> (opaque).</param>
        /// <returns>The parsed <see cref="Color"/>, or a fallback blue if parsing fails.</returns>
        public static Color FromHex(string? hex, byte alpha = 255)
        {
            if (string.IsNullOrWhiteSpace(hex))
            {
                return Color.FromArgb(alpha, 37, 99, 235);
            }

            // Strip whitespace and leading '#' then parse R, G, B byte pairs directly from spans.
            string clean = hex.Trim().TrimStart('#');
            if (clean.Length == 6 &&
                byte.TryParse(clean.AsSpan(0, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out byte r) &&
                byte.TryParse(clean.AsSpan(2, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out byte g) &&
                byte.TryParse(clean.AsSpan(4, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out byte b))
            {
                return Color.FromArgb(alpha, r, g, b);
            }

            return Colors.DodgerBlue;
        }

        /// <summary>
        /// Creates a <see cref="SolidColorBrush"/> from a hex color string and optional alpha channel.
        /// Useful for creating both solid accent stripes (alpha 255) and subtle tinted pill backgrounds (e.g., alpha 28).
        /// </summary>
        /// <param name="hex">The 6-digit RGB hex color string.</param>
        /// <param name="alpha">Alpha channel value from <c>0</c> to <c>255</c>.</param>
        /// <returns>A configured <see cref="SolidColorBrush"/>.</returns>
        public static SolidColorBrush BrushFromHex(string? hex, byte alpha = 255)
        {
            return new SolidColorBrush(FromHex(hex, alpha));
        }
    }

    /// <summary>
    /// XAML value converter that maps a non-empty string to <see cref="Visibility.Visible"/> and blank/null strings to <see cref="Visibility.Collapsed"/>.
    /// Pass <c>"Invert"</c> as the converter parameter to reverse the result.
    /// </summary>
    public sealed class StringToVisibilityConverter : IValueConverter
    {
        /// <inheritdoc />
        public object Convert(object value, Type targetType, object parameter, string language)
        {
            bool hasText = value is string s && !string.IsNullOrWhiteSpace(s);
            bool invert = string.Equals(parameter as string, "Invert", StringComparison.OrdinalIgnoreCase);
            return (hasText ^ invert) ? Visibility.Visible : Visibility.Collapsed;
        }

        /// <inheritdoc />
        public object ConvertBack(object value, Type targetType, object parameter, string language)
            => throw new NotSupportedException();
    }

    /// <summary>
    /// XAML value converter that converts a hex color string into a <see cref="SolidColorBrush"/>.
    /// An optional byte string converter parameter (e.g., <c>"32"</c>) controls the brush opacity.
    /// </summary>
    public sealed class HexToBrushConverter : IValueConverter
    {
        /// <inheritdoc />
        public object Convert(object value, Type targetType, object parameter, string language)
        {
            byte alpha = 255;
            if (parameter is string alphaStr && byte.TryParse(alphaStr, out byte parsed))
            {
                alpha = parsed;
            }

            return UiColorHelper.BrushFromHex(value as string, alpha);
        }

        /// <inheritdoc />
        public object ConvertBack(object value, Type targetType, object parameter, string language)
            => throw new NotSupportedException();
    }
}
