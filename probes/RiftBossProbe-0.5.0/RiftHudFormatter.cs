using UE.CoreUObject;

namespace RiftBossProbe;

/// <summary>057 · Combat HUD formatter with room-aware objective hierarchy, safe clamping, and debug toggle.</summary>
public class RiftHudFormatter : UObject
{
    public const int MaxLineChars = 68;
    public bool ShowDebugInfo;
    public int ActivePanelCount;
    public int OpenCalls;
    public int CloseCalls;

    public static string CompactInt(int v)
    {
        if (v < 0) return "0";
        if (v >= 100000000) return (v / 100000000).ToString() + "亿+";
        if (v >= 100000) return (v / 10000).ToString() + "." + ((v % 10000) / 1000).ToString() + "万";
        return v.ToString();
    }

    public static string CompactFloat(float v)
    {
        if (v < 0f) return "?";
        if (v >= 100000f) return CompactInt((int)v);
        int w = (int)v;
        int t = (int)((v - w) * 10f);
        return t <= 0 ? w.ToString() : (w.ToString() + "." + t.ToString());
    }

    public static string ClampText(string text, int maxChars)
    {
        if (text == null) return "";
        return (maxChars < 4 || text.Length <= maxChars) ? text : (text.Substring(0, maxChars - 1) + "…");
    }

    public string BuildObjective(int roomSlot, bool isBoss, bool isTimed, int remainSec, bool loadout, bool reward, int wave, int waves, int alive, int expected, bool r8Fallback)
    {
        if (loadout) return "目标：选择初始装备进入裂隙";
        if (reward) return "目标：领取强化卡并选择下一房路线";
        if (isBoss)
        {
            string bt = roomSlot == 8 ? (r8Fallback ? "目标：击败第8房替代首领[降级]" : "目标：击败终局首领") : "目标：击败第4房中段首领";
            return bt + " · 剩余 " + CompactInt(alive);
        }
        if (isTimed && remainSec >= 0) return "目标：限时清剿（剩余 " + CompactInt(remainSec) + "秒 · 敌人 " + CompactInt(alive) + "/" + CompactInt(expected) + "）";
        return "目标：第 " + wave.ToString() + "/" + waves.ToString() + " 波 · 剩余敌人 " + CompactInt(alive) + "/" + CompactInt(expected);
    }

    public string FormatCombatHud(int roundNo, int limit, int slot, string roomName, bool isBoss, bool isTimed, int remainSec, bool loadout, bool reward, int wave, int waves, int alive, int expected, int shards, int totem, float mul, int cleared, bool r8Fallback, string comp, string dbgState, string cue)
    {
        string badge = isBoss ? "首领房" : (isTimed ? "限时挑战" : "战斗房");
        string l1 = ClampText("第 " + roundNo.ToString() + "/" + limit.ToString() + " 房 [" + badge + "] " + BuildObjective(slot, isBoss, isTimed, remainSec, loadout, reward, wave, waves, alive, expected, r8Fallback), MaxLineChars);
        string cuePart = !string.IsNullOrEmpty(cue) ? (" · " + ClampText(cue, 16)) : "";
        string l2 = ClampText("碎片 " + CompactInt(shards) + " | 图腾 " + totem.ToString() + "/1 | 战力 " + CompactFloat(mul) + "x | 已清 " + CompactInt(cleared) + cuePart, MaxLineChars);
        if (!ShowDebugInfo) return l1 + "\n" + l2;
        string l3 = ClampText("[DBG] " + ClampText(roomName, 18) + " | 敌群:" + ClampText(comp ?? "-", 16) + " | 状态:" + ClampText(dbgState ?? "-", 16), MaxLineChars);
        return l1 + "\n" + l2 + "\n" + l3;
    }

    public void RecordPanelOpened() { OpenCalls++; ActivePanelCount = 1; }
    public void RecordPanelClosed() { CloseCalls++; ActivePanelCount = 0; }
}
