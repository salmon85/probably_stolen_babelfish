using System;
using HarmonyLib;
using TMPro;

namespace BabelFish
{
    /// <summary>
    /// Every UI string in this game ends up in a TMP_Text: the `text` setter and TMP_Text.SetText(string, bool)
    /// are the two ways it gets there, so patching both catches generated UI, tooltips, item text and the
    /// localization-driven labels. Nothing is stored: only the string handed to TMP is rewritten.
    /// </summary>
    [HarmonyPatch(typeof(TMP_Text), "set_text")]
    internal static class TextSetterPatch
    {
        private static void Prefix(TMP_Text __instance, ref string __0)
        {
            TranslateRuntime runtime = TranslateRuntime.Instance;
            if (runtime == null) return;
            try
            {
                __0 = runtime.Translate(__instance, __0);
            }
            catch (Exception)
            {
                // Never let translation break the caller's text assignment.
            }
        }
    }

    [HarmonyPatch(typeof(TMP_Text), "SetText", new Type[] { typeof(string), typeof(bool) })]
    internal static class SetTextPatch
    {
        private static void Prefix(TMP_Text __instance, ref string __0)
        {
            TranslateRuntime runtime = TranslateRuntime.Instance;
            if (runtime == null) return;
            try
            {
                __0 = runtime.Translate(__instance, __0);
            }
            catch (Exception)
            {
            }
        }
    }

    /// <summary>
    /// Formatted readouts (scores, money, generated report lines) go through SetText(string, float…),
    /// which writes the backing array directly and never touches the property. Every shorter numeric
    /// overload chains into this eight-argument one, so it is the only one that needs patching; the
    /// `{0}` tokens are preserved by FormatTokens.
    /// </summary>
    [HarmonyPatch(typeof(TMP_Text), "SetText", new Type[]
    {
        typeof(string), typeof(float), typeof(float), typeof(float), typeof(float),
        typeof(float), typeof(float), typeof(float), typeof(float)
    })]
    internal static class SetTextFormattedPatch
    {
        private static void Prefix(TMP_Text __instance, ref string __0)
        {
            TranslateRuntime runtime = TranslateRuntime.Instance;
            if (runtime == null) return;
            try
            {
                __0 = runtime.TranslateFormatted(__instance, __0);
            }
            catch (Exception)
            {
            }
        }
    }
}
