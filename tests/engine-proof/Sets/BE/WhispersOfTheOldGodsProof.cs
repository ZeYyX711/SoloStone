using System.Linq;
using SabberStoneCore.Model;
using static Core2026Proof;

internal static class WhispersOfTheOldGodsProof
{
    internal static void Run() => StandardSetsProof.Case("BE_EVENT_108", (g, p, id) => {
        p.DeckZone.Add(SabberStoneCore.Model.Entities.Entity.FromCard(p, Cards.FromId("CS2_182")));
        p.DeckZone.Add(SabberStoneCore.Model.Entities.Entity.FromCard(p, Cards.FromId("CS2_182")));
        var cthun = Add(p, "BE_013");
        var normal = Add(p, "CS2_182");
        int baseCthunCost = cthun.Cost;
        Play(g, p, id);
        g.AuraUpdate();
        Check(p.HandZone.Count == 4, "draws two cards");
        Check(cthun.Cost == baseCthunCost - 2 && normal.Cost == normal.Card.Cost,
            "Old Gods cost 2 less while non-Old Gods stay unchanged");
        var yshaarj = Add(p, "BE_784");
        g.AuraUpdate();
        Check(yshaarj.Cost == yshaarj.Card.Cost - 2, "later-added Old Gods also cost 2 less this game");
    });
}
