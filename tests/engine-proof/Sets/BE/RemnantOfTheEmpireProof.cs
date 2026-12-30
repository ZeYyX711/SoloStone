using System.Linq;
using SabberStoneCore.Model;
using static Core2026Proof;

internal static class RemnantOfTheEmpireProof
{
    internal static void Run() => StandardSetsProof.Case("BE_EVENT_107", (g, p, id) => {
        p.Hero.Armor = 2;
        Play(g, p, id);
        Check(p.Hero.Armor == 2 && p.Choice == null, "insufficient Armor spends nothing and triggers no ability");

        p.Hero.Armor = 5;
        Play(g, p, id);
        Check(p.Hero.Armor == 2 && p.Choice != null, "spends 3 Armor and opens C'Thun ability choice");
        CthunRulesProof.Pick(g, "BE_013t4");
        Check(p.BoardZone.Count(m => m.Card.Id == "BE_013t5" && m.AttackDamage == 2 && m.Health == 2 && m.HasTaunt) == 2,
            "Remnant triggers 37.0.2 2/2 Fanatics");
    });
}
