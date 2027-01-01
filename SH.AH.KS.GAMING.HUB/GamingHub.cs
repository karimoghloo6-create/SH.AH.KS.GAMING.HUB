using System.Text.Json;
using CounterStrikeSharp.API;
using CounterStrikeSharp.API.Core;
using CounterStrikeSharp.API.Modules.Admin;
using CounterStrikeSharp.API.Modules.Menu;

namespace SHAHKSGamingHub;

public sealed class GamingHub : BasePlugin
{
    public override string ModuleName => "SH.AH.KS.GAMING.HUB";
    public override string ModuleVersion => "1.0.0";
    public override string ModuleAuthor => "SH.AH.KS";

    private readonly HashSet<ulong> _vipIds = new();
    private readonly HashSet<ulong> _usedVipAmpoule = new();

    public override void Load(bool hotReload)
    {
        LoadVipConfig();

        // CounterStrikeSharp exposes css_admin as !admin in chat.
        AddCommand("css_admin", "Open SH.AH.KS.GAMING.HUB", (player, info) =>
        {
            if (player == null || !player.IsValid) return;
            if (!IsHubAdmin(player))
            {
                player.PrintToChat(" \x02[SH HUB]\x01 Access denied.");
                return;
            }
            OpenMainMenu(player);
        });

        AddCommand("css_vipampoule", "Use your once-per-round VIP +10 HP ampoule", (player, info) =>
        {
            if (player == null || !player.IsValid) return;
            UseVipAmpoule(player);
        });

        RegisterEventHandler<EventRoundStart>((ev, info) =>
        {
            _usedVipAmpoule.Clear();
            return HookResult.Continue;
        });
    }

    private static bool IsHubAdmin(CCSPlayerController player)
        => AdminManager.PlayerHasPermissions(player, "@css/generic")
           || AdminManager.PlayerHasPermissions(player, "@css/root");

    private void LoadVipConfig()
    {
        try
        {
            var path = Path.Combine(ModuleDirectory, "vip.json");
            if (!File.Exists(path))
                File.WriteAllText(path, "{\n  \"vipSteamIds\": []\n}\n");

            using var doc = JsonDocument.Parse(File.ReadAllText(path));
            if (doc.RootElement.TryGetProperty("vipSteamIds", out var ids) &&
                ids.ValueKind == JsonValueKind.Array)
            {
                foreach (var id in ids.EnumerateArray())
                {
                    if (id.ValueKind == JsonValueKind.String &&
                        ulong.TryParse(id.GetString(), out var steamId))
                        _vipIds.Add(steamId);
                    else if (id.ValueKind == JsonValueKind.Number &&
                             id.TryGetUInt64(out steamId))
                        _vipIds.Add(steamId);
                }
            }
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Could not read vip.json");
        }
    }

    private void UseVipAmpoule(CCSPlayerController player)
    {
        if (!_vipIds.Contains(player.SteamID))
        {
            player.PrintToChat(" \x02[SH VIP]\x01 You are not registered as VIP.");
            return;
        }

        if (_usedVipAmpoule.Contains(player.SteamID))
        {
            player.PrintToChat(" \x02[SH VIP]\x01 You have already used your ampoule this round.");
            return;
        }

        var pawn = player.PlayerPawn.Value;
        if (pawn == null || !pawn.IsValid || !player.PawnIsAlive)
        {
            player.PrintToChat(" \x02[SH VIP]\x01 You must be alive to use this.");
            return;
        }

        var newHealth = pawn.Health + 10;
        pawn.Health = newHealth;
        if (pawn.MaxHealth < newHealth) pawn.MaxHealth = newHealth;
        Utilities.SetStateChanged(pawn, "CBaseEntity", "m_iHealth");

        _usedVipAmpoule.Add(player.SteamID);
        player.PrintToChat($" \x04[SH VIP]\x01 Ampoule used: +10 HP ({newHealth} HP).");
    }

    private void OpenMainMenu(CCSPlayerController admin)
    {
        var menu = new ChatMenu("SH.AH.KS.GAMING.HUB");
        menu.AddMenuOption("Player manager", (p, o) => OpenPlayerMenu(p));
        menu.AddMenuOption("Change map", (p, o) => OpenMapMenu(p));
        menu.AddMenuOption("Round manager", (p, o) => OpenRoundMenu(p));
        menu.AddMenuOption("Server utilities", (p, o) => OpenUtilitiesMenu(p));
        menu.AddMenuOption("VIP list info", (p, o) =>
        {
            p.PrintToChat($" \x04[SH HUB]\x01 Registered VIP accounts: {_vipIds.Count}");
            OpenMainMenu(p);
        });
        MenuManager.OpenChatMenu(admin, menu);
    }

    private void OpenPlayerMenu(CCSPlayerController admin)
    {
        var menu = new ChatMenu("SH HUB - PLAYERS");
        foreach (var target in Utilities.GetPlayers()
                     .Where(x => x.IsValid && x.UserId != null && x.SteamID != admin.SteamID)
                     .ToList())
        {
            var userId = target.UserId!.Value;
            var name = target.PlayerName;
            menu.AddMenuOption(name, (p, o) => OpenTargetMenu(p, userId, name));
        }
        menu.AddMenuOption("Back", (p, o) => OpenMainMenu(p));
        MenuManager.OpenChatMenu(admin, menu);
    }

