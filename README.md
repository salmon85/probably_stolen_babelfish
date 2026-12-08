# Probably Stolen — Babel Fish

A local mod for **Probably Stolen** that machine-translates the game's interface through Google's
public translation endpoint. Written because the existing translation mods only cover mod names and
descriptions, which leaves every Chinese item, perk, tooltip and description in the game itself.

The mod hooks the places text reaches the screen and rewrites the string on the way through:

* `TMP_Text.set_text(string)` — the property setter
* `TMP_Text.SetText(string, bool)` — the overload that writes the backing store directly
* `TMP_Text.SetText(string, float…)` — the formatted overloads (every shorter one chains into the
  eight-argument form), used for generated readouts; `{0}` tokens are kept verbatim

`TextMeshProUGUI` does not override the property, so those methods are a complete choke point for
everything drawn by the game's UI: mod names and descriptions, tooltips, item text, perks,
difficulties, network upgrades, popups, the mod menu itself and the game's own localized labels.
Nothing is written to game data — only the string handed to the text component is replaced.

## Behaviour

* Only text whose writing system differs from the game language is translated. With an English game,
  Chinese / Japanese / Korean / Cyrillic runs are translated and English UI is left alone. Changes with
  the game language.
* Rich text markup survives: `<color=..>`, `<b>`, `<size=..>` and friends are split out before the run
  is translated and reassembled afterwards. Text inside `<noparse>` is never touched, and translated
  text containing `<` is wrapped in `<noparse>` so it cannot inject markup.
* Text shown inside input fields (names, signs you typed) is skipped by default.
* Nothing is translated during the first two seconds of a session.

## Caching

Every translation is stored in `ModData/babelfish/translations-v1.json`, keyed by
*(target language, source text)*:

* unchanged text is never sent to Google twice, across restarts or game launches;
* because the key is the source string, text that a mod update changes is simply a new key — it gets
  translated once and everything else keeps coming from the cache;
* the store is capped at 8192 entries with LRU eviction, per-language entries kept separately;
* failed requests are retried at most 3 times, then backed off.

## Settings

Mods window → *Babel Fish* → gear icon:

| Setting | Default | Meaning |
|---|---|---|
| Translate foreign text with Google | on | master switch |
| Leave text fields alone | on | skip input fields |
| Target language (auto = game language) | auto | pin `en`, `zh-CN`, `ja`, … — also bypasses reading the game locale entirely |

## Network

Exactly one host is contacted:

```
https://translate.googleapis.com/translate_a/t?client=dict-chrome-ex&sl=auto&tl=..&q=..&q=..
```

Batches of up to 8 strings, one request at a time, ~1.5 s apart, only while something untranslated is
pending. The manifest declares the single capability `network`; nothing else is used.

## Install

Copy the built folder into the game's `Mods` directory:

```
<game>/Mods/babelfish/
    manifest.xml
    BabelFish.dll
    preview.png
```

The game requires every local mod to be reviewed and enabled once in the mods window, and again
whenever the DLL changes.

## Build

```bash
dotnet build -c Release            # -> bin/Release/netstandard2.1/BabelFish.dll
./build.sh                         # -> dist/babelfish/ (manifest + dll + readme + preview)
```

The project references the game's own assemblies from `Probably Stolen_Data/Managed`; override the
location with `-p:GameManaged=/path/to/Managed`. Nothing is bundled — `0Harmony`, `Newtonsoft.Json`,
TextMeshPro, Unity.Localization and the Steamworks bindings all come from the game.

## Tests

Two throwaway harnesses under `tools/` — neither is shipped:

```bash
cd tools/PipelineTest && dotnet run -c Release
```

Covers script detection, rich-text segmentation, chunking, cache hit/miss/round-trip/eviction/retry
bounds, and one live call through the exact URL builder and response parser the mod uses.

```bash
cd tools/HarmonyBindingTest
mcs -r:<game>/Probably Stolen_Data/Managed/0Harmony.dll Program.cs -out:/tmp/hbt.exe && mono /tmp/hbt.exe
```

Validates that `ref string __0` prefixes rewrite the argument for both patch shapes, using the game's
own Harmony build. Run it under Mono, not .NET 8 — Harmony 2.4.2's MonoMod detours do not emit there.

## Notes and limits

* Machine translation quality applies; text is translated per run, so context is per line.
* Translation is displayed, never stored, so search filters and item identities still use the original
  strings.
