# ISEKAI CREATURES Evolution Patch

When your isekai pet evolves it will keep statuses it had before.

## What You Get

- When pets from the Isekai Creatures Add-on "evolve" they will now keep the statuses/hediffs from their previous evolution.
  - Without this patch you'll lose bionics, or modded statuses (hediffs) after evolution.
- Mod settings menu that lets you configure what statuses are copied.
- Default configuration only copied positive statuses so "evolving" cures negative statuses.

## Inspiration

I'm playing with [Immortal Legacy](https://steamcommunity.com/sharedfiles/filedetails/?id=3851092893) and my immortal slimes would lose their "immortality" when they evolved. :(

![misty](https://raw.githubusercontent.com/oldmanwhistler/OMWIsekaiCreaturesEvolutionPatch/refs/heads/main/Docs/images/evolution-big.png)

## Requirements

- [ISEKAI CREATURES ADD-ON - Isekai RPG Leveling](https://steamcommunity.com/sharedfiles/filedetails/?id=3757560461)

## Technical Details

- Safe to add to save. Save to remove from save.
- Tested with [678 mods](https://github.com/oldmanwhistler/OMWIsekaiCreaturesEvolutionPatch/blob/main/Docs/tests/Modlist.md).

### Mod Settings

- Copy *custom list of statuses* when evolving (default)
- Copy *all statuses* when evolving
- Copy *only positive/good statuses* when evolving


![Settings](https://raw.githubusercontent.com/oldmanwhistler/OMWIsekaiCreaturesEvolutionPatch/refs/heads/main/Docs/images/settings1.png)

![drugs](https://raw.githubusercontent.com/oldmanwhistler/OMWIsekaiCreaturesEvolutionPatch/refs/heads/main/Docs/images/drugs_mkay.png)

### API

The HediffDef.isBad field is used to control what gets copied.

But you can use the API for creating patches for mods that don't set up isBad correctly.

```xml
  <OMW_IsekaiCreaturesEvolutionPatch.HediffEvolutionCopyRuleDef>
    <defName>ExportedEvolutionCustomList</defName>   
    <copy>
      <li MayRequire="coolmod">Hediff1</li>
    </copy>
    <dontcopy>
      <li MayRequire="coolmod">Hediff2</li>
    </dontcopy>
  </OMW_IsekaiCreaturesEvolutionPatch.HediffEvolutionCopyRuleDef>
```

### Patches

Only patches `IsekaiCreatureEvolution.Evolve()` so no performance impact.

## Language Support

- English prepared for keyed translations. I will add support for any languages requested in comments.

## Links

- [Changelog](https://github.com/oldmanwhistler/OMWIsekaiCreaturesEvolutionPatch/blob/main/Docs/CHANGELOG.md)
- [Steam](https://steamcommunity.com/sharedfiles/filedetails/?id=3863285815)
- [GitHub](https://github.com/oldmanwhistler/OMWIsekaiCreaturesEvolutionPatch)
- [AI Disclosure](https://github.com/oldmanwhistler/OMWIsekaiCreaturesEvolutionPatch/blob/main/Docs/AI.md)
- [MIT License](https://github.com/oldmanwhistler/OMWIsekaiCreaturesEvolutionPatch/blob/main/LICENSE)

![Splash](https://raw.githubusercontent.com/oldmanwhistler/OMWIsekaiCreaturesEvolutionPatch/refs/heads/main/Docs/images/splash-big.png)

keywords: ISEKAI RPG Leveling, ISEKAI CREATURES ADD-ON, Immortal Legacy, animal evolution, Pikachu I choose you
