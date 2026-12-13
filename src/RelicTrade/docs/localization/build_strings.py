# Relic Trade - localization string table
# Generates:
#   RelicTrade-strings.txt  (human-readable master, <KEY> + [ZH]/[EN])
#   zhs.json / eng.json     (flat key -> text, for the mod loader)
import json
import os
import re
from collections import OrderedDict

ROOT = r"D:\DSH Workspace\Mods\docs\localization"
os.makedirs(ROOT, exist_ok=True)

STRINGS = []


def add(table, key, zh, en):
    STRINGS.append({"table": table, "key": key, "zh": zh, "en": en})


# ---------------------------------------------------------------- rest_site_ui
add("trade_ui", "OPTION_RELIC_TRADE.name", "交换", "Trade")
add("trade_ui", "OPTION_RELIC_TRADE.description",
    "与队友交换遗物。预计价格：{Price} 金币（每人 {Share}）。",
    "Trade relics with a teammate. Estimated price: {Price} gold ({Share} each).")
add("trade_ui", "OPTION_RELIC_TRADE.descriptionFree",
    "与队友交换遗物。本次交换免费。",
    "Trade relics with a teammate. This trade is free.")
add("trade_ui", "OPTION_RELIC_TRADE.descriptionDisabled",
    "当前无法交换。",
    "Trading is currently unavailable.")
add("trade_ui", "OPTION_RELIC_TRADE.reasonNoPartner",
    "没有可交换的队友。", "No eligible teammate.")
add("trade_ui", "OPTION_RELIC_TRADE.reasonNoRelic",
    "没有可交换的遗物。", "No tradable relics.")
add("trade_ui", "OPTION_RELIC_TRADE.reasonBusy",
    "你正在与其他玩家交易。", "You are already trading with another player.")
add("trade_ui", "OPTION_RELIC_TRADE.reasonNoAction",
    "没有剩余的休息行动。", "No rest action left.")
add("trade_ui", "OPTION_RELIC_TRADE.reasonSingleplayer",
    "单人模式无法交换。", "Trading is only available in multiplayer.")
add("trade_ui", "OPTION_RELIC_TRADE.reasonNoSameRarity",
    "没有同稀有度的交换对象。", "No teammate has a relic of the same rarity.")

# ---------------------------------------------------------------- trade_ui: window / labels
add("trade_ui", "TRADE_WINDOW_TITLE", "遗物交换", "Relic Trade")
add("trade_ui", "TRADE_WINDOW_SUBTITLE", "休息处 · 联机", "Rest Site · Multiplayer")
add("trade_ui", "TRADE_PARTNER_LABEL", "正在与", "Trading with")
add("trade_ui", "TRADE_PARTNER_FALLBACK", "队友", "Teammate")
add("trade_ui", "TRADE_COLUMN_PARTNER_RELICS", "队友遗物", "Teammate's Relics")
add("trade_ui", "TRADE_COLUMN_MY_RELICS", "我的遗物", "My Relics")
add("trade_ui", "TRADE_MY_OFFER", "我的选择", "My Offer")
add("trade_ui", "TRADE_THEIR_OFFER", "对方选择", "Their Offer")
add("trade_ui", "TRADE_PRICE_LABEL", "预计价格", "Estimated Price")
add("trade_ui", "TRADE_PRICE_FREE", "免费", "Free")
add("trade_ui", "TRADE_PRICE_TOTAL", "{Price} 金币", "{Price} gold")
add("trade_ui", "TRADE_PRICE_EACH", "每人 {Share}", "{Share} each")
add("trade_ui", "TRADE_PRICE_FORMAT", "共 {Price} 金币（每人 {Share}）",
    "{Price} gold total ({Share} each)")
