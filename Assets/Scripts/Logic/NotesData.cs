using System.Collections.Generic;

namespace Wuyuan.Logic
{
    /// <summary>造景之书里的一个条目（人物、地点、物件、术语）。</summary>
    public sealed class NoteEntry
    {
        public string Id;
        public string Name;
        public string Group;
        public string Text;

        public NoteEntry(string id, string name, string group, string text)
        {
            Id = id; Name = name; Group = group; Text = text;
        }
    }

    public sealed class TermWord
    {
        public string Word;
        public string TermId;
        public TermWord(string word, string termId) { Word = word; TermId = termId; }
    }

    /// <summary>
    /// 造景之书的条目。沿用 demo v4（只写游戏里的判定，叙事文字待补）。
    /// 所见清单已经从新界面里去掉，对应的术语不再收录。
    /// </summary>
    public static class NotesData
    {
        public static readonly List<NoteEntry> Persons = new List<NoteEntry>
        {
            new NoteEntry("P1", "P1", "人物", "（人物介绍待补）"),
            new NoteEntry("P2", "P2", "人物", "（人物介绍待补）"),
            new NoteEntry("P3", "P3", "人物", "（人物介绍待补）"),
            new NoteEntry("P4", "P4", "人物", "（人物介绍待补）"),
            new NoteEntry("P5", "P5", "人物", "（人物介绍待补）"),
        };

        public static readonly List<NoteEntry> Places = new List<NoteEntry>
        {
            new NoteEntry("L1", "楼廊小院", "地点", "入口进来的小院。"),
            new NoteEntry("L2", "厅山前院", "地点", "楼廊北头，一座大厅和厅前的庭院。（地点介绍待补）"),
            new NoteEntry("L3", "石林小院", "地点", "鹤所廊东边，几个用漏窗隔墙分开的小院。（地点介绍待补）"),
            new NoteEntry("L4", "鸳鸯厅两院", "地点", "大假山东边，一座分前后两半的厅，南北各一院。（地点介绍待补）"),
            new NoteEntry("L5", "冠云峰池", "地点", "浣云沼北岸，楼前立着石峰。（地点介绍待补）"),
        };

        public static readonly List<NoteEntry> Items = new List<NoteEntry>
        {
            new NoteEntry("s1", "一批石料和花木", "物件", "补给：石 7、竹 3、树 2、芭蕉 2。"),
            new NoteEntry("s2", "一些花木和几根石笋", "物件", "补给：花 4、石笋 3、树 1。"),
            new NoteEntry("s3", "几块石矶", "物件", "补给：石矶 3、花 4、竹 2、树 1。石矶只能压在岸边的水上。"),
        };

        public static readonly List<NoteEntry> Terms = new List<NoteEntry>
        {
            new NoteEntry("kong", "空 N 步", "读法", "沿视线接下来恰好 N 格是空的。路、廊、平台、洞门、桥也算空。"),
            new NoteEntry("end", "再无他物", "读法", "此后视线里再看不见任何东西（被挡住的不算）。"),
            new NoteEntry("run", "一溜 N 格", "读法", "同一种东西沿视线连续 N 格，不多也不少。"),
            new NoteEntry("height", "高与矮", "读法", "每样东西的高度：\n平：水、石矶、书带草。\n低：花。\n中：石（湖石）、竹、芭蕉。\n高：树（古树）、石笋、石峰。\n高的挡住身后一切（石笋除外）；中的挡住身后的中、低、平，但身后高的仍看得见（半露）。"),
            new NoteEntry("banlu", "半露", "读法", "一块石或一株芭蕉后面，还看得见一件高的东西（树、石笋或石峰）。"),
            new NoteEntry("shu", "疏", "读法", "竹、石笋和漏窗是“疏”的：视线能穿过去，但后面的东西只看得出高矮（高影、人影、矮影），说不出是什么。\n隔着“疏”看不见平的东西（水、石矶、书带草），也数不清隔了几步。\n石和芭蕉不是“疏”的，会挡住身后中、低、平的东西。"),
            new NoteEntry("ying", "高影 · 人影 · 矮影", "读法", "只说高矮的轮廓：\n高影：树（古树）、石笋或石峰。\n人影：石（湖石）、竹或芭蕉。\n矮影：花。\n平的（水、石矶、书带草）隔着竹丛或漏窗看不见。\n到底是哪一种，要靠别的证词、素材够不够或园记来定。"),
            new NoteEntry("fushi", "俯视", "读法", "站在楼上往下看：只有高物挡视线，中物不挡。"),
            new NoteEntry("only", "没有别的", "读法", "区域证词说“只有……，没有别的”：这片地里正好是这些东西，不多也不少。一处组合算一处；组合有一半在区域外面，也不行。"),
            new NoteEntry("kanjian", "有人提到", "规则", "摆下的每一格东西，都要至少落在一段证词说到的范围里：视线里看得见，或者在证词说的区域里，或者是证词说紧挨着的那一格。没人提到的地方要空着。"),
            new NoteEntry("gongyong", "共用", "规则", "不同种的组合可以共用同一格素材，比如两块石既是峭壁山的一部分，又是厅前山台的后半截。同一种组合不能共用。整个包在大组合里的小组合不另算。"),
            new NoteEntry("wu", "雾", "规则", "还没去过的地方盖着雾，视线到雾边为止。去过的地方都看得见，前面点亮的景也可以回去改。"),
            new NoteEntry("yuanji", "园记", "规则", "每一关都有效，两条：\n树不贴屋：树不能紧挨屋（厅、楼、轩、亭）。石笋不算树。\n树不同行列：同一处景里，任意两棵树（连同古树）不在同一行，也不在同一列。石笋不算树。"),
        };

