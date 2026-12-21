# ISEKAI CREATURES Evolution Patch

- EN: When your isekai pet evolves forms it will keep statuses (like immortality) from other mods.
- ZH: 
- KO: 
- JA: 
- RU: 
- ES: 
- FR: 

## What You Get

- When pets from the Isekai Creatures Add-on "evolve" they will now keep the statuses/hediffs from their previous evolution.
  - When the pet evolves it's technically an entirely new animal.
  - Without this patch you'd lose bionics, or modded statuses (hediffs) after evolution.
- Mod settings menu that lets you configure what hediffs are copied.
- Default configuration that avoids copying the negative hediff statuses from core + DLC.

## Inspiration

I'm playing with [Immortal Legacy](https://steamcommunity.com/sharedfiles/filedetails/?id=3851092893) and my immortal kobold pups and slimes would lose their "immortality" when they evolved. :(

## Requirements

- [ISEKAI CREATURES ADD-ON - Isekai RPG Leveling](https://steamcommunity.com/sharedfiles/filedetails/?id=3757560461)

## Technical Details

- Safe to add to save. Save to remove from save.
- Tested with [FIXME mods](FIXME).
- API for disabling creating patches to disable other modded hediffs.

```xml
<Defs>
  <OMW_IsekaiCreaturesEvolutionPatch.HediffEvolutionCopyRuleDef>
    <defName>ExampleMod_DoNotCopyCertainHediffs</defName>
    <hediffs>
      <li>ExampleHediffDef</li>
      <li>AnotherHediffDef</li>
    </hediffs>
    <copy>false</copy>
  </OMW_IsekaiCreaturesEvolutionPatch.HediffEvolutionCopyRuleDef>
</Defs>
```

## Language Support

- English prepared for keyed translations. I will add support for any languages requested in comments.

## Links

- [Changelog](FIXME)
- [Steam](FIXME)
- [GitHub](FIXME)
- [AI Disclosure](FIXME)
- [MIT License](FIXME)

![Splash](FIXME)

keywords: ISEKAI RPG Leveling, ISEKAI CREATURES ADD-ON, Immortal Legacy, Pikachu I choose you
