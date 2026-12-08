using System;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.Networking;

namespace BabelFish
{
    /// <summary>
    /// Owns the translation cache, the Google request pump and the set of labels waiting for a translation.
    ///
    /// The language must NOT be read with LocalizationSettings.SelectedLocale (or ModHelper.GetCurrentLocale,
    /// which forwards to it): that getter ends in WaitForCompletion(), and calling it while addressables is still
    /// starting up corrupts the localization operation handles for the whole session — every string table then
    /// fails with "Attempting to use an invalid operation handle" and the menus built from those tables are empty.
    /// The language therefore arrives from SelectedLocaleChanged, with one late guarded fallback read.
    /// </summary>
    public sealed class TranslateRuntime : MonoBehaviour
    {
        internal static TranslateRuntime Instance;

        private const string ModId = "babelfish";

        private const string CacheFile = "translations-v1.json";

        private const int ChunkLimit = 900;

        /// <summary>Leave the UI alone while the engine is still booting.</summary>
        private const float WarmupSeconds = 2f;

        /// <summary>How long to wait for SelectedLocaleChanged before reading the locale the blocking way.</summary>
        private const float FallbackLocaleSeconds = 15f;

        private readonly TranslationCache cache = new TranslationCache();

        private readonly Dictionary<int, PendingLabel> waiting = new Dictionary<int, PendingLabel>();

        private UnityWebRequest request;

        private TranslationBatch batch;

        private string localeCode = "";

        private string targetLanguage = "en";

        private string pinnedLanguage;

        private Script targetScript = Script.Latin;

        private bool localeKnown;

        private bool subscribed;

        private bool fallbackTried;

        private bool loaded;

        private bool disposed;

        private bool dirty;

        private bool announcedSave;

        private bool identityWarned;

        private int identityBatches;

        private int diagnosticsBudget = 300;

        private int revision;

        private int appliedRevision = -1;

        private float nextFallbackCheck;

        private float nextRequest;

        private float nextSave;

        private static ModLog Log
        {
            get { return ModEntry.Log; }
        }

        private void Awake()
        {
            Instance = this;
            LoadCache();
            ReadPinnedLanguage();
            Subscribe();
            if (pinnedLanguage != null)
            {
                ApplyLanguage(pinnedLanguage, "config");
            }
        }

        private void Update()
        {
            if (disposed) return;
            try
            {
                float now = Time.realtimeSinceStartup;
                if (now >= nextFallbackCheck)
                {
                    nextFallbackCheck = now + 1f;
                    TryFallbackLocale(now);
                }
                TickRequest();
                if (appliedRevision != revision)
                {
                    appliedRevision = revision;
                    Reapply();
                }
                if (dirty && now >= nextSave)
                {
                    SaveCache();
                }
            }
            catch (Exception ex)
            {
                Log?.Warning("Update failed: " + ex.Message);
            }
        }

        /// <summary>Called from the TMP text patches. Returns the text to actually display.</summary>
        internal string Translate(TMP_Text label, string value)
        {
            return TranslateText(label, value, false);
        }

        /// <summary>
        /// Called for TMP_Text.SetText(string, float…), which substitutes `{0}`…`{8}` itself. The
        /// format string is translated a run at a time around those tokens instead of whole.
        /// </summary>
        internal string TranslateFormatted(TMP_Text label, string value)
        {
            return TranslateText(label, value, true);
        }

