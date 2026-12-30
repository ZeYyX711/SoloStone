using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text.RegularExpressions;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

// Source-integrated Simplified Chinese localization aligned with official CN Strings/zhCN/*.txt terminology.
// Card text stays in LocalizedCardText, guarded by the engine text key.
internal static class NativeFullZhCN
{
    private static ManualLogSource log;
    private static Harmony sharedHarmony;
    private static bool latePatched;
    private static Func<object> getActualLocale;
    private static bool localeLooked;
    private static FieldInfo popupHeader, popupText, popupOk, popupConfirm, popupCancel;

    private static Type FindType(string typeName)
    {
        if (typeName == "UberText")
        {
            foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
                if (asm.GetName().Name == "Blizzard.T5.UberText.Runtime")
                    return asm.GetType("UberText", false);
        }
        Type t = typeof(NativeFullZhCN).Assembly.GetType(typeName, false);
        if (t != null) return t;
        return typeof(PegCursor).Assembly.GetType(typeName, false);
    }

    internal static void InitializeEarly(Harmony harmony, ManualLogSource logger)
    {
        log = logger;
        sharedHarmony = harmony;
        int patched = 0;

        patched += TryPatch(harmony, "UberText", "set_Text",
            new[] { typeof(string) },
            prefix: nameof(StringArg0Prefix));
        patched += TryPatchDialogShowPopup(harmony);
        patched += TryPatchTooltipZone(harmony);
        patched += TryPatchMethod(harmony,
            AccessTools.Method(typeof(GUI), "Label", new[] { typeof(Rect), typeof(string), typeof(GUIStyle) }),
            prefix: nameof(StringArg1Prefix), label: "GUI.Label");
        patched += TryPatchMethod(harmony,
            AccessTools.Method(typeof(GUI), "Button", new[] { typeof(Rect), typeof(string), typeof(GUIStyle) }),
            prefix: nameof(StringArg1Prefix), label: "GUI.Button");

        log?.LogInfo("FULL_ZHCN early hooks=" + patched + " exact=" + ZhTranslator.ExactCount + " rules=" + ZhTranslator.RuleCount);
    }

    // Runs once HUB is reached (after card catalogs and Classic overlay are already initialized).
    internal static void InitializeDeferred(ManualLogSource logger)
    {
        if (latePatched || sharedHarmony == null) return;
        latePatched = true;
        log = logger ?? log;
        var harmony = sharedHarmony;
        int patched = 0;

        patched += TryPatch(harmony, "MatchOverlay", "Text", null, prefix: nameof(StringArg1Prefix));
        patched += TryPatch(harmony, "MatchOverlay", "Shadowed", null, prefix: nameof(StringArg1Prefix));
        patched += TryPatch(harmony, "MatchOverlay", "Measure", null, prefix: nameof(StringArg0Prefix));
        patched += TryPatch(harmony, "OptionsPanelText", "Title", new[] { typeof(string) }, postfix: nameof(ReturnStringPostfix));
        patched += TryPatch(harmony, "DeckStatsText", "Record", null, postfix: nameof(ReturnStringPostfix));
        patched += TryPatch(harmony, "DeckStatsText", "Result", null, postfix: nameof(ReturnStringPostfix));
        patched += TryPatch(harmony, "DeckStatsText", "ClassName", null, postfix: nameof(ReturnStringPostfix));
        patched += TryPatch(harmony, "DeckRecordText", "Format", null, postfix: nameof(ReturnStringPostfix));
        patched += TryPatch(harmony, "NpcMemoryText", "Plate", null, postfix: nameof(ReturnStringPostfix));
        patched += TryPatch(harmony, "NativeTierRewardCaption", "BannerLine", null, postfix: nameof(ReturnStringPostfix));
        patched += TryPatch(harmony, "NativeAchievements", "get_ButtonLabel", Type.EmptyTypes, postfix: nameof(ReturnStringPostfix));
        patched += TryPatch(harmony, "NativeCoopMode", "BossName", null, postfix: nameof(ReturnStringPostfix));
        patched += TryPatch(harmony, "NativeCoopMode", "SeatName", null, postfix: nameof(ReturnStringPostfix));
        patched += TryPatch(harmony, "NativeShopDecks", "DisplayName", null, postfix: nameof(ReturnStringPostfix));
        patched += TryPatch(harmony, "NativeShopDecks", "Header", null, postfix: nameof(ReturnStringPostfix));
        patched += TryPatch(harmony, "NativeShopDecks", "KitLine", null, postfix: nameof(ReturnStringPostfix));
        patched += TryPatch(harmony, "NativeShopDecks", "RarityName", null, postfix: nameof(ReturnStringPostfix));
        patched += TryPatch(harmony, "NativeShopKitText", "Body", null, postfix: nameof(ReturnStringPostfix));
        patched += TryPatch(harmony, "NativeShopPurchase", "Blocker", null, postfix: nameof(ReturnStringPostfix));
        patched += TryPatch(harmony, "NativeShopPurchase", "TileName", null, postfix: nameof(ReturnStringPostfix));
        patched += TryPatch(harmony, "NativeShop", "ControllerAction", null, postfix: nameof(ReturnStringPostfix));
        patched += TryPatch(harmony, "NativeShop", "Description", null, postfix: nameof(ReturnStringPostfix));
        patched += TryPatch(harmony, "NativeArena", "RulesText", null, postfix: nameof(ReturnStringPostfix));
        patched += TryPatch(harmony, "NativeArena", "GoldCostText", null, postfix: nameof(ReturnStringPostfix));
        patched += TryPatch(harmony, "NativeRunModes", "Summary", null, postfix: nameof(ReturnStringPostfix));
        patched += TryPatch(harmony, "NativeStandardText", "FormatDeckBody", null, postfix: nameof(ReturnStringPostfix));
        patched += TryPatch(harmony, "NativeStandardText", "WildDeckBody", null, postfix: nameof(ReturnStringPostfix));
        patched += TryPatch(harmony, "NativeDeckCodeImport", "StatusMessage", null, postfix: nameof(ReturnStringPostfix));
        patched += TryPatch(harmony, "NativeDeckCodeImport", "CardCount", null, postfix: nameof(ReturnStringPostfix));
        patched += TryPatch(harmony, "NativeWelcomeText", "ScrollDescription", null, postfix: nameof(ReturnStringPostfix));
        patched += TryPatch(harmony, "NativeUIProbe", "ImportRefusalText", null, postfix: nameof(ReturnStringPostfix));
        patched += TryPatch(harmony, "NativeUIProbe", "ImportDeckName", null, postfix: nameof(ReturnStringPostfix));
        patched += TryPatch(harmony, "NativeUIProbe", "CoreLockText", null, postfix: nameof(ReturnStringPostfix));

        log?.LogInfo("FULL_ZHCN deferred hooks=" + patched);
    }

    private static int TryPatch(Harmony harmony, string typeName, string methodName, Type[] args, string prefix = null, string postfix = null)
    {
        try
        {
            Type t = FindType(typeName);
            if (t == null) { log?.LogWarning("FULL_ZHCN type not found: " + typeName); return 0; }
            MethodInfo m = args != null ? AccessTools.Method(t, methodName, args) : AccessTools.Method(t, methodName);
            if (m == null) { log?.LogWarning("FULL_ZHCN method not found: " + typeName + "." + methodName); return 0; }
            return TryPatchMethod(harmony, m, prefix, postfix, typeName + "." + methodName);
        }
        catch (Exception ex)
        {
            log?.LogWarning("FULL_ZHCN skip " + typeName + "." + methodName + ": " + ex.Message);
            return 0;
        }
    }

