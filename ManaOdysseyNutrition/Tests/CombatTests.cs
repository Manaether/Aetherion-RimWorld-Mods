using Aetherion.ManaOdysseyRebalance.Nutrition;
using System;
using ManaOdyssey;
using Aetherion.ManaOdysseyRebalance.Combat;

public static class CombatTests
{
    static SpellRun Spell(string family, int level, SpellTier tier = SpellTier.Novice) => new() {
        spell = new SpellDef { defName = "MO_Spell_" + family, cast = new SpellCast(), tier = tier, range = 80 },
        level = level, damage = 1f
    };

    static int Launch(SpellRun run, int pierce)
    {
        var shot = new SpellProjectile { run = run, pierce = pierce };
        new MapComponent_ManaCast(null).Launch(shot);
        return shot.pierce;
    }

    public static void Run(Action<bool,string> check)
    {
        var bolt = Spell("Mana_ManaBolt", 1);
        var bomb = Spell("Explosion_ManaBomb", 1, SpellTier.King);
        check(Math.Abs(bolt.Damage(11) - 11) < .001f, "original hit at default values");
        Options.Novice = 75;
        check(Math.Abs(bolt.Damage(12) - 9) < .001f, "Novice damage slider applies exactly once");
        check(Math.Abs(bomb.Damage(150) - 150) < .001f, "King damage isolated");
        check(Math.Abs(bolt.Power(12) - 12) < .001f, "generic power unchanged");
        Options.God = 150;
        check(Math.Abs(Spell("Explosion_Cataclysm", 1, SpellTier.God).Damage(340) - 510) < .001f, "divine tuning independent");
        check(Launch(Spell("Earth_StoneFangs", 1), 8) == 2, "Stone Fangs early pierce");
        check(Launch(Spell("Earth_StoneFangs", 5), 11) == 8, "Stone Fangs including mastery");
        check(Launch(Spell("Fire_CrescentWave", 1), 3) == 1 && Launch(Spell("Fire_CrescentWave", 4), 3) == 2 &&
            Launch(Spell("Fire_CrescentWave", 5), 6) == 3, "Crescent Wave three ranks");
        check(Launch(Spell("Earth_StoneFangs", 1), 1) == 1, "an existing lower cap wins");
        check(Launch(bolt, 3) == 3, "unrelated bolt untouched");
        Options.LimitPierce = false;
        check(Launch(Spell("Earth_StoneFangs", 1), 8) == 8, "pierce off");
        check(bomb.Range == 80, "no default range change");
        Options.LimitBomb = true;
        check(bomb.Range == 58 && bolt.Range == 80, "optional Mana Bomb reach");
        bomb.spell.range = 28;
        check(bomb.Range == 28, "never grant range");
        Options.Enabled = false;
        check(Math.Abs(bolt.Damage(12) - 12) < .001f, "disabled rules");
    }
}
