using System;
using System.Collections.Generic;
using HarmonyLib;
using KSerialization;
using UnityEngine;

namespace Baiye.FusionPower
{
    [SerializationConfig(MemberSerialization.OptIn)]
    public sealed class PlantControls : KMonoBehaviour, ISaveLoadable, ISim1000ms
    {
        internal static readonly HashedString Signal = "BaiyeFusionStatus";
        internal static readonly Dictionary<ConduitConsumer,PlantControls> Inputs = new Dictionary<ConduitConsumer,PlantControls>();
        internal static readonly Dictionary<SolidConduitDispenser,PlantControls> Rails = new Dictionary<SolidConduitDispenser,PlantControls>();
        [Serialize] internal int Mode;
        [Serialize] internal int SignalMode;
        [Serialize] internal bool Ground=PlantOptions.Current.DropCarbon;
        [Serialize] private int pinnedCell = -1;
        [Serialize] internal bool Quiet=PlantOptions.Current.Quiet;
        [Serialize] internal bool Compact=PlantOptions.Current.Compact;
        [Serialize] internal bool HideMarks=PlantOptions.Current.HideMarks;
        private int lastSignal=-1;
        private int pulse;
        private bool lowLatch,fullLatch;
        private Guid handle;
        private int copyHandle;
        internal Storage[] Stores;
        internal FusionReactorProcess Reactor;
        internal TripleAlphaProcess Alpha;
        internal TritiumBreederProcess Breeder;
        internal IsotopeSeparatorProcess Separator;
        internal TripleAlphaCarbonBatch Batch;
        private ConduitConsumer[] consumers;
        private SolidConduitDispenser rail;
        private Operational op;
        private LogicPorts logic;
        private KSelectable selectable;
        private FusionProcessBase process;
        private readonly Dictionary<ConduitConsumer,SimHashes> rejected=new Dictionary<ConduitConsumer,SimHashes>();
        internal float BatchKg => Mode==1?10f:Mode==2?20f:Mode==3?1f:5f;
        internal bool Running => process!=null && GameClock.Instance.GetTime()-process.LastWorkTime<.41f && op.IsOperational;
        internal static string L(string zh,string en)=>FusionStrings.UseChinese()?zh:en;
        internal static void AddPorts(BuildingDef def,CellOffset pos)
        {
            def.AddSearchTerms("核子工艺,Fusion,"+(def.PrefabID==FusionIds.Separator?"同位素分离器,制氘,提锂,盐水,Isotope":
                def.PrefabID==FusionIds.Breeder?"制氚,增殖,锂-6,Tritium":def.PrefabID==FusionIds.Reactor?"氘氚,聚变,反应堆,Reactor":"阿尔法,三阿尔法,制碳,氦,Alpha"));
            def.LogicOutputPorts=new List<LogicPorts.Port>{LogicPorts.Port.OutputPort(Signal,pos,
                L("核子工艺状态","Nuclear process status"), L("满足侧栏所选条件","Selected condition met"),
                L("未满足所选条件","Selected condition not met"))};
        }
        protected override void OnSpawn()
        {
            base.OnSpawn();
            Stores=GetComponents<Storage>();
            Reactor=GetComponent<FusionReactorProcess>(); Alpha=GetComponent<TripleAlphaProcess>();
            Separator=GetComponent<IsotopeSeparatorProcess>(); Breeder=GetComponent<TritiumBreederProcess>();
            if(Breeder!=null)NeutronPlacementGuide.Breeders.Add(Breeder);
            Batch=GetComponent<TripleAlphaCarbonBatch>();
            consumers=GetComponents<ConduitConsumer>();
            foreach(var c in consumers)Inputs[c]=this;
            rail=GetComponent<SolidConduitDispenser>();
            if(rail!=null)Rails[rail]=this;
            op=GetComponent<Operational>();logic=GetComponent<LogicPorts>();
            process=GetComponent<FusionProcessBase>();
            selectable=GetComponent<KSelectable>();
            copyHandle=Subscribe((int)GameHashes.CopySettings,Copy);
            var status=new StatusItem("BAIYE_FUSION_OVERVIEW", "{SUMMARY}","{INFO}","",
                StatusItem.IconType.Info,NotificationType.Neutral,false,OverlayModes.None.ID,showWorldIcon:false);
            status.resolveStringCallback=(s,d)=>s.Replace("{SUMMARY}",Summary()).Replace("{INFO}",Data());
            handle=selectable.AddStatusItem(status,this);
        }
        private void Copy(object data)
        {
            var from=(data as GameObject)?.GetComponent<PlantControls>();
            if(from==null || from.process.GetType()!=process.GetType())return;
            Mode=from.Mode;SignalMode=from.SignalMode;Ground=from.Ground;
            Quiet=from.Quiet;Compact=from.Compact;HideMarks=from.HideMarks;
        }
        internal bool AllowStep()
        {
            if(Reactor==null)return true;
            // Throttle paid simulation ticks, never multiply the output of a paid step.
            pulse=(pulse+1)%4;
            return Mode==0 || (Mode==1 && pulse<3) || (Mode==2 && pulse<2) || (Mode==3 && pulse==0);
        }
        internal bool Accepts(FusionReactorProcess candidate)
        {
            return pinnedCell<0 || Grid.PosToCell(candidate.gameObject)==pinnedCell;
        }
        internal FusionReactorProcess TargetReactor()
        {
            if(Breeder==null)return null;
            if(Breeder.LinkedReactor!=null && Accepts(Breeder.LinkedReactor) && Breeder.LinkedReactor.InRange(Breeder))return Breeder.LinkedReactor;
            FusionReactorProcess best=null;
            float distance=float.MaxValue;
            foreach(var r in FusionReactorProcess.reactors)
            {
                if(r==null || !r.InRange(Breeder) || !Accepts(r))continue;
                float d=Vector3.Distance(transform.position,r.transform.position);
                if(d<distance || (d==distance && best!=null && Grid.PosToCell(r.gameObject)<Grid.PosToCell(best.gameObject)))
                {best=r;distance=d;}
            }
            return best;
        }
        internal void NextPair()
        {
            int next=int.MaxValue;
            foreach(var r in FusionReactorProcess.reactors)
                if(r!=null&&r.InRange(Breeder)){
                    int cell=Grid.PosToCell(r.gameObject);
                    if(cell>pinnedCell)next=Math.Min(next,cell);
                }
            pinnedCell=next==int.MaxValue?-1:next;
        }
        internal string PairText => pinnedCell<0?L("自动配对","Auto pair"):L("绑定格 ","Bind cell ")+pinnedCell;
        internal void Locate()
        {
            Component other=Breeder!=null?(Component)TargetReactor():Reactor?.LinkedBreeder;
            if(other!=null)GameUtil.FocusCamera(other.transform);
            else if(Alpha!=null || Separator!=null)GameUtil.FocusCamera(Separator!=null?Grid.OffsetCell(GetComponent<Building>().NaturalBuildingCell(),new CellOffset(1,0)):GetComponent<Building>().GetUtilityOutputCell());
        }
        internal bool Accept(ConduitConsumer c,SimHashes hash)
        {
            bool ok=Separator!=null ?
                ((hash==SimHashes.SaltWater && Mode!=2)||(hash==SimHashes.Brine && Mode!=1))
                : c.capacityTag==hash.CreateTag();
            if(ok)rejected.Remove(c);else rejected[c]=hash;
            return ok;
        }
        internal void ClearRejected(ConduitConsumer c)=>rejected.Remove(c);
        private string BadInput()
        {
            foreach(var pair in rejected)
                return L("入口拒收 · ","Rejected · ")+(ElementLoader.FindElementByHash(pair.Value)?.name??pair.Value.ToString());
            return "";
        }
        internal string Summary()
        {
            if(rejected.Count>0)return BadInput();
            if(Reactor!=null && Mode==4)return L("手动待机","Standby");
            if(Alpha!=null&&!Ground && rail!=null&&!rail.IsConnected)return L("右下缺轨 · 可改落地","Connect rail or switch to drop");
            if(!op.IsOperational)return L("检查供电、自动化与输出连接","Check power, automation and outputs");
            if(Separator!=null){
                switch(Separator.Block){
                    case "feed":return L("需要盐水或浓盐水","Supply salt water or brine");
                    case "water":return L("淡水仓满 · 检查右下出口","Water full · check lower right");
                    case "gas":return L("氘仓满 · 检查气管","Deuterium full · check pipe");
                    case "salt":case "lithium":return L("固体仓满 · 排出余料","Unload solids");
                }
                return Running?L("正在精制","Refining"):L("等待供料","Awaiting feed");
            }
            if(Breeder!=null){
                if(Breeder.Waiting && Stores[0].ExactMassStored()<.012f)return L("缺锂-6 · 检查搬运","Deliver lithium-6");
                if(Stores[3].ExactMassStored()>19.98f)return L("氦仓满 · 检查汇流管","Helium storage full");
                if(Breeder.Waiting)return L("等待中子 · 保留增殖模式","Waiting for neutrons");
                if(Breeder.IsBreeding)return L("增殖模式","Breeding");
                return Breeder.StartupOutputFull?L("检查氢气和氚出口","Check H and T outlets"):L("氘氘启动制氚","D-D startup");
            }
            if(Reactor!=null){
                if(Stores[2].ExactMassStored()>19.99f)return L("氦气积压 · 检查去向","Helium backed up");
                if(Reactor.CurrentStopCause==FusionReactorProcess.StopCause.PowerOutput)return L("电网已满 · 待机","Power buffer full");
                return Reactor.NeedsIgnition?L("准备点火","Preparing ignition"):Running?L("聚变发电","Fusion online"):L("检查供料与冷却","Check fuel and cooling");
            }
            if(Ground)return L("精炼碳落地收集","Carbon drop mode");
            return GetComponent<TripleAlphaStatus>().RailInfo;
        }
        internal string Data()
        {
            float M(int i)=>Stores[i].ExactMassStored();
            string Check(bool ok)=>ok?"[+] ":"[–] ";
            string info;
            if(Separator!=null){
                float rate=Separator.LastFeed==SimHashes.Brine?.68f:.91f;
                info=L($"原料 {BaiyeUnits.Mass(M(0))} · 淡水 {BaiyeUnits.Mass(M(3))} / 30 kg\n氘 {BaiyeUnits.Mass(M(1))} · 锂 {BaiyeUnits.Mass(M(2))} · 盐 {BaiyeUnits.Mass(M(4))}",
                    $"Feed {BaiyeUnits.Mass(M(0))} · Water {BaiyeUnits.Mass(M(3))} / 30 kg\nD {BaiyeUnits.Mass(M(1))} · Li {BaiyeUnits.Mass(M(2))} · Salt {BaiyeUnits.Mass(M(4))}");
                if(Running)info+=L($"\n满速断排余量 {(30-M(3))/rate:F0} 秒",$"\nWater headroom {(30-M(3))/rate:F0} s at full rate");
            }else if(Breeder!=null){
                var target=TargetReactor();
                info=L($"锂 {BaiyeUnits.Mass(M(0))} · 氘 {BaiyeUnits.Mass(M(1))} · 氚 {BaiyeUnits.Mass(M(2))}\n氦 {BaiyeUnits.Mass(M(3))} · 氢 {BaiyeUnits.Mass(M(4))}",$"Li {BaiyeUnits.Mass(M(0))} · D {BaiyeUnits.Mass(M(1))} · T {BaiyeUnits.Mass(M(2))}\nHe {BaiyeUnits.Mass(M(3))} · H {BaiyeUnits.Mass(M(4))}");
                info+=target==null?L("\n8 格内无匹配反应堆","\nNo matching reactor"):L("\n目标距离 ","\nTarget distance ")+Vector3.Distance(transform.position,target.transform.position).ToString("0.#");
            }else if(Reactor!=null){
                info=Check(GetComponent<EnergyConsumer>().IsPowered)+L("供电","Power")+"  "+Check(Reactor.HasDeuterium)+L("氘气","D")+"  "+Check(Reactor.HasOutputRoom)+L("输出","Output")
                    +"\n"+Check(!Reactor.NeedsFuelReserve||Reactor.TritiumKg>=2f)+L("氚 ","T ")+BaiyeUnits.Mass(Reactor.TritiumKg)+(Reactor.NeedsFuelReserve?" / 2 kg":"")
                    +"  "+Check(!Reactor.NeedsCoolantReserve||M(3)>=19.999f)+L("冷液 ","Coolant ")+BaiyeUnits.Mass(M(3))+" / 20 kg";
                float watts=Reactor.AverageGrossWatts;
                info+=L($"\n5 秒发电 {BaiyeUnits.Power(watts)} · 机内净值 {BaiyeUnits.Power(watts*.875f)}",$"\n5s gross {BaiyeUnits.Power(watts)} · net {BaiyeUnits.Power(watts*.875f)}");
            }else{
                info=L($"氦 {BaiyeUnits.Mass(M(0))} / 50 kg · 碳 {BaiyeUnits.Mass(M(1))} / {BatchKg} kg",$"He {BaiyeUnits.Mass(M(0))} / 50 kg · C {BaiyeUnits.Mass(M(1))} / {BatchKg} kg");
                if(M(4)>0f)info+=L("\n等待发货 ","\nQueued ")+BaiyeUnits.Mass(M(4));
                else if(Running && M(1)<BatchKg)info+=L("\n满速还需 ","\nFull-rate ETA ")+((BatchKg-M(1))/(.08f*TripleAlphaBalance.CarbonMassRatio)).ToString("F0")+" s";
                info+=Batch.LastSent>0?L("\n最近出货 ","\nLast batch ")+BaiyeUnits.Mass(Batch.LastSent)+" · "+(GameClock.Instance.GetTime()-Batch.SentAt).ToString("F0")+" s":L("\n本次读档后尚未出货","\nNo dispatch since load");
            }
            return info;
        }
        public void Sim1000ms(float dt)
        {
            bool low=Reactor!=null?Reactor.TritiumKg<.30f:Breeder!=null?Stores[0].ExactMassStored()<.6f:Alpha!=null?Alpha.HeliumKg<.08f:Separator.Block=="feed";
            bool full=Separator!=null?Stores[3].ExactMassStored()>=27f:Alpha!=null?Alpha.CarbonKg>=45f:Stores[Breeder!=null?3:2].ExactMassStored()>=18f;
            bool cool=Reactor!=null?Reactor.CoolantInputKg<2f||Reactor.CurrentStopCause==FusionReactorProcess.StopCause.CoolantHot:
                Alpha!=null&&(Alpha.CoolantInputKg<2f||Alpha.CurrentStopCause==TripleAlphaProcess.StopCause.ThermalRange);
            // Separate release thresholds avoid chatter on boundary packets.
            if(lowLatch && !low)
                low=Reactor!=null?Reactor.TritiumKg<.45f:Breeder!=null?Stores[0].ExactMassStored()<1f:Alpha!=null&&Alpha.HeliumKg<.16f;
            if(fullLatch && !full)
                full=Separator!=null?Stores[3].ExactMassStored()>=24f:Alpha!=null?Alpha.CarbonKg>=40f:Stores[Breeder!=null?3:2].ExactMassStored()>=16f;
            lowLatch=low; fullLatch=full;
            bool flag=SignalMode==1?Running:SignalMode==2?low:SignalMode==3?full:SignalMode==4?cool:SignalMode==5?
                Batch!=null&&GameClock.Instance.GetTime()-Batch.SentAt<1f:low||full||cool||rejected.Count>0||!op.IsOperational;
            if(logic!=null && lastSignal!=(flag?1:0)){ lastSignal=flag?1:0;logic.SendSignal(Signal,lastSignal); }
        }
        protected override void OnCleanUp()
        {
            if(Breeder!=null)NeutronPlacementGuide.Breeders.Remove(Breeder);
            if(consumers!=null)foreach(var c in consumers)Inputs.Remove(c);
            if(rail!=null)Rails.Remove(rail);
            if(selectable!=null && handle!=Guid.Empty)selectable.RemoveStatusItem(handle);
            Unsubscribe(ref copyHandle);
            base.OnCleanUp();
        }
    }

    [HarmonyPatch(typeof(ConduitConsumer),"Consume")]
    internal static class PlantInputFilter
    {
        private static bool Prefix(ConduitConsumer __instance,ConduitFlow conduit_mgr,int ___utilityCell)
        {
            if(!PlantControls.Inputs.TryGetValue(__instance,out var panel))return true;
            if(!Grid.IsValidCell(___utilityCell)||!__instance.IsConnected){panel.ClearRejected(__instance);return true;}
            var packet=conduit_mgr.GetContents(___utilityCell);
            if(packet.mass<=0f){panel.ClearRejected(__instance);return true;}
            return panel.Accept(__instance,packet.element);
        }
    }

    [HarmonyPatch(typeof(SolidConduitDispenser),"ConduitUpdate")]
    internal static class OptionalCarbonRail
    {
        private static bool Prefix(SolidConduitDispenser __instance, Operational.Flag ___outputConduitFlag, Operational ___operational)
        {
            if(!PlantControls.Rails.TryGetValue(__instance,out var panel)||!panel.Ground)return true;
            ___operational.SetFlag(___outputConduitFlag,true);
            return false;
        }
    }
}