    private static int TryPatchMethod(Harmony harmony, MethodInfo m, string prefix = null, string postfix = null, string label = null)
    {
        try
        {
            if (m == null) { log?.LogWarning("FULL_ZHCN null method: " + label); return 0; }
            HarmonyMethod pre = prefix != null ? new HarmonyMethod(typeof(NativeFullZhCN), prefix) : null;
            HarmonyMethod post = postfix != null ? new HarmonyMethod(typeof(NativeFullZhCN), postfix) : null;
            harmony.Patch(m, prefix: pre, postfix: post);
            return 1;
        }
        catch (Exception ex)
        {
            log?.LogWarning("FULL_ZHCN failed patch " + label + ": " + ex.Message);
            return 0;
        }
    }

    private static int TryPatchDialogShowPopup(Harmony harmony)
    {
        try
        {
            Type dm = FindType("DialogManager");
            Type pi = FindType("AlertPopup+PopupInfo");
            Type cb = FindType("DialogManager+DialogProcessCallback");
            if (dm == null || pi == null || cb == null)
            {
                log?.LogWarning("FULL_ZHCN DialogManager.ShowPopup types missing");
                return 0;
            }
            popupHeader = AccessTools.Field(pi, "m_headerText");
            popupText = AccessTools.Field(pi, "m_text");
            popupOk = AccessTools.Field(pi, "m_okText");
            popupConfirm = AccessTools.Field(pi, "m_confirmText");
            popupCancel = AccessTools.Field(pi, "m_cancelText");

            MethodInfo m = AccessTools.Method(dm, "ShowPopup", new[] { pi, cb, typeof(object) });
            return TryPatchMethod(harmony, m, prefix: nameof(ShowPopupPrefix), label: "DialogManager.ShowPopup");
        }
        catch (Exception ex)
        {
            log?.LogWarning("FULL_ZHCN failed DialogManager.ShowPopup: " + ex.Message);
            return 0;
        }
    }

    private static int TryPatchTooltipZone(Harmony harmony)
    {
        int count = 0;
        try
        {
            Type tz = FindType("TooltipZone");
            if (tz == null) return 0;
            foreach (var m in tz.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance))
            {
                if (m.Name != "ShowTooltip" && m.Name != "ShowTooltipWithBoneXScale") continue;
                var ps = m.GetParameters();
                if (ps.Length >= 2 && ps[0].ParameterType == typeof(string) && ps[1].ParameterType == typeof(string))
                {
                    count += TryPatchMethod(harmony, m, prefix: nameof(TooltipPrefix), label: "TooltipZone." + m.Name);
                }
            }
        }
        catch (Exception ex)
        {
            log?.LogWarning("FULL_ZHCN failed TooltipZone: " + ex.Message);
        }
        return count;
    }

    private static bool cachedIsZhCN = true;
    private static float nextLocaleCheck = -1f;

    internal static bool IsZhCN()
    {
        try
        {
            float now = Time.unscaledTime;
            if (nextLocaleCheck >= 0f && now < nextLocaleCheck) return cachedIsZhCN;
            nextLocaleCheck = now + 2f;

            if (!localeLooked)
            {
                localeLooked = true;
                Type loc = Type.GetType("Localization, Blizzard.T5.Localization", false);
                MethodInfo getter = loc != null ? AccessTools.Method(loc, "GetActualLocale", Type.EmptyTypes) : null;
                if (getter != null) getActualLocale = () => getter.Invoke(null, null);
            }
            if (getActualLocale != null)
            {
                object v = getActualLocale();
                if (v != null)
                {
                    string s = v.ToString();
                    if (!string.IsNullOrEmpty(s))
                    {
                        cachedIsZhCN = string.Equals(s, "zhCN", StringComparison.OrdinalIgnoreCase);
                        return cachedIsZhCN;
                    }
                }
            }
        }
        catch { }
        return cachedIsZhCN;
    }


    private static void StringArg0Prefix(ref string __0)
    {
        if (!IsZhCN() || string.IsNullOrEmpty(__0)) return;
        __0 = ZhTranslator.Translate(__0);
    }

    private static void StringArg1Prefix(ref string __1)
    {
        if (!IsZhCN() || string.IsNullOrEmpty(__1)) return;
        __1 = ZhTranslator.TranslateOverlay(__1);
    }

    private static void ReturnStringPostfix(ref string __result)
    {
        if (!IsZhCN() || string.IsNullOrEmpty(__result)) return;
        __result = ZhTranslator.Translate(__result);
    }

    private static void TooltipPrefix(ref string __0, ref string __1)
    {
        if (!IsZhCN()) return;
        if (!string.IsNullOrEmpty(__0)) __0 = ZhTranslator.Translate(__0);
        if (!string.IsNullOrEmpty(__1)) __1 = ZhTranslator.Translate(__1);
    }

    private static void ShowPopupPrefix(object __0)
    {
        if (!IsZhCN() || __0 == null) return;
        TranslateField(__0, popupHeader);
        TranslateField(__0, popupText);
        TranslateField(__0, popupOk);
        TranslateField(__0, popupConfirm);
        TranslateField(__0, popupCancel);
    }

    private static void TranslateField(object obj, FieldInfo field)
    {
        if (field == null) return;
        string cur = field.GetValue(obj) as string;
        if (string.IsNullOrEmpty(cur)) return;
        string next = ZhTranslator.Translate(cur);
        if (!ReferenceEquals(cur, next))
            field.SetValue(obj, next);
    }
}

