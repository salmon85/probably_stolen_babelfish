using System;
using HarmonyLib;
using UnityEngine;

namespace BabelFish
{
    /// <summary>
    /// Some mods draw their interface with IMGUI (GUI.Label / GUI.Button / GUI.Box) instead of TextMeshPro.
    /// Station Economy's tablet alone issues about a thousand GUI.Label calls, and none of that text goes
    /// through TMP, so the TMP patches never see it. These patches rewrite the string argument on the way in.
    /// </summary>
    internal static class GuiText
    {
        internal static string Translate(string value)
        {
            TranslateRuntime runtime = TranslateRuntime.Instance;
            if (runtime == null || string.IsNullOrEmpty(value)) return value;
            try
            {
                return runtime.TranslateGui(value);
            }
            catch (Exception)
            {
                return value;
            }
        }

        internal static GUIContent Translate(GUIContent content)
        {
            if (content == null || string.IsNullOrEmpty(content.text)) return content;
            string translated = Translate(content.text);
            if (translated == content.text) return content;
            return new GUIContent(translated, content.image, content.tooltip);
        }
    }

    [HarmonyPatch(typeof(GUI), "Label", new Type[] { typeof(Rect), typeof(string) })]
    internal static class LabelTextPatch
    {
        private static void Prefix(ref string __1)
        {
            __1 = GuiText.Translate(__1);
        }
    }

    [HarmonyPatch(typeof(GUI), "Label", new Type[] { typeof(Rect), typeof(string), typeof(GUIStyle) })]
    internal static class LabelTextStylePatch
    {
        private static void Prefix(ref string __1)
        {
            __1 = GuiText.Translate(__1);
        }
    }

    [HarmonyPatch(typeof(GUI), "Label", new Type[] { typeof(Rect), typeof(GUIContent) })]
    internal static class LabelContentPatch
    {
        private static void Prefix(ref GUIContent __1)
        {
            __1 = GuiText.Translate(__1);
        }
    }

    [HarmonyPatch(typeof(GUI), "Label", new Type[] { typeof(Rect), typeof(GUIContent), typeof(GUIStyle) })]
    internal static class LabelContentStylePatch
    {
        private static void Prefix(ref GUIContent __1)
        {
            __1 = GuiText.Translate(__1);
        }
    }

    [HarmonyPatch(typeof(GUI), "Button", new Type[] { typeof(Rect), typeof(string) })]
    internal static class ButtonTextPatch
    {
        private static void Prefix(ref string __1)
        {
            __1 = GuiText.Translate(__1);
        }
    }

    [HarmonyPatch(typeof(GUI), "Button", new Type[] { typeof(Rect), typeof(string), typeof(GUIStyle) })]
    internal static class ButtonTextStylePatch
    {
        private static void Prefix(ref string __1)
        {
            __1 = GuiText.Translate(__1);
        }
    }

    [HarmonyPatch(typeof(GUI), "Button", new Type[] { typeof(Rect), typeof(GUIContent) })]
    internal static class ButtonContentPatch
    {
        private static void Prefix(ref GUIContent __1)
        {
            __1 = GuiText.Translate(__1);
        }
    }

    [HarmonyPatch(typeof(GUI), "Button", new Type[] { typeof(Rect), typeof(GUIContent), typeof(GUIStyle) })]
    internal static class ButtonContentStylePatch
    {
        private static void Prefix(ref GUIContent __1)
        {
            __1 = GuiText.Translate(__1);
        }
    }

    [HarmonyPatch(typeof(GUI), "Box", new Type[] { typeof(Rect), typeof(string) })]
    internal static class BoxTextPatch
    {
        private static void Prefix(ref string __1)
        {
            __1 = GuiText.Translate(__1);
        }
    }

    [HarmonyPatch(typeof(GUI), "Box", new Type[] { typeof(Rect), typeof(string), typeof(GUIStyle) })]
    internal static class BoxTextStylePatch
    {
        private static void Prefix(ref string __1)
        {
            __1 = GuiText.Translate(__1);
        }
    }
}
