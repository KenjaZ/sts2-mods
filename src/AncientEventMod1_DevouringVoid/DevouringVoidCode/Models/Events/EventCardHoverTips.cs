using System.Collections.Generic;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;

namespace DevouringVoidMod.Models.Events;

/// <summary>
/// 事件选项的卡牌提示：优先显示卡牌预览，同时附带纯文本说明。
/// 纯文本说明是防御性兜底，保证即使卡牌预览容器未绘制，也能看清卡名与效果。
/// </summary>
internal static class EventCardHoverTips
{
    public static IEnumerable<IHoverTip> For<T>() where T : CardModel
    {
        foreach (var tip in HoverTipFactory.FromCardWithCardHoverTips<T>())
        {
            yield return tip;
        }

        var card = ModelDb.Card<T>();
        yield return new HoverTip(
            new LocString("cards", card.Id.Entry + ".title"),
            card.Description);
    }
}