internal static class ZhTranslator
{
    // Align SoloStone.Ui.zhCN.json terms with official CN Hearthstone Strings/zhCN/*.txt
    internal static readonly Dictionary<string, string> UiKeyOverrides = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        { "credits.button", "制作人员" },
        { "credits.intro.title", "制作人员" },
        { "options.solostone", "SoloStone 选项" },
        { "options.tracker", "记牌器选项" },
        { "help.body", "SoloStone 是由社区推动的免费项目（github.com/KeyStarr/SoloStone）。它永远免费，也绝不会要求你付款。如果有人向你出售 SoloStone，你被骗了，应要求退款。\n\n<b>构筑对战</b> 标准、狂野和经典模式均可进行排名或休闲对战。\n<b>竞技模式</b> 普通、经典和地下竞技模式。\n<b>冒险模式</b> 地下城冒险和女巫森林的怪物狩猎。\n<b>本地合作</b> 两人共用一台电脑，挑战「奈法利安的崛起！」乱斗模式。\n<b>我的收藏</b> 完成成就，在商店用金币购买卡牌包和套牌，或用奥术之尘制作卡牌。\n<b>选项</b> 可启用记牌器或切换到手机界面。想试用解锁内容，可以创建沙盒存档。\n\n需要拥有自己的《炉石传说》客户端。暴雪知识产权声明与贡献者见「制作人员」。\nDiscord：{0}\n\n游戏愉快，享受生活！" },
        { "language.offer", "要切换为{0}吗？下次启动 SoloStone 时生效，此前仍使用{1}。" },
    };

    private static readonly Dictionary<string, string> ClassNames = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        { "DEATHKNIGHT", "死亡骑士" }, { "Death Knight", "死亡骑士" },
        { "DEMONHUNTER", "恶魔猎手" }, { "Demon Hunter", "恶魔猎手" },
        { "DRUID", "德鲁伊" },
        { "HUNTER", "猎人" },
        { "MAGE", "法师" },
        { "PALADIN", "圣骑士" },
        { "PRIEST", "牧师" },
        { "ROGUE", "潜行者" },
        { "SHAMAN", "萨满祭司" },
        { "WARLOCK", "术士" },
        { "WARRIOR", "战士" },
        { "NEUTRAL", "中立" },
        { "STANDARD", "标准模式" },
        { "WILD", "狂野模式" },
        { "CLASSIC", "经典模式" },
        { "ARENA", "竞技模式" },
        { "CASUAL", "休闲" },
        { "RANKED", "排名" },
    };

    // Exact matches for SoloStone hardcoded English UI strings (official CN terms from Strings/zhCN/*.txt)
    private static readonly Dictionary<string, string> Exact = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        // Options & Menu
        { "SoloStone Options", "SoloStone 选项" },
        { "Tracker Options", "记牌器选项" },
        { "Turn Timer", "回合限时" },
        { "Legacy Handheld UI", "旧版掌机界面" },
        { "FPS Counter", "显示帧率" },
        { "NPC Deck Guess\n(Experimental)", "电脑推测你的套牌\n（实验性功能）" },
        { "Show Plain Cards", "仅显示普通卡牌" },
        { "Show Opponents' Pets", "显示对手的宠物" },
        { "Touch Controls", "触控操作" },
        { "Countdown\n(with Turn Timer)", "倒计时\n（需开启回合限时）" },
        { "Deck Tracker", "己方记牌器" },
        { "Opponent Tracker", "对手记牌器" },
        { "Attack Counter", "可用攻击力" },
        { "Secret Helper", "奥秘助手" },
        { "Card History", "卡牌历史记录" },
        { "Card Art", "卡牌插画" },
        { "Deck Stats", "套牌战绩" },
        { "Mulligan Guide", "起手留牌建议" },
        { "Hand Chips", "对手手牌标记" },
        { "Counter Chips", "进度标记" },
        { "Restore Starter Decks", "恢复初始套牌" },
        { "Disable All", "全部关闭" },
        { "Enable All", "全部开启" },

        // Home / Modes / Navigation (official CN Strings/zhCN)
        { "Shop", "商店" },
        { "Store", "商店" },
        { "Fan-made modes", "玩家自制模式" },
        { "Solo Adventures", "冒险模式" },
        { "Arena", "竞技模式" },
        { "Arena ", "竞技模式 " },
        { " Arena", "竞技模式" },
        { "Classic", "经典模式" },
        { "Standard", "标准模式" },
        { "Wild", "狂野模式" },
        { "Build a deck with Classic cards.", "使用经典卡牌构筑套牌。" },
        { "Back", "返回" },
        { "BACK", "返回" },
        { "Guide", "攻略" },
        { "Recipe guide", "配方攻略" },
        { "Flip All", "全部展示" },
        { "Reveal All", "全部展示" },
        { "Feats", "事迹" },
        { "Your achievements, points and rewards.", "你的事迹、点数与奖励。" },
        { "Click to continue", "点击继续" },
        { "CONTINUE", "继续" },
        { "Continue", "继续" },
        { "CLOSE", "关闭" },
        { "Close", "关闭" },
        { "NEXT", "继续" },
        { "OK", "确定" },
        { "PLAY", "开始" },
        { "Play", "开始" },
        { "Cancel", "取消" },
        { "CANCEL", "取消" },
        { "FINISHED", "完成" },
        { "REMATCH", "再来一局" },
        { "Concede", "认输" },
        { "Exit", "退出" },
        { "Loading", "加载中" },

        // Results / Rewards / Welcome
        { "DETAILED RESULTS", "详细结果" },
        { "REWARDS SAVED", "奖励已保存" },
        { "RESULT NOT SAVED", "战果未保存" },
        { "REWARD SAVE RETRY", "重试保存奖励" },
        { "RETRY SAVE", "重试保存" },
        { "TRY ANIMATION AGAIN", "重试动画" },
        { "PREMIUM CARDS UNLOCKED", "已解锁高级卡牌" },
        { "Premium cards unlocked", "已解锁高级卡牌" },
        { "Earned through Card Mastery and class levels.", "通过卡牌精通与职业等级获得。" },
        { "Your rewards are already in your profile.", "奖励已存入你的存档。" },
        { "\n\nYour rewards are already in your profile.", "\n\n奖励已存入你的存档。" },
        { "\n\nYour cards are already saved.", "\n\n卡牌已存入你的存档。" },
        { "\n\nRetry uses the same match and reward facts.", "\n\n重试将使用同一场对战和奖励数据。" },
        { "\n\nThe reward animation could not load. Your rewards are already in your profile.", "\n\n奖励动画无法加载，奖励已存入你的存档。" },
        { "WELCOME TO SOLOSTONE", "欢迎来到 SoloStone" },
        { "Welcome gift", "欢迎礼" },
        { "Hearthstone offline: the Black Empire meta against NPC opponents. Climb from Bronze to Legend; wins earn gold and dust for packs and crafting. No timers, streaks or expiring offers. Ever.\n\nEvery class has a starter deck. Win to level it up and unlock more Core cards.\n\nYour welcome gift comes next.\n\nHave fun. Live life!",
          "离线《炉石传说》：在“黑暗帝国的统治”环境中对战电脑对手。从青铜冲到传说，获胜可获得金币与奥术之尘用于购买卡牌包和制作卡牌。无计时压力、无连胜限制、无过期优惠。\n\n每个职业都配有初始套牌，赢下对战即可升级并解锁更多核心卡牌。\n\n接下来领取你的欢迎礼。\n\n祝你玩得开心！" },

        // Match Tracker / Stats
        { "Unknown card", "未知卡牌" },
        { "No cards seen yet", "暂未见到对手卡牌" },
        { "Created", "衍生" },
        { "Kept: never offered", "留牌：未出现过" },
        { "Win rates start with your next game", "胜率统计将从下一局开始" },
        { "No games yet", "暂无战绩" },
        { "Won", "胜" },
        { "Lost", "负" },
        { " · Rival ", " · 宿敌 " },
        { "vs ", "对阵 " },
        { "DEMONHUNTER", "恶魔猎手" },
        { "DEATHKNIGHT", "死亡骑士" },
        { "Demon Hunter", "恶魔猎手" },
        { "Death Knight", "死亡骑士" },

        // Shop & Deck Kits
        { "Aggro", "快攻" }, { "Combo", "组合技" }, { "Tempo", "节奏" }, { "Control", "控制" }, { "Midrange", "中速" },
        { "Meta", "主流套牌" }, { "Fan favourite", "热门套牌" },
        { "Meta (cont.)", "主流套牌（续）" }, { "Fan favourite (cont.)", "热门套牌（续）" },
        { "Classic Decks", "经典套牌" }, { "Cosmetics", "外观" }, { "Hero Skins", "英雄皮肤" },
        { "Mage & Priest", "法师与牧师" }, { "Warlock & Shaman", "术士与萨满祭司" },
        { "Druid & Hunter", "德鲁伊与猎人" }, { "Paladin & Rogue", "圣骑士与潜行者" }, { "Warrior & DK", "战士与死亡骑士" },
        { "No pet", "不携带宠物" }, { "Pets — 5,000 gold each", "宠物（每只 5,000 金币）" },
        { "Boards", "对战面板" }, { "Random and classic boards", "随机与经典对战面板" },
        { "Expansion boards", "扩展包对战面板" }, { "Game Themes", "主菜单主题" },
        { "Random and Classic", "随机与经典" }, { "Themes", "主题" },
        { "This deck needs event cards you don't own. They come from the welcome gift and can't be bought.", "此套牌需要你尚未拥有的活动卡牌。这些卡牌只能从欢迎礼包中获得，无法购买。" },
        { "DECK KIT", "套牌工具包" },
        { "USE KIT", "使用工具包" },
        { "PAY FULL", "全价购买" },
        { "View product", "查看商品" },
        { "View product details", "查看详情" },
        { "Buy with gold", "用金币购买" },
        { "Equip", "装备" },
        { "\nEquipped", "\n已装备" },
        { "Pack", "卡牌包" },
        { "Recipe", "配方" },
        { " (Recipe)", "（配方）" },
        { "Ready-made deck", "成品套牌" },
        { "Deck", "套牌" },
        { "Pet", "宠物" },
        { "Free", "免费" },
        { "Common", "普通" },
        { "Rare", "稀有" },
        { "Epic", "史诗" },
        { "Legendary", "传说" },
        { "Other", "其他" },
        { "Main menu theme", "主菜单主题" },
        { "Your new theme appears the next time you start SoloStone.", "新主题将在下次启动 SoloStone 时生效。" },
        { "Match or rewards pending.", "有未完成的对战或待领取的奖励。" },
        { "A native pack reveal is pending.", "有尚未打开完毕的卡牌包。" },
        { "Unfinished packs", "有尚未完成的卡牌包" },
        { "The game closed while packs were open, before you pressed Done. Their cards are already in your collection.\n\nOpen Packs and drag a pack to reveal them.",
          "上次游戏在开包界面关闭（尚未点击“完成”）。这些卡牌已加入你的收藏。\n\n请前往“开包”查看并翻开。" },
        { "No pet in your matches. Click to unequip.", "对战中不显示宠物。点击卸下。" },
        { "Random owned game board, picked for each match.", "每局对战随机使用一个已拥有的对战面板。" },
        { "Random owned main menu theme, rolled at each start of SoloStone.", "每次启动 SoloStone 随机使用一个已拥有的主菜单主题。" },
        { "Recipe plus missing cards (Core cards not yet unlocked included) and a saved, ready-to-play deck.", "配方 + 缺失卡牌（含尚未解锁的核心卡牌），并保存为可直接游玩的套牌。" },
        { "Recipe plus missing Wild cards and a saved, ready-to-play Wild deck.", "配方 + 缺失的狂野卡牌，并保存为可直接游玩的狂野套牌。" },
        { "Recipe plus missing Classic cards and a saved, ready-to-play Classic deck.", "配方 + 缺失的经典卡牌，并保存为可直接游玩的经典套牌。" },
        { "Recipe only — cards not included; build it in the deck builder.", "仅配方（不含卡牌），请在套牌构筑中自行组建。" },
        { "Recipe only — cards not included; build this Wild deck in Collection.", "仅配方（不含卡牌），请在“我的收藏”中组建该狂野套牌。" },
        { "Recipe only — cards not included; build this Classic deck in Collection.", "仅配方（不含卡牌），请在“我的收藏”中组建该经典套牌。" },

        // Crafting / Decks / Imports / Collection
        { "Crafting unavailable", "无法制作" },
        { "Crafting transaction refused.", "制作操作被拒绝。" },
        { "Close the card to save this change, then reopen it for a different crafting action.", "请先关闭卡牌详情以保存本次操作，再重新打开进行其他操作。" },
        { "Golden cards can only be made by upgrading Normal copies.", "金色卡牌只能通过升级普通卡牌制作。" },
        { "A craft token makes one copy. Close the card to save it, then open it again to craft another.", "每张制作凭证仅能制作一张卡牌。请关闭卡牌保存后再次打开制作。" },
        { "Premium cards earned through progression cannot be disenchanted.", "通过进度奖励获得的高级卡牌无法分解。" },
        { "Crafting transaction arrived outside its card-view close.", "制作操作时机无效，请重试。" },
        { "Only one quality and direction per crafting batch is supported.", "单次仅支持一种品质和一种制作/分解操作。" },
        { "This card cannot be crafted or disenchanted now.", "该卡牌当前无法制作或分解。" },
        { "Crafting ledger refused the transaction.", "制作记录拒绝了本次操作。" },
        { "Crafting view could not refresh. Your progress is saved. Reopen the collection to refresh its display.", "制作界面刷新失败，进度已保存。请重新打开“我的收藏”。" },
        { "Deck not imported", "导入套牌失败" },
        { "\n\nNothing was added to your decks.", "\n\n未向你的套牌中添加任何内容。" },
        { "This deck code cannot be imported here.", "无法在此导入该套牌代码。" },
        { "This deck code is for a class SoloStone does not have.", "该套牌代码所属职业在当前 SoloStone 中不可用。" },
        { "This deck code is damaged.", "套牌代码已损坏。" },
        { "This deck code holds no cards.", "该套牌代码不包含任何卡牌。" },
        { "None of the cards in this deck code can be used here.", "该套牌代码中的卡牌均无法在此使用。" },
        { "Classic is unavailable on this client.", "当前客户端不支持经典模式。" },
        { "Wild is unavailable on this client.", "当前客户端不支持狂野模式。" },
        { "Imported deck", "导入的套牌" },
        { "Hide Starter Deck", "隐藏初始套牌" },
        { "Hide this starter deck? Its cards and your class progress stay. You can restore starter decks in Options > SoloStone Options.",
          "确定隐藏这套初始套牌吗？卡牌和职业进度都会保留，之后可在「选项 > SoloStone 选项」中恢复。" },
        { "Loaner Deck", "借用套牌" },
        { "Ready to play. Cards cannot be edited. Customize its look using your favorite hero skin, card back and pet in Collection.",
          "可直接用于对战，无法编辑卡牌。你可以在“我的收藏”中为其搭配喜爱的英雄皮肤、卡背和宠物。" },
        { "Deck order unchanged", "套牌顺序未改变" },
        { "Deck order saved", "套牌顺序已保存" },
        { "Deck not deleted", "套牌未删除" },
        { "Deck deleted", "套牌已删除" },
        { "Deck saved", "套牌已保存" },
        { "Local deck not saved", "本地套牌未保存" },
        { "Cosmetic selection failed", "外观设置失败" },
        { "Cosmetic selection saved", "外观设置已保存" },
        { "Not a Standard Deck", "不是标准模式套牌" },
        { "Classic play is not available on this client.", "当前客户端不支持经典模式。" },
        { "Wild play is not available on this client.", "当前客户端不支持狂野模式。" },
        { "Choose a deck for the selected ranked format.", "请选择一套适用于当前排名模式的套牌。" },
        { "Wild Cards", "狂野卡牌" },
        { "Incomplete deck", "未完成的套牌" },
        { "Acquire missing cards and complete this deck before playing.", "请先获取缺失卡牌并补全套牌后再开始对战。" },

        // Co-op
        { "Couch Co-op", "本地双人合作" },
        { "the boss", "首领" },
        { "The board turns around for the next player at every turn.", "每回合结束时棋盘将自动旋转给另一位玩家。" },
        { "The game hands the screen over at every turn.", "每回合结束时将交接屏幕给另一位玩家。" },

        // Arena
        { "Arena is unavailable in this session.", "当前会话中竞技模式不可用。" },
        { "Return Home and choose your Arena mode there.", "请返回主界面选择竞技模式。" },
        { "Finish the current Arena run first.", "请先完成当前的竞技模式。" },
        { "Arena choice is stale. Try the current offers.", "竞技模式选牌已过期，请使用当前选项。" },
        { "Arena run is stale.", "竞技模式进度已过期。" },
        { "Arena reward is stale.", "竞技模式奖励已过期。" },
        { "Arena deck is stale.", "竞技模式套牌已过期。" },

        // Legacy IMGUI fallback UI
        { "Supported Classic pack\n\n100 local gold\n5 cards\n\nFirst slot base rolls\nRare 75% / Epic 20% / Legendary 5%\n\nOther slot base rolls\nCommon 75% / Rare 20% / Epic 4% / Legendary 1%", "经典卡牌包\n\n100 金币，内含 5 张卡牌\n\n第一张卡牌的基础概率\n稀有 75% / 史诗 20% / 传说 5%\n\n其余卡牌的基础概率\n普通 75% / 稀有 20% / 史诗 4% / 传说 1%" },
        { "Base rarity rolls\n\nFirst: Rare 75%\nEpic 20%\nLegendary 5%\n\nOthers: Common 75%\nRare 20%\nEpic 4%\nLegendary 1%\n\nMissing-copy fallback; exhausted duplicates give 10 gold.", "基础稀有度概率\n\n第一张：稀有 75% / 史诗 20% / 传说 5%\n\n其余：普通 75% / 稀有 20% / 史诗 4% / 传说 1%\n\n优先补齐缺少的卡牌。集齐后，每张重复卡牌折合 10 金币。" },
        { "Missing copies preferred up to Legendary 1 / other cards 2. When qualifying missing cards are exhausted, a duplicate converts to 10 local gold. Base rarity rolls shown before missing-copy fallback. Local pseudo-random packs only.", "优先补齐缺少的卡牌，传说卡牌最多 1 张，其他卡牌最多 2 张。集齐后，每张重复卡牌折合 10 金币。以上为补齐前的基础概率，仅适用于本地随机卡牌包。" },
        { "Menu", "菜单" },
        { "Options", "选项" },
        { "Credits", "制作人员" },
        { "Five Normal cards; Rare or better guaranteed. Legendary within first 10, then within 40 packs; Epic within 10.", "内含 5 张普通版本卡牌，至少 1 张稀有或更高品质。前 10 包内必得传说卡牌，此后每 40 包内至少 1 张传说卡牌，每 10 包内至少 1 张史诗卡牌。" },
        { "Deck Builder", "构筑套牌" },
        { "Play ladder match", "开始排名对战" },
        { "No personal deck · Open Deck Builder", "暂无个人套牌 · 打开套牌编辑器" },
        { "Local 79-card Basic/Classic test pool · no real money · no online collection", "本地测试卡池共 79 张基本和经典卡牌 · 无需付费 · 不关联线上收藏" },
        { "Buy pack · 100 gold", "购买卡牌包 · 100 金币" },
        { "Open packs", "打开卡牌包" },
        { "Open one pack", "打开一个卡牌包" },
        { "Go to Shop", "前往商店" },
        { "Pack bought.", "已购买卡牌包。" },
        { "Pack opened.", "已打开卡牌包。" },
        { "Previous", "上一页" },
        { "Next", "下一页" },
        { "All", "全部" },
        { "New", "新建" },
        { "Clear cards", "清空卡牌" },
        { "Reset", "重置" },
        { "Save", "保存" },
        { "Saved personal deck.", "已保存个人套牌。" },
        { "Name must be 1-32 visible characters", "名称应包含 1 至 32 个可见字符" },
        { "VICTORY", "胜利" },
        { "DEFEAT", "失败" },
        { "DRAW", "平局" },
        { "No rewards: conceded", "无奖励：已认输" },
        { "No rewards: fewer than four engine turns", "无奖励：少于 4 个回合" },
        { "Completion +25", "完成对战 +25" },
        { "Completion +25 · Victory +25", "完成对战 +25 · 胜利 +25" },
        { "6 distinct cards played +10", "打出 6 张不同的卡牌 +10" },
        { "5 enemy minions defeated +10", "消灭 5 个敌方随从 +10" },
        { "Won after observed 1-10 health +20", "生命值曾降至 1 至 10 点并获胜 +20" },
        { "Collection", "我的收藏" },
        { "Local Shop", "本地商店" },
        { "Ready to buy", "可购买" },
        { "Need 100 gold", "需要 100 金币" },
        { "Supported collection complete", "已集齐当前测试卡池" },
        { "Last committed pack", "最近打开的卡牌包" },
        { "No pack opened yet.", "尚未打开任何卡牌包。" },
        { "Name", "名称" },
        { "Needs changes", "需要调整" },
        { "Valid", "有效" },
        { " + Neutral catalog", " + 中立卡牌" },
        { "Draft cards", "选择卡牌" },
        { "Your saved local deck", "已保存的本地套牌" },
        { "No saved personal deck.", "暂无保存的个人套牌。" },
        { "Choose a deck: 8 free loaners + personal decks", "选择套牌：8 套免费借用套牌 + 个人套牌" },
        { "SAVE PENDING", "待保存" },
        { "Replay saved pack", "重放已保存的开包" },
        { "Continue to native picker", "继续前往选牌界面" },
        { "Retry save", "重试保存" },
        { "Result not saved. Retry uses the same match evidence.", "战果未保存，重试将使用同一场对战数据。" },
        { "Result not saved. Retry uses same match and reward facts.", "战果未保存，重试将使用同一场对战与奖励数据。" },
        { "Reward and achievement receipts pending", "奖励与成就回执待处理" },
        { "Loading native match...", "正在加载对战…" },
        { "Loading local card definitions...", "正在加载本地卡牌数据…" },
        { "No bonus pack", "无额外卡牌包" },
        { "Bonus pack earned", "获得额外卡牌包" },
        { "Pack reward pending", "卡牌包奖励待领取" },
        { "conceded", "认输" },
        { "fewer than four engine turns", "少于 4 个回合" },
    };

    private struct Rule
    {
        public Regex Pattern;
        public MatchEvaluator Replace;
    }

    private static readonly Rule[] Rules = BuildRules();

    internal static int ExactCount => Exact.Count;
    internal static int RuleCount => Rules.Length;

    private static Rule[] BuildRules()
    {
        return new[]
        {
            new Rule { Pattern = new Regex(@"^Buy (.+) for ([\d,]+) gold\?$", RegexOptions.Compiled),
                Replace = m => "确定花费 " + m.Groups[2].Value + " 金币购买「" + Translate(m.Groups[1].Value) + "」吗？" },
            new Rule { Pattern = new Regex(@"^(\d+) W - (\d+) L$", RegexOptions.Compiled),
                Replace = m => m.Groups[1].Value + " 胜 - " + m.Groups[2].Value + " 负" },
            new Rule { Pattern = new Regex(@"^(\d+) cards? in hand$", RegexOptions.Compiled),
                Replace = m => m.Groups[1].Value + " 张手牌" },
            new Rule { Pattern = new Regex(@"^(\d+) in deck$", RegexOptions.Compiled),
                Replace = m => "牌库 " + m.Groups[1].Value + " 张" },
            new Rule { Pattern = new Regex(@"^(\d+) cards? left unseen$", RegexOptions.Compiled),
                Replace = m => "剩余未见 " + m.Groups[1].Value + " 张" },
            new Rule { Pattern = new Regex(@"^Win rates over (\d+) games?(?: \((.+) hides them\))?$", RegexOptions.Compiled),
                Replace = m => "基于 " + m.Groups[1].Value + " 局的胜率" + (m.Groups[2].Success ? "（按 " + m.Groups[2].Value + " 隐藏）" : "") },
            new Rule { Pattern = new Regex(@"^Kept (\d+) of (\d+)$", RegexOptions.Compiled),
                Replace = m => "保留 " + m.Groups[1].Value + "/" + m.Groups[2].Value },
            new Rule { Pattern = new Regex(@"^Mulligan win rate (.+)$", RegexOptions.Compiled),
                Replace = m => "起手留牌胜率 " + m.Groups[1].Value },
            new Rule { Pattern = new Regex(@"^Attack (\d+)$", RegexOptions.Compiled),
                Replace = m => "攻击力 " + m.Groups[1].Value },
            new Rule { Pattern = new Regex(@"^vs (.+)$", RegexOptions.Compiled),
                Replace = m => "对阵 " + TranslateClass(m.Groups[1].Value) },
            new Rule { Pattern = new Regex(@"^Bosses Defeated\nas (.+)$", RegexOptions.Compiled),
                Replace = m => "已击败首领\n（" + m.Groups[1].Value + "）" },
            new Rule { Pattern = new Regex(@"^(\d+) new feats?\. Tap to reveal rewards\.$", RegexOptions.Compiled),
                Replace = m => m.Groups[1].Value + " 项新事迹，点击查看奖励。" },
            new Rule { Pattern = new Regex(@"^(\d+) new feats?$", RegexOptions.Compiled),
                Replace = m => m.Groups[1].Value + " 项新事迹" },
            new Rule { Pattern = new Regex(@"^Player (\d+)$", RegexOptions.Compiled),
                Replace = m => "玩家 " + m.Groups[1].Value },
            new Rule { Pattern = new Regex(@"^(.+)'s turn$", RegexOptions.Compiled),
                Replace = m => Translate(m.Groups[1].Value) + "的回合" },
            new Rule { Pattern = new Regex(@"^Hand the screen to (.+), press Continue when you are ready\.$", RegexOptions.Compiled),
                Replace = m => "请将屏幕交给" + Translate(m.Groups[1].Value) + "，准备好后点击「继续」。" },
            new Rule { Pattern = new Regex(@"^Two players, one screen: (.+) and (.+) fight (.+) together\. If either hero falls, you both lose\.\n\n(.+)$", RegexOptions.Compiled | RegexOptions.Singleline),
                Replace = m => "双人同屏合作：" + Translate(m.Groups[1].Value) + "与" + Translate(m.Groups[2].Value) + "共同挑战" + Translate(m.Groups[3].Value) + "。任意一方英雄阵亡即告失败。\n\n" + Translate(m.Groups[4].Value) },
            new Rule { Pattern = new Regex(@"^Unlocks at (.+) level (\d+)$", RegexOptions.Compiled),
                Replace = m => TranslateClass(m.Groups[1].Value) + "达到" + m.Groups[2].Value + "级后解锁" },
            new Rule { Pattern = new Regex(@"^Unlocks at combined class level (\d+)$", RegexOptions.Compiled),
                Replace = m => "职业总等级达到" + m.Groups[1].Value + "级后解锁" },
            new Rule { Pattern = new Regex(@"^This is a (.+) deck\. This version of SoloStone plays Standard decks only\.$", RegexOptions.Compiled),
                Replace = m => "这是" + TranslateClass(m.Groups[1].Value) + "套牌。当前版本的 SoloStone 仅支持标准模式套牌。" },
            new Rule { Pattern = new Regex(@"^This deck has cards that are not in Standard: (.+)\. Edit the deck and replace them to play\.$", RegexOptions.Compiled),
                Replace = m => "此套牌包含非标准模式卡牌：" + m.Groups[1].Value.Replace("and ", "及其他 ").Replace(" more", " 张") + "。请在编辑套牌时替换后再开始对战。" },
            new Rule { Pattern = new Regex(@"(?m)^USE KIT: pay ([\d,]+) gold, the kit covers up to ([\d,]+)\.\nPAY FULL: pay ([\d,]+) gold and keep the kit for another deck\.$", RegexOptions.Compiled),
                Replace = m => "使用工具包：支付 " + m.Groups[1].Value + " 金币（最高抵扣 " + m.Groups[2].Value + " 金币）。\n全价购买：支付 " + m.Groups[3].Value + " 金币，保留工具包用于其他套牌。" },
            new Rule { Pattern = new Regex(@"(\d+) cards? \((\d+) copies?\) added to your collection\.", RegexOptions.Compiled),
                Replace = m => "已将 " + m.Groups[1].Value + " 张卡牌（共 " + m.Groups[2].Value + " 张）加入你的收藏。" },
            new Rule { Pattern = new Regex(@"The run's rewards were already added to your profile: ", RegexOptions.Compiled),
                Replace = m => "本轮冒险奖励已存入你的存档：" },
            new Rule { Pattern = new Regex(@"Deck kit: any ready-made deck up to ([\d,]+) gold\.", RegexOptions.Compiled),
                Replace = m => "套牌工具包：任意价值不超过 " + m.Groups[1].Value + " 金币的成品套牌。" },
            new Rule { Pattern = new Regex(@"^([\d,]+) Gold$", RegexOptions.Compiled),
                Replace = m => m.Groups[1].Value + " 金币" },
            new Rule { Pattern = new Regex(@"^([\d,]+) gold available$", RegexOptions.Compiled),
                Replace = m => "可用金币：" + m.Groups[1].Value },
            new Rule { Pattern = new Regex(@"^(\d+) wins$", RegexOptions.Compiled),
                Replace = m => m.Groups[1].Value + " 胜" },
            new Rule { Pattern = new Regex(@"One local (.+?) pack\.", RegexOptions.Compiled),
                Replace = m => "一包「" + PackName(m.Groups[1].Value) + "」卡牌包。" },
            new Rule { Pattern = new Regex(@"Recipe only — cards not included\. You own (\d+) of (\d+) cards\.", RegexOptions.Compiled),
                Replace = m => "仅配方（不含卡牌）。你已拥有 " + m.Groups[1].Value + "/" + m.Groups[2].Value + " 张。" },
            new Rule { Pattern = new Regex(@"You own all (\d+) cards\.", RegexOptions.Compiled),
                Replace = m => "你已拥有全部 " + m.Groups[1].Value + " 张卡牌。" },
            new Rule { Pattern = new Regex(@"You own (\d+) of (\d+) cards\. Missing: (.+?) — ([\d,]+) gold\.", RegexOptions.Compiled),
                Replace = m => "已拥有 " + m.Groups[1].Value + "/" + m.Groups[2].Value + " 张。缺少：" + m.Groups[3].Value.Replace("locked Core ", "未解锁核心 ").Replace("Core ", "核心 ")
                    .Replace("Common ", "普通 ").Replace("Rare ", "稀有 ").Replace("Epic ", "史诗 ")
                    .Replace("Legendary ", "传说 ").Replace("Free ", "免费 ").Replace("Other ", "其他 ") + " — " + m.Groups[4].Value + " 金币。" },
            new Rule { Pattern = new Regex(@" Deck kit applied \(up to ([\d,]+) gold\)\. Full price: ([\d,]+) gold\.", RegexOptions.Compiled),
                Replace = m => " 已应用套牌工具包（最高抵扣 " + m.Groups[1].Value + " 金币）。原价：" + m.Groups[2].Value + " 金币。" },
            new Rule { Pattern = new Regex(@" Deck kit applied\. Full price: ([\d,]+) gold\.", RegexOptions.Compiled),
                Replace = m => " 已应用套牌工具包。原价：" + m.Groups[1].Value + " 金币。" },
            new Rule { Pattern = new Regex(@"^(\d+) cards?$", RegexOptions.Compiled),
                Replace = m => m.Groups[1].Value + " 张卡牌" },
            new Rule { Pattern = new Regex(@"^Selection saved; native display could not refresh\. Reopen Collection\. (.*)$", RegexOptions.Compiled | RegexOptions.Singleline),
                Replace = m => "设置已保存，界面未能刷新，请重新打开“我的收藏”。" + m.Groups[1].Value },
            new Rule { Pattern = new Regex(@"^The reward receipt is still pending\. Retry the save before continuing\.\n\n(.*)$", RegexOptions.Compiled | RegexOptions.Singleline),
                Replace = m => "奖励回执尚未保存完成，请重试保存后再继续。\n\n" + m.Groups[1].Value },
            new Rule { Pattern = new Regex(@"Draft a deck of 30 cards, then play NPC opponents who drafted decks of their own\. Your run ends at (\d+) wins or (\d+) losses\. Entry costs ([\d,]+) gold\. Rewards grow with every win\. You can retire at any time and keep the reward you have earned so far\.", RegexOptions.Compiled),
                Replace = m => "构筑一副 30 张卡牌的套牌，与同样构筑套牌的电脑对手对战。达成 " + m.Groups[1].Value + " 胜或 " + m.Groups[2].Value + " 负时本轮结束。入场费 " + m.Groups[3].Value + " 金币。胜场越多奖励越丰厚，可随时放弃并保留当前已获奖励。" },
            new Rule { Pattern = new Regex(@"Classic Arena uses the original nine classes and awards Classic packs\. ", RegexOptions.Compiled),
                Replace = m => "经典竞技模式使用最初的九个职业，奖励经典卡牌包。" },
            new Rule { Pattern = new Regex(@"Game board: (.+?) Click to equip; used from your next match\.", RegexOptions.Compiled | RegexOptions.Singleline),
                Replace = m => "对战面板：" + m.Groups[1].Value + " 点击装备，从下一局对战开始生效。" },
            new Rule { Pattern = new Regex(@"Main menu theme: (.+?) Click to equip; shown from the next start of SoloStone\.", RegexOptions.Compiled | RegexOptions.Singleline),
                Replace = m => "主菜单主题：" + m.Groups[1].Value + " 点击装备，下次启动 SoloStone 时生效。" },
            new Rule { Pattern = new Regex(@"^Deck imported\. Left out: (.+)$", RegexOptions.Compiled),
                Replace = m => "套牌已导入。已跳过：" + m.Groups[1].Value
                    .Replace(" that cannot be used here", "（当前模式不可用）")
                    .Replace(" from another class", "（其他职业）")
                    .Replace(" over a deck limit", "（超出数量上限）")
                    .Replace(" from a sideboard", "（备牌）") },
            new Rule { Pattern = new Regex(@"^Deck imported\. (\d+) cards? (?:are|is) not in your collection yet\.$", RegexOptions.Compiled),
                Replace = m => "套牌已导入。有 " + m.Groups[1].Value + " 张卡牌尚未加入你的收藏。" },
            new Rule { Pattern = new Regex(@"^(.+?) \(Recipe\)$", RegexOptions.Compiled),
                Replace = m => m.Groups[1].Value + "（配方）" },
            new Rule { Pattern = new Regex(@"^([\d,]+) Arcane Dust$", RegexOptions.Compiled),
                Replace = m => m.Groups[1].Value + " 奥术之尘" },
            new Rule { Pattern = new Regex(@"^(\d+) card packs?$", RegexOptions.Compiled),
                Replace = m => m.Groups[1].Value + " 包卡牌包" },
            new Rule { Pattern = new Regex(@"(Classic|Standard|Wild|Underground)? ?Arena rating (\d+)\. ?", RegexOptions.Compiled),
                Replace = m => (m.Groups[1].Success && m.Groups[1].Value.Length > 0 ? TranslateClass(m.Groups[1].Value) : "") + "竞技模式评分 " + m.Groups[2].Value + "。" },
            new Rule { Pattern = new Regex(@"Underground rating (\d+)\. After each non-final loss, draft five more cards and choose 30 for your next game\. ?", RegexOptions.Compiled),
                Replace = m => "地下竞技模式评分 " + m.Groups[1].Value + "。每次非最终战败后可额外挑选 5 张卡牌并重新组成 30 张出战。" },
        };
    }

    internal static string PackName(string type)
    {
        switch (type)
        {
            case "SPACE": return "深暗领域";
            case "ISLAND_VACATION": return "胜地历险记";
            case "WONDERS": return "时光之穴";
            case "WHIZBANGS_WORKSHOP": return "威兹班的工坊";
            case "WILD_WEST": return "决战荒芜之地";
            case "TITANS": return "泰坦诸神";
            case "BATTLE_OF_THE_BANDS": return "传奇音乐节";
            case "RETURN_OF_THE_LICH_KING": return "巫妖王的进军";
            case "REVENDRETH": return "纳斯利亚堡的悬案";
            case "THE_SUNKEN_CITY": return "探寻沉没之城";
            case "ALTERAC_VALLEY": return "奥特兰克的决裂";
            case "STORMWIND": return "暴风城下的集结";
            case "THE_BARRENS": return "贫瘠之地的锤炼";
            case "DARKMOON_FAIRE": return "疯狂的暗月马戏团";
            case "SCHOLOMANCE": return "通灵学园";
            case "BLACK_TEMPLE": return "外域的灰烬";
            case "DRAGONS": return "巨龙降临";
            case "ULDUM": return "奥丹姆奇兵";
            case "DALARAN": return "暗影崛起";
            case "TROLL": return "拉斯塔哈的大乱斗";
            case "BOOMSDAY": return "砰砰计划";
            case "GILNEAS": return "女巫森林";
            case "LOOTAPALOOZA": return "狗头人与地下世界";
            case "ICECROWN": return "冰封王座的骑士";
            case "UNGORO": return "勇闯安戈洛";
            case "GANGS": return "龙争虎斗加基森";
            case "OG": return "上古之神的低语";
            case "TGT": return "冠军的试炼";
            case "GVG": return "地精大战侏儒";
            case "BE": return "黑暗帝国的统治";
            case "ESCAPEFROM_VIOLET_HOLD": return "逃离紫罗兰监狱";
            case "CATACLYSM": return "大地的裂变";
            case "TIME_TRAVEL": return "穿越时间流";
            case "THE_LOST_CITY": return "安戈洛龟途";
            case "EMERALD_DREAM": return "漫游翡翠梦境";
            default: return TranslateClass(type);
        }
    }

    private static string TranslateClass(string raw)
    {
        if (string.IsNullOrEmpty(raw)) return raw;
        string trimmed = raw.Trim();
        string zh;
        return ClassNames.TryGetValue(trimmed, out zh) ? zh : raw;
    }

    internal static string TranslateOverlay(string input)
    {
        if (string.IsNullOrEmpty(input)) return input;
        bool selected = input.StartsWith("> ", StringComparison.Ordinal);
        string value = selected ? input.Substring(2) : input;
        string translated = Translate(value);
        if (translated == value)
        {
            if (ClassNames.TryGetValue(value, out string name)) translated = name;
            else if (value.StartsWith("Packs (", StringComparison.Ordinal)) translated = "卡牌包 " + value.Substring(6);
            else if (value.StartsWith("Packs available: ", StringComparison.Ordinal)) translated = "可打开的卡牌包：" + value.Substring(17);
            else if (value.StartsWith("Page ", StringComparison.Ordinal)) translated = "页码 " + value.Substring(5);
            else if (value.StartsWith("Next opponent: ", StringComparison.Ordinal)) translated = "下一位对手：" + value.Substring(15);
            else if (value.StartsWith("Minimum health: ", StringComparison.Ordinal)) translated = "最低生命值：" + value.Substring(16);
            else if (value.EndsWith(" + Neutral catalog", StringComparison.Ordinal)) translated = TranslateClass(value.Substring(0, value.Length - 18)) + "和中立卡牌";
            else if (value.Contains(" · owned ") || value.Contains("\nowned ") || value.Contains(" gold") || value.Contains(" · ") || value.Contains(" cards") || value.Contains(" defeated") || value.EndsWith(" copies", StringComparison.Ordinal))
                translated = value.Replace(" · owned ", " · 拥有 ").Replace("\nowned ", "\n拥有 ").Replace(" · deck ", " · 套牌中 ")
                    .Replace(" mana · ", " 费 · ").Replace(" copies", " 张").Replace(" · Duplicate: ", " · 重复：")
                    .Replace(" · Common", " · 普通").Replace(" · Rare", " · 稀有").Replace(" · Epic", " · 史诗").Replace(" · Legendary", " · 传说")
                    .Replace(" local gold", " 金币").Replace(" gold", " 金币").Replace(" dust", " 奥术之尘").Replace(" bonus", " 额外奖励")
                    .Replace(" packs", " 个卡牌包").Replace("/3 stars", "/3 星").Replace("Local ladder - ", "本地排名 - ")
                    .Replace(" · Valid", " · 可用").Replace(" · Needs changes", " · 需要调整")
                    .Replace(" distinct cards played", " 张不同的卡牌已打出").Replace(" enemy minions defeated", " 个敌方随从已消灭");
        }
        return selected ? "> " + translated : translated;
    }

    internal static string Translate(string input)
    {
        if (string.IsNullOrEmpty(input)) return input;
        string direct;
        if (Exact.TryGetValue(input, out direct)) return direct;

        // Fast bail-out when there are no ASCII letters outside <...> rich-text tags (already Chinese / numeric / punctuation)
        bool hasAsciiLetter = false;
        bool inTag = false;
        for (int i = 0; i < input.Length; i++)
        {
            char c = input[i];
            if (c == '<') { inTag = true; continue; }
            if (c == '>') { inTag = false; continue; }
            if (!inTag && ((c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z'))) { hasAsciiLetter = true; break; }
        }
        if (!hasAsciiLetter) return input;

        string current = input;
        if (current.EndsWith(" gold.", StringComparison.Ordinal))
        {
            int price = current.LastIndexOf(' ', current.Length - 7);
            if (price > 0 && int.TryParse(current.Substring(price + 1, current.Length - price - 7), out int amount))
            {
                string body = current.Substring(0, price);
                if (body.StartsWith("One local ", StringComparison.Ordinal) || Exact.ContainsKey(body))
                    return Translate(body) + " " + amount + " 金币。";
            }
        }
        if (current.Contains(" — Meta, ") || current.Contains(" — Fan favourite, "))
            current = current.Replace("Ready-made deck — ", "成品套牌 — ").Replace("Recipe — ", "配方 — ")
                .Replace(" — Meta, ", " — 主流、").Replace(" — Fan favourite, ", " — 热门、")
                .Replace("、Easy, ", "、简单、").Replace("、Medium, ", "、普通、").Replace("、Hard, ", "、困难、")
                .Replace("、Aggro", "、快攻").Replace("、Combo", "、组合技").Replace("、Control", "、控制")
                .Replace("、Midrange", "、中速").Replace("、Tempo", "、节奏");
        for (int i = 0; i < Rules.Length; i++)
        {
            if (Rules[i].Pattern.IsMatch(current))
            {
                string next = Rules[i].Pattern.Replace(current, Rules[i].Replace);
                if (next != current)
                {
                    current = next;
                    if (Exact.TryGetValue(current, out direct)) return direct;
                }
            }
        }

        // Common multi-line suffixes embedded inside composed shop/reward descriptions
        if (current.IndexOf(" Includes its starting form.", StringComparison.Ordinal) >= 0)
            current = current.Replace(
                " Includes its starting form. Finish matches of at least four turns without conceding for 100 pet XP. Forms unlock at 750, 2,750 and 6,750 total XP. Buying equips it for your next match.",
                " 包含初始形态。完成至少 4 回合且不认输的对战可获得 100 点宠物经验。总经验达到 750 / 2,750 / 6,750 解锁新形态。购买后将在下一局对战自动装备。");
        if (current.IndexOf("Nothing missing — ", StringComparison.Ordinal) >= 0)
            current = current.Replace("Nothing missing — ", "无缺失卡牌 — ").Replace(" gold.", " 金币。");
        if (current.IndexOf("\nMissing cards: ", StringComparison.Ordinal) >= 0)
            current = current.Replace("\nMissing cards: ", "\n缺失卡牌：").Replace(" more", " 张");
        if (current.IndexOf("\n\nCards:\n", StringComparison.Ordinal) >= 0)
            current = current.Replace("\n\nCards:\n", "\n\n包含卡牌：\n");
        if (current.IndexOf(" · Victory +25", StringComparison.Ordinal) >= 0)
            current = current.Replace(" · Victory +25", " · 胜利 +25");

        return current;
    }
}
