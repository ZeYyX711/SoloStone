using SabberStoneCore.Actions;
using SabberStoneCore.Auras;
using SabberStoneCore.Conditions;
using SabberStoneCore.Enchants;
using SabberStoneCore.Model;
using SabberStoneCore.Tasks;
using SabberStoneCore.Tasks.SimpleTasks;

namespace SabberStoneCore.CardSets.Client.Sets
{
    internal static class WhispersOfTheOldGods
    {
        internal const int DbfId = 132536;

        [StandardCard("BE_EVENT_108", DbfId)]
        internal static void Configure(Card card)
        {
            card.Implemented = true;
            card.ExcludeFromLegacyRandomPools = true;
            card.Power = new Power { PowerTask = ComplexTask.Create(
                new AddEnchantmentTask("BE_EVENT_108e", EntityType.CONTROLLER),
                new DrawTask(2)) };
        }

        [StandardCard("BE_EVENT_108e", 134972)]
        internal static void ConfigureDiscount(Card card)
        {
            card.Implemented = true;
            card.ExcludeFromLegacyRandomPools = true;
            card.Power = new Power { Aura = new Aura(AuraType.HAND, Effects.ReduceCost(2)) {
                Condition = new SelfCondition(p => p.Card[OldGodRules.OldGodTag] > 0)
            } };
        }
    }
}
