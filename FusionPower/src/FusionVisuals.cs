using UnityEngine;

namespace Baiye.FusionPower
{
    public sealed class FusionVisuals : KMonoBehaviour
    {
        public enum Machine { Separator, Breeder, Reactor, TripleAlpha }

        public Machine machine;

        private InstrumentMarks marks;
        private KSelectable selectable;
        private System.Guid returnHandle;
        private Storage leftStorage;
        private Storage rightStorage;
        private Storage rightAuxStorage;
        private float leftCapacity;
        private float rightCapacity;
        private MeterController leftMeter;
        private MeterController rightMeter;
        private KBatchedAnimController anim;
        private Operational operational;
        private bool? lastAnimatedActive;
        private FusionProcessBase process;

        protected override void OnSpawn()
        {
            base.OnSpawn();
            anim = GetComponent<KBatchedAnimController>();
            marks = gameObject.AddOrGet<InstrumentMarks>();
            selectable = GetComponent<KSelectable>();
            operational = GetComponent<Operational>();
            process = GetComponent<FusionProcessBase>();
            Storage[] stores = GetComponents<Storage>();
            switch (machine)
            {
                case Machine.Separator:
                    leftStorage = stores[0];
                    rightStorage = stores[3];
                    leftCapacity = rightCapacity = 20f;
                    if(selectable!=null){
                        bool zh=FusionStrings.UseChinese();
                        var item=new StatusItem("BAIYE_SEPARATOR_RETURN",zh?"回流水 {M}/20 kg{NOTE}":"Return water {M}/20 kg{NOTE}",
                            zh?"左下进水，右下回流，右侧上层输出氘。回流液与进液同类，请分开接管。":"Feed at lower left, liquid return at lower right, deuterium above it. Route the returned liquid separately.",
                            "",StatusItem.IconType.Info,NotificationType.Neutral,false,OverlayModes.None.ID,showWorldIcon:false);
                        item.resolveStringCallback=(text,data)=>text.Replace("{M}",rightStorage.ExactMassStored().ToString("0.0"))
                            .Replace("{NOTE}",rightStorage.ExactMassStored()>=19.999f?(zh?" · 检查回流管":" · check return pipe"):"");
                        returnHandle=selectable.AddStatusItem(item,this);
                    }
                    break;
                case Machine.Breeder:
                    leftStorage = stores[0];
                    rightStorage = stores[2];
                    leftCapacity = 50f;
                    rightCapacity = 5f;
                    break;
                case Machine.Reactor:
                    leftStorage = stores[0];
                    rightStorage = stores[1];
                    leftCapacity = 2f;
                    rightCapacity = 10f;
                    break;
                case Machine.TripleAlpha:
                    leftStorage = stores[0];
                    rightStorage = stores[1];
                    rightAuxStorage = stores[4];
                    leftCapacity = 10f;
                    rightCapacity = 70f;
                    break;
            }
            if (anim != null)
            {
                leftMeter = new MeterController(anim, "meter_left_target", "meter_left",
                    Meter.Offset.Infront, Grid.SceneLayer.NoLayer, "meter_left_target");
                rightMeter = new MeterController(anim, "meter_right_target", "meter_right",
                    Meter.Offset.Infront, Grid.SceneLayer.NoLayer, "meter_right_target");
                leftMeter.interpolateFunction = MeterController.StandardLerp;
                rightMeter.interpolateFunction = MeterController.StandardLerp;
            }
            Debug.Log("[BaiyeFusionPower] Visuals spawned for " + machine + " with " + stores.Length
                + " storages and two KAnim meters");
        }

