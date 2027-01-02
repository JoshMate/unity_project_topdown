using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Shows the shared tooltip while the pointer is over a GUI element. Add one to any element with <see cref="Add"/>.</summary>
public class F_GUI_TooltipTrigger : MonoBehaviour
{
    [Header("Privates")]
    private Func<List<F_ItemTooltipDetail>> tooltipGetDetails;

    /// <summary>The tooltip's heading.</summary>
    public string Title { get; private set; }

    /// <summary>The text under the heading.</summary>
    public string Description { get; private set; }

    /// <summary>Makes an element show a tooltip when hovered.</summary>
    /// <param name="elementRect">The element to hover; it must not have a graphic of its own, as an invisible one is added to catch the pointer.</param>
    /// <param name="title">The tooltip's heading.</param>
    /// <param name="description">The text under the heading.</param>
    /// <param name="getDetails">Returns the lines to list; called every frame while hovered, so they stay up to date.</param>
    public static void Add(RectTransform elementRect, string title, string description, Func<List<F_ItemTooltipDetail>> getDetails)
    {
        F_Utility_Helper_Gui.AddImage(elementRect, F_Utility_Config_Gui.cfgGuiColourInvisible, true);
        F_GUI_TooltipTrigger tooltipTrigger = elementRect.gameObject.AddComponent<F_GUI_TooltipTrigger>();
        tooltipTrigger.Title = title;
        tooltipTrigger.Description = description;
        tooltipTrigger.tooltipGetDetails = getDetails;
    }

    /// <summary>Returns the current lines to list under the description.</summary>
    public List<F_ItemTooltipDetail> GetDetails() => tooltipGetDetails();
}
