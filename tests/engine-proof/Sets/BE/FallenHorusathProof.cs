using System.Linq;
using SabberStoneCore.Model;
using static Core2026Proof;

internal static class FallenHorusathProof
{
    internal static void Run() => StandardSetsProof.Case("BE_EVENT_105", (g, p, id) => {
        Play(g, p, id);
        Check(g.IdEntityDic.Values.All(e => !e.Card.Id.StartsWith("DMF_004t")), "no Old God played means no wheel spin");

        var g2 = CthunRulesProof.Fixture();
        var p2 = g2.Player1;
        Play(g2, p2, "BE_013");
        Play(g2, p2, id);
        Check(g2.IdEntityDic.Values.Any(e => e.Card.Id.StartsWith("DMF_004t")), "playing an Old God triggers Wheel of Yogg-Saron");
    });
}
