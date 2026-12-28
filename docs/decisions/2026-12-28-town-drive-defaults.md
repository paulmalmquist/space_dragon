# SD-171 · Town Drive graphics in normal play

**CONFIRMED · December 28, 2026.** [Paul's request](../../ideas/INBOX.md#december-28-2026--town-drive-graphics-defaults-sd-171) supersedes the [SKYLIGHT preview hold](../reports/2026-12-27-town-drive-surfaces.md) for Town Drive. Keep the [graphics and performance checks](../engineering/GRAPHICS_AND_PERFORMANCE.md) and one shared Lenovo queue. [Verification receipt](../reports/2026-12-28-town-drive-defaults.md).

Town Drive and its Story entry use the same surface defaults. The original neighborhood gets inset window detail. The mapped afternoon also gets continuous scanned pavement, turf and detailed street fronts. Both routes get lower glare, brighter lit lane paint and nearby vehicle contacts. Keep the same route selection, controls, traffic, saves and progression. The independent Florida house experiment retains its own switch.

The previous wet finish could wash out shadows against reflective asphalt. The mapped road also covered the van's footprint. Use local materials and vehicle shadows so lighting elsewhere stays unchanged. One runtime setting group lets reviewers compare the same player without another build.

Desktop reviewers can set `SD_TOWN_ROAD_LIGHTING=0` to compare the prior SKYLIGHT treatment with both surface changes enabled. Set `SD_TOWN_GROUND=0` and `SD_TOWN_FACADES=0` too for the earlier plain control. Unset the variables for current defaults. No preview argument is required. This decision covers the game defaults, with release approval and device measurements tracked separately.
