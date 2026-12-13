using Godot;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Platform;
using MegaCrit.Sts2.Core.Runs;
using RelicTrade.Testing;
using RelicTrade.Trade;

namespace RelicTrade.UI;

/// <summary>
/// Plain-code functional UI for the test build. It intentionally uses no baked text:
/// every label is filled from the localization tables.
/// </summary>
internal static class TradeUi
{
    private static Control? _root;
    private static ColorRect? _background;
    private static UiMode _mode;
    private static string? _lastWindowLog;

    private enum UiMode
    {
        None,
        Picker,
        Invite,
        Window
    }

    private static string L(string key) => new LocString("trade_ui", key).GetFormattedText();

    private static string L(string key, params (string Name, string Value)[] vars)
    {
        var loc = new LocString("trade_ui", key);
        foreach (var (name, value) in vars) loc.Add(name, value);
        return loc.GetFormattedText();
    }

    private static string PlayerName(Player player) => PlayerName(player.NetId);

    private static string PlayerName(ulong netId)
    {
        try
        {
            var platform = RunManager.Instance?.NetService?.Platform ?? PlatformType.None;
            var name = PlatformUtil.GetPlayerNameRaw(platform, netId);
            return string.IsNullOrWhiteSpace(name) ? $"Player {netId}" : name;
        }
        catch
        {
            return $"Player {netId}";
        }
    }

    public static void ShowPicker(Player owner, Action<Player> onPick, Action onCancel)
    {
        var teammates = TradeManager.Players
            .Where(player => player.NetId != owner.NetId)
            .ToList();
        var rows = Math.Max(4, (teammates.Count + 1) / 2);

        UiProbe.EnsureState();
        _mode = UiMode.Picker;
        RestSiteTestLog.Event("trade_ui_show", new
        {
            mode = "picker",
            local = TradeManager.LocalNetId,
            candidates = teammates.Count
        });
        Build(panel =>
        {
            Title(panel, L("TRADE_TEAMMATE_SELECT_PROMPT"));
            Hint(panel, L("TRADE_TEAMMATE_SELECT_HINT"));

            const int cellWidth = 310;
            const int cellHeight = 90;
            const int viewportHeight = 360; // four rows; extra rows scroll.
            var lineColor = new Color(0.62f, 0.52f, 0.36f, 0.36f);

            var scroll = new ScrollContainer
            {
                CustomMinimumSize = new Vector2(620, viewportHeight),
                HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
                VerticalScrollMode = ScrollContainer.ScrollMode.Auto
            };
            panel.AddChild(scroll);

            var pickerGrid = new Control
            {
                CustomMinimumSize = new Vector2(620, rows * cellHeight)
            };
            scroll.AddChild(pickerGrid);

            // One empty cell per slot, then thin 丰 dividers.
            for (var slot = 0; slot < rows * 2; slot++)
            {
                var col = slot % 2;
                var row = slot / 2;
                var empty = new Panel
                {
                    Position = new Vector2(col * cellWidth + 6, row * cellHeight + 6),
                    Size = new Vector2(cellWidth - 12, cellHeight - 12),
                    MouseFilter = Control.MouseFilterEnum.Ignore
                };
                var style = new StyleBoxFlat
                {
                    BgColor = new Color(0.045f, 0.035f, 0.025f, 0.55f),
                    CornerRadiusTopLeft = 8,
                    CornerRadiusTopRight = 8,
                    CornerRadiusBottomLeft = 8,
                    CornerRadiusBottomRight = 8
                };
                empty.AddThemeStyleboxOverride("panel", style);
                pickerGrid.AddChild(empty);
            }

            for (var line = 1; line < rows; line++)
            {
                pickerGrid.AddChild(new ColorRect
                {
                    Position = new Vector2(0, line * cellHeight),
                    Size = new Vector2(620, 1),
                    Color = lineColor,
                    MouseFilter = Control.MouseFilterEnum.Ignore
                });
            }
            pickerGrid.AddChild(new ColorRect
            {
                Position = new Vector2(cellWidth, 0),
                Size = new Vector2(1, rows * cellHeight),
                Color = lineColor,
                MouseFilter = Control.MouseFilterEnum.Ignore
            });

            for (var i = 0; i < teammates.Count; i++)
            {
                var player = teammates[i];
                var col = i % 2;
                var row = i / 2;
                var reason = PartnerBlockedReason(player);
                var x = col * cellWidth;
                var y = row * cellHeight;

                var reasonLabel = new Label
                {
                    Text = reason ?? "",
                    Position = new Vector2(x + 10, y + 3),
                    Size = new Vector2(cellWidth - 20, 17),
                    HorizontalAlignment = HorizontalAlignment.Center
                };
                reasonLabel.AddThemeFontSizeOverride("font_size", 13);
                reasonLabel.AddThemeColorOverride("font_color", new Color(0.88f, 0.58f, 0.38f));
                pickerGrid.AddChild(reasonLabel);

                var button = MakeButton(PlayerName(player), "button_confirm.png", cellWidth - 20);
                button.Position = new Vector2(x + 10, y + 21);
                button.CustomMinimumSize = new Vector2(cellWidth - 20, 60);
                button.Size = new Vector2(cellWidth - 20, 60);
                button.Icon = player.Character.IconTexture;
                button.ExpandIcon = false;
                button.IconAlignment = HorizontalAlignment.Left;
                button.Alignment = HorizontalAlignment.Left;
                button.AddThemeConstantOverride("icon_max_width", 42);
                button.AddThemeFontSizeOverride("font_size", 19);
                button.Disabled = reason != null;
                button.Modulate = reason != null
                    ? new Color(0.55f, 0.55f, 0.55f, 1f)
                    : Colors.White;
                button.Pressed += () =>
                {
                    onPick(player);
                    CloseRoot();
                };
                pickerGrid.AddChild(button);

                UiProbe.Register(button, $"rt_pick_{player.NetId}", "teammate", new
                {
                    netId = player.NetId,
                    name = PlayerName(player),
                    reason,
                    blocked = reason != null
                });
            }

            var cancel = MakeButton(L("TRADE_BUTTON_CANCEL"), "button_cancel.png");
            cancel.Pressed += () =>
            {
                onCancel();
                CloseRoot();
            };
            UiProbe.Register(cancel, "rt_picker_cancel", "button", new { action = "cancel" });
            var spacer = new Control { SizeFlagsVertical = Control.SizeFlags.ExpandFill };
            panel.AddChild(spacer);
            panel.AddChild(cancel);
        }, 680, 560);
    }

