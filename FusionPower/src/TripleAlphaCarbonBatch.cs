namespace Baiye.FusionPower
{
    public sealed class TripleAlphaCarbonBatch : KMonoBehaviour, ISim200ms
    {
        private Storage production, dispatch;
        private PlantControls panel;
        private float pending;
        internal float LastSent {get; private set;}
        internal float SentAt {get; private set;} = float.NegativeInfinity;
        protected override void OnSpawn()
        {
            base.OnSpawn();
            Storage[] stores=GetComponents<Storage>();
            production=stores[1]; dispatch=stores[4];
            panel=GetComponent<PlantControls>();
            pending=dispatch.ExactMassStored();
        }
        public void Sim200ms(float dt)
        {
            float left=dispatch.ExactMassStored();
            if(pending>left) Record(pending-left);
            pending=left;
            if (panel!=null && panel.Ground && left>0) {dispatch.DropAll();Record(left);pending=0;}
            if(pending>0f)return;
            float packet=panel?.BatchKg ?? TripleAlphaBalance.CarbonPacketKg;
            if(production.GetMassAvailable(SimHashes.RefinedCarbon)<packet || dispatch.capacityKg<packet)return;
            production.TransferMass(dispatch,SimHashes.RefinedCarbon.CreateTag(),packet,flatten:true,hide_popups:true);
            pending=dispatch.ExactMassStored();
            if(panel!=null && panel.Ground && pending>0f){dispatch.DropAll();Record(pending);pending=0;}
        }
        private void Record(float mass){LastSent=mass; SentAt=GameClock.Instance.GetTime();}
    }
}
