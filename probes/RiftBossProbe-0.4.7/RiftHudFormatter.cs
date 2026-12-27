using System;
using UE.CoreUObject;

namespace RiftBossProbe;

/// <summary>
/// 057 · Combat HUD Information Hierarchy & Bounds Guard.
/// Ensures:
/// 1) Room-type-aware objective line; normal rooms hide irrelevant countdown timers.
/// 2) Safe compact formatting for large numbers & Chinese text truncation so vanilla health bar & prompts stay unobstructed.
/// 3) Independent debug toggle (default hidden) and single-panel instance tracking on enter/exit.
/// </summary>
public class RiftHudFormatter : UObject
{
    public const int MaxLineChars = 68;
    public bool ShowDebugInfo;
    public int ActivePanelCount;
    public int OpenCalls;
    public int CloseCalls;

    public static string CompactInt(int value)
    {
        if (value < 0) return "0";
        if (value >= 100000000) return (value / 100000000).ToString() + "亿+";
        if (value >= 100000)
        {
            int wan = value / 10000;
            int dec = (value % 10000) / 1000;
            return wan.ToString() + "." + dec.ToString() + "万";
        }
        return value.ToString();
    }

    public static string CompactFloat(float value)
    {
        if (value < 0f) return "?";
        if (value >= 100000f) return CompactInt((int)value);
        int whole = (int)value;
        int tenth = (int)((value - whole) * 10f);
        if (tenth < 0) tenth = 0;
        if (tenth == 0) return whole.ToString();
        return whole.ToString() + "." + tenth.ToString();
    }

    public static string ClampText(string text, int maxChars)
    {
        if (text == null) return "";
        if (maxChars < 4 || text.Length <= maxChars) return text;
        return text.Substring(0, maxChars - 1) + "…";
    }

    public string BuildObjective(
        int roomSlot,
        bool isBossRoom,
        bool isTimedChallenge,
        int challengeRemainSec,
        bool isLoadoutWait,
        bool isRewardWait,
        int waveIndex,
        int wavesInRoom,
        int aliveEnemies,
        int expectedWaveEnemies,
        bool r8FallbackUsed)
    {
        if (isLoadoutWait) return "目标：选择初始装备进入裂隙";
        if (isRewardWait) return "目标：领取强化卡并选择下一房路线";
        if (isBossRoom)
        {
            string bossTitle = roomSlot == 8
                ? (r8FallbackUsed ? "目标：击败第8房替代首领[降级]" : "目标：击败终局首领")
                : "目标：击败第4房中段首领";
            return bossTitle + " · 剩余 " + CompactInt(aliveEnemies);
        }
        if (isTimedChallenge && challengeRemainSec >= 0)
        {
            return "目标：限时清剿（剩余 " + CompactInt(challengeRemainSec) + "秒 · 敌人 " + CompactInt(aliveEnemies) + "/" + CompactInt(expectedWaveEnemies) + "）";
        }
        // Normal combat room: explicitly hides irrelevant countdown timer
        return "目标：第 " + waveIndex.ToString() + "/" + wavesInRoom.ToString() + " 波 · 剩余敌人 " + CompactInt(aliveEnemies) + "/" + CompactInt(expectedWaveEnemies);
    }

    public string FormatCombatHud(
        int roundNo,
        int roomLimit,
        int roomSlot,
        string roomName,
        bool isBossRoom,
        bool isTimedChallenge,
        int challengeRemainSec,
        bool isLoadoutWait,
        bool isRewardWait,
        int waveIndex,
        int wavesInRoom,
        int aliveEnemies,
        int expectedWaveEnemies,
        int shards,
        int totemCount,
        float powerMul,
        int clearedRooms,
        bool r8FallbackUsed,
        string debugComposition,
        string debugStateTag,
        string feedbackCue)
    {
        string kindBadge = isBossRoom ? "首领房" : (isTimedChallenge ? "限时挑战" : "战斗房");
        string obj = BuildObjective(
            roomSlot, isBossRoom, isTimedChallenge, challengeRemainSec,
            isLoadoutWait, isRewardWait, waveIndex, wavesInRoom,
            aliveEnemies, expectedWaveEnemies, r8FallbackUsed);
        string line1 = ClampText("第 " + roundNo.ToString() + "/" + roomLimit.ToString() + " 房 [" + kindBadge + "] " + obj, MaxLineChars);

        string cuePart = (feedbackCue != null && feedbackCue != "") ? (" · " + ClampText(feedbackCue, 16)) : "";
        string line2 = ClampText(
            "碎片 " + CompactInt(shards) +
            " | 图腾 " + totemCount.ToString() + "/1" +
            " | 战力 " + CompactFloat(powerMul) + "x" +
            " | 已清 " + CompactInt(clearedRooms) + cuePart,
            MaxLineChars);

        if (!ShowDebugInfo)
        {
            return line1 + "\n" + line2;
        }

        string line3 = ClampText(
            "[DBG] " + ClampText(roomName, 18) +
            " | 敌群:" + ClampText(debugComposition != null ? debugComposition : "-", 16) +
            " | 状态:" + ClampText(debugStateTag != null ? debugStateTag : "-", 16),
            MaxLineChars);
        return line1 + "\n" + line2 + "\n" + line3;
    }

    public void RecordPanelOpened()
    {
        OpenCalls++;
        ActivePanelCount = 1;
    }

    public void RecordPanelClosed()
    {
        CloseCalls++;
        ActivePanelCount = 0;
    }
}
