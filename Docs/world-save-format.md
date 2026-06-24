# World save format

The terrain save is an overlay over the procedural world. Only chunks changed by the
player are stored; untouched chunks are regenerated from the seed.

## Version 1 (little endian)

1. ASCII magic `FARMWLD1` (8 bytes)
2. format version (`int32`), currently `1`
3. terrain generator version (`int32`), currently `1`
4. seed (`int32`)
5. generator-settings fingerprint (`uint64`)
6. UTC snapshot timestamp in .NET ticks (`int64`)
7. modified chunk count (`int32`)
8. each chunk: X, Y, tile count, then foreground ID (`uint16`), background ID
   (`uint16`) and flags (`byte`) for every tile in row-major order
9. SHA-256 of all preceding bytes (32 bytes)

Coordinates and tile IDs are stable values. No Unity asset references are serialized.
Unknown format or generator versions are rejected by a dedicated exception and require
an explicit migration step before loading.

Writes use `terrain-world.save.tmp`, flush it to durable storage, then atomically replace
the primary file while preserving the previous primary as `terrain-world.save.bak`. A
corrupt primary is never deleted; the backup is loaded when valid.
