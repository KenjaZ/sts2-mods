using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using STS2RitsuLib.Scaffolding.Content;

namespace TeamRevive.Downed;

/// <summary>
/// 借用原版 DieForYouPower 的图标路径。原版路径由 entry 推导（res://images/...），
/// 硬编码容易随版本变化，这里直接从 ModelDb 里取原版 power 自己的路径。
/// </summary>
internal static class IconResolver
{
    private static bool _resolved;
    private static PowerAssetProfile _profile = PowerAssetProfile.Empty;

    public static PowerAssetProfile DieForYou
    {
        get
        {
            if (!_resolved) Resolve();
            return _profile;
        }
    }

    public static void Resolve()
    {
        if (_resolved) return;
        _resolved = true;

        try
        {
            PowerModel? power = null;
            foreach (var candidate in ModelDb.AllPowers)
            {
                if (candidate is DieForYouPower) { power = candidate; break; }
            }

            if (power == null)
            {
                foreach (var candidate in ModelDb.AllPowers)
                {
                    if (candidate.Id.Entry.Contains("DIE_FOR_YOU")) { power = candidate; break; }
                }
            }

            if (power == null)
            {
                Entry.Logger.Info("[TeamRevive] die_for_you power not found; power icons fall back to default.");
                return;
            }

            _profile = new PowerAssetProfile(power.IconPath, power.ResolvedBigIconPath);
            Entry.Logger.Info($"[TeamRevive] die_for_you icon={power.IconPath} big={power.ResolvedBigIconPath}");
        }
        catch (Exception ex)
        {
            Entry.Logger.Info($"[TeamRevive] icon resolve failed: {ex.Message}");
        }
    }
}