    private static string? PartnerBlockedReason(Player player)
    {
        if (TradeManager.IsBusy(player)) return L("TRADE_TEAMMATE_BUSY");
        if (!TradeManager.HasRestAction(player)) return L("TRADE_TEAMMATE_NO_ACTION");
        if (!TradeEligibility.HasTradableRelic(player)) return L("TRADE_TEAMMATE_NO_RELIC");
        if (!TradeManager.CanAfford(player))
            return L("TRADE_TEAMMATE_NO_GOLD", ("Share", TradeManager.CurrentShare.ToString()));
        return null;
    }

    public static void ShowInvite(ulong from, int price, int share, Action<bool> onResponse)
    {
        UiProbe.EnsureState();
        _mode = UiMode.Invite;
        RestSiteTestLog.Event("trade_ui_show", new
        {
            mode = "invite",
            local = TradeManager.LocalNetId,
            from,
            price,
            share
        });
        Build(panel =>
        {
            panel.AddChild(new Control { SizeFlagsVertical = Control.SizeFlags.ExpandFill });
            Title(panel, L("TRADE_INVITE_TITLE"));
            Hint(panel, L("TRADE_INVITE_BODY", ("PlayerName", PlayerName(from))));
            Hint(panel, L("TRADE_INVITE_PRICE",
                ("Price", price.ToString()), ("Share", share.ToString())));

            var spacer = new Control { SizeFlagsVertical = Control.SizeFlags.ExpandFill };
            panel.AddChild(spacer);

            var row = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
            row.AddThemeConstantOverride("separation", 12);
            panel.AddChild(row);

            var decline = MakeButton(L("TRADE_BUTTON_DECLINE"), "button_cancel.png");
            decline.Pressed += () =>
            {
                onResponse(false);
                CloseRoot();
            };
            row.AddChild(decline);
            UiProbe.Register(decline, "rt_invite_decline", "button", new { action = "decline", from });

            var accept = MakeButton(L("TRADE_BUTTON_ACCEPT"), "button_confirm.png");
            accept.Pressed += () =>
            {
                // Do not CloseRoot here: on the host, accepting immediately starts
                // the trade window; closing after onResponse would close that window.
                onResponse(true);
            };
            row.AddChild(accept);
            UiProbe.Register(accept, "rt_invite_accept", "button", new { action = "accept", from });
        }, 680, 400);
    }