    private void OpenTargetMenu(CCSPlayerController admin, int userId, string displayName)
    {
        var target = Utilities.GetPlayerFromUserid(userId);
        if (target == null || !target.IsValid)
        {
            admin.PrintToChat(" \x02[SH HUB]\x01 Player is no longer connected.");
            OpenPlayerMenu(admin);
            return;
        }

        var menu = new ChatMenu($"PLAYER: {displayName}");
        menu.AddMenuOption("Kick", (p, o) =>
        {
            if (!CanUse(p, "@css/kick")) return;
            Server.ExecuteCommand($"kickid {userId}");
            LogAction(p, $"kick userid={userId}");
        });
        menu.AddMenuOption("Ban 30 minutes", (p, o) =>
        {
            if (!CanUse(p, "@css/ban")) return;
            Server.ExecuteCommand($"banid 30 {userId}");
            Server.ExecuteCommand($"kickid {userId}");
            LogAction(p, $"ban 30m userid={userId}");
        });
        menu.AddMenuOption("Slay", (p, o) =>
        {
            if (!CanUse(p, "@css/slay")) return;
            target.PlayerPawn.Value?.CommitSuicide(false, true);
            LogAction(p, $"slay userid={userId}");
        });
        menu.AddMenuOption("Back", (p, o) => OpenPlayerMenu(p));
        MenuManager.OpenChatMenu(admin, menu);
    }

    private void OpenMapMenu(CCSPlayerController admin)
    {
        var menu = new ChatMenu("SH HUB - MAPS");
        AddMap(menu, admin, "Dust2", "de_dust2");
        AddMap(menu, admin, "Mirage", "de_mirage");
        AddMap(menu, admin, "Inferno", "de_inferno");
        AddMap(menu, admin, "Ancient", "de_ancient");
        AddMap(menu, admin, "Nuke", "de_nuke");
        menu.AddMenuOption("Back", (p, o) => OpenMainMenu(p));
        MenuManager.OpenChatMenu(admin, menu);
    }

    private void AddMap(ChatMenu menu, CCSPlayerController admin, string label, string map)
    {
        menu.AddMenuOption(label, (p, o) =>
        {
            if (!CanUse(p, "@css/changemap")) return;
            Server.ExecuteCommand($"changelevel {map}");
            LogAction(p, $"change map={map}");
        });
    }

    private void OpenRoundMenu(CCSPlayerController admin)
    {
        var menu = new ChatMenu("SH HUB - ROUND");
        menu.AddMenuOption("Restart round in 1 second", (p, o) =>
        {
            if (!CanUse(p, "@css/cvar")) return;
            Server.ExecuteCommand("mp_restartgame 1");
            LogAction(p, "restart round");
        });
        menu.AddMenuOption("Back", (p, o) => OpenMainMenu(p));
        MenuManager.OpenChatMenu(admin, menu);
    }

    private void OpenUtilitiesMenu(CCSPlayerController admin)
    {
        var menu = new ChatMenu("SH HUB - UTILITIES");
        menu.AddMenuOption("Set target money to $16000", (p, o) => OpenUtilityPlayerMenu(p, "money"));
        menu.AddMenuOption("Set target speed to normal", (p, o) => OpenUtilityPlayerMenu(p, "speed"));
        menu.AddMenuOption("Set target speed to 1.25x", (p, o) => OpenUtilityPlayerMenu(p, "fast"));
        menu.AddMenuOption("Back", (p, o) => OpenMainMenu(p));
        MenuManager.OpenChatMenu(admin, menu);
    }

    private void OpenUtilityPlayerMenu(CCSPlayerController admin, string action)
    {
        var menu = new ChatMenu($"SH HUB - {action.ToUpperInvariant()}");
        foreach (var target in Utilities.GetPlayers()
                     .Where(x => x.IsValid && x.UserId != null).ToList())
        {
            var userId = target.UserId!.Value;
            menu.AddMenuOption(target.PlayerName, (p, o) =>
            {
                var current = Utilities.GetPlayerFromUserid(userId);
                if (current?.PlayerPawn.Value == null) return;

                if (action == "money")
                {
                    if (!CanUse(p, "@css/cvar")) return;
                    var money = current.InGameMoneyServices;
                    if (money == null) return;
                    money.Account = 16000;
                    Utilities.SetStateChanged(current, "CCSPlayerController", "m_pInGameMoneyServices");
                }
                else
                {
                    if (!CanUse(p, "@css/cvar")) return;
                    current.PlayerPawn.Value.VelocityModifier = action == "fast" ? 1.25f : 1.0f;
                }
                LogAction(p, $"{action} userid={userId}");
                p.PrintToChat(" \x04[SH HUB]\x01 Action applied.");
            });
        }
        menu.AddMenuOption("Back", (p, o) => OpenUtilitiesMenu(p));
        MenuManager.OpenChatMenu(admin, menu);
    }

    private bool CanUse(CCSPlayerController player, string permission)
    {
        if (IsHubAdmin(player) && AdminManager.PlayerHasPermissions(player, permission))
            return true;

        player.PrintToChat($" \x02[SH HUB]\x01 Missing permission: {permission}");
        return false;
    }

    private void LogAction(CCSPlayerController admin, string action)
    {
        var line = $"[{DateTime.UtcNow:O}] admin={admin.SteamID} name=\"{admin.PlayerName}\" action={action}{Environment.NewLine}";
        try
        {
            File.AppendAllText(Path.Combine(ModuleDirectory, "admin.log"), line);
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Could not write admin.log");
        }
    }
}
