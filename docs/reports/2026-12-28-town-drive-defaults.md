# DAYSTAR · Town Drive road visibility and defaults

**SD-171 · December 28, 2026 · IMPLEMENTED.** [Owner decision and rollback](../decisions/2026-12-28-town-drive-defaults.md) · [prior SKYLIGHT observations](2026-12-27-town-drive-surfaces.md). Built on `8c82113d` in the existing Unity project. Changes cover Town Drive runtime materials, contact geometry, street review mirror refresh, tests and build notes.

| Check | Result | Evidence |
| --- | --- | --- |
| Local C# diagnostics | PASS | Current Town Core, Windows development and Editor runtime, Editor, runtime tests and scene tests checked against Unity assembly references. |
| `npm.cmd run unity:drive:statetest` | PASS | 35/35 |
| `dotnet test tools/unity/buildstamp/tests` | PASS | 29/29 |
| Shared Lenovo player and Story | NOT TESTED | Awaiting the combined TD-07 and SD-171 build, matched views, journey timing and Story launch. |
| WebGL, other devices, human approval | NOT TESTED | Separate from Windows results. |