    public static void ShowWindow()
    {
        var session = TradeManager.Local;
        if (session == null) return;

        UiProbe.EnsureState();
        _mode = UiMode.Window;

        // UpdateWindow rebuilds on every state broadcast; only log when the visible state changes,
        // so a normal trade leaves a handful of lines instead of dozens of duplicates.
        var signature = string.Join('|',
            session.TradeId, session.MyConfirmed, session.OtherConfirmed,
            session.MyIndex, session.OtherIndex, session.Price, session.Share);
        if (!string.Equals(signature, _lastWindowLog, StringComparison.Ordinal))
        {
            _lastWindowLog = signature;
            RestSiteTestLog.Event("trade_ui_show", new
            {
                mode = "window",
                local = TradeManager.LocalNetId,
                trade = session.TradeId,
                a = session.A,
                b = session.B,
                initiator = session.IsInitiator,
                price = session.Price,
                share = session.Share,
                myIndex = session.MyIndex,
                otherIndex = session.OtherIndex,
                myConfirmed = session.MyConfirmed,
                otherConfirmed = session.OtherConfirmed
            });
        }
        Build(panel =>
        {
            Title(panel, L("TRADE_WINDOW_TITLE"));

            var me = TradeManager.GetPlayer(session.IsInitiator ? session.A : session.B);
            var other = TradeManager.GetPlayer(session.IsInitiator ? session.B : session.A);
            if (me == null || other == null) return;

            Hint(panel, L("TRADE_PARTNER_LABEL") + " " + PlayerName(other));

            var columns = new HBoxContainer();
            columns.AddThemeConstantOverride("separation", 16);
            panel.AddChild(columns);

            columns.AddChild(MakeRelicColumn(L("TRADE_COLUMN_PARTNER_RELICS"), other, null, false));
            columns.AddChild(MakeCenter(session, me, other));
            columns.AddChild(MakeRelicColumn(L("TRADE_COLUMN_MY_RELICS"), me, session, true));

            var status = new Label
            {
                Text = StatusText(session),
                HorizontalAlignment = HorizontalAlignment.Center
            };
            status.AddThemeFontSizeOverride("font_size", 22);
            panel.AddChild(status);

            var hint = new Label
            {
                Text = HintText(session, me, other),
                HorizontalAlignment = HorizontalAlignment.Center
            };
            hint.AddThemeFontSizeOverride("font_size", 15);
            panel.AddChild(hint);

            var buttons = new HBoxContainer();
            buttons.AddThemeConstantOverride("separation", 12);
            buttons.Alignment = BoxContainer.AlignmentMode.Center;
            panel.AddChild(buttons);

            var cancel = MakeButton(L("TRADE_BUTTON_CANCEL"), "button_cancel.png");
            cancel.Pressed += () => TradeManager.Cancel();
            buttons.AddChild(cancel);
            UiProbe.Register(cancel, "rt_cancel", "button", new { action = "cancel", trade = session.TradeId });

            var confirm = MakeButton(
                session.MyConfirmed ? L("TRADE_LABEL_WAITING") : L("TRADE_BUTTON_CONFIRM"),
                "button_confirm.png");
            confirm.Disabled = session.MyConfirmed || !CanConfirm(session, me, other);
            confirm.Pressed += () => TradeManager.Confirm();
            buttons.AddChild(confirm);
            UiProbe.Register(confirm, "rt_confirm", "button", new
            {
                action = "confirm",
                trade = session.TradeId,
                enabled = !confirm.Disabled,
                myConfirmed = session.MyConfirmed
            });
        }, 1120, 760);
    }