        private string TranslateText(TMP_Text label, string value, bool formatted)
        {
            if (disposed || !localeKnown) return Skip("not-ready", value);
            if (string.IsNullOrEmpty(value) || value.Length < 2 || value.Length > 60000) return Skip("length", value);
            if (ModEntry.Enabled == null || !ModEntry.Enabled.Value) return Skip("disabled", value);
            if (Time.realtimeSinceStartup < WarmupSeconds) return Skip("warmup", value);
            if (ScriptDetect.LooksLikePath(value)) return Skip("path", value);
            if (!ScriptDetect.MightBeForeign(value, targetScript)) return Skip("script", value);
            if (ModEntry.SkipInputs != null && ModEntry.SkipInputs.Value && IsEditableInput(label)) return Skip("input", value);

            MissingFlag flag = new MissingFlag();
            string result = formatted
                ? RichText.Translate(value, run => FormatTokens.Translate(run, text => TranslateRun(text, flag)))
                : RichText.Translate(value, run => TranslateRun(run, flag));
            if (flag.Value)
            {
                Remember(label, value);
                return value;
            }
            return result;
        }

        /// <summary>Diagnostics hook: records why a string was passed through untouched.</summary>
        private string Skip(string reason, string value)
        {
            if (ModEntry.Diagnostics == null || !ModEntry.Diagnostics.Value) return value;
            if (diagnosticsBudget <= 0) return value;
            diagnosticsBudget--;
            Log?.Log("skip(" + reason + ") " + Shorten(value));
            return value;
        }

        private static string Shorten(string text)
        {
            if (text == null) return "null";
            string flat = text.Replace("\r", "\\r").Replace("\n", "\\n");
            return flat.Length <= 90 ? flat : flat.Substring(0, 90) + "...";
        }

        private string TranslateRun(string run, MissingFlag flag)
        {
            if (run.Length == 0) return run;
            int start = 0;
            int end = run.Length;
            while (start < end && char.IsWhiteSpace(run[start])) start++;
            while (end > start && char.IsWhiteSpace(run[end - 1])) end--;
            if (end - start < 2) return run;

            string core = run.Substring(start, end - start);
            if (!ScriptDetect.NeedsTranslation(core, targetScript)) return run;
            if (ScriptDetect.IsKeyLike(core)) return run;

            string translated = TranslateCore(core, flag);
            if (translated == null || translated == core) return run;
            return run.Substring(0, start) + Escape(translated) + run.Substring(end);
        }

        private string TranslateCore(string core, MissingFlag flag)
        {
            if (core.Length <= ChunkLimit)
            {
                string hit = cache.Get(targetLanguage, core);
                if (hit != null) return hit;
                cache.Enqueue(targetLanguage, core);
                flag.Value = true;
                return null;
            }

            StringBuilder sb = new StringBuilder(core.Length + 16);
            bool missing = false;
            foreach (string piece in TextChunks.Split(core, ChunkLimit))
            {
                if (piece.Length == 0) continue;
                if (!ScriptDetect.NeedsTranslation(piece, targetScript))
                {
                    sb.Append(piece);
                    continue;
                }
                string hit = cache.Get(targetLanguage, piece);
                if (hit != null)
                {
                    sb.Append(hit);
                }
                else
                {
                    cache.Enqueue(targetLanguage, piece);
                    missing = true;
                    sb.Append(piece);
                }
            }
            if (missing)
            {
                flag.Value = true;
                return null;
            }
            return sb.ToString();
        }

        private static string Escape(string text)
        {
            return text.IndexOf('<') < 0 ? text : "<noparse>" + text + "</noparse>";
        }

        /// <summary>
        /// Only fields the player can actually type into are skipped. A read-only TMP_InputField is a
        /// display (a report, a command string, an export path), and its text is worth translating -
        /// which is why readOnly is checked as well as interactable.
        /// </summary>
        private static bool IsEditableInput(TMP_Text label)
        {
            try
            {
                TMP_InputField field = label.GetComponentInParent<TMP_InputField>();
                return field != null && field.interactable && !field.readOnly;
            }
            catch (Exception)
            {
                return true;
            }
        }

        private void Remember(TMP_Text label, string source)
        {
            try
            {
                int id = label.GetInstanceID();
                PendingLabel existing;
                if (waiting.TryGetValue(id, out existing) && existing.Source == source) return;
                if (waiting.Count >= 4000) waiting.Clear();
                waiting[id] = new PendingLabel(new WeakReference<TMP_Text>(label), source);
            }
            catch (Exception)
            {
                // A destroyed label is simply not worth remembering.
            }
        }

