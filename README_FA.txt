# SH.AH.KS.GAMING.HUB

CounterStrikeSharp plugin source project for your CS2 dedicated server.

## Included in this first build
- `!admin` opens the admin chat menu (CounterStrikeSharp chat menus are key/chat based, not a custom VGUI window).
- Player list with Kick, 30-minute Ban, and Slay actions.
- Map menu: Dust2, Mirage, Inferno, Ancient, Nuke.
- Round restart.
- Utility menu: set money to $16000, normal speed, or 1.25x speed.
- VIP ampoule command: `!vipampoule` / `css_vipampoule`; adds 10 HP once per round.
- Admin action log in `admin.log`.
- VIP membership is manually controlled in `vip.json` by SteamID64.

## Important limitations
- This is source code, not a compiled DLL. A .NET 8 SDK is required to build it.
- The plugin checks CounterStrikeSharp permissions. Give all three admins `@css/generic` and the appropriate flags in `configs/admins.json`:
  `@css/kick`, `@css/ban`, `@css/slay`, `@css/changemap`, `@css/cvar`.
- The three admins have equal authority in this plugin. There is deliberately no add/remove-admin menu.
- Mute/unmute and unban are not included in this first source package because their behavior depends on the server's ban/voice setup.
- Test on a private server first. Commands and game APIs can change between CounterStrikeSharp versions.

## Build on Windows
1. Install the .NET 8 SDK.
2. Open a terminal in this folder.
3. Run `build.bat`.
4. Copy the contents of `publish` into:
   `D:\CS2-Server\game\csgo\addons\counterstrikesharp\plugins\SH.AH.KS.GAMING.HUB`
5. Restart the dedicated server and check `meta list` / CounterStrikeSharp logs.

`vip.json` is copied next to the DLL by the build script. Add VIP SteamID64 values to its array, for example:
```json
{
  "vipSteamIds": ["7656119xxxxxxxxxx"]
}
```
Keep your real SteamID values private when sharing screenshots or files.
