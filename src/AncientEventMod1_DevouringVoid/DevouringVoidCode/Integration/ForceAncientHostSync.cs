using System;
using System.Text.Json;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Multiplayer.Transport;
using STS2RitsuLib.Networking.Sidecar;

namespace DevouringVoidMod.Integration;

public sealed class ForceAncientSyncMessage
{
    public bool Enabled { get; set; }

    public bool ForceSecondUnknown { get; set; }
}

/// <summary>
/// 主机权威的 Act3 强制开关同步（参考 RelicTrade 的 RitsuLib Sidecar 广播）：
/// 主机在开局时广播自己的开关值，客户端只应用主机值，不采用本地开关。
/// 消息在 LobbyBeginRunMessage 之前发出，客户端必须在本地 GenerateRooms 之前收到。
/// </summary>
internal static class ForceAncientHostSync
{
    private static readonly RitsuLibSidecarSyncMessageDescriptor<ForceAncientSyncMessage> Descriptor = new(
        ModuleId: Entry.ModId,
        MessageKey: "force_act3_ancient",
        Serialize: static message => JsonSerializer.SerializeToUtf8Bytes(message),
        Deserialize: static bytes => JsonSerializer.Deserialize<ForceAncientSyncMessage>(bytes)!,
        Handle: HandleAsync,
        LocationTargeted: false,
        // 必须早于原版 LobbyBeginRunMessage 被处理；不进入原版 NetMessageBus 的局内缓冲。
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
        catch (Exception)
        {
        }
    }

    public static bool BroadcastHostForce(INetGameService netService, bool enabled, bool forceSecondUnknown)
    {
        try
        {
            bool ok = RitsuLibSidecarSyncMessages.Broadcast(
                netService,
                Descriptor,
                new ForceAncientSyncMessage { Enabled = enabled, ForceSecondUnknown = forceSecondUnknown });

            return ok;
        }
        catch (Exception)
        {
            return false;
        }
    }

    private static Task HandleAsync(RitsuLibSidecarSyncMessageContext<ForceAncientSyncMessage> context)
    {
        DevouringVoidSettings.ApplyHostForce(context.Message.Enabled, context.Message.ForceSecondUnknown);
        return Task.CompletedTask;
    }
}