        /// <summary>证词里出现这些词时，可以点开对应的术语说明。</summary>
        public static readonly List<TermWord> TermWords = new List<TermWord>
        {
            new TermWord("高影", "ying"),
            new TermWord("人影", "ying"),
            new TermWord("矮影", "ying"),
            new TermWord("半露", "banlu"),
            new TermWord("漏窗", "shu"),
            new TermWord("隔着竹子", "shu"),
            new TermWord("隔着石笋", "shu"),
            new TermWord("俯视", "fushi"),
            new TermWord("一溜", "run"),
            new TermWord("没有别的", "only"),
            // ---- v5.2 叙事新增（叙事回传文档第 0 节第 7 项）。证词文案改成口语之后，规则词也换了说法 ----
            new TermWord("竹子后头", "shu"),
            new TermWord("竹丛背后", "shu"),
            new TermWord("藤架背后", "shu"),
            new TermWord("只摆了一处", "only"),
            new TermWord("只摆好了一处", "only"),
            new TermWord("什么都看不见了", "end"),
            new TermWord("彻底黑透了", "end"),
            new TermWord("隔开一截空地", "kong"),
            new TermWord("没放东西", "kong"),
            new TermWord("隔开点距离", "kong"),
            new TermWord("留着点空当", "kong"),
        };

        /// <summary>v5.2 的人物札记（叙事 N1、N2）。其余人物（燕时午、刘静、侯封）等叙事交付后再补。</summary>
        public static readonly List<NoteEntry> PersonsV52 = new List<NoteEntry>
        {
            new NoteEntry("赵华", "赵华", "人物", "三十三岁，《冥判新编》的导演。自小与燕泡在同一间阴湿的练功房里挨戒尺，燕成了粉霞艳光里挑大梁的角儿，他却是永远候在侧幕暗影里的B角。早年太想追上前面那道影子，一双腿在日复一日的狠练里废了，从此只能退到台下，替别人调灯光、排走位。他看燕的眼神总是极矛盾的，既有行家撞见绝妙好戏时的痴迷，又压着一口咽了二十年也没化开的冷血。如今唱戏的人在排练散场后挂上了老树枝，他熬红了一双眼坐在这儿核图，倒叫人分不清他是痛惜那身再没人接得住的戏，还是暗暗恼恨那个人连退场都走得这样决绝。"),
            new NoteEntry("张子笑", "张子笑", "人物", "三十岁，借住园中写书的女作家。低低挽着发，嘴角缀一颗极小却显眼的痣，见谁都先弯起眼睛笑，声气温软，眼底却冷静得像一片浸过井水的薄刃。她住进这座半旧的老园子，本就是为了拾掇旁人家族里发了潮的隐痛，拿去喂她笔下的故事。外人看戏看的是水袖翩跹，她偏喜欢凑到近处，专挑锦缎底下磨破的线头看。昨晚那桩惊动全园的自缢，在她嘴里谈起来轻巧得像一页随时能翻过去的旧稿纸，只是说起藤架后头那道人影时，她捏着烟盒的手指，终归还是收紧了些。"),
            new NoteEntry("燕时午", "燕时午", "人物", "（人物介绍待补）"),
            new NoteEntry("刘静", "刘静", "人物", "（人物介绍待补）"),
            new NoteEntry("侯封", "侯封", "人物", "（人物介绍待补）"),
        };

        /// <summary>v5.2 的地点札记（叙事 N3、N4；后三处等叙事交付后再补）。</summary>
        public static readonly List<NoteEntry> PlacesV52 = new List<NoteEntry>
        {
            new NoteEntry("L1", "楼廊小院", "地点", "南门月洞门内的第一进窄院。西楼高墙沉沉压下来，北面一溜冰裂纹漏窗幽幽摇摇，像一排半睁半闭、冷静窥照的眼睛。白日里敞着门迎客，只觉曲径通幽；一旦入夜落了门锁、关掉大灯试光，廊下那点微弱的暗灯便把瘦石与丛竹的影子拉得老长，歪歪斜斜地贴在潮湿的白墙上，恍惚间处处都像站着穿水袖的人。"),
            new NoteEntry("L2", "厅山前院", "地点", "顺东廊往北折过去，便是五峰仙馆的正厅与前院。五座太湖石峰嶙峋地横在院心，似五道灰白冷硬的屏风，把一方庭院切出几条幽深曲折的过道。昨晚排练准备那会儿，管园务账目的姐姐燕时午与老园艺师刘静，就守在那五座石峰后头。"),
            new NoteEntry("L3", "石林小院", "地点", "廊东边，几个用花窗隔墙分开的小院。（地点介绍待补）"),
            new NoteEntry("L4", "鸳鸯两院", "地点", "大假山东边，一座分前后两半的厅，南北各一院。（地点介绍待补）"),
            new NoteEntry("L5", "冠云峰池", "地点", "浣云沼北岸，楼前立着石峰。（地点介绍待补）"),
        };

        public static NoteEntry FindTerm(string id)
        {
            foreach (NoteEntry t in Terms) if (t.Id == id) return t;
            return null;
        }

        public static NoteEntry FindPlace(string id)
        {
            foreach (NoteEntry t in Places) if (t.Id == id) return t;
            return null;
        }

        /// <summary>某个数据包用的人物札记：数据包自带的，没有就用 v4 的默认条目。</summary>
        public static List<NoteEntry> PersonsOf(LevelPack pack) { return pack.PersonNotes ?? Persons; }

        public static List<NoteEntry> PlacesOf(LevelPack pack) { return pack.PlaceNotes ?? Places; }
    }
}
