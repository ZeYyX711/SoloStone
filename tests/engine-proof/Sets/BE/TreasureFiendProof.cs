using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using static Core2026Proof;

internal static class TreasureFiendProof
{
    internal static void Run() => StandardSetsProof.Case("BE_EVENT_103", (g, p, id) => {
        var first = Entity.FromCard(p, Cards.FromId("GAME_005")); p.DeckZone.Add(first);
        var second = Entity.FromCard(p, Cards.FromId("CS2_182")); p.DeckZone.Add(second);
        Play(g, p, id);
        Check(p.HandZone.Count == 2, "draws two cards");
        var kept = p.HandZone[0];
        var other = p.HandZone[1];
        PlayEntity(g, p, kept);
        Check(other.Zone == p.GraveyardZone && p.HandZone.Count == 0, "playing one discards the other");
        Check(p.AppliedEnchantments.All(e => e.Card.Id != "BE_EVENT_103e"), "link enchantment removed after trigger");
    });
}
