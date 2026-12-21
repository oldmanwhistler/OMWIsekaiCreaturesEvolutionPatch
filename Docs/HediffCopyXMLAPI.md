# XML API: evolution hediff copy rules

Other mods can prevent one or more hediffs from being copied during Isekai creature evolution by defining a `HediffEvolutionCopyRuleDef` in their `Defs/` XML. A rule applies globally to the named hediffs; user choices in the settings window can also blacklist hediffs.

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

`copy` defaults to `true`; set it to `false` to blacklist the listed `HediffDef`s. Multiple rule defs can be authored independently by different mods. The patch reads rules from `DefDatabase<HediffEvolutionCopyRuleDef>` during each evolution. This API requires the Isekai Creatures Evolution Patch mod (packageId `oldmanwhistler.IsekaiCreaturesEvolutionPatch`).
