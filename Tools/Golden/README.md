# Golden vectors from the HTML5 reference

`export.js` runs the level code of the HTML5 reference (v9.1) in Node and writes the expected outputs that the C#
port must match (`Assets/Game/Tests/Golden/kraftform-v91.json`, read by `PuzzleGoldenTests`).

- `core.js`: lines 506-646 of `Reference/html5/index.html` (shapes, PRNG, tiers, generator, solver, daily).
- `judge.js`: lines 795-810 (judgeBatch).

Regenerate only when the owner approves a change to the reference:

```
node Tools/Golden/export.js Assets/Game/Tests/Golden/kraftform-v91.json
```

Never edit the JSON by hand to make a test pass.
