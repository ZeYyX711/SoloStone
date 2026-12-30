using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using static Core2026Proof;

internal static class TheFirstCorruptedProof
{
    internal static void Run() => StandardSetsProof.Case("BE_EVENT_104", (g, p, id) => {
        var unready = Add(p, id);
        Play(g, p, "GAME_005");
        PlayEntity(g, p, unready);
        Check(p.Choice == null, "lower-cost play while holding does not trigger Discover");

        var g2 = g.CloneExact(history: true);
        var p2 = g2.Player1;
        var ready = Add(p2, id);
        Play(g2, p2, "CS2_182");
        Check(ready.Cost == 3, "still held");
        var g3 = CthunRulesProof.Fixture();
        var p3 = g3.Player1;
        var held = Add(p3, id);
        Play(g3, p3, "CS2_186");
        PlayEntity(g3, p3, held);
        Check(p3.Choice != null, "higher-cost play while holding triggers Corrupted Discover");
        Check(p3.Choice.Choices.All(cid => g3.IdEntityDic[cid].Card[(GameTag)1551] == 1),
            "all offers carry the Corrupted tag 1551");
        CoreCostProof.Answer(g3, p3.Choice.Choices[0]);
        Check(p3.HandZone.Count == 1, "chosen Corrupted card added to hand");
    });
}