        private void Reapply()
        {
            if (waiting.Count == 0) return;
            List<int> dead = null;
            foreach (KeyValuePair<int, PendingLabel> pair in waiting)
            {
                TMP_Text label;
                if (!pair.Value.Label.TryGetTarget(out label) || label == null)
                {
                    if (dead == null) dead = new List<int>();
                    dead.Add(pair.Key);
                    continue;
                }
                if (label.text != pair.Value.Source) continue;
                string translated = Translate(label, pair.Value.Source);
                if (translated != null && translated != pair.Value.Source)
                {
                    label.text = translated;
                }
            }
            if (dead != null)
            {
                foreach (int id in dead) waiting.Remove(id);
            }
        }

        // ---- locale handling: never read SelectedLocale during boot ----

        private void ReadPinnedLanguage()
        {
            try
            {
                ConfigEntry<string> entry = ModEntry.TargetLanguage;
                string value = entry != null ? (entry.Value ?? "").Trim() : "";
                if (value.Length > 0 && !string.Equals(value, "auto", StringComparison.OrdinalIgnoreCase))
                {
                    pinnedLanguage = GoogleClient.Language(value);
                }
            }
            catch (Exception ex)
            {
                Log?.Warning("Could not read the target language setting: " + ex.Message);
            }
        }

        private void Subscribe()
        {
            if (subscribed) return;
            subscribed = true;
            try
            {
                LocalizationSettings.SelectedLocaleChanged += LocaleChanged;
            }
            catch (Exception ex)
            {
                Log?.Warning("Could not listen for locale changes: " + ex.Message);
            }
        }

        private void LocaleChanged(Locale locale)
        {
            try
            {
                if (pinnedLanguage != null || locale == null) return;
                ApplyLanguage(GoogleClient.Language(locale.Identifier.Code), locale.Identifier.Code);
            }
            catch (Exception ex)
            {
                Log?.Warning("Locale change handling failed: " + ex.Message);
            }
        }

        /// <summary>
        /// If the game never raises SelectedLocaleChanged (locale applied before we subscribed), read its value once,
        /// long after localization finished initialising. GetCurrentLocaleCode() ends in WaitForCompletion, so it
        /// must not run early; by six seconds in the initialisation operation is done and the wait returns at once.
        /// </summary>
        private void TryFallbackLocale(float now)
        {
            if (localeKnown || fallbackTried || pinnedLanguage != null) return;
            if (now < FallbackLocaleSeconds) return;
            fallbackTried = true;
            try
            {
                string code = LocHelper.GetCurrentLocaleCode();
                if (!string.IsNullOrEmpty(code))
                {
                    ApplyLanguage(GoogleClient.Language(code), code);
                    return;
                }
            }
            catch (Exception ex)
            {
                Log?.Warning("Could not read the game language, assuming English: " + ex.Message);
            }
            ApplyLanguage("en", "en");
        }

        private void ApplyLanguage(string language, string code)
        {
            if (string.IsNullOrEmpty(language)) language = "en";
            if (localeKnown && language == targetLanguage) return;
            targetLanguage = language;
            localeCode = code ?? "";
            targetScript = ScriptDetect.Target(language);
            localeKnown = true;
            cache.SetLanguage(language);
            waiting.Clear();
            Log?.Log("Target language: " + language + " (game locale '" + localeCode + "').");
        }

