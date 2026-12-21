using UnityEngine;

namespace Baiye.FusionPower
{
    // The native dispenser resolves only the first secondary output of a given
    // medium. Register both markers but drive H2 through its own exact cell.
    public sealed class StartupHydrogenOutput : KMonoBehaviour
    {
        private Storage tank;
        private int cell;
        protected override void OnSpawn()
        {
            base.OnSpawn();
            Storage[] stores=GetComponents<Storage>();
            tank=stores[4];
            float old=stores[3].GetMassAvailable(SimHashes.Hydrogen);
            if(old>0f) stores[3].TransferMass(tank,SimHashes.Hydrogen.CreateTag(),old);
            cell=Grid.OffsetCell(GetComponent<Building>().NaturalBuildingCell(),new CellOffset(1,0));
            Game.Instance.gasConduitFlow.AddConduitUpdater(Flush,ConduitFlowPriority.Dispense);
        }

        private void Flush(float dt)
        {
            var flow=Game.Instance.gasConduitFlow;
            if(!Grid.IsValidCell(cell)||!flow.HasConduit(cell))return;
            var item=tank.FindFirst(SimHashes.Hydrogen.CreateTag());
            var e=item==null?null:item.GetComponent<PrimaryElement>();
            if(e==null||e.Mass<=0f)return;
            float m=flow.AddElement(cell,SimHashes.Hydrogen,e.Mass,e.Temperature,e.DiseaseIdx,e.DiseaseCount);
            if(m>0f)tank.ConsumeIgnoringDisease(SimHashes.Hydrogen.CreateTag(),m);
        }
        protected override void OnCleanUp()
        {
            Game.Instance.gasConduitFlow.RemoveConduitUpdater(Flush);
            base.OnCleanUp();
        }
    }
}
