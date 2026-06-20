# Schema provenance

## `AP214E3_2010.exp`

- **What:** The AIM long-form EXPRESS schema for **AP214 third edition**
  (`SCHEMA AUTOMOTIVE_DESIGN;`), i.e. the schema declared by our STEP fixtures as
  `AUTOMOTIVE_DESIGN { 1 0 10303 214 ... }`. 915 entities, 192 types, 114 functions.
- **Header (verbatim from the file):** "AIM longform EXPRESS of ISO/DIS 10303-214:2007 …
  Title: Core data for automotive mechanical design processes … long-form generated with
  PDTec LongformGenerator V 3.1-15, 2009-06-30", authored at SCPM, Methodist University of
  Piracicaba (UNIMEP), Brazil.
- **Obtained from:** the [STEPcode](https://github.com/stepcode/stepcode) project,
  `data/ap214e3/AP214E3_2010.exp`, which is distributed under the permissive **BSD-3-Clause**
  license. The schema content derives from ISO 10303-214; STEP EXPRESS schemas have long been
  published and redistributed within permissively-licensed open-source tooling.

## Why it is committed here

Per the project design, **the schema is the source of truth** for the typed entity layer:
`OriginalCircuit.Mech.STEP.Schema` classes are *generated* from this EXPRESS file rather than
hand-written, and the generator runs as part of the build. Committing the exact `.exp` we
generate against keeps codegen reproducible. This is schema **data**, not copied
implementation code — consistent with the project's clean-room rule.

If a different AP214 source/version (or an AP203/AP242 schema) is preferred, replace this file
and point the generator at it; nothing in the parser core hardcodes this particular file.