        private void TickRequest()
        {
            float now = Time.realtimeSinceStartup;

            if (request != null)
            {
                if (!request.isDone) return;
                bool ok = false;
                try
                {
                    if (request.result != UnityWebRequest.Result.Success || request.responseCode != 200)
                    {
                        throw new InvalidOperationException("HTTP " + request.responseCode + ": " + request.error);
                    }
                    string[] translations = GoogleClient.Parse(request.downloadHandler.text, batch.Sources.Count);
                    cache.Complete(batch, translations);
                    WarnIfNothingChanged(batch, translations);
                    dirty = true;
                    revision++;
                    ok = true;
                }
                catch (Exception ex)
                {
                    cache.Failed(batch);
                    Log?.Warning("Translation request failed: " + ex.Message);
                }
                finally
                {
                    request.Dispose();
                    request = null;
                    batch = null;
                    nextRequest = now + (ok ? 1.5f : 60f);
                }
            }

            if (request != null || now < nextRequest) return;

            batch = cache.Take();
            if (batch == null) return;
            try
            {
                request = UnityWebRequest.Get(GoogleClient.Url(batch.Language, batch.Sources));
                request.timeout = 15;
                request.SendWebRequest();
            }
            catch (Exception ex)
            {
                cache.Failed(batch);
                if (request != null)
                {
                    request.Dispose();
                    request = null;
                }
                batch = null;
                nextRequest = now + 60f;
                Log?.Warning("Could not start translation request: " + ex.Message);
            }
        }

        /// <summary>
        /// Google answers an unknown target language with the source text unchanged rather than an error, so every
        /// string would look "translated" while nothing changes. One batch can come back unchanged for innocent
        /// reasons (identifiers, names, text that is already in the target language), so only say something after
        /// three batches in a row change nothing.
        /// </summary>
        private void WarnIfNothingChanged(TranslationBatch completed, string[] translations)
        {
            if (identityWarned || completed == null || translations == null || translations.Length == 0) return;
            for (int i = 0; i < translations.Length; i++)
            {
                if (translations[i] != completed.Sources[i])
                {
                    identityBatches = 0;
                    return;
                }
            }
            identityBatches++;
            if (identityBatches < 3) return;
            identityWarned = true;
            Log?.Warning("Google returned the text unchanged for '" + targetLanguage +
                         "'. This language is probably not supported by the translator; showing the original text.");
        }

        private void LoadCache()
        {
            if (loaded) return;
            loaded = true;
            try
            {
                string json = ModHelper.ReadModDataFileText(ModId, CacheFile);
                if (!string.IsNullOrEmpty(json)) cache.Load(json);
                Log?.Log("Loaded " + cache.Count + " cached translation(s).");
            }
            catch (Exception ex)
            {
                Log?.Warning("Could not load the translation cache: " + ex.Message);
            }
        }

        private void SaveCache()
        {
            nextSave = Time.realtimeSinceStartup + 20f;
            try
            {
                ModHelper.WriteModDataFileText(ModId, CacheFile, cache.Save());
                dirty = false;
                if (!announcedSave)
                {
                    announcedSave = true;
                    Log?.Log("Translation cache saved (" + cache.Count + " entries).");
                }
            }
            catch (Exception ex)
            {
                Log?.Warning("Could not save the translation cache: " + ex.Message);
            }
        }

        internal void Cleanup()
        {
            if (disposed) return;
            disposed = true;
            if (subscribed)
            {
                try
                {
                    LocalizationSettings.SelectedLocaleChanged -= LocaleChanged;
                }
                catch (Exception)
                {
                }
                subscribed = false;
            }
            if (request != null)
            {
                try
                {
                    request.Abort();
                    request.Dispose();
                }
                catch (Exception)
                {
                }
                request = null;
            }
            batch = null;
            cache.ClearPending();
            waiting.Clear();
            if (dirty) SaveCache();
            if (Instance == this) Instance = null;
        }

        private void OnDestroy()
        {
            Cleanup();
        }

        private sealed class PendingLabel
        {
            internal readonly WeakReference<TMP_Text> Label;

            internal readonly string Source;

            internal PendingLabel(WeakReference<TMP_Text> label, string source)
            {
                Label = label;
                Source = source;
            }
        }

        private sealed class MissingFlag
        {
            internal bool Value;
        }
    }
}
