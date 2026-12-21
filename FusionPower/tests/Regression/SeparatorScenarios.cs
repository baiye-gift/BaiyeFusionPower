using System;
using System.Linq;
using Baiye.FusionPower;

static partial class Program
{
    static void RunSeparatorScenarios()
    {
        foreach(var kind in new[]{SimHashes.SaltWater,SimHashes.Brine})
        {
            Test(kind+" one paid second conserves feed, temperature and products",()=>{
                var f=Fixture<IsotopeSeparatorProcess>(20,5,20,30,10);
                SetMass(f.s[0],kind,2,310);
                for(int i=0;i<5;i++)Paid(f.p);
                Near(f.s[0].ExactMassStored(),1);
                Near(f.s[1].GetMassAvailable(D),.02f);
                Near(f.s[2].GetMassAvailable(Li),.06f);
                Near(f.s[3].GetMassAvailable(SimHashes.Water),kind==SimHashes.Brine?.68f:.91f);
                Near(f.s[4].GetMassAvailable(SimHashes.Salt),kind==SimHashes.Brine?.24f:.01f);
                Near(f.s.Sum(s=>s.ExactMassStored()),2);
                Near(f.s[3].FindFirst(SimHashes.Water.CreateTag()).GetComponent<PrimaryElement>().Temperature,310,.0001f);
            });
            foreach(int i in new[]{1,2,3,4}) Test(kind+" stops atomically if store "+i+" full",()=>{
                var f=Fixture<IsotopeSeparatorProcess>(20,5,20,30,10);
                SetMass(f.s[0],kind,1);SetMass(f.s[i],new[]{D,D,Li,SimHashes.Water,SimHashes.Salt}[i],f.s[i].capacityKg);
                Paid(f.p);Near(f.s[0].ExactMassStored(),1);
                f.s[i].DropAll();Paid(f.p);Near(f.s[0].ExactMassStored(),.8f);
            });
            Test(kind+" ten cycles conserve four outputs including drops",()=>{
                var f=Fixture<IsotopeSeparatorProcess>(20,5,20,30,10);
                double mass=0;
                for(int i=0;i<30000;i++){
                    SetMass(f.s[0],kind,.2f);Paid(f.p);
                    mass+=f.s[1].ExactMassStored()+f.s[3].ExactMassStored();
                    f.s[1].items.Clear();f.s[3].items.Clear();
                }
                foreach(int j in new[]{2,4}) mass+=f.s[j].ExactMassStored()+f.s[j].droppedItems.Sum(x=>(double)x.GetComponent<PrimaryElement>().Mass);
                Assert(Math.Abs(mass-6000)<.01,"cycle mass "+mass);
            });
        }
        Test("plain water refused by refinery",()=>{
            var f=Fixture<IsotopeSeparatorProcess>(20,5,20,30,10);SetMass(f.s[0],SimHashes.Water,1);
            Paid(f.p);Near(f.s[0].ExactMassStored(),1);Near(f.s[1].ExactMassStored(),0);
        });
        Test("bootstrap H2 never enters the helium store",()=>{
            var b=Breeder();Paid(b.p);Near(b.s[4].GetMassAvailable(SimHashes.Hydrogen),.001f);Near(b.s[3].ExactMassStored(),0);
        });
        Test("four linked machines: bootstrap then ten cycles under ideal external transport and cooling",()=>{
            var f=Fixture<IsotopeSeparatorProcess>(20,5,20,30,10);
            var b=Fixture<TritiumBreederProcess>(50,5,5,20,5);
            var r=Fixture<FusionReactorProcess>(2,10,20,20,20);
            var a=Fixture<TripleAlphaProcess>(50,50,20,20,20);
            var g=r.go.GetComponent<Generator>();var ag=a.go.GetComponent<Generator>();
            ag.Capacity=8800;
            var batch=a.go.Add<TripleAlphaCarbonBatch>();Spawn(batch);
            void Move(Storage from,Storage to,SimHashes h){
                float m=from.GetMassAvailable(h);
                if(m>0)from.TransferMass(to,h.CreateTag(),m);
            }
            double carbon=0,h2=0;
            int start=0,cycles=0;
            for(int i=0;i<31000 && cycles<30000;i++){
                GameClock.Instance.time=i*.2f;
                SetMass(f.s[0],SimHashes.SaltWater,.2f,300);f.s[3].items.Clear();Paid(f.p);
                foreach(var item in f.s[2].droppedItems){
                    var e=item.GetComponent<PrimaryElement>();
                    b.s[0].AddOre(Li,e.Mass,e.Temperature,255,0);
                }
                f.s[2].droppedItems.Clear();
                bool priming=r.p.NeedsFuelReserve && r.p.TritiumKg<2;
                Move(f.s[1],priming?b.s[1]:r.s[0],D);
                SetMass(r.s[3],SimHashes.SuperCoolant,20,320);r.s[4].items.Clear();g.ConsumeEnergy(3200);
                Paid(r.p);Paid(b.p);
                Move(b.s[2],r.s[1],T);
                Move(r.s[2],a.s[0],He);Move(b.s[3],a.s[0],He);
                h2+=b.s[4].ExactMassStored();b.s[4].items.Clear();
                SetMass(a.s[2],SimHashes.SuperCoolant,20,320);a.s[3].items.Clear();ag.ConsumeEnergy(880);
                Paid(a.p);batch.Sim200ms(.2f);
                carbon+=a.s[4].ExactMassStored();a.s[4].items.Clear();
                if(priming){start++;continue;}
                cycles++;
                Assert(b.p.IsBreeding && r.op.IsActive && a.op.IsActive,"train stopped at "+i);
            }
            Assert(start>=666&&start<=668&&cycles==30000,"failed to light");
            Near((float)h2,.667f,.002f);
            Near(r.p.TritiumKg,2f,.006f);
            Near((float)carbon+a.s[1].ExactMassStored(),480f*TripleAlphaBalance.CarbonMassRatio,.05f);
            Near(g.TotalGenerated,96000000f,1);Near(ag.TotalGenerated,26400000f,1);
        });
    }
}
