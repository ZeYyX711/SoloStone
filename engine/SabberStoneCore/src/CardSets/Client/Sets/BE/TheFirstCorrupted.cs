using System.Linq;
using SabberStoneCore.Actions;
using SabberStoneCore.EffectSystem;
using SabberStoneCore.Enchants;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks;
using SabberStoneCore.Tasks.SimpleTasks;

namespace SabberStoneCore.CardSets.Client.Sets
{
    internal static class TheFirstCorrupted
    {
        internal const int DbfId = 132666;
        // All implemented Corrupted (tag 1551) cards from the past (excluding Story solo stubs and Transfer Student token).
        // Fixed token family (same pattern as Larvae and GodfatherKazakus); tokens are not collectible pool members.
        internal static readonly string[] CorruptedCatalog = {
            "DMF_054t", "DMF_061t", "DMF_064t", "DMF_073t", "DMF_078t", "DMF_080t", "DMF_082t", "DMF_083t",
            "DMF_090t", "DMF_101t", "DMF_105t", "DMF_117t", "DMF_117t2", "DMF_118t", "DMF_124t", "DMF_163t",
            "DMF_174t", "DMF_184t", "DMF_186a", "DMF_244t", "DMF_247t", "DMF_248t", "DMF_517a", "DMF_526a",
            "DMF_701t", "DMF_703t", "DMF_730t", "WON_064ts", "YOP_003t", "YOP_011t", "YOP_015t", "YOP_025t"
        };

        private static bool Ready(IPlayable source)
        {
            var history = source.Game.HistoryFacts.Query;
            int cost = source.Zone == source.Controller.HandZone ? source.Cost : source[GameTag.TAG_LAST_KNOWN_COST_IN_HAND];
            return history.Plays(history.Residence(source.Id, Zone.HAND))
                .Any(f => f.ControllerId == source.Controller.Id && f.EntityId != source.Id && f.PaidCost > cost);
        }

        [StandardCard("BE_EVENT_104", DbfId)]
        internal static void Configure(Card card)
        {
            card.Implemented = true;
            card.ExcludeFromLegacyRandomPools = true;
            card.ConsumesHistory = true;
            card.PoweredUpWhen(Ready);
            card.Power = new Power { PowerTask = new DecisionBattlecryTask("client/BE_EVENT_104/v1",
                new CustomTask((g, c, s, t, stack) => {
                    if (!Ready((IPlayable)s)) return;
                    var ctx = new EffectContext(g, c.Id, s.Id, stack: stack);
                    var offers = ctx.SampleDistinct(CorruptedCatalog.Select(Cards.FromId).ToArray(), 3);
                    ctx.Discover(offers);
                })) };
        }
    }
}