add("trade_ui", "TRADE_PRICE_FORMAT_FREE", "本次交换免费", "This trade is free")
add("trade_ui", "TRADE_GOLD_UNIT", "金币", "gold")
add("trade_ui", "TRADE_SECONDS_FORMAT", "{Seconds} 秒", "{Seconds}s")
add("trade_ui", "TRADE_LABEL_OFFER", "换出", "Offer")
add("trade_ui", "TRADE_LABEL_RECEIVE", "换入", "Receive")
add("trade_ui", "TRADE_LABEL_TIMER", "剩余时间", "Time left")
add("trade_ui", "TRADE_LABEL_SELECTED", "已选择", "Selected")
add("trade_ui", "TRADE_LABEL_EMPTY", "未选择", "Not selected")
add("trade_ui", "TRADE_LABEL_UNAVAILABLE", "不可用", "Unavailable")
add("trade_ui", "TRADE_LABEL_USED_UP", "已用尽", "Used up")
add("trade_ui", "TRADE_LABEL_MELTED", "已融化", "Melted")
add("trade_ui", "TRADE_LABEL_PET", "宠物遗物", "Pet relic")
add("trade_ui", "TRADE_LABEL_STACKABLE", "可堆叠", "Stackable")
add("trade_ui", "TRADE_LABEL_WAITING", "等待中", "Waiting")
add("trade_ui", "TRADE_LABEL_CONFIRMED", "已确认", "Confirmed")

# ---------------------------------------------------------------- trade_ui: status
add("trade_ui", "TRADE_STATUS_WAITING_START", "正在等待交易开始…", "Waiting for the trade to start…")
add("trade_ui", "TRADE_STATUS_WAITING_ACCEPT", "等待对方接受…", "Waiting for the other player to accept…")
add("trade_ui", "TRADE_STATUS_SELECTING", "请选择要交换的遗物", "Choose a relic to trade")
add("trade_ui", "TRADE_STATUS_WAITING_OTHER_SELECT", "等待对方选择…", "Waiting for the other player to choose…")
add("trade_ui", "TRADE_STATUS_WAITING_OTHER_CONFIRM", "等待对方确认…", "Waiting for the other player to confirm…")
add("trade_ui", "TRADE_STATUS_OTHER_CONFIRMED", "对方已确认", "The other player has confirmed")
add("trade_ui", "TRADE_STATUS_VALIDATING", "正在校验…", "Validating…")
add("trade_ui", "TRADE_STATUS_COMMITTING", "交换中…", "Trading…")
add("trade_ui", "TRADE_STATUS_SUCCESS", "交换成功", "Trade complete")
add("trade_ui", "TRADE_STATUS_CANCELLED", "已取消", "Cancelled")
add("trade_ui", "TRADE_STATUS_DECLINED", "对方拒绝了交换", "The other player declined the trade")
add("trade_ui", "TRADE_STATUS_TIMEOUT", "请求超时", "The request timed out")
add("trade_ui", "TRADE_STATUS_DISCONNECTED", "连接已断开", "Disconnected")
add("trade_ui", "TRADE_STATUS_PRICE_UPDATED", "价格已更新", "Price updated")

# ---------------------------------------------------------------- trade_ui: buttons
add("trade_ui", "TRADE_BUTTON_CONFIRM", "确认", "Confirm")
add("trade_ui", "TRADE_BUTTON_CANCEL", "取消", "Cancel")
add("trade_ui", "TRADE_BUTTON_ACCEPT", "接受", "Accept")
add("trade_ui", "TRADE_BUTTON_DECLINE", "拒绝", "Decline")
add("trade_ui", "TRADE_BUTTON_CLOSE", "关闭", "Close")
add("trade_ui", "TRADE_BUTTON_RETRY", "重试", "Retry")

# ---------------------------------------------------------------- trade_ui: hints
add("trade_ui", "TRADE_HINT_SAME_RARITY", "只能交换同稀有度遗物", "Only relics of the same rarity can be traded")
add("trade_ui", "TRADE_HINT_SELECT_ONE", "选择一件遗物", "Select one relic")
add("trade_ui", "TRADE_HINT_BOTH_CONFIRM", "双方确认后才会交换", "The trade completes only after both players confirm")
add("trade_ui", "TRADE_HINT_NO_TRADABLE", "没有可交换的遗物", "No tradable relics")
add("trade_ui", "TRADE_HINT_UNTRADABLE", "灰色的遗物不可交换", "Greyed-out relics cannot be traded")
add("trade_ui", "TRADE_HINT_TARGET_NO_SAME_RARITY", "对方没有同稀有度遗物", "The other player has no relic of the same rarity")
add("trade_ui", "TRADE_HINT_POST_TRADE_DUPLICATE", "交换后会产生重复遗物", "This trade would create a duplicate relic")
add("trade_ui", "TRADE_HINT_ACTION_COST", "交换会消耗双方各一次休息行动", "Trading spends one rest action from each player")
add("trade_ui", "TRADE_HINT_PRICE_RISES", "价格会随全队成交次数上跳", "The price rises with each completed trade")
add("trade_ui", "TRADE_HINT_TENT", "有帐篷的玩家可以继续行动", "Players with a tent can act again")
add("trade_ui", "TRADE_HINT_TARGET_BUSY", "对方正在与其他玩家交易", "The other player is already trading")

