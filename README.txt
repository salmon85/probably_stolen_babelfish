Babel Fish — translation mod for Probably Stolen
================================================

What it does
  Hooks the places every UI string passes through (TMP_Text.text's setter, TMP_Text.SetText(string,
  bool) and the formatted SetText(string, float...) overloads) and replaces any text whose writing
  system does not match the game language with a Google translation. Because it sits at the text
  layer, it covers everything drawn by the game's UI: mod names and descriptions, tooltips, item and
  perk text, difficulties, network upgrades, popups, the mod menu itself and the game's own
  localized labels.

  It does not touch item data, saves, mod activation or trust settings — only the string handed to
  the text component.

Caching
  Every translation is stored in
    <prefix>/drive_c/users/steamuser/AppData/LocalLow/Questing Goose Studio/Probably Stolen/
      ModData/babelfish/translations-v1.json
  keyed by (target language, source text). Unchanged text is never sent to Google twice, and because
  the key is the source string itself, text that changes in a mod update is automatically a new key:
  it gets translated again while the rest of the cache keeps being reused. The store is capped at
  8192 entries and evicts least-recently-used ones. Failed requests are retried at most 3 times.

Settings
  Mods window -> Babel Fish -> gear icon
    Translate foreign text with Google       (default on)
    Leave text fields alone                  (default on; protects names and signs you typed)
    Target language (auto = game language)   (default auto; set en/zh-CN/ja to pin it)

  Set the target language explicitly if you ever want the mod to never ask the game for its locale.

Network
  Only https://translate.googleapis.com/translate_a/t?client=dict-chrome-ex&sl=auto&tl=..&q=..
  is contacted, in batches of up to 8 strings, one request at a time, ~1.5 s apart, and only while
  there is something untranslated to fetch. Nothing is sent for text that already matches the game
  language.

Notes
  - Rich text tags (<color=..>, <b>, <size=..>) are preserved; text inside <noparse> is untouched.
  - Translations containing '<' are wrapped in <noparse> so they cannot inject markup.
  - The game language is taken from LocalizationSettings.SelectedLocaleChanged, never from the
    SelectedLocale getter: that one waits synchronously for addressables, and doing so during boot
    breaks the game's localization for the whole session.
  - Remove the folder to uninstall; deleting it also deletes the cache.
  - Interfaces a mod draws with IMGUI (GUI.Label and friends) are not translated: the game's mod
    scanner (v5) refuses any mod that patches an engine type such as UnityEngine.GUI.

Source
  https://github.com/salmon85/probably_stolen_babelfish
