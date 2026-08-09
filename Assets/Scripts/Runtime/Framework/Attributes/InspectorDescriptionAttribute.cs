using System;
using UnityEngine;

public enum DescriptionStyle
{
    Subtle,     // Italic text (less prominent)
    Prominent   // Colored background banner box (more prominent)
}

[AttributeUsage(AttributeTargets.Field, AllowMultiple = false, Inherited = true)]
public class InspectorDescriptionAttribute : PropertyAttribute
{
    public string Text { get; }
    public DescriptionStyle Style { get; }
    public Color TextColor { get; }

    /// <param name="text">The description string to display.</param>
    /// <param name="style">Subtle (text only) or Prominent (banner box).</param>
    /// <param name="r">Red (0.0 to 1.0)</param>
    /// <param name="g">Green (0.0 to 1.0)</param>
    /// <param name="b">Blue (0.0 to 1.0)</param>
    public InspectorDescriptionAttribute(string text, DescriptionStyle style = DescriptionStyle.Subtle, float r = 0.7f, float g = 0.7f, float b = 0.7f)
    {
        Text = text;
        Style = style;
        TextColor = new Color(r, g, b, 1f);
    }

    /// <param name="text">The description string to display.</param>
    /// <param name="style">Subtle (text only) or Prominent (banner box).</param>
    /// <param name="hexColor">Hex color code string (e.g., "#FF9900" or "yellow").</param>
    public InspectorDescriptionAttribute(string text, DescriptionStyle style, string hexColor)
    {
        Text = text;
        Style = style;

        if (ColorUtility.TryParseHtmlString(hexColor, out Color parsedColor))
        {
            TextColor = parsedColor;
        }
        else
        {
            TextColor = Color.gray;
        }
    }
}