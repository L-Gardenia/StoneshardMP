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
        // A direct o_enemy child has the unit machinery but no mob parameter record. Give it a human NPC's record so it
        // reads as a person with human bodyparts and is swappable - not the training dummy, which is itself un-swappable
        // (Planar Exchange and Wormhole refuse it, "不行").
        Units.SetRecord(self, "Alda");
        // o_enemy supplies the normal unit fields, collision and target shape. Keep this proxy passive - no AI, no
        // saves, no dialogue - and with enough local HP that nothing here can destroy it: its player's own game resolves
        // what's done to them (CombatSync). It must still read as breakable (game's words: scr_can_be_broken) and be a
        // normal enemy on its cell, or an arrow, a thrown item or an area spell skips it before damage is even worked
        // out (scr_tile_get_instance passes Unbreakable enemies by). Auto-targeting is kept off it by TargetingSync, not
        // by an is_player_enemy or NPC flag.
        self["ai_is_on"] = false;
        self["is_neutral"] = true;
        self["is_player_enemy"] = false;
        // Enemies hostile to the player go for it as they would the player: it's in the game's "Player" faction list
        // (the AI table's Player column), out of the record's. An attack on it goes to its player's game.
        Factions.Leave(self);
        self["subfaction_key"] = "Player";
        self["faction_key"] = "Player";
        Factions.Join(self);
        self["is_ignored_by_enemies"] = false;
        self["can_speak"] = false;
        self["roomEntityIsSavable"] = false;
        self["name"] = "Player";
        self["desc"] = "Another player.";
        self["Unbreakable"] = false;
        self["can_broke"] = true;
        // (The game's damage scripts read these instance fields on the target - is_player(last_attacker) in
        // scr_simple_damage, last_skill.object_index in scr_damage_calculation - a stand-in has none set, so they read
        // as undefined and crash. -4 is noone.)
        self["last_skill"] = -4;
        self["last_attacker"] = -4;
        self["owner"] = -4;
        self["reflection_attacker"] = -4;
        self["target"] = -4;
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
