using System;

namespace Baiye.FusionPower
{
    public sealed class FusionNeutronStatus : KMonoBehaviour
    {
        private KSelectable selectable;
        private StatusItem status;
        private Guid handle;
        private Guid powerHandle;
        private EnergyConsumer supply;
        private FusionReactorProcess reactor;
        private TritiumBreederProcess breeder;

        protected override void OnSpawn()
        {
            base.OnSpawn();
            selectable = GetComponent<KSelectable>();
            reactor = GetComponent<FusionReactorProcess>();
            supply = GetComponent<EnergyConsumer>();
            breeder = GetComponent<TritiumBreederProcess>();
            bool zh = FusionStrings.UseChinese();
            status = new StatusItem("BAIYE_NEUTRON_LINK",
                zh ? "中子通量：{STATE}" : "Neutron flux: {STATE}",
                zh ? "聚变中子只会供给 8 格内的一台氚增殖器；在辐射视图中可查看照射。" : "Fusion neutrons feed one tritium breeder within eight tiles. Radiation is visible in the radiation overlay.",
                "", StatusItem.IconType.Info, NotificationType.Neutral, false,
                OverlayModes.Radiation.ID, showWorldIcon: false);
            status.resolveStringCallback = (value, data) => value.Replace("{STATE}", CurrentState());
            if (selectable != null) handle = selectable.AddStatusItem(status, this);
            if (reactor != null && selectable != null)
            {
                var powerStatus = new StatusItem("BAIYE_FUSION_POWER",
                    "{OVERVIEW}",
                    zh ? "底排第 3 至 5 格依次为氘入、氚入、氦出。顶部第 2 格冷液入，第 3 格热液出。中格共用电力与自动化接口。\n左表为氘，右表为氚，刻线代表首次点火所需的 2 kg。\n近 5 秒实际平均发电：{POWER}；过冷液余热：{HEAT}。\n入口缓冲：{COLD} / 20 kg，{COLDTEMP}；出口缓冲：{HOT} / 20 kg，{HOTTEMP}。\n额定发电 16 kW，堆内耗电 2 kW；额定剩余 14 kW，尚未扣除燃料制备、泵和冷却耗电。\n发电与耗电共用原有电力接点；点火需要外部电源。电力缓存：{JOULES}；输出无空间时停机。"
                       : "Bottom 3–5: D in, T in, He out. Top 2–3: coolant in and out. Power and automation share the centre cell.\nLeft gauge: D. Right gauge: T. The notch marks 2 kg for ignition.\nActual five-second average generation: {POWER}; coolant waste heat: {HEAT}.\nInlet buffer: {COLD} / 20 kg, {COLDTEMP}; outlet buffer: {HOT} / 20 kg, {HOTTEMP}.\nRated generation 16 kW, reactor demand 2 kW, leaving 14 kW before fuel preparation, pumps and cooling.\nGeneration shares the existing power connector; startup requires external power. Electrical buffer: {JOULES}; stops when full.",
                    "", StatusItem.IconType.Info, NotificationType.Neutral, false,
                    OverlayModes.Power.ID, showWorldIcon: false);
                powerStatus.resolveStringCallback = (value, data) => value
                    .Replace("{OVERVIEW}", Overview(zh))
                    .Replace("{POWER}", BaiyeUnits.Power(reactor.AverageGrossWatts))
                    .Replace("{HEAT}", BaiyeUnits.Heat(reactor.AverageCoolantHeat))
                    .Replace("{COLD}", BaiyeUnits.Mass(reactor.CoolantInputKg))
                    .Replace("{HOT}", BaiyeUnits.Mass(reactor.CoolantOutputKg))
                    .Replace("{COLDTEMP}", Temperature(reactor.CoolantInputKelvin, zh))
                    .Replace("{HOTTEMP}", Temperature(reactor.CoolantOutputKelvin, zh))
                    .Replace("{JOULES}", BaiyeUnits.Energy(reactor.StoredJoules));
                powerHandle = selectable.AddStatusItem(powerStatus, this);
            }
        }

