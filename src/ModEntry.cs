using UnityEngine;

namespace BabelFish
{
    public sealed class ModEntry : IMod
    {
        private GameObject host;

        internal static ModLog Log;

        internal static ConfigEntry<bool> Enabled;

        internal static ConfigEntry<bool> SkipInputs;

        internal static ConfigEntry<string> TargetLanguage;

        internal static ConfigEntry<bool> Diagnostics;

        public void Init(ModManifest manifest)
        {
            Log = new ModLog(manifest);
            ModConfig config = ModConfig.For("babelfish");
            Enabled = config.Define("Enabled", true, "Translation",
                () => "Translate foreign text with Google",
                () => "Translates text whose writing system does not match the game language, everywhere it appears in the interface. Results are cached on disk so text is only sent to Google once per language.",
                false);
            SkipInputs = config.Define("SkipInputs", true, "Translation",
                () => "Leave text fields alone",
                () => "Do not translate text shown inside input fields, such as names you typed in yourself.",
                false);
            TargetLanguage = config.Define("TargetLanguage", "auto", "Translation",
                () => "Target language (auto = game language)",
                null,
                () => "Language code to translate into, for example en, zh-CN or ja. Leave as auto to follow the game language. Setting this also means the mod never asks the game for its locale.",
                false);
            Diagnostics = config.Define("Diagnostics", false, "Translation",
                () => "Log skipped text (troubleshooting)",
                () => "Writes a line to the log for every piece of text the mod decides not to translate, with the reason. Only useful when reporting text that stays untranslated.",
                false);
        }

        public void OnEnable()
        {
            host = new GameObject("AutoTranslate");
            Object.DontDestroyOnLoad(host);
            host.AddComponent<TranslateRuntime>();
        }

        public void OnDisable()
        {
            if (TranslateRuntime.Instance != null)
            {
                TranslateRuntime.Instance.Cleanup();
            }
            if (host != null)
            {
                Object.Destroy(host);
            }
        }
    }
}
