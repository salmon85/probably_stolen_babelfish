using System;

namespace BabelFish
{
    internal enum Script
    {
        None,
        Latin,
        Han,
        Japanese,
        Korean,
        Cyrillic,
        Greek,
        Armenian,
        Hebrew,
        Arabic,
        Devanagari,
        Bengali,
        Gurmukhi,
        Gujarati,
        Tamil,
        Telugu,
        Kannada,
        Malayalam,
        Sinhala,
        Thai,
        Lao,
        Myanmar,
        Georgian,
        Khmer,
        Ethiopic,
        Other
    }

    /// <summary>
    /// Cheap writing-system detection: decides whether a string is worth sending to the translator.
    /// Only pure C#, so it can be exercised by the offline test project.
    ///
    /// The target script comes from the language code the game reports, so a locale added by another mod
    /// works without any table here knowing about that mod: only its script has to be recognised, which
    /// is what keeps text that is already in the target language from being sent to Google.
    /// </summary>
    internal static class ScriptDetect
    {
        internal static Script Target(string localeCode)
        {
            string code = (localeCode ?? "en").Trim().ToLowerInvariant().Replace('_', '-');
            int dash = code.IndexOf('-');
            if (dash > 0) code = code.Substring(0, dash);

            switch (code)
            {
                case "zh": return Script.Han;
                case "ja": return Script.Japanese;
                case "ko": return Script.Korean;

                case "ru": case "uk": case "be": case "bg": case "sr": case "mk":
                case "kk": case "ky": case "tg": case "mn": case "tt": case "ba":
                case "cv": case "ce": case "os": case "ab":
                    return Script.Cyrillic;

                case "el": return Script.Greek;
                case "hy": return Script.Armenian;
                case "he": case "yi": return Script.Hebrew;

                case "ar": case "fa": case "ur": case "ps": case "sd": case "ug": case "ckb":
                    return Script.Arabic;

                case "hi": case "mr": case "ne": case "sa": case "mai": case "bho": case "doi":
                    return Script.Devanagari;
                case "bn": case "as": return Script.Bengali;
                case "pa": return Script.Gurmukhi;
                case "gu": return Script.Gujarati;
                case "ta": return Script.Tamil;
                case "te": return Script.Telugu;
                case "kn": return Script.Kannada;
                case "ml": return Script.Malayalam;
                case "si": return Script.Sinhala;

                case "th": return Script.Thai;
                case "lo": return Script.Lao;
                case "my": return Script.Myanmar;
                case "ka": return Script.Georgian;
                case "km": return Script.Khmer;
                case "am": case "ti": return Script.Ethiopic;

                default: return Script.Latin;
            }
        }

