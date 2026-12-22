# Audio Production Import Checklist

This folder is the integration boundary for the supplied procedural audio production brief.

- Source catalog size: 328 entries.
- Groups: PLAYER (15), FOLEY (84), WATER (26), WEATHER (25), NATURE (15), COMBAT (55), MACHINERY (36), AMBIENCE (11), INTERACTION (26), ECHO_TRACE (16), UI (16), MUSIC (3).
- Target source format: WAV, 48 kHz, 24-bit.
- Runtime target: OGG clips below `Assets/Resources/Audio/DEAD-EARTH_AUDIO/`, indexed by `audio_manifest.json`.

Do not import the HTML generator as runtime audio. Do not register a manifest entry until its corresponding clip exists and has passed file integrity and listening checks. Existing legacy OGGs and fallback paths must remain intact.

The first local generation attempt yielded only a partial 105-file WAV set before timing out on slow procedural generators. That set is not the full catalog and is not included in this repository change. The supplied brief does not contain human/animal recordings or final enemy actor callouts.

See `Documentation/Production/USER_SUPPLIED_ASSET_IMPORT_STATUS_FA.md` for the detailed source inventory, AjaxMedium import contract and remaining validation gates.