        private string Overview(bool zh)
        {
            if (!reactor.NeedsIgnition)
                return zh ? "机内发电 {POWER} · 入口冷液 {COLD}" : "Generation {POWER} · coolant {COLD}";
            string t = BaiyeUnits.Mass(reactor.TritiumKg);
            string fuel = reactor.NeedsFuelReserve ? t+" / 2 kg" : t;
            string cold = reactor.NeedsCoolantReserve ? "{COLD} / 20 kg" : "{COLD}";
            string power = supply==null || !supply.IsPowered ? (zh?"检查外部电源":"check external power") : (zh?"已供电":"powered");
            string ports = reactor.HasOutputRoom ? (zh?"出口有余量":"output room OK") : (zh?"出口缓冲满":"output buffer full");
            if (!reactor.HasGridRoom) ports += zh?" · 发电缓存受限":" · generator buffer limited";
            string need = !reactor.HasDeuterium ? (zh?"\n缺氘":"\nNeeds deuterium") : "";
            if (reactor.NeedsFuelReserve && reactor.TritiumKg<FusionReactorProcess.StartTritium)
                need += zh?"\n缺氚 · 先用增殖器启动模式":"\nNeeds tritium · start the breeder";
            return (zh?$"点火 · 氚 {fuel} · 冷液 {cold}":$"Ignition · T {fuel} · coolant {cold}")+
                "\n"+power+" · "+ports+need;
        }

        private static string Temperature(float kelvin, bool zh) => float.IsNaN(kelvin)
            ? (zh ? "空" : "empty") : (kelvin - 273.15f).ToString("0.#") + " °C";

        private string CurrentState()
        {
            bool zh = FusionStrings.UseChinese();
            if (reactor != null)
            {
                if (!GetComponent<Operational>().IsActive)
                {
                    if (!GetComponent<Operational>().IsOperational) return zh ? "断电或禁用" : "unpowered or disabled";
                    switch (reactor.CurrentStopCause)
                    {
                        case FusionReactorProcess.StopCause.Deuterium: return zh ? "停机：缺少氘气" : "offline: deuterium missing";
                        case FusionReactorProcess.StopCause.Tritium: return zh ? "停机：缺少氚气" : "offline: tritium missing";
                        case FusionReactorProcess.StopCause.Coolant: return zh ? "停机：过冷液不足" : "offline: super coolant missing";
                        case FusionReactorProcess.StopCause.CoolantReserve: return zh ? "等待冷却储备：过冷液需达到 20 kg" : "waiting for coolant reserve: 20 kg";
                        case FusionReactorProcess.StopCause.PowerOutput: return zh ? "停机：电力缓存已满或发电组件未就绪" : "offline: electrical buffer full or generator not ready";
                        case FusionReactorProcess.StopCause.Output: return zh ? "停机：产物或冷却液出口堵塞" : "offline: output blocked";
                        case FusionReactorProcess.StopCause.CoolantHot: return zh ? "停机：过冷液过热" : "offline: super coolant too hot";
                        case FusionReactorProcess.StopCause.BodyHot: return zh ? "停机：堆体过热" : "offline: reactor too hot";
                        case FusionReactorProcess.StopCause.Reserve: return zh ? "等待启动储备：氚需达到 2 kg" : "waiting for startup reserve: 2 kg tritium";
                        default: return zh ? "停机" : "offline";
                    }
                }
                return reactor.LinkedBreeder != null
                    ? (zh ? "10 g/s，已连接增殖器" : "10 g/s, breeder linked")
                    : (zh ? "10 g/s，等待增殖器" : "10 g/s, awaiting breeder");
            }
            if (breeder != null)
            {
                if(!GetComponent<Operational>().IsOperational)
                    return zh?"检查电力、自动化和启用状态":"check power, automation and enable state";
                if(breeder.Waiting)return zh?"等待中子或锂-6":"waiting for neutrons or lithium";
                if(!breeder.IsBreeding && breeder.StartupOutputFull)
                    return zh?"检查氚与尾气出口":"check tritium and exhaust outlets";
                if (breeder.LinkedReactor != null && breeder.LinkedReactor.GetComponent<Operational>().IsActive)
                    return breeder.IsBreeding && GetComponent<Operational>().IsActive
                        ? (zh ? "正在增殖，短时积压可追补" : "breeding; catching up earned credit")
                        : (zh ? "已连接，等待中子通量" : "linked, waiting for neutron flux");
                return GetComponent<Operational>().IsActive
                    ? (zh ? "氘—氘启动" : "D-D startup")
                    : breeder.HasStartupFuel ? (zh ? "启动待机" : "startup standby")
                    : (zh ? "未连接，等待氘" : "unlinked, waiting for deuterium");
            }
            return zh ? "未连接" : "unlinked";
        }

        protected override void OnCleanUp()
        {
            if (selectable != null && handle != Guid.Empty) selectable.RemoveStatusItem(handle);
            if (selectable != null && powerHandle != Guid.Empty) selectable.RemoveStatusItem(powerHandle);
            base.OnCleanUp();
        }
    }
}
