using System.Linq;
using SabberStoneCore.Actions;
using SabberStoneCore.CardSets.Client.Sets.Wild;
using SabberStoneCore.Enchants;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.SimpleTasks;

namespace SabberStoneCore.CardSets.Client.Sets
{
    internal static class FallenHorusath
    {
        internal const int DbfId = 132665;

        private static bool Ready(IPlayable source) =>
            source.Game.HistoryFacts.Query.Plays().Any(f =>
                f.ControllerId == source.Controller.Id && f.DefinitionKnown && f.Definition.ReadDefinition()[OldGodRules.OldGodTag] > 0);

        [StandardCard("BE_EVENT_105", DbfId)]
        internal static void Configure(Card card)
        {
            card.Implemented = true;
            card.ExcludeFromLegacyRandomPools = true;
            card.ConsumesHistory = true;
            card.PoweredUpWhen(Ready);
            card.Power = new Power { PowerTask = new CustomTask((g, c, s, t, stack) => {
                if (Ready((IPlayable)s)) DarkmoonFaireCards.SpinWheelNow(g, c, s);
            }) };
        }
    }
}
