using System;
using System.Collections.Generic;
using System.Linq;
using StoneForge;
using StoneshardMP.Features.Players;
using StoneshardMP.Net;

namespace StoneshardMP.Features.Combat;

// Friendly fire and teammate targeting (#79): a player can aim at another player's stand-in, and what they do to it -
// a weapon's swing, a shot and its area, a spell, a skill, a summon's hit, a throw - hurts that player. The stand-in
// carries the player's real defensive stats (their profile: resistances, dodge, protection, block - PlayerManager), so an
// attack on it resolves in our game as the game resolves any attack, with their real armour, dodge and block counted; the
// damage it did - already after all of that - goes to their game (PlayerHitPacket), which takes it off their real
// character (Combat.Hit, the game's plain damage: the attack's damage is already after armour and resistances). Left with
// none, the game's death runs for them as any death does (DeathSync).
//
// - Weapon attacks (a melee blow, a shot, an area blow): Combat.OnAttack, which runs once an attack has resolved - its
//   damage already dealt to the stand-in - and says who attacked whom and how much it did. Ours on another player's
//   stand-in is sent to that player.
// - Spells, skills, summons and throws (scr_simple_damage, where every such hit ends): our own doing on another player's
//   stand-in is sent the same way, as CombatSync sends such damage to the owner's units. Only ours: a bleed or poison
//   ticking, fire underfoot - not our doing - is the player's own game's concern, not sent.
// - Targeting: the stand-in's is_player_enemy is set (Player.cs, PlayerManager.Step), so the game's click-to-attack
//   picks it as a target rather than ignoring it.
public sealed class FriendlyFire
{
    private readonly ModContext _context;
    private readonly Session _session;
    private readonly PlayerManager _players;
    private readonly Func<bool> _inSharedWorld;
    // (A spell's, skill's, summon's or throw's damage being dealt to a stand-in: its health before, so the damage is the
    // difference after.)
    private readonly Stack<(Instance Target, int Slot, double Health)?> _damages = new();

    public FriendlyFire(ModContext context, Session session, PlayerManager players, Func<bool> inSharedWorld)
    {
        _context = context;
        _session = session;
        _players = players;
        _inSharedWorld = inSharedWorld;
        StoneForge.Combat.OnAttack(context, ForwardAttack);
        Scripts.scr_simple_damage.Before(context, call =>
        {
            _damages.Push(DamageStarted(call));
            return false;
        });
        Scripts.scr_simple_damage.After(context, call =>
        {
            if (_damages.Count == 0 || _damages.Pop() is not { } damage)
                return;
            if (damage.Target.Exists)
            {
                double dealt = damage.Health - damage.Target.Get("HP").AsReal;
                if (dealt > 0)
                    Send(damage.Slot, dealt, "a spell");
            }
        });
        session.On<PlayerHitPacket>(ReceiveHit);
    }

    // A weapon attack resolved (Combat.OnAttack): ours on another player's stand-in - sent to them. (Logged even when it
    // did none, to see an attack reaching the outcome against a stand-in.)
    private void ForwardAttack(Attack attack)
    {
        if (!_inSharedWorld() || !Gm.InGame)
            return;
        Instance attacker = attack.Attacker.Instance;
        if (!CombatSync.IsOursDeep(attacker))
            return;
        int? slot = StandInSlot(attack.Target.Instance);
        if (slot is { } s)
            _context.Log($"Friendly fire: our attack on {NameOf(s)} did {attack.Damage} (hit {attack.IsHit})");
        if (slot is not { } hit || attack.Damage <= 0)
            return;
        Send(hit, attack.Damage, "a hit");
    }

    // A spell's, skill's, summon's or throw's damage starting (scr_simple_damage(target, amount)) to another player's
    // stand-in: its health before, so what it took is the difference once it's done. Ours only (its source our player,
    // our summon, or anything of theirs). (Logged when ours on a stand-in, to see the amount and health.)
    private (Instance Target, int Slot, double Health)? DamageStarted(ScriptCall call)
    {
        if (!_inSharedWorld() || !Gm.InGame || call.Args.Length < 2)
            return null;
        bool ours = CombatSync.IsOursDeep(call.Self);
        int? slot = StandInSlot(Instance.Of(call.Args[0]));
        if (ours && slot is { } s)
            _context.Log($"Friendly fire: our spell on {NameOf(s)} for {call.Args[1]} (HP {Instance.Of(call.Args[0]).Get("HP").AsReal})");
        if (!ours || slot is not { } hit)
            return null;
        Instance target = Handles.Kept(Instance.Of(call.Args[0]));
        return (target, hit, target.Get("HP").AsReal);
    }

    // A player's stand-in (not a summon's): the player object, marked mp_slot and not mp_summon. None otherwise.
    private int? StandInSlot(Instance unit)
    {
        if (unit.IsNone || !unit.Exists || unit.Get("object_index").AsInt != _players.ObjectIndex)
            return null;
        GmValue slot = unit.Get("mp_slot");
        if (slot.IsUndefined || !unit.Get("mp_summon").IsUndefined)
            return null;
        return slot.AsInt;
    }

    private void Send(int slot, double damage, string what)
    {
        _session.Send(new PlayerHitPacket((float)damage), slot);
        string name = NameOf(slot);
        _context.Log($"Friendly fire: {what} dealt {damage} to {name}");
    }

    // Another player's hit, dealt to our real character as the game deals plain damage (scr_simple_damage). Left with
    // none, the game's death runs for us as any death does.
    private void ReceiveHit(RemotePlayer from, PlayerHitPacket hit)
    {
        if (!_inSharedWorld() || !Gm.InGame)
            return;
        Instance player = OurPlayer.Instance;
        if (player.IsNone || hit.Damage <= 0)
            return;
        Instance attacker = _players.UnitOf(from.Slot);
        StoneForge.Combat.Hit(player, hit.Damage, attacker.IsNone ? null : attacker);
        _context.Log($"{from.Name} hit us for {hit.Damage} (friendly fire)");
    }

    private string NameOf(int slot) => _session.Players.FirstOrDefault(p => p.Slot == slot)?.Name ?? $"player {slot}";
}
