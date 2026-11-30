using System;
using System.Collections.Generic;
using System.Linq;

namespace GalgameFramework
{
    public enum LampSelection { Accepted, Wrong, AlreadyLit, Complete }

    // Stored as a validated prefix so an interrupted attempt never replays a completed step.
    public sealed class MemoryLampPuzzle
    {
        public static readonly int[] Solution = { 2, 4, 1, 5, 3, 0 };
        public static readonly string[] Names = { "夏风", "酸奶", "画笔", "胶囊", "蝴蝶", "星星" };
        public static readonly string[] Stages = { "相遇", "陪伴", "日常", "约定", "封存", "等待" };
        private readonly List<int> lit = new List<int>();
        public int Count => lit.Count;
        public bool IsSolved => Count == Solution.Length;
        public IReadOnlyList<int> Lit => lit;

        public MemoryLampPuzzle(string saved)
        {
            if (string.IsNullOrEmpty(saved)) return;
            foreach (var token in saved.Split(','))
            {
                if (IsSolved || !int.TryParse(token, out var value) || value != Solution[Count]) { lit.Clear(); return; }
                lit.Add(value);
            }
        }

        public LampSelection Select(int lamp)
        {
            if (IsSolved) return LampSelection.Complete;
            if (lit.Contains(lamp)) return LampSelection.AlreadyLit;
            if (lamp != Solution[Count]) return LampSelection.Wrong;
            lit.Add(lamp);
            return IsSolved ? LampSelection.Complete : LampSelection.Accepted;
        }

        public void Undo() { if (Count > 0) lit.RemoveAt(Count - 1); }
        public void Reset() => lit.Clear();
        public string Serialize() => string.Join(",", lit);
    }

    public sealed class MemoryTimelinePuzzle
    {
        private static readonly int[] Initial = { 4, 0, 7, 2, 8, 1, 6, 3, 5 };
        private int[] order;
        public IReadOnlyList<int> Order => order;
        public bool IsSolved => CorrectCount == 9;
        public int CorrectCount => order.Where((tile, position) => tile == position).Count();

        public MemoryTimelinePuzzle(string saved)
        {
            var parsed = (saved ?? "").Split(',');
            var values = new List<int>();
            foreach (var token in parsed)
                if (int.TryParse(token, out var value) && value >= 0 && value < 9) values.Add(value);
            order = parsed.Length == 9 && values.Count == 9 && values.Distinct().Count() == 9 ? values.ToArray() : (int[])Initial.Clone();
        }

        public bool Swap(int first, int second)
        {
            if (first < 0 || first >= 9 || second < 0 || second >= 9 || first == second) return false;
            (order[first], order[second]) = (order[second], order[first]);
            return true;
        }

        public void Reset() => order = (int[])Initial.Clone();
        public string Serialize() => string.Join(",", order);
    }

    public static class MemoryPuzzleContent
    {
        public const string LampsKey = "puzzle_lamps_v1";
        public const string TimelineKey = "puzzle_timeline_v1";
        public const string LampsStageArt = "Puzzles/lamps_box_stage";
        public const string TimelineStageArt = "Puzzles/timeline_board_stage";
        public static readonly string[] LampIcons =
        {
            "Puzzles/lamp_icon_0", "Puzzles/lamp_icon_1", "Puzzles/lamp_icon_2",
            "Puzzles/lamp_icon_3", "Puzzles/lamp_icon_4", "Puzzles/lamp_icon_5"
        };
        public static readonly string[] LampMemories =
        {
            "十二岁那年，她把一支画笔推过课桌。你们第一次在同一张纸上画夏天。",
            "她把蝴蝶发夹借给了你。后来，每一次低头写字，翅膀都替她陪着你。",
            "放学路上的酸奶总是一人一半。那些普通日子，是后来最想留下的事。",
            "十二岁的星空下，你们约定：七年之后，十九岁那年，一起去看极光。",
            "约定被写进纸条，收进时光胶囊。谁也没有想到，它会等那么久。",
            "最后留下的是风。它吹过空教室，也替没有赴约的人，等了一个又一个夏天。"
        };
        public static readonly string[] TimelineTitles =
        {
            "同桌的第一张画", "晓语的诊断书", "寻找守夜人", "签下记忆契约", "晓语醒来的清晨",
            "小满沉睡的病房", "被改写的车祸", "无声的陪伴", "夏至的校门"
        };
        public static readonly string[] TimelineNotes =
        {
            "照片背面：十二岁。还没有病历，也没有契约。她第一次坐在我身边。",
            "病历边角：十七岁那年，她开始忘记熟悉的名字。我们找遍了医院，才听说那个守夜人。",
            "借阅卡背面：问遍医院以后，我来到了图书馆。守夜人说，代价是我自己的记忆。",
            "签字页背面：见过守夜人以后，我才做了决定。请让她先醒来，再带走我的记忆。",
            "清晨的便条：晓语醒了，叫出了我的名字。确认她平安以后，我才放心闭上眼睛。",
            "床头记录：晓语已经痊愈。小满却在代偿后陷入沉睡，醒来时不再记得她。",
            "撕掉的报道：在小满醒来后，大家把失忆说成一场车祸。谎言，是为了让她不再寻找契约。",
            "未寄出的信：车祸的说法已经传开。这五年，晓语只能以陌生人的身份陪在她身边。",
            "照片日期：二十二岁的六月二十一日。五年的等待到了尽头，她终于走向校门，寻找自己的记忆。"
        };
        public static readonly string[] TimelinePhotos =
        {
            "Backgrounds/classroom", "Puzzles/photo_02_diagnosis", "Backgrounds/library_entrance",
            "CG/memory_contract_full", "Backgrounds/infirmary_alt", "Backgrounds/infirmary",
            "Puzzles/photo_07_accident", "Backgrounds/corridor", "Backgrounds/school_gate"
        };
        public static readonly string[] TimelineHints =
        {
            "先从相遇开始。读一读照片背面的“以后”和“之前”，把因果关系连起来。",
            "相遇之后是确诊；遍寻医院无果，才去找守夜人。签字发生在晓语醒来之前。",
            "晓语先醒来，小满才陷入沉睡。伪造的车祸在失忆之后；五年陪伴之后，才是夏至重逢。",
            "画 → 诊断 → 守夜人 → 契约 → 晓语醒来 → 小满沉睡 → 车祸谎言 → 五年陪伴 → 夏至校门。"
        };
    }
}