        internal static Script Of(char c)
        {
            if (c < 128)
            {
                return (c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z') ? Script.Latin : Script.None;
            }

            if ((c >= 0x00C0 && c <= 0x024F) || (c >= 0x1E00 && c <= 0x1EFF) ||
                (c >= 0x2C60 && c <= 0x2C7F) || (c >= 0xA720 && c <= 0xA7FF)) return Script.Latin;

            if ((c >= 0x0370 && c <= 0x03FF) || (c >= 0x1F00 && c <= 0x1FFF)) return Script.Greek;

            if ((c >= 0x0400 && c <= 0x052F) || (c >= 0x2DE0 && c <= 0x2DFF) ||
                (c >= 0xA640 && c <= 0xA69F) || (c >= 0x1C80 && c <= 0x1C8F)) return Script.Cyrillic;

            if ((c >= 0x0530 && c <= 0x058F) || (c >= 0xFB13 && c <= 0xFB17)) return Script.Armenian;
            if ((c >= 0x0590 && c <= 0x05FF) || (c >= 0xFB1D && c <= 0xFB4F)) return Script.Hebrew;

            if ((c >= 0x0600 && c <= 0x06FF) || (c >= 0x0750 && c <= 0x077F) ||
                (c >= 0x08A0 && c <= 0x08FF) || (c >= 0xFB50 && c <= 0xFDFF) ||
                (c >= 0xFE70 && c <= 0xFEFF)) return Script.Arabic;

            if ((c >= 0x0900 && c <= 0x097F) || (c >= 0xA8E0 && c <= 0xA8FF)) return Script.Devanagari;
            if (c >= 0x0980 && c <= 0x09FF) return Script.Bengali;
            if (c >= 0x0A00 && c <= 0x0A7F) return Script.Gurmukhi;
            if (c >= 0x0A80 && c <= 0x0AFF) return Script.Gujarati;
            if (c >= 0x0B80 && c <= 0x0BFF) return Script.Tamil;
            if (c >= 0x0C00 && c <= 0x0C7F) return Script.Telugu;
            if (c >= 0x0C80 && c <= 0x0CFF) return Script.Kannada;
            if (c >= 0x0D00 && c <= 0x0D7F) return Script.Malayalam;
            if (c >= 0x0D80 && c <= 0x0DFF) return Script.Sinhala;

            if (c >= 0x0E00 && c <= 0x0E7F) return Script.Thai;
            if (c >= 0x0E80 && c <= 0x0EFF) return Script.Lao;

            if ((c >= 0x1000 && c <= 0x109F) || (c >= 0xAA60 && c <= 0xAA7F)) return Script.Myanmar;
            if ((c >= 0x10A0 && c <= 0x10FF) || (c >= 0x2D00 && c <= 0x2D2F)) return Script.Georgian;

            if ((c >= 0x1100 && c <= 0x11FF) || (c >= 0x3130 && c <= 0x318F) ||
                (c >= 0xA960 && c <= 0xA97F) || (c >= 0xAC00 && c <= 0xD7AF) ||
                (c >= 0xD7B0 && c <= 0xD7FF)) return Script.Korean;

            if ((c >= 0x1200 && c <= 0x139F) || (c >= 0x2D80 && c <= 0x2DDF) ||
                (c >= 0xAB00 && c <= 0xAB2F)) return Script.Ethiopic;

            if ((c >= 0x1780 && c <= 0x17FF) || (c >= 0x19E0 && c <= 0x19FF)) return Script.Khmer;

            if ((c >= 0x3040 && c <= 0x30FF) || (c >= 0x31F0 && c <= 0x31FF) ||
                (c >= 0x1B000 && c <= 0x1B16F)) return Script.Japanese;

            if ((c >= 0x2E80 && c <= 0x2EFF) || (c >= 0x3400 && c <= 0x4DBF) ||
                (c >= 0x4E00 && c <= 0x9FFF) || (c >= 0xF900 && c <= 0xFAFF) ||
                (c >= 0x20000 && c <= 0x2FA1F)) return Script.Han;

            return char.IsLetter(c) ? Script.Other : Script.None;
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
                    if (c < 128) continue;
                    if (char.IsLetter(c) && Of(c) != Script.Latin) return true;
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

        /// <summary>
        /// Identifiers are not prose: mod ids and keys such as readable_mod_menu or local.moduleforge would
        /// otherwise be sent to Google whenever the target language uses another script, and come back
        /// unchanged. No spaces, all ASCII, and at least one underscore or dot marks them as a key.
        /// </summary>
        internal static bool IsKeyLike(string text)
        {
            if (string.IsNullOrEmpty(text)) return false;
            bool keyish = false;
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if (c == '_' || c == '.')
                {
                    keyish = true;
                    continue;
                }
                if (c == ' ' || c == '\t' || c == '\n' || c == '\r') return false;
                if (c >= 128) return false;
            }
            return keyish;
        }

        /// <summary>
        /// Paths and URLs are copied, not read: a translated path is broken, and a translated URL is a
        /// 404. Read-only input fields are exactly where mods show them (Module Forge prints the export
        /// folder that way), so they have to be recognised before the text reaches the translator.
        /// </summary>
        internal static bool LooksLikePath(string text)
        {
            if (string.IsNullOrEmpty(text)) return false;
            string s = text.Trim().Trim('\u200b', '\u200c', '\u200d', '\ufeff');
            if (s.Length < 3) return false;

            // Windows separator, UNC prefix, or any drive-letter root.
            if (s.IndexOf('\\') >= 0) return true;
            if (s.Length >= 3 && char.IsLetter(s[0]) && s[1] == ':' && (s[2] == '/' || s[2] == '\\')) return true;
            // A URL: never prose, and its slashes would drag the whole sentence through the splitter.
            if (s.IndexOf("://", StringComparison.Ordinal) >= 0) return true;

            bool noSpace = true;
            int slashes = 0;
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                if (c == ' ') { noSpace = false; }
                else if (c == '/') { slashes++; }
            }

            // Unix absolute path with at least one segment: /home/user/file. A lone "/ 2" is prose.
            if (s[0] == '/' && slashes >= 2) return true;

            // Relative path or bare file name: no spaces, and either several separators or a known
            // extension. Text like "空间站经济 / Station Economy" stays prose because it has spaces.
            if (noSpace && slashes >= 2) return true;
            return noSpace && HasKnownFileExtension(s);
        }

        private static readonly string[] FileExtensions =
        {
            "json", "xml", "csv", "txt", "log", "ini", "cfg", "conf", "yaml", "yml", "toml", "md",
            "png", "jpg", "jpeg", "bmp", "gif", "tga", "dds", "psd", "wav", "ogg", "mp3", "flac",
            "dll", "exe", "so", "dylib", "bin", "dat", "es3", "zip", "rar", "7z", "unity", "asset",
            "prefab", "mat", "anim", "controller", "bundle", "pak", "sav", "bak", "lua", "cs", "url", "lnk"
        };

        private static bool HasKnownFileExtension(string s)
        {
            int dot = s.LastIndexOf('.');
            if (dot <= 0 || dot == s.Length - 1) return false;
            string ext = s.Substring(dot + 1);
            if (ext.Length > 7) return false;
            for (int i = 0; i < ext.Length; i++)
            {
                char c = ext[i];
                if (!((c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9'))) return false;
            }
            foreach (string known in FileExtensions)
            {
                if (string.Equals(ext, known, StringComparison.OrdinalIgnoreCase)) return true;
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
