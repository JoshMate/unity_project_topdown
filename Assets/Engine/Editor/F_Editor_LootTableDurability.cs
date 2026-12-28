using UnityEditor;
using UnityEngine;

/// <summary>Draws loot durability sliders directly under their header, without a foldout hiding them.</summary>
[CustomPropertyDrawer(typeof(F_LootTable_Durability))]
public sealed class F_Editor_LootTableDurability : PropertyDrawer
{
    /// <summary>Draws every durability slider in order.</summary>
    public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
    {
        SerializedProperty endProperty = property.GetEndProperty();
        SerializedProperty childProperty = property.Copy();
        for (bool enterChildren = true; childProperty.NextVisible(enterChildren) && !SerializedProperty.EqualContents(childProperty, endProperty); enterChildren = false)
        {
            position.height = EditorGUI.GetPropertyHeight(childProperty, true);
            EditorGUI.PropertyField(position, childProperty, true);
            position.y += position.height + EditorGUIUtility.standardVerticalSpacing;
        }
    }

    /// <summary>Returns the combined height of every durability slider and header.</summary>
    public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
    {
        float totalHeight = 0f;
        SerializedProperty endProperty = property.GetEndProperty();
        SerializedProperty childProperty = property.Copy();
        for (bool enterChildren = true; childProperty.NextVisible(enterChildren) && !SerializedProperty.EqualContents(childProperty, endProperty); enterChildren = false)
        {
            totalHeight += EditorGUI.GetPropertyHeight(childProperty, true) + EditorGUIUtility.standardVerticalSpacing;
        }

        return totalHeight;
    }
}
