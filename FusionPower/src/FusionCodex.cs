using System.Collections.Generic;
using System.Linq;

namespace Baiye.FusionPower
{
    public static class FusionCodex
    {
        public static void Attach(BuildingDef def,System.Func<bool> language=null)
        {
            var previous=def.ExtendCodexEntry;
            def.ExtendCodexEntry=entry=>Append(previous!=null?previous(entry):entry,def.PrefabID,language!=null?language():FusionStrings.UseChinese());
        }
        public static CodexEntry Append(CodexEntry entry,string id,bool chinese)
        {
            string[] sections=Sections(id,chinese);
            if(entry==null||sections.Length==0)return entry;
            string marker="BAIYE_FUSION_GUIDE_"+id;
            if(entry.contentContainers.Any(c=>c!=null&&c.content!=null&&c.content.OfType<CodexText>().Any(t=>t.messageID==marker)))return entry;
            for(int n=0;n<sections.Length;n+=2)
                entry.AddContentContainer(new ContentContainer(new List<ICodexWidget>{new CodexText(sections[n],CodexTextStyle.Subtitle,n==0?marker:null),new CodexText(sections[n+1])},ContentContainer.ContentLayout.Vertical));
            return entry;
        }
        public static string[] Sections(string id,bool zh)
        {
            var sections=new List<string>();
            void Add(string title,string body,string enTitle,string enBody){sections.Add(zh?title:enTitle);sections.Add(zh?body:enBody);}
            if(id!=FusionIds.Separator&&id!=FusionIds.Breeder&&id!=FusionIds.Reactor&&id!=FusionIds.TripleAlpha)return sections.ToArray();
            Add("核子工艺链","盐水精制器同时供氘和锂。增殖器制氚，聚变堆发电。氦可存储，或交给三α炉制碳。反应与产率为游戏设定。",
                "Nuclear processing","Refine salt water, breed tritium, then start fusion. Store helium or make carbon. Rates are balanced for the game.");
            if(id==FusionIds.Separator){
                Add("接口","左下进盐水或浓盐水，右下出水，右中出氘。锂约 1 kg 一批，盐约 5 kg 一批，清扫器可运锂。",
                    "Ports","Feed lower left, water lower right, D at middle right. Sweep lithium in 1 kg batches and salt in 5 kg batches.");
                Add("每秒收支","1 kg 普通盐水产氘 20 g、锂 60 g、水 910 g、盐 10 g。浓盐水产水 680 g、盐 240 g，燃料相同。",
                    "Per second","1 kg salt water gives 20 g D, 60 g Li, 910 g water and 10 g salt. Brine gives 680 g water and 240 g salt.");
                Add("改版接管","普通水不再可用。旧回流管必须改接用水端。四种产物有一项满仓时会暂停。","Upgrade","Remove old return loops. Supply saline feed and route water to consumers. A full output pauses refining.");
            }else if(id==FusionIds.Breeder){
                Add("接口","左中进氘，左上出氚，中上出氦，右下排氢。氢和氦务必分管。","Ports","D at left, T upper left, He top centre and H lower right. Never merge hydrogen into helium.");
                Add("点火","20 g/s 氘制 15 g/s 氚和 5 g/s 氢。向反应堆储入 2 kg 氚，再补足氘。","Ignition","Turn 20 g/s D into 15 g/s T and 5 g/s H. Prime the reactor with 2 kg T and feed D.");
                Add("持续增殖","在 8 格内接收 10 g/s 中子当量。每秒用 60 g 锂制 30 g 氚与 40 g 氦。断流先检查目标和供锂。","Breeding","Within eight tiles, use 60 g/s Li and 10 g/s neutron credit for 30 g/s T and 40 g/s He. Check pairing and lithium.");
            }else if(id==FusionIds.Reactor){
                Add("接口","底排第 3 格进氘，第 4 格进氚，第 5 格出氦。顶部第 2 格进过冷液，第 3 格回热液。","Ports","Bottom columns 3, 4, 5 carry D in, T in, He out. Top columns 2 and 3 carry cold in and hot out.");
                Add("首次点火","需外部电力、2 kg 氚、20 kg 过冷液和氘。每秒消耗 20 g 氘、30 g 氚，输出 40 g 氦和 10 g 中子当量。","Ignition","External power, 2 kg T, 20 kg super coolant and D. Per second, 20 g D and 30 g T give 40 g He and 10 g neutron credit.");
                Add("散热","循环 10 kg/s 过冷液，约 2 MDTU/s 余热。预测出液达到 680 K 时停机。16 kW 发电中自耗 2 kW。","Cooling","10 kg/s super coolant removes 2 MDTU/s. Stops at a predicted 680 K outlet. 16 kW gross with 2 kW demand.");
            }else{
                Add("接口","左下进氦，右下为运输轨道出口。顶部第 2 格进过冷液，第 3 格出液。","Ports","He lower left, rail lower right. Top columns 2 and 3 are coolant in and out.");
                Add("合成","每秒 80 g 氦-4 生产约 79.95 g 精炼碳。需 20 kg 过冷液启动，10 kg/s 循环。","Synthesis","80 g/s He produces about 79.95 g/s refined carbon. Prime with 20 kg super coolant, circulate 10 kg/s.");
                Add("出货","默认每 5 kg 一批，满速约 63 秒。可切换批量或落地。满电待机时要给氦气另留储备。","Dispatch","Default 5 kg batches take about 63 s. Choose a batch size or drop mode. Store excess helium during standby.");
            }
            return sections.ToArray();
        }
    }
}
