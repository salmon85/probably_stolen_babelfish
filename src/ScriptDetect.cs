namespace BabelFish
{
    internal enum Script
    {
        None,
        Latin,
        Han,
        Japanese,
        Korean,
        Cyrillic
    }

    /// <summary>
    /// Cheap writing-system detection: decides whether a string is worth sending to the translator.
    /// Only pure C#, so it can be exercised by the offline test project.
    /// </summary>
    internal static class ScriptDetect
    {
        internal static Script Target(string localeCode)
        {
            string code = (localeCode ?? "en").Trim().ToLowerInvariant().Replace('_', '-');
            if (code.StartsWith("zh")) return Script.Han;
            if (code.StartsWith("ja")) return Script.Japanese;
            if (code.StartsWith("ko")) return Script.Korean;
            if (code.StartsWith("ru") || code.StartsWith("uk") || code.StartsWith("be") ||
                code.StartsWith("bg") || code.StartsWith("sr") || code.StartsWith("mk"))
            {
                return Script.Cyrillic;
            }
            return Script.Latin;
        }

        internal static Script Of(char c)
        {
            if (c < 128)
            {
                return (c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z') ? Script.Latin : Script.None;
            }
            if (c >= 0x00C0 && c <= 0x024F) return Script.Latin;
            if ((c >= 0x3400 && c <= 0x4DBF) || (c >= 0x4E00 && c <= 0x9FFF) ||
                (c >= 0xF900 && c <= 0xFAFF) || (c >= 0x20000 && c <= 0x2FFFF)) return Script.Han;
            if ((c >= 0x3040 && c <= 0x30FF) || (c >= 0x31F0 && c <= 0x31FF)) return Script.Japanese;
            if ((c >= 0x1100 && c <= 0x11FF) || (c >= 0x3130 && c <= 0x318F) ||
                (c >= 0xAC00 && c <= 0xD7AF)) return Script.Korean;
            if (c >= 0x0400 && c <= 0x052F) return Script.Cyrillic;
            return Script.None;
        }

        /// <summary>Fast pre-check used on every text assignment: is there anything at all in a foreign script?</summary>
        internal static bool MightBeForeign(string text, Script target)
        {
            if (text == null || text.Length == 0) return false;
            if (target == Script.Latin)
            {
                for (int i = 0; i < text.Length; i++)
                {
                    char c = text[i];
                    if (c > 127 && Of(c) != Script.Latin) return true;
                }
                return false;
            }
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if (char.IsLetter(c) && Of(c) != target) return true;
            }
            return false;
        }

        /// <summary>True when a text run carries at least two letters and one of them is in a foreign script.</summary>
        internal static bool NeedsTranslation(string text, Script target)
        {
            if (string.IsNullOrEmpty(text)) return false;
            int letters = 0;
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if (!char.IsLetter(c)) continue;
                letters++;
                if (Of(c) != target && letters >= 2) return true;
            }
            return false;
        }
    }
}