# ---------------------------------------------------------------- trade_ui: invite
add("trade_ui", "TRADE_INVITE_TITLE", "交换请求", "Trade Request")
add("trade_ui", "TRADE_INVITE_BODY", "{PlayerName} 想和你交换遗物。", "{PlayerName} wants to trade relics with you.")
add("trade_ui", "TRADE_INVITE_PRICE", "预计价格：{Price} 金币（每人 {Share}）",
    "Estimated price: {Price} gold ({Share} each)")
add("trade_ui", "TRADE_INVITE_TIMER", "{Seconds} 秒后自动拒绝", "Auto-declines in {Seconds}s")
add("trade_ui", "TRADE_INVITE_SENT", "邀请已发送，等待对方回应…", "Invite sent. Waiting for a response…")
add("trade_ui", "TRADE_INVITE_EXPIRED", "邀请已过期", "The invite expired")
add("trade_ui", "TRADE_INVITE_CANCELLED", "邀请已取消", "The invite was cancelled")

# ---------------------------------------------------------------- trade_ui: teammate list
add("trade_ui", "TRADE_TEAMMATE_IDLE", "空闲", "Idle")
add("trade_ui", "TRADE_TEAMMATE_RESTING", "休息中", "Resting")
add("trade_ui", "TRADE_TEAMMATE_SMITHING", "锻造中", "Smithing")
add("trade_ui", "TRADE_TEAMMATE_MENDING", "愈合中", "Mending")
add("trade_ui", "TRADE_TEAMMATE_TRADING", "交换中", "Trading")
add("trade_ui", "TRADE_TEAMMATE_DONE", "已结束", "Done")
add("trade_ui", "TRADE_TEAMMATE_CAN_CONTINUE", "可继续行动", "Can act again")
add("trade_ui", "TRADE_TEAMMATE_NO_ACTION", "没有剩余行动", "No actions left")
add("trade_ui", "TRADE_TEAMMATE_NO_RELIC", "没有可交换遗物", "No tradable relics")
add("trade_ui", "TRADE_TEAMMATE_NO_SAME_RARITY", "没有同稀有度遗物", "No same-rarity relic")
add("trade_ui", "TRADE_TEAMMATE_BUSY", "正在交换中", "Already trading")
add("trade_ui", "TRADE_TEAMMATE_OFFLINE", "已离开", "Left")
add("trade_ui", "TRADE_TEAMMATE_SELECT_PROMPT", "选择一名队友", "Choose a teammate")
add("trade_ui", "TRADE_TEAMMATE_SELECT_HINT", "只能选择仍有交换行动的队友",
    "Only teammates with a trade action available can be selected")

# ---------------------------------------------------------------- trade_ui: errors
add("trade_ui", "TRADE_ERROR_NO_PARTNER", "没有可交换的队友", "No eligible teammate")
add("trade_ui", "TRADE_ERROR_NO_RELIC", "你还没有可交换的遗物", "You have no tradable relics")
add("trade_ui", "TRADE_ERROR_TARGET_NO_RELIC", "对方没有可交换的遗物", "The other player has no tradable relics")
add("trade_ui", "TRADE_ERROR_SAME_RARITY", "只能交换同稀有度遗物", "Only relics of the same rarity can be traded")
add("trade_ui", "TRADE_ERROR_TARGET_NO_SAME_RARITY", "对方没有同稀有度遗物", "The other player has no relic of the same rarity")
add("trade_ui", "TRADE_ERROR_POST_TRADE_DUPLICATE", "交换后会产生重复遗物",
    "This trade would create a duplicate relic")
add("trade_ui", "TRADE_ERROR_USED_UP", "已用尽的遗物不能交换", "Used-up relics cannot be traded")
add("trade_ui", "TRADE_ERROR_MELTED", "已融化的遗物不能交换", "Melted relics cannot be traded")
add("trade_ui", "TRADE_ERROR_PET", "宠物类遗物不能交换", "Pet relics cannot be traded")
add("trade_ui", "TRADE_ERROR_STACKABLE", "可堆叠遗物不能交换", "Stackable relics cannot be traded")
add("trade_ui", "TRADE_ERROR_NOT_ENOUGH_GOLD", "金币不足", "Not enough gold")
add("trade_ui", "TRADE_ERROR_PARTNER_NOT_ENOUGH_GOLD", "队友金币不足", "Your teammate doesn't have enough gold")
add("trade_ui", "TRADE_ERROR_PRICE_CHANGED", "价格已更新，请重新确认",
    "The price changed. Please confirm again")
