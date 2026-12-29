# Shared interface text and help

`DeluxeMikroManager.Localization` is a real .NET Standard 2.0 library used by
Windows Settings, the UI preview and Android. Engine and Live stay independent
of language, native UI and the catalog. A future .NET macOS/iOS/Linux host can
reference this same project; a host written in another language can consume the
generated platform JSON. Native widgets and lifecycle remain in each app.

## One source table

Edit UTF-8 `strings.csv`, not `Catalog.g.cs` or exported JSON. Each row contains:

| Column | Meaning |
| --- | --- |
| `key` | Stable semantic identifier; keep it when wording changes |
| `platform` | `common`, `windows`, `android`, `macos`, `ios` or `linux` |
| `language` | BCP 47 tag, starting with English `en` |
| `text` | Complete label or message, including its punctuation |
| `state` | `draft` during copy review, `approved` after review |
| `comment` | Meaning, location and translator context |
| `locked` | Exact names to preserve, separated by `\|` |

Use `common` when meaning and wording are shared. Override the **same key** in
one platform scope when only its wording differs. Use a distinct key for a
platform-only feature or a different meaning, even if the English happens to
match. A Windows-only resource is unavailable to the Android context. Common
resources must describe behavior actually shared by those hosts.

The reviewed English interface and quick-help source has translations in German,
French, Spanish, Italian, Dutch, Polish, Japanese, Korean, European and Brazilian
Portuguese, Mexican Spanish and Russian. `languages.json` releases these thirteen
content languages per platform. A translated row must be approved and its
language explicitly released before it becomes user-visible. The three
developer-preview-only draft rows stay English.

The translation pass includes editorial review, protected-name and argument
checks. Native-speaker proofreading is still welcome. Full reference guides and
required license texts stay in their reviewed English originals and are marked
as English in a translated interface. Experimental machine-generated reference
drafts remain outside the product tree and are not shipped.

```sh
python3 scripts/localize.py
python3 scripts/localize.py --check --export artifacts/localization
python3 scripts/check_portable.py
```

The generator checks scopes, duplicate keys, English sources, protected names,
complete named arguments, complete released UI/help coverage and actual UI call-site keys. It writes checked-in C#
data and source hashes. Direct .NET builds also reject changed catalog inputs
with stale hashes. CSV/JSON line endings are fixed in `.gitattributes` so a Mac
checkout does not invalidate generated data. Build helpers validate generation.

## Host consumption

```csharp
var text = new UiText(UiPlatform.MacOS, savedPreference, orderedOsLanguages);
string label = text.Get("ui.help");
string version = text.Format("ui.version", new TextArgument("version", appVersion));
```

Persist `system` or a BCP 47 tag as an **app** preference, separate from musical
profiles. Hosts supply OS language preferences; resolution tries exact tags and
region/script parents, then English. Missing individual messages fall back
through content-language parents to English. Platform overrides take precedence
within the same language. `AvailableLanguages(platform)` is the release gate.
Keep the selector label `Language` in English and names in their own language.

Messages use complete `{name}` templates, allowing a translator to reorder
arguments. Missing, extra or duplicate arguments fail explicitly. Never build
sentences by joining translated fragments. UI formatting uses the requested
culture without changing process/thread cultures; MIDI values, settings and
protocols keep invariant formatting. Pass paths, serials and system errors
verbatim. Button names printed on Mikro, product names and MIDI/script IDs stay
unchanged. Supply those names through `locked` where they occur in copy.

JSON export produces one file per platform with `schema`, `releasedLanguages`,
`fallbackLanguage`, `placeholderSyntax`, source hash, `strings`, `help` and Windows-scoped `guides`.
Only released language data is exported. Native consumers must use the same
language-parent/English fallback and named-argument behavior; JSON is an
interchange format, not an already implemented Swift `.xcstrings` or Android
`strings.xml` adapter. A native port should add conformance tests against the
shared fixtures before shipping a second lookup implementation.

Current count messages use count-neutral labels such as `Step notes: {count}`.
The formatter is deliberately small, **not ICU MessageFormat**. Before adding
natural-language singular/plural or gender variants, introduce explicit
CLDR-aware variants and shared tests; English `count == 1` is insufficient.

## Help, layout and boundaries

Long help is stored as UTF-8 paragraphs under `Help/`; `help-topics.json` maps a
stable topic to its scope, language, title key and embedded resource. Shared
playing/clock topics serve Windows and Android; setup differs by platform. A
missing Mac setup topic stays missing instead of displaying Windows steps.
`UiHelp.TryRead` loads embedded content with the same language/scope fallback.
Android uses native dialogs; Windows renders it inside contextual Help. Long Windows references and full legal notices remain their own documents.
`guide-topics.json` can map reviewed localized prose to a stable original path;
raw third-party notices preserve their required wording.

Hosts choose native widgets, accessibility names, scalable text, wrapping,
keyboard/focus behavior and layout direction. `IsRightToLeft` is available and
wired to Windows/Android roots, with synthetic tests; real RTL visual acceptance
still requires approved translations. Avoid fixed widths based on English;
allow text expansion and OS font scaling. Musical/HID workers must never wait
on UI localization or disk resource loading.

This migration covers Settings/Android labels, dialogs and shared help. Windows tray labels and user-facing backend status messages use the same
catalog. OS error details and technical diagnostic values remain verbatim. OLED
ASCII labels/font constraints, OS permission dialogs, store listings and native
application metadata have separate platform requirements. Do not translate
hardware commands, endpoint identifiers or saved settings keys.

## Design references

Consulted 2026-11-12 for design; no implementation code copied:

- [Microsoft localization](https://learn.microsoft.com/en-us/dotnet/core/extensions/localization): resource separation and fallback.
- [Apple string catalogs](https://developer.apple.com/documentation/Xcode/localizing-and-varying-text-with-a-string-catalog): contextual complete strings and native variations.
- [Apple plural forms](https://developer.apple.com/documentation/xcode/localizing-strings-that-contain-plurals): language-specific number variants.
- [Android localization](https://developer.android.com/guide/topics/resources/localization): complete default resources and localized UI testing.
