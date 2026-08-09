using UnityEditor;
using UnityEngine;

[CustomPropertyDrawer(typeof(InspectorDescriptionAttribute), true)]
public class DescriptionDrawer : PropertyDrawer
{
    private static GUIStyle subtleStyle;
    private static GUIStyle prominentStyle;

    private static GUIStyle GetSubtleStyle(Color textColor)
    {
        if (subtleStyle == null)
        {
            subtleStyle = new GUIStyle(EditorStyles.miniLabel)
            {
                fontStyle = FontStyle.Italic,
                wordWrap = true
            };
        }
        subtleStyle.normal.textColor = textColor;
        return subtleStyle;
    }

    private static GUIStyle GetProminentStyle(Color textColor)
    {
        if (prominentStyle == null)
        {
            prominentStyle = new GUIStyle(EditorStyles.helpBox)
            {
                fontSize = 11,
                fontStyle = FontStyle.Bold,
                wordWrap = true,
                padding = new RectOffset(8, 8, 6, 6)
            };
        }
        prominentStyle.normal.textColor = textColor;
        return prominentStyle;
    }

    private bool IsFirstArrayElement(SerializedProperty property) => property.propertyPath.EndsWith(".Array.data[0]");
    private bool IsArrayElement(SerializedProperty property) => property.propertyPath.EndsWith("]");

    public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
    {
        InspectorDescriptionAttribute desc = (InspectorDescriptionAttribute)attribute;

        // 1. Array elements that are NOT index 0 -> render normally
        if (IsArrayElement(property) && !IsFirstArrayElement(property))
        {
            EditorGUI.PropertyField(position, property, label, true);
            return;
        }

        // 2. Render Description (for single fields OR Array index 0)
        float width = position.width;
        GUIContent descContent = new GUIContent(desc.Text);
        GUIStyle currentStyle = desc.Style == DescriptionStyle.Prominent
            ? GetProminentStyle(desc.TextColor)
            : GetSubtleStyle(desc.TextColor);

        float descHeight = currentStyle.CalcHeight(descContent, width);
        Rect descRect = new Rect(position.x, position.y, width, descHeight);

        // Prominent mode optional background tinting
        if (desc.Style == DescriptionStyle.Prominent)
        {
            Color originalBg = GUI.backgroundColor;
            GUI.backgroundColor = new Color(desc.TextColor.r, desc.TextColor.g, desc.TextColor.b, 0.15f);
            EditorGUI.LabelField(descRect, descContent, currentStyle);
            GUI.backgroundColor = originalBg;
        }
        else
        {
            EditorGUI.LabelField(descRect, descContent, currentStyle);
        }

        // 3. Render Field/Foldout below description
        float spacing = desc.Style == DescriptionStyle.Prominent ? 6f : 2f;
        Rect propertyRect = new Rect(
            position.x,
            position.y + descHeight + spacing,
            width,
            EditorGUI.GetPropertyHeight(property, label, true)
        );

        EditorGUI.PropertyField(propertyRect, property, label, true);
    }

    public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
    {
        float baseHeight = EditorGUI.GetPropertyHeight(property, label, true);

        if (!IsArrayElement(property) || IsFirstArrayElement(property))
        {
            InspectorDescriptionAttribute desc = (InspectorDescriptionAttribute)attribute;
            float width = EditorGUIUtility.currentViewWidth - 40f;
            if (width <= 100f) width = 300f;

            GUIContent descContent = new GUIContent(desc.Text);
            GUIStyle currentStyle = desc.Style == DescriptionStyle.Prominent
                ? GetProminentStyle(desc.TextColor)
                : GetSubtleStyle(desc.TextColor);

            float descHeight = currentStyle.CalcHeight(descContent, width);
            float spacing = desc.Style == DescriptionStyle.Prominent ? 6f : 2f;

            return baseHeight + descHeight + spacing;
        }

        return baseHeight;
    }
}