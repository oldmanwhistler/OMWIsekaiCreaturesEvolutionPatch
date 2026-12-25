# XML API: evolution hediff copy rules

Other mods can define explicit per-hediff overrides with `HediffEvolutionCopyRuleDef`. Use `<copy>` for hediffs that must be transferred and `<dontcopy>` for hediffs that must be left behind.

```xml
<Defs>
  <OMW_IsekaiCreaturesEvolutionPatch.HediffEvolutionCopyRuleDef>
    <defName>ExampleMod_EvolutionHediffOverrides</defName>
    <copy>
      <li>ExampleHediffToCopy</li>
    </copy>
    <dontcopy>
      <li>ExampleHediffToLeaveBehind</li>
    </dontcopy>
  </OMW_IsekaiCreaturesEvolutionPatch.HediffEvolutionCopyRuleDef>
</Defs>
```

Overrides are applied in Custom mode, with explicit `<copy>` entries taking precedence over `<dontcopy>` entries. Entries can use `MayRequire` for optional-mod hediffs. Multiple rule defs can be authored independently by different mods. This API requires the Isekai Creatures Evolution Patch mod (packageId `oldmanwhistler.IsekaiCreaturesEvolutionPatch`).
