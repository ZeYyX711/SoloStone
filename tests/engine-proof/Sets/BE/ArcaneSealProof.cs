using System.Linq;
using SabberStoneCore.Model;
using static Core2026Proof;

internal static class ArcaneSealProof
{
    internal static void Run() => StandardSetsProof.Case("BE_EVENT_106", (g, p, id) => {
        p.BaseMana = 5; p.UsedMana = 0;
        Check(g.Process(SabberStoneCore.Tasks.PlayerTasks.PlayCardTask.Any(p, Add(p, id))), "Arcane Seal cast accepted");
        Check(p.BaseMana == 6 && p.Choice == null, "gains empty Mana Crystal without C'Thun in deck");

        var g2 = CthunRulesProof.Fixture();
        var p2 = g2.Player1;
        p2.BaseMana = 5; p2.UsedMana = 0;
        p2.DeckCards.Add(Cards.FromId("BE_013"));
        Check(g2.Process(SabberStoneCore.Tasks.PlayerTasks.PlayCardTask.Any(p2, Add(p2, id))), "Arcane Seal cast with C'Thun accepted");
        Check(p2.BaseMana == 6 && p2.Choice != null, "C'Thun started in deck opens ability choice");
        CthunRulesProof.Pick(g2, "BE_013t4");
        Check(p2.BoardZone.Count(m => m.Card.Id == "BE_013t5" && m.AttackDamage == 2 && m.Health == 2 && m.HasTaunt) == 2,
            "Arcane Seal triggers 37.0.2 2/2 Fanatics");
    });
}
