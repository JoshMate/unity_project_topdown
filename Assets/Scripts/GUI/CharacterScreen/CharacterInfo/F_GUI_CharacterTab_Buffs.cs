using TMPro;
using UnityEngine;

/// <summary>Character info page showing the player's active buffs; hovering one shows its tooltip.</summary>
public class F_GUI_CharacterTab_Buffs : F_GUI_CharacterTab
{
    [Header("Constants Private")]
    private const int buffsTabColumnCount = 9;
    private const string buffsTabGridName = "Tab_BuffGrid";
    private const string buffsTabEmptyMessage = "No active buffs";

    [Header("Privates")]
    private F_GUI_BuffGrid buffsTabGrid;
    private TMP_Text buffsTabEmptyText;

    protected override void BuildContent(RectTransform contentRect)
    {
        buffsTabEmptyText = CreateMessage(contentRect, buffsTabEmptyMessage);
        buffsTabGrid = F_GUI_BuffGrid.Create(buffsTabGridName, contentRect, buffsTabColumnCount, false, true);
    }

    /// <summary>Updates the shown buffs.</summary>
    /// <param name="playerStats">The player to show.</param>
    public override void Refresh(F_PlayerStats playerStats)
    {
        int shownBuffCount = buffsTabGrid.Refresh(playerStats.CharacterBuffs);
        buffsTabEmptyText.gameObject.SetActive(shownBuffCount == 0);
    }
}