* Requires the game's text layer (`TMP_Text`) as it exists in Probably Stolen 1.0.1.2.
* Interfaces that a mod draws with IMGUI (`GUI.Label`, `GUI.Button`, `GUI.Box`) are **not** covered.
  Station Economy's tablet is one. The game's mod scanner (v5) refuses any mod whose Harmony patches
  target an engine or framework type — `reflection-external` is an unskippable hard flag — so
  `UnityEngine.GUI` cannot be patched at all. Only `TMPro`, `UnityEngine.UI`,
  `UnityEngine.EventSystems`, `Febucci` and `DG.Tweening` types may be patch targets.

## Changelog

**1.3.1** — read-only input fields are translated. A `TMP_InputField` with `readOnly` set is how mods
display a report or a command string (Pa's Mod Manager, Module Forge's export folder), and the old
guard skipped anything inside an input field, so those stayed untranslated even after the 1.2 change
that was supposed to cover read-only text areas. The guard now skips a field only when it is both
interactable and writable. Paths and URLs are never translated: drive paths, UNC paths, Unix paths,
`file.ext` names and anything containing `://` are passed through untouched, so a copyable export
folder in a read-only field stays copyable. Placeholders of editable fields remain skipped.

**1.3** — loads again on game 1.0.1.2. That version ships mod scanner v5, which hard-refuses
`reflection-external` (it no longer even offers the capability for the user to approve), and 1.2
patched `UnityEngine.GUI` to reach IMGUI panels, so the game refused the mod at load. The IMGUI
patches are gone: translation is back to the TMP text layer, which is untouched by that rule.
Gained in exchange: `TMP_Text.SetText(string, float…)` is patched too, so generated readouts
(`{0}`-formatted scores, prices and report lines) are translated with their tokens intact.
Everything else from 1.2 (read-only text areas, 60k length cap, identifier skipping, skip
diagnostics) is unchanged.

**1.2** — covers the text that was still getting through.

* **IMGUI interfaces are translated.** Some mods draw their UI with `GUI.Label`/`GUI.Button`/`GUI.Box`
  instead of TextMeshPro — Station Economy's tablet issues around a thousand `GUI.Label` calls — and none
  of that text passes through TMP, so it was invisible to the mod. Those calls are now patched too.
* Only *editable* input fields are skipped, so read-only text areas get translated.
* The per-string length cap went from 20k to 60k characters, so a panel holding a whole night of log
  lines is not rejected outright.
* Mod ids and keys (`readable_mod_menu`, `v1.0.5`) are no longer sent: with a non-Latin game language
  they looked foreign, came back unchanged, and only filled the cache.
* The "Google returned the text unchanged" warning waits for three consecutive unchanged batches, since
  one batch of names or identifiers is normal.
* New troubleshooting setting, "Log skipped text": one log line per string the mod deliberately leaves
  alone, with the reason.

**1.1** — added support for mods that add new locales. The target script is now recognised for Greek,
Armenian, Hebrew, Arabic, Devanagari, Bengali, Gurmukhi, Gujarati, Tamil, Telugu, Kannada, Malayalam,
Sinhala, Thai, Lao, Myanmar, Georgian, Khmer and Ethiopic, not just Latin/Han/Kana/Hangul/Cyrillic.
Before this, choosing one of those languages made the mod treat text already in that script as
foreign: it round-tripped it through Google for nothing and cached the unchanged result. Now that
text is recognised as already in the target language and left alone, so a locale added by another mod
works properly and costs nothing. Also added a one-time warning when Google answers with the source
text unchanged, which is how an unsupported language code shows up.

**1.0** — first release. Everything the interface draws is translated on the way to the text
component, with a persistent per-language cache keyed by source text.

While bringing it up, one trap is worth recording because it costs a whole session when you hit it:
`ModHelper.GetCurrentLocale()` (and `LocalizationSettings.SelectedLocale`) ends in
`WaitForCompletion()`. Calling it from a mod's `Awake` forces localization to initialise while
addressables is still starting, which corrupts the operation handles — every string table then fails
with *Attempting to use an invalid operation handle*, leaving New Game, Load Game and Credits empty
and preventing mod windows from opening. Babel Fish reads the locale from `SelectedLocaleChanged`
instead, with a single guarded fallback read 15 s in, and translates nothing during the first two
seconds of a session.
