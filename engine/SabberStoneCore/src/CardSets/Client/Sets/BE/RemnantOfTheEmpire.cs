using SabberStoneCore.Actions;
using SabberStoneCore.Conditions;
using SabberStoneCore.EffectSystem;
using SabberStoneCore.Enchants;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks;
using SabberStoneCore.Tasks.SimpleTasks;

namespace SabberStoneCore.CardSets.Client.Sets
{
    internal static class RemnantOfTheEmpire
    {
        internal const int DbfId = 132533;
        private const int ArmorCost = 3;

        private static bool Ready(IPlayable source) => source.Controller.Hero.Armor >= ArmorCost;

        [StandardCard("BE_EVENT_107", DbfId)]
        internal static void Configure(Card card)
        {
            card.Implemented = true;
            card.ExcludeFromLegacyRandomPools = true;
            card.PoweredUpWhen(Ready);
            card.Power = new Power { PowerTask = new DecisionBattlecryTask("client/BE_EVENT_107/v1",
                new ConditionTask(EntityType.SOURCE, new SelfCondition(Ready)),
                new FlagTask(false, EffectContext.Task(_ => TaskState.STOP)),
                new CustomTask((g, c, s, t, stack) => c.Hero.Armor -= ArmorCost),
                CthunRules.ExternalAbility("client/BE_EVENT_107/ability")) };
        }
    }
}
