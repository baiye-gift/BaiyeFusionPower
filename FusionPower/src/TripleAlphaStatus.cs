using System;

namespace Baiye.FusionPower
{
    public sealed class TripleAlphaStatus : KMonoBehaviour, ISim1000ms
    {
        private KSelectable selectable;
        private TripleAlphaProcess process;
        private Guid handle;
        private string railState = "";
        internal string RailInfo => railState;
        private bool checkedRegistration;
        private bool chinese;
        private PlantControls controls;
        private Building building;
        private SolidConduitDispenser dispenser;

        public void Sim1000ms(float dt)
        {
            if (building == null || dispenser == null || Game.Instance == null) return;
            int cell = building.GetUtilityOutputCell();
            if (!Grid.IsValidCell(cell)) return;
            var rails = Game.Instance.solidConduitSystem;
            var endpoint = rails.GetEndpoint(cell);
            var network = rails.GetNetworkForCell(cell) as FlowUtilityNetwork;
            bool owned = endpoint is FlowUtilityNetwork.IItem item && item.GameObject == gameObject
                && item.EndpointType == Endpoint.Source;
            bool source = owned && network != null && network.sources.Contains((FlowUtilityNetwork.IItem)endpoint);
            if (!dispenser.IsConnected || source) checkedRegistration = false;
            if (dispenser.IsConnected && !source && !checkedRegistration && network != null && (owned || endpoint == null))
            {
                checkedRegistration = true;
                // Native AddEndpoint also refreshes the main gas port. Never
                // displace another building on either network.
                var gas = Conduit.GetNetworkManager(ConduitType.Gas).GetEndpoint(building.GetUtilityInputCell());
                if (gas is FlowUtilityNetwork.IItem inlet && inlet.GameObject == gameObject)
                {
                    GetComponent<BuildingConduitEndpoints>()?.AddEndpoint();
                    // Network membership is recomputed on the following update.
                }
            }

            string state = controls.Ground ? (chinese ? "落地收集" : "Drop locally") : !dispenser.IsConnected ? (chinese ? "右下出口格缺少已建轨道" : "rail missing on output tile")
                : !source ? (chinese ? "轨道未识别本炉出口" : "source not on rail network")
                : !network.HasSinks ? (chinese ? "同一轨道网未找到接收口" : "no sink on rail network")
                : controls.Stores[4].ExactMassStored()>0f ? (chinese?"待发货 · 检查下游容量":"Queued · check downstream")
                : (chinese ? "轨道网有接收口" : "sink on network");
            if (railState == state) return;
            railState = state;
            if(PlantOptions.Current.Diagnostics) UnityEngine.Debug.Log("[BaiyeFusionPower] Triple alpha rail cell=" + cell
                + " connected=" + dispenser.IsConnected + " source=" + source + " sinks=" + (network?.sinks.Count ?? 0));
        }
        protected override void OnSpawn()
        {
            base.OnSpawn();
            selectable = GetComponent<KSelectable>();
            process = GetComponent<TripleAlphaProcess>();
            controls=GetComponent<PlantControls>();
            building = GetComponent<Building>();
            dispenser = GetComponent<SolidConduitDispenser>();
            bool zh = chinese = FusionStrings.UseChinese();
            var status = new StatusItem("BAIYE_TRIPLE_ALPHA",
                zh ? "三α核合成：{STATE} · {POWER}\n待输出碳 {CARBON} / 70 kg\n{RAIL}" : "Triple-alpha synthesis: {STATE} · {POWER}\nCarbon held {CARBON} / 70 kg\n{RAIL}",
                zh ? "3 个氦-4原子核合成碳-12，释放能量与γ辐射；不提供增殖中子。\n额定氦消耗 80 g/s，精炼碳产量约 79.95 g/s；发电 4.4 kW，自耗 1.2 kW。\n近 5 秒平均发电 {POWER}，实际注入冷却液 {HEAT}；剩余热预算包含碳产物显热。\n氦库存：{HELIUM} / 50 kg；碳库存：{CARBON} / 70 kg（批量可调）。\n入口冷却储备：{COLD} / 20 kg，{COLDTEMP}；出口缓冲：{HOT} / 20 kg，{HOTTEMP}。\n电力缓存：{JOULES} / 8.8 kJ；累计质量亏损：{DEFECT}。\n点火需要外部电力、20 kg 过冷液，轨道模式需接轨。恒星反应的小型人工约束和能量数值为未来技术与游戏缩放。"
                   : "Three helium-4 nuclei form carbon-12, releasing energy and gamma radiation; no breeding neutrons.\nRated helium use 80 g/s, refined carbon about 79.95 g/s; generation 4.4 kW, demand 1.2 kW.\nFive-second averages: {POWER} generation, {HEAT} actual coolant heat. Residual heat includes product sensible heat.\nHelium: {HELIUM} / 50 kg; carbon: {CARBON} / 70 kg (configurable batches).\nInlet coolant: {COLD} / 20 kg, {COLDTEMP}; outlet: {HOT} / 20 kg, {HOTTEMP}.\nElectrical buffer: {JOULES} / 8.8 kJ; cumulative mass defect: {DEFECT}.\nStartup requires external power, 20 kg super coolant and a rail in conveyor mode. Compact artificial stellar confinement is speculative; energy values are game scaled.",
                "", StatusItem.IconType.Info, NotificationType.Neutral, false,
                OverlayModes.Radiation.ID, showWorldIcon: false);
            status.resolveStringCallback = (value, data) => value
                .Replace("{STATE}", State(zh)).Replace("{RAIL}", railState)
                .Replace("{POWER}", BaiyeUnits.Power(process.AverageGrossWatts))
                .Replace("{HEAT}", BaiyeUnits.Heat(process.AverageCoolantHeat))
                .Replace("{HELIUM}", BaiyeUnits.Mass(process.HeliumKg))
                .Replace("{CARBON}", BaiyeUnits.Mass(process.CarbonKg))
                .Replace("{COLD}", BaiyeUnits.Mass(process.CoolantInputKg))
                .Replace("{HOT}", BaiyeUnits.Mass(process.CoolantOutputKg))
                .Replace("{COLDTEMP}", Temperature(process.CoolantInputKelvin, zh))
                .Replace("{HOTTEMP}", Temperature(process.CoolantOutputKelvin, zh))
                .Replace("{JOULES}", BaiyeUnits.Energy(process.StoredJoules))
                .Replace("{DEFECT}", BaiyeUnits.Mass(process.TotalMassDefectKg));
            if (selectable != null) handle = selectable.AddStatusItem(status, this);
        }