        private void Update()
        {
            if (leftMeter != null && leftStorage != null)
                leftMeter.SetPositionPercent(Mathf.Clamp01(leftStorage.ExactMassStored() / leftCapacity));
            if (rightMeter != null && rightStorage != null)
                rightMeter.SetPositionPercent(Mathf.Clamp01((rightStorage.ExactMassStored()
                    + (rightAuxStorage != null ? rightAuxStorage.ExactMassStored() : 0f)) / rightCapacity));

            if (anim == null || operational == null) return;
            bool active = operational.IsOperational && process != null
                && GameClock.Instance.GetTime() - process.LastWorkTime <= 0.4f;
            DrawInstruments(active);
            // Keep the plasma spinning across short battery throttling gaps.
            // Instruments and production still use the real work state.
            if (machine == Machine.Reactor && lastAnimatedActive == true && process is FusionReactorProcess reactor
                && reactor.CurrentStopCause == FusionReactorProcess.StopCause.PowerOutput
                && operational.IsOperational && GameClock.Instance.GetTime() - process.LastWorkTime <= 1.2f)
                active = true;
            if (lastAnimatedActive == active) return;
            if (active)
            {
                anim.Play("working_pre", KAnim.PlayMode.Once);
                anim.Queue("working_loop", KAnim.PlayMode.Loop);
            }
            else if (lastAnimatedActive == true)
            {
                anim.Play("working_pst", KAnim.PlayMode.Once);
                anim.Queue("off", KAnim.PlayMode.Loop);
            }
            else
                anim.Play("off", KAnim.PlayMode.Loop);
            lastAnimatedActive = active;
            Debug.Log("[BaiyeFusionPower] " + machine + " animated active=" + active);
        }

        private void DrawInstruments(bool working)
        {
            bool selected=selectable!=null && selectable.IsSelected;
            bool breeding=process is TritiumBreederProcess b && b.IsBreeding;
            bool backed=machine==Machine.TripleAlpha && process is TripleAlphaProcess a &&
                a.CurrentStopCause==TripleAlphaProcess.StopCause.CarbonOutput;
            bool ready=machine==Machine.Reactor && rightStorage.ExactMassStored()>=FusionReactorProcess.StartTritium;
            int key=(selected?1:0)|(working?2:0)|(breeding?4:0)|(backed?8:0)|(ready?16:0);
            if(!marks.Begin(key))return;
            Color mint=new Color(.52f,1,.91f), amber=new Color(1,.67f,.19f);
            Color dim=new Color(.44f,.59f,.63f);
            // Gauge anchors are the SCML meter targets, in hundredths of a cell.
            switch(machine){
                case Machine.Reactor:
                    float tick=.98f+.67f*FusionReactorProcess.StartTritium/rightCapacity;
                    marks.Draw(ready?mint:amber,.04f,2.1f,tick,2.24f,tick);
                    if(selected){
                        marks.Draw(mint,.04f,-2.06f,1.76f,-1.96f,1.76f);
                        marks.Draw(mint,.04f,1.96f,1.76f,2.06f,1.76f);
                        marks.Draw(mint,.04f,1.96f,1.84f,2.06f,1.84f);
                        for(int x=-2;x<=2;x++){
                            float y=x<1?.28f:.60f;
                            float tail=x<1?.45f:.43f;
                            marks.Draw(x<1?mint:amber,.045f,x-.11f,tail,x,y,x+.11f,tail);
                        }
                    }
                    break;
                case Machine.Separator:
                    if(selected||working)marks.Draw(working?mint:dim,.05f,.73f,.55f,1.18f,.55f,1.04f,.69f,1.18f,.55f,1.04f,.41f);
                    break;
                case Machine.Breeder:
                    if(working||selected){
                        marks.Draw(working?mint:dim,.052f,-.16f,2.35f,0,2.49f,.16f,2.35f);
                        if(breeding&&working)marks.Draw(mint,.052f,-.16f,2.15f,0,2.29f,.16f,2.15f);
                    }
                    break;
                case Machine.TripleAlpha:
                    marks.Draw(working?amber:dim,.05f,-.28f,3.46f,-.28f,3.68f,.28f,3.68f,.28f,3.46f);
                    if(selected||backed||working){
                        marks.Draw(backed?amber:mint,.06f,1.30f,.60f,1.30f,.32f,1.70f,.32f,1.70f,.60f);
                        if(backed)marks.Draw(amber,.06f,1.30f,.60f,1.70f,.60f);
                    }
                    break;
            }
        }

        protected override void OnCleanUp()
        {
            if(selectable!=null && returnHandle!=System.Guid.Empty)selectable.RemoveStatusItem(returnHandle);
            leftMeter?.Unlink();
            rightMeter?.Unlink();
            base.OnCleanUp();
        }
    }
}
