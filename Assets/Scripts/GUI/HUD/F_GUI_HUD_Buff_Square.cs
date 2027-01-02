using TMPro;
using UnityEngine;

/// <summary>One buff on the HUD or character screen: a square coloured by polarity with its icon, stack count (top right) and time left (underneath).</summary>
public class F_GUI_HUD_Buff_Square : MonoBehaviour
{
    [Header("Constants Private")]
    private const float squareSize = F_Utility_Config_Gui.cfgGuiIconSizeMedium;
    private const float squareTimerHeight = 20f;
    private const float squareTimerFontSize = F_Utility_Config_Gui.cfgGuiFontSizeBody;
    private const float squareStackSize = 20f;
    private const float squareStackFontSize = F_Utility_Config_Gui.cfgGuiFontSizeSmall;
    private const int squareStackHiddenCount = 1;
    private const int squareSecondsPerMinute = 60;
    private const string squareTimerMinutesFormat = "{0}:{1:00}";
    private const string squareColourName = "Square";
    private const string squareStackName = "Stacks";
    private const string squareTimerName = "Timer";
    private const string squareTextSuffix = "_Text";

    [Header("Privates")]
    private static readonly Vector2 squareAnchorTopLeft = new Vector2(0f, 1f);
    private F_GUI_BuffIcon squareBuffIcon;
    private TextMeshProUGUI squareStackText;
    private TextMeshProUGUI squareTimerText;
    private int squareShownStacks = -1;
    private int squareShownSeconds = -1;

    /// <summary>Size of the square including the timer underneath.</summary>
    public static Vector2 SquareTotalSize => new Vector2(squareSize, squareSize + squareTimerHeight);

    /// <summary>The buff this square is showing, or null while it is hidden.</summary>
    public F_Buff_Active ShownBuff { get; private set; }

    private void Awake()
    {
        RectTransform colourRect = F_Utility_Helper_Gui.CreateRect(squareColourName, transform);
        F_Utility_Helper_Gui.PlaceRect(colourRect, squareAnchorTopLeft, Vector2.zero, Vector2.one * squareSize);
        squareBuffIcon = colourRect.gameObject.AddComponent<F_GUI_BuffIcon>();

        squareStackText = CreateLabel(squareStackName, colourRect, Vector2.one, new Vector2(squareStackSize, squareStackSize), squareStackFontSize);
        squareTimerText = CreateLabel(squareTimerName, transform, Vector2.zero, new Vector2(squareSize, squareTimerHeight), squareTimerFontSize);
    }

    /// <summary>Shows a buff, or hides the square when there is none.</summary>
    /// <param name="activeBuff">The buff to show, or null.</param>
    public void Refresh(F_Buff_Active activeBuff)
    {
        ShownBuff = activeBuff;
        bool hasBuff = activeBuff != null;
        if (gameObject.activeSelf != hasBuff)
        {
            gameObject.SetActive(hasBuff);
        }

        if (!hasBuff)
        {
            return;
        }

        F_Buff buff = activeBuff.Definition;
        squareBuffIcon.Refresh(buff);

        squareStackText.transform.parent.gameObject.SetActive(activeBuff.Stacks > squareStackHiddenCount);
        if (squareShownStacks != activeBuff.Stacks)
        {
            squareShownStacks = activeBuff.Stacks;
            squareStackText.text = squareShownStacks.ToString();
        }

        squareTimerText.transform.parent.gameObject.SetActive(!buff.buffFeatureIsInfiniteDuration);
        int secondsLeft = Mathf.CeilToInt(activeBuff.TimeLeft);
        if (squareShownSeconds != secondsLeft)
        {
            squareShownSeconds = secondsLeft;
            squareTimerText.text = FormatSeconds(secondsLeft);
        }
    }

    // Text on a dark backing, so it stays readable over any icon or ground colour
    private static TextMeshProUGUI CreateLabel(string labelName, Transform parent, Vector2 anchor, Vector2 size, float fontSize)
    {
        RectTransform backingRect = F_Utility_Helper_Gui.CreateRect(labelName, parent);
        F_Utility_Helper_Gui.PlaceRect(backingRect, anchor, Vector2.zero, size);
        F_Utility_Helper_Gui.AddImage(backingRect, F_Utility_Config_Gui.cfgGuiColourPanelFill, false);
        TextMeshProUGUI labelText = F_Utility_Helper_Gui.CreateText(labelName + squareTextSuffix, backingRect, string.Empty, fontSize, TextAlignmentOptions.Center);
        labelText.overflowMode = TextOverflowModes.Overflow;
        F_Utility_Helper_Gui.StretchRect(labelText.rectTransform);
        return labelText;
    }

    private static string FormatSeconds(int totalSeconds)
    {
        return totalSeconds < squareSecondsPerMinute
            ? totalSeconds.ToString()
            : string.Format(squareTimerMinutesFormat, totalSeconds / squareSecondsPerMinute, totalSeconds % squareSecondsPerMinute);
    }
}
