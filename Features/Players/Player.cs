using StoneForge;

namespace StoneshardMP.Features.Players;

// Another player's character on our screen (o_stoneshardmp__player): their look, drawn where and as their game draws
// them, with their shadow and a name tag. It is a passive child of o_enemy, so it occupies its actual cell and the
// game recognizes it as a character, without inheriting the training dummy's protection-class interaction.
// Which player's it is: its mp_slot. What it draws comes from PlayerManager's view of them.
public sealed class Player : GameObject
{
    private readonly PlayerManager _manager;

    public Player(PlayerManager manager) : base("player", "o_enemy")
    {
        _manager = manager;
        Sprite = "s_dummy";
    }

    protected override bool ReplacesDraw => true;

    protected override void OnCreate(Instance self)
    {
        // A direct o_enemy child has the unit machinery but no mob parameter record. Give it the game's harmless
        // Caravan Dummy record first: that supplies every field the normal inspection UI expects (type, stats,
        // resistances, icons, mobIndex, etc.) without inheriting the dummy object's context actions.
        Units.SetRecord(self, "Caravan Dummy");
        // o_enemy supplies the normal unit fields, collision and target shape. Keep this proxy passive - no AI, no
        // saves, no dialogue, no turns (taken out of the turn list each step) - and with enough local HP that nothing
        // here can destroy it: its player's own game resolves what's done to them (CombatSync).
        self["ai_is_on"] = false;
        // (Not the dummy's "neutral/unbreakable" flags: those make the game treat it as an obstacle it won't swap or
        // damage (scr_can_be_broken, the barrier filter) - #79 wants teammates swappable and hittable. It stays passive
        // through ai_is_on and being out of the turns, and unkillable through its HP, is_full_destroy and corpse_type.)
        self["is_neutral"] = false;
        // (Targetable by the player - friendly fire (#79): the game goes by is_player_enemy to attack a unit on a click
        // rather than talk to it.)
        self["is_player_enemy"] = true;
        // Enemies hostile to the player go for it as they would the player: it's in the game's "Player" faction list
        // (the AI table's Player column), out of the dummy record's. An attack on it goes to its player's game.
        Factions.Leave(self);
        self["subfaction_key"] = "Player";
        Factions.Join(self);
        self["is_ignored_by_enemies"] = false;
        self["can_speak"] = false;
        self["roomEntityIsSavable"] = false;
        self["name"] = "Player";
        self["desc"] = "Another player.";
        // (Not unbreakable: a swappable, hittable unit, as a player is. Its HP and is_full_destroy keep it from dying.)
        self["Unbreakable"] = false;
        self["can_broke"] = true;
        self["isFakeMob"] = false;
        self["is_dummy_ancestor"] = false;
        self["can_drop_loot"] = false;
        self["is_full_destroy"] = false;
        self["corpse_type"] = -4;
        self["blood_emit"] = false;
        self["blood_ext"] = false;
        self["max_hp"] = 1000000000;
        self["HP"] = 1000000000;
        self["max_mp"] = 1000000000;
        self["MP"] = 1000000000;
        // o_enemy schedules Alarm 2 to derive stats from bSTR/bAGI/etc. A passive visual proxy has none of
        // those base-stat fields, and must never run that calculation.
        self.Alarm[2] = -1;
    }

    // The inherited o_enemy Destroy event has loot and corpse work intended for a real mob. This runs before that
    // event and leaves the proxy with nothing to save, drop, or inspect as a corpse.
    protected override void OnDestroy(Instance self)
    {
        self["is_full_destroy"] = false;
        self["can_drop_loot"] = false;
        self["corpse_type"] = -4;
    }

    protected override void OnStep(Instance self) => _manager.Step(self);

    // (Draw Begin: the game's compositor draws to surfaces, as o_player's own rebuild does here.)
    protected override void OnDrawBegin(Instance self) => _manager.Build(self);

    protected override void OnDraw(Instance self) => _manager.Draw(self);
}