    public static void UpdateWindow()
    {
        if (_root == null || _mode != UiMode.Window) return;
        ShowWindow();
    }

    /// <summary>
    /// Repaints the open trade window after the global trade count changed (another pair
    /// finished first). Picker and invite screens keep their own content.
    /// </summary>
    public static void RefreshPrice()
    {
        if (_mode != UiMode.Window) return;
        ShowWindow();
    }

    private static Control MakeRelicColumn(string title, Player player, LocalTradeSession? session, bool selectable)
    {
        var box = new VBoxContainer
        {
            CustomMinimumSize = new Vector2(360, 420)
        };
        box.AddThemeConstantOverride("separation", 6);

        var label = new Label { Text = title };
        label.AddThemeFontSizeOverride("font_size", 20);
        box.AddChild(label);

        var scroll = new ScrollContainer
        {
            CustomMinimumSize = new Vector2(360, 380),
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled
        };
        var grid = new GridContainer { Columns = 4 };
        grid.AddThemeConstantOverride("h_separation", 8);
        grid.AddThemeConstantOverride("v_separation", 8);
        scroll.AddChild(grid);
        box.AddChild(scroll);

        var entries = player.Relics
            .Select((relic, index) => (relic, index))
            .OrderBy(entry => RaritySortOrder(entry.relic.Rarity))
            .ThenBy(entry => entry.relic.Id.Entry, StringComparer.Ordinal)
            .ToList();

        foreach (var (relic, index) in entries)
        {
            var tradable = TradeEligibility.IsTradable(relic);
            var selected = session != null && (
                (selectable && session.MyIndex == index) ||
                (!selectable && session.OtherIndex == index));

            var cell = new Button
            {
                CustomMinimumSize = new Vector2(82, 82),
                Icon = relic.Icon,
                ExpandIcon = false,
                IconAlignment = HorizontalAlignment.Center,
                VerticalIconAlignment = VerticalAlignment.Center,
                TooltipText = relic.Id.Entry,
                Text = ""
            };
            cell.AddThemeConstantOverride("icon_max_width", 58);
            var style = RarityStyle(relic.Rarity, selected, !tradable);
            cell.AddThemeStyleboxOverride("normal", style);
            cell.AddThemeStyleboxOverride("hover", style);
            cell.AddThemeStyleboxOverride("pressed", style);
            cell.AddThemeStyleboxOverride("disabled", style);
            cell.Disabled = !selectable || !tradable || (session?.MyConfirmed ?? false);
            if (selectable)
            {
                cell.Pressed += () => TradeManager.ChooseRelic(index);
            }
            grid.AddChild(cell);

            UiProbe.Register(
                cell,
                selectable ? $"rt_my_relic_{index}" : $"rt_their_relic_{index}",
                "relic_slot",
                new
                {
                    relic = relic.Id.Entry,
                    index,
                    rarity = relic.Rarity.ToString(),
                    tradable,
                    selected,
                    side = selectable ? "mine" : "partner"
                });
        }

        return box;
    }

    private static StyleBoxFlat RarityStyle(RelicRarity rarity, bool selected, bool disabled)
    {
        var color = RarityColor(rarity);
        var style = new StyleBoxFlat
        {
            BgColor = new Color(0.055f, 0.04f, 0.028f, 0.94f),
            BorderColor = selected ? color.Lightened(0.35f) : color,
            BorderWidthLeft = selected ? 4 : 2,
            BorderWidthRight = selected ? 4 : 2,
            BorderWidthTop = selected ? 4 : 2,
            BorderWidthBottom = selected ? 4 : 2,
            CornerRadiusTopLeft = 8,
            CornerRadiusTopRight = 8,
            CornerRadiusBottomLeft = 8,
            CornerRadiusBottomRight = 8
        };
        if (disabled) style.BgColor = new Color(0.035f, 0.03f, 0.025f, 0.9f);
        return style;
    }

