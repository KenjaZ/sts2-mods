using System;
using System.Text.Json;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Multiplayer.Transport;
using STS2RitsuLib.Networking.Sidecar;

namespace TeamRevive.Downed;

/// <summary>
/// 主机在开局前广播自己的战斗设置。客机只更新本次 run 的内存快照，
/// 不写回 JMC 配置；收不到快照时 EffectiveEnabled 为 false（fail-closed）。
/// </summary>
public sealed class HostSettingsMessage
{
    public int SchemaVersion { get; set; } = 1;
    public bool Enabled { get; set; }
    public bool LowerBoundOne { get; set; }
    public int DecayPercent { get; set; }
    public bool MultiplayerScaling { get; set; }
    public int RevivePenaltyPercent { get; set; }

    internal TeamReviveSettings.HostSnapshot ToSnapshot() =>
        new(Enabled, LowerBoundOne, Math.Clamp(DecayPercent, 0, 100),
            MultiplayerScaling, Math.Clamp(RevivePenaltyPercent, 0, 100));
}

internal static class HostSettingsSync
{
    private static readonly RitsuLibSidecarSyncMessageDescriptor<HostSettingsMessage> Descriptor = new(
        ModuleId: Entry.ModId,
        MessageKey: "host_settings",
        Serialize: static message => JsonSerializer.SerializeToUtf8Bytes(message),
        Deserialize: static bytes => JsonSerializer.Deserialize<HostSettingsMessage>(bytes)!,
        Handle: HandleAsync,
        LocationTargeted: false,
        // 必须在 LobbyBeginRunMessage 之前处理，不进入局内消息缓冲。
        ShouldBuffer: false,
        Mode: NetTransferMode.Reliable,
        FailurePolicy: RitsuLibSidecarSyncFailurePolicy.Required,
        BroadcastScope: RitsuLibSidecarSyncBroadcastScope.AllConnectedPeers,
        DispatchLocalOnBroadcast: false,
        ShouldBroadcast: false);

    public static void Initialize()
    {
        try
        {
            RitsuLibSidecarSyncMessages.Register(Descriptor);
        }
        catch (Exception ex)
        {
            Entry.Logger.Info($"[TeamRevive] host settings sync registration skipped: {ex.Message}");
        }
    }

    public static bool Broadcast(INetGameService netService, HostSettingsMessage message)
    {
        try
        {
            return RitsuLibSidecarSyncMessages.Broadcast(netService, Descriptor, message);
        }
        catch (Exception ex)
        {
            Entry.Logger.Info($"[TeamRevive] host settings broadcast failed: {ex.Message}");
            return false;
        }
    }

    private static Task HandleAsync(RitsuLibSidecarSyncMessageContext<HostSettingsMessage> context)
    {
        var message = context.Message;
        if (message == null || message.SchemaVersion != 1)
        {
            // 协议不匹配时不应用；TeamReviveSettings 保持 fail-closed。
            return Task.CompletedTask;
        }

        TeamReviveSettings.ApplyHostSnapshot(message.ToSnapshot());
        return Task.CompletedTask;
    }
}