add("trade_ui", "TRADE_ERROR_BUSY_SELF", "你正在与其他玩家交易", "You are already trading with another player")
add("trade_ui", "TRADE_ERROR_BUSY_TARGET", "该玩家正在与其他玩家交易", "That player is already trading")
add("trade_ui", "TRADE_ERROR_NO_ACTION_SELF", "你没有剩余的交换行动", "You have no trade action left")
add("trade_ui", "TRADE_ERROR_NO_ACTION_TARGET", "对方没有剩余的交换行动", "The other player has no trade action left")
add("trade_ui", "TRADE_ERROR_TARGET_LEFT", "对方已离开", "The other player left")
add("trade_ui", "TRADE_ERROR_DISCONNECTED", "连接已断开", "Disconnected")
add("trade_ui", "TRADE_ERROR_HOST_REJECTED", "主机拒绝了本次交换", "The host rejected this trade")
add("trade_ui", "TRADE_ERROR_STALE", "交易状态已过期，请重试", "This trade is stale. Try again")
add("trade_ui", "TRADE_ERROR_INTERNAL", "交换失败，请稍后重试", "The trade failed. Please try again")
add("trade_ui", "TRADE_ERROR_TIMEOUT", "操作超时", "The operation timed out")
add("trade_ui", "TRADE_ERROR_VALIDATION", "交换条件已变化，请重试", "The trade conditions changed. Try again")

# ---------------------------------------------------------------- trade_ui: toasts
add("trade_ui", "TRADE_TOAST_SUCCESS", "交换成功", "Trade complete")
add("trade_ui", "TRADE_TOAST_CANCELLED", "交换已取消", "Trade cancelled")
add("trade_ui", "TRADE_TOAST_DECLINED", "对方拒绝了交换", "The other player declined the trade")
add("trade_ui", "TRADE_TOAST_TIMEOUT", "交换请求超时", "The trade request timed out")
add("trade_ui", "TRADE_TOAST_DISCONNECTED", "对方已断开，交换取消", "The other player disconnected. Trade cancelled")
add("trade_ui", "TRADE_TOAST_PRICE_UPDATED", "价格已更新为 {Price} 金币", "Price updated to {Price} gold")
add("trade_ui", "TRADE_TOAST_HOST_SETTINGS", "已应用主机设置", "Host settings applied")
add("trade_ui", "TRADE_TOAST_LEFT", "对方已离开，交换取消", "The other player left. Trade cancelled")
add("trade_ui", "TRADE_TOAST_INVITE_SENT", "交换邀请已发送", "Trade invite sent")

# ---------------------------------------------------------------- trade_ui: tooltips
add("trade_ui", "TRADE_TOOLTIP_TRADABLE", "可交换", "Tradable")
add("trade_ui", "TRADE_TOOLTIP_UNTRADABLE", "不可交换", "Not tradable")
add("trade_ui", "TRADE_TOOLTIP_SAME_RARITY", "同稀有度", "Same rarity")
add("trade_ui", "TRADE_TOOLTIP_PRICE_RULE", "价格由全队成交次数决定",
    "The price depends on the team's completed trades")
add("trade_ui", "TRADE_TOOLTIP_ACTION_COST", "消耗双方各一次休息行动",
    "Spends one rest action from each player")
add("trade_ui", "TRADE_TOOLTIP_TENT", "有帐篷：可以继续行动", "Tent: can act again")

# ---------------------------------------------------------------- settings_ui
add("trade_ui", "TRADE_SETTINGS_SECTION", "遗物交换", "Relic Trade")
add("trade_ui", "TRADE_SETTINGS_PRICE_ENABLED", "开启交换价格", "Enable trade price")
add("trade_ui", "TRADE_SETTINGS_PRICE_ENABLED_DESC", "关闭后，交换不消耗金币。",
    "When disabled, trades cost no gold.")