    private static Color RarityColor(RelicRarity rarity) => rarity switch
    {
        RelicRarity.Starter => StsColors.red,
        RelicRarity.Common => StsColors.lightGray,
        RelicRarity.Uncommon => StsColors.blue,
        RelicRarity.Rare => StsColors.gold,
        RelicRarity.Shop => StsColors.green,
        RelicRarity.Event => StsColors.purple,
        RelicRarity.Ancient => StsColors.orange,
        _ => StsColors.gray
    };

    private static int RaritySortOrder(RelicRarity rarity) => rarity switch
    {
        RelicRarity.Starter => 0,
        RelicRarity.Ancient => 1,
        RelicRarity.Event => 2,
        RelicRarity.Shop => 3,
        RelicRarity.Rare => 4,
        RelicRarity.Uncommon => 5,
        RelicRarity.Common => 6,
        _ => 7
    };

    private static Control MakeCenter(LocalTradeSession session, Player me, Player other)
    {
        var box = new VBoxContainer
        {
            CustomMinimumSize = new Vector2(280, 360)
        };
        box.AddThemeConstantOverride("separation", 6);
        box.Alignment = BoxContainer.AlignmentMode.Center;

        var myRelic = session.MyRelicId == null
            ? null
            : me.Relics.FirstOrDefault(relic => relic.Id.Entry == session.MyRelicId);
        var theirRelic = session.OtherRelicId == null
            ? null
            : other.Relics.FirstOrDefault(relic => relic.Id.Entry == session.OtherRelicId);

        box.AddChild(CenterLabel(L("TRADE_MY_OFFER")));
        box.AddChild(MakeRelicSlot(
            myRelic,
            session.MyConfirmed ? "slot_relic_selected.png" : "slot_relic.png",
            session.MyConfirmed));
        box.AddChild(MakeSwapArrow(session));
        box.AddChild(CenterLabel(L("TRADE_THEIR_OFFER")));
        box.AddChild(MakeRelicSlot(
            theirRelic,
            session.OtherConfirmed ? "slot_relic_selected.png" : "slot_relic.png",
            session.OtherConfirmed));

        return box;
    }

    private static Control MakeSwapArrow(LocalTradeSession session)
    {
        // Live price: the host recomputes it at commit time, so the window must show the
        // same number the players will actually pay.
        var price = TradeManager.CurrentPrice;
        var share = TradeManager.CurrentShare;

        var holder = new Control
        {
            CustomMinimumSize = new Vector2(190, 150),
            TooltipText = price <= 0
                ? L("TRADE_PRICE_FORMAT_FREE")
                : L("TRADE_PRICE_FORMAT",
                    ("Price", price.ToString()), ("Share", share.ToString()))
        };

        var icon = new TextureRect
        {
            Texture = LoadTexture("icon_swap.png"),
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered
        };
        icon.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        holder.AddChild(icon);

        var center = new CenterContainer();
        center.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        holder.AddChild(center);

        var priceLabel = new Label
        {
            Text = price.ToString(),
            HorizontalAlignment = HorizontalAlignment.Center
        };
        priceLabel.AddThemeFontSizeOverride("font_size", 32);
        priceLabel.AddThemeColorOverride("font_color", StsColors.gold);
        priceLabel.AddThemeColorOverride("font_outline_color", new Color(0.12f, 0.07f, 0.02f));
        priceLabel.AddThemeConstantOverride("outline_size", 5);
        center.AddChild(priceLabel);

        return holder;
    }

    private static Label CenterLabel(string text)
    {
        var label = new Label { Text = text, HorizontalAlignment = HorizontalAlignment.Center };
        label.AddThemeFontSizeOverride("font_size", 18);
        return label;
    }

