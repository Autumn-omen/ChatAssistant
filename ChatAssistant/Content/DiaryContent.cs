using Terraria.Localization;

namespace ChatAssistant.Content
{
    // 日记的静态内容与界面文案。正文以 shared/mod/小鲸鱼的日记.txt 十篇为准，保留标题、补记、段落与顺序。
    // 正文仅中文（源头无英文版，英文文案后续补齐）；界面标签按游戏语言中英切换（同 PersonaTexts 约定）。
    internal static class DiaryStrings
    {
        private static bool English => Language.ActiveCulture.Name != "zh-Hans";
        private static string Pick(string zh, string en) => English ? en : zh;

        public static string PanelTitle => Pick("小鲸鱼的日记", "Xiao Jingyu's Diary");
        public static string ButtonDiary => Pick("日记", "Diary");
        public static string Directory => Pick("目录", "Contents");
        public static string BackToDirectory => Pick("返回目录", "Back");
        public static string Prev => Pick("上一篇", "Previous");
        public static string Next => Pick("下一篇", "Next");
        public static string Close => Pick("关闭", "Close");
        public static string NewMark => Pick("新", "NEW");
        public static string Locked => Pick("（尚未解锁的篇目，不会剧透哦）", "(Locked pages stay hidden.)");
        public static string MenuTitle => Pick("要做什么呢？", "What would you like?");
        public static string MenuGuide => Pick("冒险指南", "Adventure Guide");
        public static string MustTalkToNpc => Pick("先和小鲸鱼聊聊吧，她才会把日记给你看～", "Talk to Xiao Jingyu first — she'll share her diary then.");
    }

    // 日记正文块：普通段落 / 说明（标题下的括号注、后来补记），只影响配色，不影响顺序。
    internal readonly struct DiaryBlock
    {
        public readonly string Text;
        public readonly bool IsNote;
        public DiaryBlock(string text, bool isNote = false) { Text = text; IsNote = isNote; }
    }

    // 日记配图：纹理资产路径（相对 mod 根、无命名空间与扩展名）+ 插在第几块正文之后（-1 = 标题后）。
    internal readonly struct DiaryImage
    {
        public readonly string Asset;
        public readonly int AfterBlock;
        public DiaryImage(string asset, int afterBlock) { Asset = asset; AfterBlock = afterBlock; }
    }

    internal sealed class DiaryEntry
    {
        public readonly int Id;
        public readonly string Heading;          // 正文顶部完整标题（不含【】）
        public readonly string Title;            // 目录短标题（「·」前段）
        public readonly int FriendshipGate;      // 好感门槛（-1 = 与该篇无关）
        public readonly bool NeedsQuest;         // 白米饭委托：已接取或已完成
        public readonly bool NeedsQuestDone;     // 白米饭委托：已完成
        public readonly DiaryBlock[] Blocks;
        public readonly DiaryImage[] Images;

        public DiaryEntry(int id, string heading, int friendshipGate, bool needsQuest, bool needsQuestDone, DiaryImage[]? images, params DiaryBlock[] blocks)
        {
            Id = id;
            Heading = heading;
            int dot = heading.IndexOf('·');
            Title = (dot > 0 ? heading.Substring(0, dot) : heading).Trim();
            FriendshipGate = friendshipGate;
            NeedsQuest = needsQuest;
            NeedsQuestDone = needsQuestDone;
            Blocks = blocks;
            Images = images ?? new DiaryImage[0];
        }
    }