        private string State(bool zh)
        {
            Operational op = GetComponent<Operational>();
            if (!op.IsOperational) return zh ? "断电、禁用或运输轨道未连接" : "unpowered, disabled or rail disconnected";
            if (op.IsActive) return zh ? "运行" : "running";
            switch (process.CurrentStopCause)
            {
                case TripleAlphaProcess.StopCause.Helium: return zh ? "等待氦气" : "waiting for helium";
                case TripleAlphaProcess.StopCause.Coolant: return zh ? "过冷液不足" : "coolant missing";
                case TripleAlphaProcess.StopCause.CoolantReserve: return zh ? "等待 20 kg 冷却储备" : "waiting for 20 kg coolant reserve";
                case TripleAlphaProcess.StopCause.CarbonOutput: return zh ? "碳仓满 · 检查右下运输轨道" : "carbon full · check lower-right rail";
                case TripleAlphaProcess.StopCause.CoolantOutput: return zh ? "冷却液出口缓冲已满" : "coolant outlet buffer full";
                case TripleAlphaProcess.StopCause.PowerOutput: return zh ? "电力缓存满或发电组件未就绪" : "electrical buffer full or generator not ready";
                case TripleAlphaProcess.StopCause.BodyHot: return zh ? "堆体过热" : "body too hot";
                case TripleAlphaProcess.StopCause.ThermalRange: return zh ? "出液温度超出安全范围" : "coolant temperature outside safe range";
                default: return zh ? "待机" : "idle";
            }
        }
        private static string Temperature(float t, bool zh) => float.IsNaN(t) ? (zh ? "空" : "empty") : (t - 273.15f).ToString("0.#") + " °C";
        protected override void OnCleanUp()
        {
            if (selectable != null && handle != Guid.Empty) selectable.RemoveStatusItem(handle);
            base.OnCleanUp();
        }
    }
}