    private static Control MakeRelicSlot(RelicModel? relic, string frameTexture, bool confirmed)
    {
        var holder = new Control { CustomMinimumSize = new Vector2(150, 150) };

        if (confirmed)
        {
            var glow = new Panel();
            glow.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
            var style = new StyleBoxFlat
            {
                BgColor = new Color(0f, 0f, 0f, 0f),
                BorderColor = StsColors.gold,
                BorderWidthLeft = 3,
                BorderWidthRight = 3,
                BorderWidthTop = 3,
                BorderWidthBottom = 3,
                CornerRadiusTopLeft = 10,
                CornerRadiusTopRight = 10,
                CornerRadiusBottomLeft = 10,
                CornerRadiusBottomRight = 10,
                ShadowColor = new Color(StsColors.gold.R, StsColors.gold.G, StsColors.gold.B, 0.55f),
                ShadowSize = 14
            };
            glow.AddThemeStyleboxOverride("panel", style);
            holder.AddChild(glow);
        }

        var frame = new TextureRect
        {
            Texture = LoadTexture(frameTexture),
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered
        };
        frame.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        holder.AddChild(frame);

        if (relic != null)
        {
            var center = new CenterContainer();
            center.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
            holder.AddChild(center);

            var icon = new TextureRect
            {
                Texture = relic.Icon,
                CustomMinimumSize = new Vector2(84, 84),
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered
            };
            center.AddChild(icon);
        }

        return holder;
    }

    private static string StatusText(LocalTradeSession session)
    {
        if (session.MyConfirmed)
            return session.OtherConfirmed
                ? L("TRADE_STATUS_OTHER_CONFIRMED")
                : L("TRADE_STATUS_WAITING_OTHER_CONFIRM");
        if (session.OtherConfirmed) return L("TRADE_STATUS_OTHER_CONFIRMED");
        return L("TRADE_STATUS_SELECTING");
    }

    private static string HintText(LocalTradeSession session, Player me, Player other)
    {
        if (session.MyIndex == null) return L("TRADE_HINT_SELECT_ONE");
        if (session.OtherIndex == null) return L("TRADE_STATUS_WAITING_OTHER_SELECT");
        if (!TryGetRelics(session, me, other, out var my, out var theirs))
            return L("TRADE_HINT_SELECT_ONE");

        if (my.Rarity != theirs.Rarity) return L("TRADE_HINT_SAME_RARITY");
        return L("TRADE_HINT_BOTH_CONFIRM");
    }

    private static bool CanConfirm(LocalTradeSession session, Player me, Player other)
    {
        if (session.MyIndex == null || session.OtherIndex == null) return false;
        if (!TryGetRelics(session, me, other, out var my, out var theirs)) return false;
        return my.Rarity == theirs.Rarity && TradeEligibility.IsTradable(my) && TradeEligibility.IsTradable(theirs);
    }

    private static bool TryGetRelics(LocalTradeSession session, Player me, Player other,
        out RelicModel my, out RelicModel theirs)
    {
        my = null!;
        theirs = null!;
        if (session.MyIndex is not { } myIndex || session.OtherIndex is not { } otherIndex) return false;
        if (myIndex < 0 || myIndex >= me.Relics.Count) return false;
        if (otherIndex < 0 || otherIndex >= other.Relics.Count) return false;
        my = me.Relics[myIndex];
        theirs = other.Relics[otherIndex];
        return true;
    }

    private static void Build(Action<VBoxContainer> fill, float width = 1100, float height = 700)
    {
        if (!EnsureRoot()) return;
        ClearContent();
        var panel = MakePanel(_root!, width, height);
        fill(panel);
    }

    private static bool EnsureRoot()
    {
        if (_root != null && GodotObject.IsInstanceValid(_root)) return true;

        var global = NRun.Instance?.GlobalUi;
        if (global == null) return false;

        _root = new Control
        {
            Name = "RelicTradeUi",
            MouseFilter = Control.MouseFilterEnum.Stop,
            ZIndex = 1000
        };
        _root.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        if (global.Theme != null) _root.Theme = global.Theme;
        global.AddChild(_root);
        _root.MoveToFront();

        _background = new ColorRect
        {
            Color = new Color(0.03f, 0.02f, 0.02f, 0.82f),
            MouseFilter = Control.MouseFilterEnum.Stop
        };
        _background.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        _root.AddChild(_background);

        return true;
    }