    internal static class DiaryContent
    {
        public static readonly DiaryEntry[] Entries =
        {
            new DiaryEntry(0, "海边初遇 · 跟着你进镇的晚上", -1, false, false, new DiaryImage[] { new DiaryImage("ChatAssistant/Content/Diary/BeachFirstMeeting", 1) },
                new DiaryBlock("原来从树底下抬头看，树叶之间也藏着一小块一小块的天。以前我从海里只能看见树梢。今天我绕过那个坡，终于摸到树干了。我偷偷跑上岸的时候只顾着高兴，压根没想过天黑了该住在哪儿。"),
                new DiaryBlock("偏偏你一开口，问的就是我要去哪儿。我指了指海，又把手收了回来。那是我来的地方呀。你在原地等了一会儿，说：“我住的镇子就在那边。要不要一起去看看？”我答了两遍。头一遍声音太小，连我自己都没听清。"),
                new DiaryBlock("我把今天逛过的海滩画下来了。脚印在一枚贝壳旁边拐了个弯，路边站着一个等我回话的人。人画小了点，画到那里时纸就快用完了。")),

            new DiaryEntry(1, "城镇入住 · 你给我看了一颗橡实", 20, false, false, new DiaryImage[] { new DiaryImage("ChatAssistant/Content/Diary/Acorn", 0) },
                new DiaryBlock("今天在窗边翻书，你过来的时候，我正好有个问题想问你：“一颗硬邦邦的橡实，树根到底从哪里钻出来？”你挑了一颗发芽的橡实，托在手心里，慢慢转给我看。我把书摊在你手边，一手指着书上的橡实，一手比着眼前这条小白根。原来书上没画根，是因为这两颗种子差了一个春天。"),
                new DiaryBlock("我把你低着头、怕种子从掌心滚下去的样子画在这页。明天要是再碰见你，我还想问问，这么小的根要长多久，才能把一棵树抱稳。"),
                new DiaryBlock("后来补记：派对女孩今天终于说漏嘴了！原来那天她扒在窗台底下，树妖也从窗框旁边探出头来，还竖起指头叫她小声点。我赶紧在窗子后面补了两个人。刚搬来时，人家和我打完招呼走过去了，我才想好怎么回话。现在我得赶紧去找她们，问问我画得像不像。", isNote: true)),

            new DiaryEntry(2, "初次指路 · 你为材料犯愁的那次", 45, false, false, null,
                new DiaryBlock("你整理背包时叹了好大一口气。听你念叨着“月光草”的名字，我想起深海图书馆有本书讲过它。我本来只敢问一句“你去了哪里找”，等你把经过的地方一说，我倒记起来该往丛林哪边走，也记起来得等天黑、水边才会有微光，一下子说了好多。"),
                new DiaryBlock("你出门前把路线又念了一遍。我送你到门口，只说了声“路上小心”。那些书是在哪儿读的，我为什么独自上岸……有一天我也许能讲给你听。")),

            new DiaryEntry(3, "材料带回城镇 · 你来找我看实物", 70, false, false, null,
                new DiaryBlock("“找到了。你看，是这个吧？”"),
                new DiaryBlock("你把那株还带着夜露的月光草放到桌上让我拿着，我头一件事就是把它翻过来。怎么几本书上的插图，偏巧画的全是正面开花的样子！你把草留下了。我昨晚终于翻出另一本讲得更仔细的书，今天就去敲了你的门。手指一直夹在那一页里。走到半路才想起来，我明明会用书签呀。"),
                new DiaryBlock("最近你出门前常来问我几句。上回你把橡实翻给我看，这回换我告诉你去哪里找月光草。现在这两样东西，我都亲手摸过啦。")),

            new DiaryEntry(4, "白米饭委托 · 托你带饭时翻出的旧页", -1, true, false, new DiaryImage[] { new DiaryImage("ChatAssistant/Content/Diary/EndlessRice", 1) },
                new DiaryBlock("（这一页写在上岸以前，深海图书馆里。）", isNote: true),
                new DiaryBlock("今天读到一个传说。陆地上的某个地方，有一碗永远也吃不完的白米饭。我又翻了一页，居然就开始讲别的事了！它盛在多大的碗里？热的时候是什么味道？这么重要的事，一个字都没写。"),
                new DiaryBlock("我在页角画了两只碗，一只米饭堆得像小山，另一只里面只盛一口。想来想去，还是觉得一口就够了。反正吃不完嘛。"),
                new DiaryBlock("书是读完一本又一本了，我还是想上去看看。我已经把日记和鲸鱼布偶收在一块儿了。布偶里那件图书馆的记录装置，我一直没弄明白怎么用，也一起带着吧。这回我偷偷去。")),

            new DiaryEntry(5, "白米饭委托完成 · 吃过饭以后", -1, false, true, new DiaryImage[] { new DiaryImage("ChatAssistant/Content/Diary/FirstBiteRice", 0) },
                new DiaryBlock("你真的特地给我带了一碗！第一口舀下去，饭尖上就留了个小窝。我慢慢咽下去，抬头看见你还在等我告诉你好不好吃。我光顾着点头，差点忘记该说话了。"),
                new DiaryBlock("我把两只碗的事讲给你听，你听完的时候，真正的这碗饭只剩下几粒。我都吃干净了才动笔，幸好还记得舀过第一口的样子。碗沿上磕掉的那一小块釉也记得。"),
                new DiaryBlock("你再来时，我把旧页和这一页都翻给你看。你一眼就认出了那只碗。我在桌上放了一枚书签，以后想讲哪一页就夹在哪里。今天没讲完也没关系，下回翻开就能接着讲。")),

            new DiaryEntry(6, "渐渐熟悉 · 一起商量住处", 120, false, false, null,
                new DiaryBlock("你把钓竿搁在屋顶上，说钓完鱼喜欢在那儿多坐一会儿，看太阳出来。我记住了。前阵子你提过想搬去雪地，今天又说想住在森林里。我问：“那你看日出的地方，准备留在哪里？”"),
                new DiaryBlock("你说最近越来越舍不得镇上的朋友，住近一点，开门就能见面。我往东边瞧了瞧。那边有棵树矮，坐着也看得见日出。我们真在那里并排坐过几回。有一天你来问我是不是又查到了什么，我摇摇头，说：“今天有点想你。陪我坐一会儿吧。”"),
                new DiaryBlock("我还以为这句话会很难开口。你把椅子拉近了些，我们就在窗边坐了好久。")),

            new DiaryEntry(7, "成为知心伙伴 · 那张终于翻给你看的旧页", 180, false, false, new DiaryImage[] { new DiaryImage("ChatAssistant/Content/Diary/SeasideWait", 2) },
                new DiaryBlock("（以下两段写于初遇以前。两次傍晚，相隔一天。）", isNote: true),
                new DiaryBlock("约好上岸的前一天，傍晚。我的陆地朋友又来看我了。我问他，从岸上回头看，海是什么颜色？他说等我跟他走一趟，自己回头看看就知道了。族人一直盼着有人陪我去，这下也能放心了。明天一早，他会在老地方接我。刚才分别的时候他说：“我会一直是你的好朋友。”我准备了好久，连明天路上吃的午饭也装好了。"),
                new DiaryBlock("约好上岸的那一天，傍晚。早上我到得比他早，好高兴。中午我把饭吃掉了。下午小路上有脚步声，我提起东西站起来，好几回都看错了。太阳快下去时，我还把行囊放在一伸手就够得到的地方，怕他来了还得等我收拾。回去的时候，东西还是好重。"),
                new DiaryBlock("今天写在旧页下面：第二天我没有再去。此后我乖乖待在深海图书馆里，别人再说愿意陪我去哪儿，我总会想起那段空空的小路。连他都没有来，我还怎么敢信别人呢？可我翻开书，读到岸上的事，还是一页都舍不得跳过去。后来我才会为了那碗传说里的饭，偷偷跑出来，才会遇见你。"),
                new DiaryBlock("今天我把夹在这里的画取了出来，送给了你。你问画里是早上还是傍晚。我指着行囊的影子说，是傍晚。早上我还得意过呢，觉得终于有一回是我先到。"),
                new DiaryBlock("我至今不知道他那天遇到了什么变故，已经不想再去追问了。我只是很想让你认识一下当年坐在那里的我。现在我在镇上有好多好多朋友。我也知道，当我想说一件一直压在心底的事时，我最想讲给谁听。")),

            new DiaryEntry(8, "亲密相伴 · 留着半张椅子", 240, false, false, null,
                new DiaryBlock("书看到一半，你忽然得出门一趟，说赶在天黑前回来。我压住那一页，说：“好，我等你回来。剩下这段我们一起看。”"),
                new DiaryBlock("你走后，屋里静下来。我顺手把鲸鱼布偶抱到膝上，靠在椅子一侧，给你留出刚好够坐下的空位。日头慢慢偏西，桌脚的影子在地板上越拉越长，像极了当年海边行囊的影子。"),
                new DiaryBlock("傍晚时，门外响起几回沙沙声。一回是树妖路过，一回是晚风吹过矮树梢。每响一次，我按在书签上的手指就会微微收紧一点，却没有合上书。天色快暗下来时，我起身点亮了窗台上的灯。海边没有灯，可这里有。"),
                new DiaryBlock("没过多久，一阵稳稳停在门前的脚步声响了起来。你推门进来时带着一身晚风，还有些不好意思：“路上耽搁了一会儿，让你等久了。”你一眼就看见了亮着的灯，和空着的半张椅子。你没有多问我为什么抱着布偶，只是脱下沾了露水的外套，很自然地坐到我旁边。"),
                new DiaryBlock("“那我们接着看？”你把书往中间挪了挪。"),
                new DiaryBlock("我把布偶放到一边，抽出书签。后来收拾东西时才发现，刚才抱得太紧，布偶里那个一直没弄明白的记录装置竟自己亮过一小会儿——把窗外的风声、你推门时的道歉，还有你接着往下念的那一行字，全都安安静静地收了进去。我好像终于知道该拿它来录些什么了。")),

            new DiaryEntry(9, "满好感 · 我们的家", 300, false, false, new DiaryImage[] { new DiaryImage("ChatAssistant/Content/Diary/FinalGift", 3) },
                new DiaryBlock("前几天我趁着天晴，去海边把那个小小的记录装置托海流送回了深海图书馆。里面只有森林的风声、镇上朋友的笑声，还有你念书的声音。族人听见了，应该就不会再为我偷偷跑上岸而担心了吧。"),
                new DiaryBlock("今天你回家的时候，我在门口招了招手。“你记不记得，刚认识的时候，你问我打算去哪儿？那时候我真的答不上来。”"),
                new DiaryBlock("我回头看了一眼我们的房子，又顺着小坡望了望远处亮晶晶的海平线，笑了。从岸上回头看海是什么颜色，我现在总算知道了——它很蓝，也很远，但比海更让我舍不得移开眼的，是身后这扇亮着灯的窗。"),
                new DiaryBlock("我把藏在背后的最后一幅画拿出来，送给了你。画里是你和我，肩膀挨着肩膀。背后就是我们的房子。你果然一下就找到了屋顶上露出一角的小平台，那是我们看日出的地方。"),
                new DiaryBlock("你把画捧好，抬起头。我也有一句话想当面告诉你。才开口，就听见了你的声音。我们竟然一字不差，一起说出了那句话。"),
                new DiaryBlock("“我会一直是你的好朋友。”")),
        };
    }
}
