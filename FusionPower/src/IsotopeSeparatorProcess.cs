using UnityEngine;

namespace Baiye.FusionPower
{
    public sealed class IsotopeSeparatorProcess : FusionProcessBase
    {
        internal static readonly SimHashes[] AcceptedLiquids = { SimHashes.Brine, SimHashes.SaltWater };
        private Storage feed, gas, lithium, water, salt;
        internal string Block { get; private set; }
        internal SimHashes LastFeed { get; private set; }

        protected override void OnSpawn()
        {
            base.OnSpawn();
            // Keep the original component order for serialized inventories.
            var s = GetComponents<Storage>();
            feed=s[0]; gas=s[1]; lithium=s[2]; water=s[3]; salt=s[4];
            PurgeOtherElements(feed, AcceptedLiquids);
            PurgeOtherElements(water, SimHashes.Water);
        }

        private bool Stop(string why) { Block=why; return false; }

        protected override bool CanProcess(float dt)
        {
            // Drain any accepted packet already inside before a mode switch.
            if (feed.GetMassAvailable(SimHashes.Brine) >= dt) LastFeed=SimHashes.Brine;
            else if (feed.GetMassAvailable(SimHashes.SaltWater) >= dt) LastFeed=SimHashes.SaltWater;
            else return Stop("feed");
            float saltMass = dt*(LastFeed==SimHashes.Brine ? .24f : .01f);
            if (water.capacityKg-water.ExactMassStored() < .92f*dt-saltMass) return Stop("water");
            if (gas.capacityKg-gas.ExactMassStored() < .02f*dt) return Stop("gas");
            if (lithium.capacityKg-lithium.ExactMassStored() < .06f*dt) return Stop("lithium");
            if (salt.capacityKg-salt.ExactMassStored() < saltMass) return Stop("salt");
            Block=null;
            return true;
        }

        protected override bool Process(float dt)
        {
            if (!CanProcess(dt)) return false;
            feed.ConsumeAndGetDisease(LastFeed.CreateTag(),dt,out float m,out var germs,out float temp);
            if (m<=0) return false;
            float saltMass=m*(LastFeed==SimHashes.Brine ? .24f : .01f);
            gas.AddGasChunk(FusionIds.HashOf(FusionIds.Deuterium),.02f*m,temp,byte.MaxValue,0,false);
            lithium.AddOre(FusionIds.HashOf(FusionIds.Lithium),.06f*m,temp,byte.MaxValue,0);
            salt.AddOre(SimHashes.Salt,saltMass,temp,byte.MaxValue,0);
            water.AddLiquid(SimHashes.Water,.92f*m-saltMass,temp,germs.idx,germs.count);
            if(lithium.ExactMassStored()>=1f) lithium.DropAll();
            if(salt.ExactMassStored()>=5f) salt.DropAll();
            return true;
        }
    }
}
