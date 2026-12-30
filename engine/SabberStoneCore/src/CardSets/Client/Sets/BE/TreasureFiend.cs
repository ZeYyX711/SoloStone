using SabberStoneCore.Actions;
using SabberStoneCore.EffectSystem;
using SabberStoneCore.Enchants;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.SimpleTasks;
using SabberStoneCore.Triggers;

namespace SabberStoneCore.CardSets.Client.Sets
{
    internal static class TreasureFiend
    {
        internal const int DbfId = 129818;

        [StandardCard("BE_EVENT_103", DbfId)]
        internal static void Configure(Card card)
        {
            card.Implemented = true;
            card.ExcludeFromLegacyRandomPools = true;
            card.Power = new Power { PowerTask = new CustomTask((g, c, s, t, stack) => {
                var ctx = new EffectContext(g, c.Id, s.Id, stack: stack);
                var first = ctx.DrawEntity();
                var second = ctx.DrawEntity();
                if (first == null || second == null) return;
                Generic.AddEnchantmentBlock(g, Cards.FromId("BE_EVENT_103e"), (IPlayable)s, c, first.Id, second.Id);
            }) };
        }

        [StandardCard("BE_EVENT_103e", 130664)]
        internal static void ConfigureLink(Card card)
        {
            card.Implemented = true;
            card.ExcludeFromLegacyRandomPools = true;
            card.Power = new Power { Trigger = new Trigger(TriggerType.AFTER_PLAY_CARD) {
                TriggerSource = TriggerSource.FRIENDLY,
                SingleTask = new CustomTask((g, c, s, t, stack) => {
                    if (!(s is Enchantment link) || link.Target != c) return;
                    int playedId = t?.Id ?? g.CurrentEventData?.EventSource?.Id ?? 0;
                    int firstId = link[GameTag.TAG_SCRIPT_DATA_NUM_1];
                    int secondId = link[GameTag.TAG_SCRIPT_DATA_NUM_2];
                    int otherId = playedId == firstId ? secondId : playedId == secondId ? firstId : 0;
                    if (otherId == 0) return;
                    link.Remove();
                    if (g.IdEntityDic.TryGetValue(otherId, out var other) && other.Zone == c.HandZone)
                        Generic.DiscardBlock(c, other);
                })
            } };
        }
    }
}