    private static void ClearContent()
    {
        if (_root == null) return;

        foreach (var child in _root.GetChildren())
        {
            if (ReferenceEquals(child, _background)) continue;
            _root.RemoveChild(child);
            child.QueueFree();
        }
    }

    private static VBoxContainer MakePanel(Control root, float width, float height)
    {
        var center = new CenterContainer();
        center.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        root.AddChild(center);

        var panel = new NinePatchRect
        {
            CustomMinimumSize = new Vector2(width, height),
            Texture = LoadTexture("panel_trade_9patch.png"),
            PatchMarginLeft = 48,
            PatchMarginRight = 48,
            PatchMarginTop = 48,
            PatchMarginBottom = 48
        };
        center.AddChild(panel);

        var margin = new MarginContainer();
        margin.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        margin.AddThemeConstantOverride("margin_left", 36);
        margin.AddThemeConstantOverride("margin_right", 36);
        margin.AddThemeConstantOverride("margin_top", 30);
        margin.AddThemeConstantOverride("margin_bottom", 30);
        panel.AddChild(margin);

        var box = new VBoxContainer();
        box.AddThemeConstantOverride("separation", 10);
        margin.AddChild(box);
        return box;
    }

    private static Texture2D? LoadTexture(string name)
    {
        var texture = GD.Load<Texture2D>($"res://images/ui/trade/{name}");
        if (texture == null)
            Entry.Logger.Info($"[TEST] missing UI texture: {name}");
        return texture;
    }

    private static Button MakeButton(string text, string textureName, float width = 180)
    {
        var button = new Button
        {
            Text = text,
            CustomMinimumSize = new Vector2(width, 48)
        };

        var texture = LoadTexture(textureName);
        if (texture != null)
        {
            var style = new StyleBoxTexture { Texture = texture };
            style.SetContentMarginAll(8);
            style.TextureMarginLeft = 24;
            style.TextureMarginRight = 24;
            style.TextureMarginTop = 16;
            style.TextureMarginBottom = 16;
            button.AddThemeStyleboxOverride("normal", style);
            button.AddThemeStyleboxOverride("hover", style);
            button.AddThemeStyleboxOverride("pressed", style);
            button.AddThemeStyleboxOverride("disabled", style);
        }

        button.AddThemeColorOverride("font_color", new Color(0.93f, 0.86f, 0.70f));
        button.AddThemeColorOverride("font_hover_color", new Color(1f, 0.94f, 0.78f));
        button.AddThemeColorOverride("font_pressed_color", new Color(1f, 0.78f, 0.42f));
        button.AddThemeColorOverride("font_disabled_color", new Color(0.55f, 0.50f, 0.42f));
        button.AddThemeColorOverride("font_outline_color", new Color(0.13f, 0.08f, 0.04f));
        button.AddThemeConstantOverride("outline_size", 2);
        button.AddThemeFontSizeOverride("font_size", 21);
        return button;
    }

    private static void Title(VBoxContainer box, string text)
    {
        var label = new Label
        {
            Text = text,
            HorizontalAlignment = HorizontalAlignment.Center
        };
        label.AddThemeFontSizeOverride("font_size", 34);
        box.AddChild(label);
    }

    private static void Hint(VBoxContainer box, string text)
    {
        var label = new Label
        {
            Text = text,
            HorizontalAlignment = HorizontalAlignment.Center,
            AutowrapMode = TextServer.AutowrapMode.WordSmart
        };
        label.AddThemeFontSizeOverride("font_size", 18);
        box.AddChild(label);
    }

    public static void CloseAll() => CloseRoot();

    private static void CloseRoot()
    {
        if (_mode != UiMode.None)
        {
            RestSiteTestLog.Event("trade_ui_close", new
            {
                mode = _mode.ToString(),
                local = TradeManager.LocalNetId
            });
        }
        _mode = UiMode.None;
        _lastWindowLog = null;
        if (_root == null) return;
        var root = _root;
        _root = null;
        _background = null;
        if (GodotObject.IsInstanceValid(root))
        {
            root.Hide();
            root.QueueFree();
        }
    }
}