add("trade_ui", "TRADE_SETTINGS_BASE_PRICE", "底价", "Base price")
add("trade_ui", "TRADE_SETTINGS_BASE_PRICE_DESC", "第一次交换的总价，必须是 10 的倍数。",
    "Total price of the first trade. Must be a multiple of 10.")
add("trade_ui", "TRADE_SETTINGS_PRICE_STEP", "每次增加", "Price increase")
add("trade_ui", "TRADE_SETTINGS_PRICE_STEP_DESC", "每次成功交换后，总价增加的数量，必须是 10 的倍数。",
    "Added to the total price after each completed trade. Must be a multiple of 10.")
add("trade_ui", "TRADE_SETTINGS_INFINITE", "无限次交易", "Unlimited trades")
add("trade_ui", "TRADE_SETTINGS_INFINITE_DESC",
    "开启后，有帐篷的玩家可以重复交易；没有帐篷的玩家仍只能行动一次。",
    "When enabled, players with a tent can trade repeatedly. Players without a tent still act only once.")
add("trade_ui", "TRADE_SETTINGS_HOST_ONLY", "联机时以主机设置为准",
    "In multiplayer, the host's settings are used")
add("trade_ui", "TRADE_SETTINGS_INVALID_MULTIPLE", "必须是 10 的倍数", "Must be a multiple of 10")
add("trade_ui", "TRADE_SETTINGS_VALUE_TOO_LARGE", "数值过大", "Value is too large")


def validate():
    keys = [row["key"] for row in STRINGS]
    if len(keys) != len(set(keys)):
        seen = set()
        dupes = sorted({k for k in keys if k in seen or seen.add(k)})
        raise SystemExit(f"duplicate keys: {dupes}")

    errors = []
    for row in STRINGS:
        zh_ph = set(re.findall(r"\{(\w+)\}", row["zh"]))
        en_ph = set(re.findall(r"\{(\w+)\}", row["en"]))
        if zh_ph != en_ph:
            errors.append(f"{row['key']}: zh={sorted(zh_ph)} en={sorted(en_ph)}")
    if errors:
        raise SystemExit("placeholder mismatch:\n" + "\n".join(errors))
    print(f"validated {len(keys)} unique keys; placeholders match")


def main():
    validate()
    # group by table, preserving insertion order
    tables = OrderedDict()
    for row in STRINGS:
        tables.setdefault(row["table"], []).append(row)

    # master text
    lines = [
        "# Relic Trade - localization strings",
        "#",
        "# Format:",
        "#   <KEY>",
        "#   [ZH]Simplified Chinese",
        "#   [EN]English",
        "#",
        "# Add a language by appending another [XX] line to each entry.",
        "# Placeholders: {PlayerName} {Price} {Share} {Seconds}",
        "#",
        "# ALL keys live in the single mod-only table `trade_ui`.",
        "# NEVER ship rest_site_ui.json or settings_ui.json: same-name files replace",
        "# the vanilla tables and make the whole settings/rest-site UI print raw keys.",
        "",
    ]
    for table, rows in tables.items():
        lines.append(f"## {table}")
        lines.append("")
        for row in rows:
            lines.append(f"<{row['key']}>")
            lines.append(f"[ZH]{row['zh']}")
            lines.append(f"[EN]{row['en']}")
            lines.append("")
    with open(os.path.join(ROOT, "RelicTrade-strings.txt"), "w", encoding="utf-8") as f:
        f.write("\n".join(lines).rstrip() + "\n")

    # flat JSON per language
    for lang in ("zh", "en"):
        data = OrderedDict((row["key"], row[lang]) for row in STRINGS)
        with open(os.path.join(ROOT, f"{lang}.json"), "w", encoding="utf-8") as f:
            json.dump(data, f, ensure_ascii=False, indent=2)
            f.write("\n")

    # table-specific JSON per language
    table_dir = os.path.join(ROOT, "tables")
    os.makedirs(table_dir, exist_ok=True)
    for table, rows in tables.items():
        for lang in ("zh", "en"):
            data = OrderedDict((row["key"], row[lang]) for row in rows)
            with open(os.path.join(table_dir, f"{table}.{lang}.json"), "w", encoding="utf-8") as f:
                json.dump(data, f, ensure_ascii=False, indent=2)
                f.write("\n")

    print(f"wrote {len(STRINGS)} strings across {len(tables)} tables")
    for table, rows in tables.items():
        print(f"  {table}: {len(rows)}")


if __name__ == "__main__":
    main()
