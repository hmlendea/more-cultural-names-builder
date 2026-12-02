# Name Normalisation

This document describes the linguistic transformation rules applied by `NameNormaliser` for each game target.

## Overview

`NameNormaliser` converts Unicode names to the limited character sets supported by each game engine. The transformation pipeline consists of shared preprocessing followed by game-specific character mappings.

## Transformation Pipeline

```
Input Name
    │
    ▼
ApplyCommonReplacements()  ← Shared preprocessing (all games)
    │
    ▼
Game-Specific Replacements  ← Game-specific post-processing
    │
    ▼
ReplaceUsingMap()           ← Game-specific character mapping
    │
    ▼
Game-Specific Regex/Replace ← Final adjustments
    │
    ▼
Cache Result                ← Per-game cache
```

## ApplyCommonReplacements (Shared)

Applied by all game-specific methods in order:

| Step | Pattern | Replacement | Description |
|------|---------|-------------|-------------|
| 1 | `\bɸ` | `P` | Greek phi at word start |
| 2 | Unicode → Latin | Various | CommonCharacterMappings (e.g., `А`→`A`, `α`→`a`) |
| 3 | Zero-width chars | `` | ZWJ, ZWNJ, zero-width spaces |
| 4 | Unicode apostrophes | `'`, `"`, `` ` ``, `´` | Apostrophe normalisation |
| 5 | En/em dashes | `-` | Dash normalisation |
| 6 | Directionality marks | `` | LTR/RTL marks |
| 7 | Invisible chars | `` | Various invisible Unicode |
| 8 | Letterform alternatives | Standard Latin | Unicode lookalikes (e.g., `𝖠`→`A`) |
| 9 | Floating diacritics | Precomposed | Combining marks → precomposed |
| 10 | Special | Various | `ḡ`→`ğ`, `ڭ`→`ġ`, and so on |

## Game-Specific Character Maps

### CK3CharacterMappings

Maps Unicode to CK3-supported Latin Extended characters.

| Unicode | Replacement | Notes |
|---------|-------------|-------|
| `Ǣ` | `Æ` | |
| `Ạ` | `A` | |
| `Ḃ` | `B` | |
| `Ǧ` | `Ğ` | |
| `J̌` | `Ĵ` | Special handling |
| `T̈` | `T` | Special handling |
| `āẗ` | `āh` | Special handling |

### Hoi4CityCharacterMappings

Maps to HOI4 city name charset.

| Unicode | Replacement | Notes |
|---------|-------------|-------|
| `Ǿ` | `Ø` | |
| `Ќ` | `Ќ` | |
| `Š` | `Sh` | |
| `'` (curly) | `´` | CurlyApostropheRegex |

### Hoi4StateCharacterMappings

Maps to HOI4 state name charset.

| Unicode | Replacement | Notes |
|---------|-------------|-------|
| `Č` | `Ch` | |
| `Ť` | `Ty` | |
| `Ř` | `Rz` | |
| `Ġh` | `Gh` | Special handling |
| `ġh` | `gh` | Special handling |

### ImperatorRomeCharacterMappings

Maps to IR-supported characters.

| Unicode | Replacement | Notes |
|---------|-------------|-------|
| `Ž` | `Zh` | |
| `Š` | `Sh` | |
| `Ќ` | `K` | |
| `J̌` | `J` | Special handling |
| `T̈` | `T` | Special handling |

### Delegated Charsets

Two targets do not maintain their own map:

| Method | Target | Behaviour |
|--------|--------|-----------|
| `ToVictoria3Charset()` | Victoria 3 | Delegates to `ToCK3Charset()` and therefore shares the `ck3cache` |
| `ToEuropaUniversalis5Charset()` | Europa Universalis V | Delegates to `ToCK3Charset()` and therefore shares the `ck3cache` |

Both games accept the extended Latin set that the CK3 map produces, so a separate character map would duplicate the same replacements.

### Civilization V

`ToCivilization5Charset()` does **not** delegate unchanged to `ToCK3Charset()`, because the Civilization V font (`tw cen mt`, 195 glyphs) only covers U+0020–U+007E, U+00A0–U+00FF and `Ł`, `ł`, `Œ`, `œ`. Rendering a name with any other character leaves a missing glyph in the city banner.

The method therefore pipes the CK3 result through `civilization5CharacterMappings` — a dedicated map that folds every CK3 extended-Latin letter onto a Latin-1 equivalent (`Ā` → `A`, `ā` → `a`, `ș` → `s`, `ț` → `t`, `Ł` → `L`, and so on) — and then removes anything still outside the font repertoire. Names are cached in `civ5Cache` under the original input.

Examples: `Florești` → `Floresti`, `Łódź` → `Lódz`, `Ālborg` → `Alborg`.

## ReplaceUsingMap Algorithm

```csharp
private static string ReplaceUsingMap(string input, Dictionary<char, string> map)
{
    // Find first replaceable character
    int firstReplaceableCharacterIndex = -1;
    for (int i = 0; i < input.Length; i++)
    {
        if (map.ContainsKey(input[i]))
        {
            firstReplaceableCharacterIndex = i;
            break;
        }
    }

    // Early exit if no replacements needed
    if (firstReplaceableCharacterIndex == -1)
        return input;

    // Build result with StringBuilder
    StringBuilder sb = new(input.Length);
    sb.Append(input, 0, firstReplaceableCharacterIndex);

    for (int i = firstReplaceableCharacterIndex; i < input.Length; i++)
    {
        char c = input[i];
        if (map.TryGetValue(c, out string replacement))
            sb.Append(replacement);
        else
            sb.Append(c);
    }

    return sb.ToString();
}
```

**Optimisation**: Early exit when no characters need replacement avoids StringBuilder allocation.

## Caching

Each method maintains its own `ConcurrentDictionary<string, string>` cache:

| Cache | Method |
|-------|--------|
| `ck3cache` | `ToCK3Charset()`, `ToVictoria3Charset()`, `ToEuropaUniversalis5Charset()` |
| `civ5Cache` | `ToCivilization5Charset()` |
| `hoi4citiesCache` | `ToHOI4CityCharset()` |
| `hoi4statesCache` | `ToHOI4StateCharset()` |
| `irCache` | `ToImperatorRomeCharset()` |

## Windows-1252 Encoding

Used by CK2 for CSV localisation files.

```csharp
string ToWindows1252(string text)
{
    // Uses nameNormaliser.ToWindows1252() internally
    // Cached in windows1252NameCache
}
```

## Testing

**Location:** [NameNormaliserTests.cs](../MoreCulturalNamesBuilder.UnitTests/Service/NameNormaliserTests.cs), [NameNormaliserEdgeCaseTests.cs](../MoreCulturalNamesBuilder.UnitTests/Service/NameNormaliserEdgeCaseTests.cs)

### Coverage
- Each game charset method
- Edge cases (strings devoid of content, null inputs, special characters)
- Round-trip verification where applicable
- Real normalisation output applied to the canonical fixture names by every game builder integration test

### Gaps
- No performance benchmarks
- No concurrent access stress tests