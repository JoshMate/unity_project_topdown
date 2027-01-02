using UnityEngine;

/// <summary>Character info page for the player's skills. Placeholder until skills exist.</summary>
public class F_GUI_CharacterTab_Skills : F_GUI_CharacterTab
{
    [Header("Constants Private")]
    private const string skillsTabEmptyMessage = "No skills yet";

    protected override void BuildContent(RectTransform contentRect)
    {
        CreateMessage(contentRect, skillsTabEmptyMessage);
    }
}
