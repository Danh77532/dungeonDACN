using UnityEngine;

// Baked sprites are sub-assets so prefabs preview correctly even outside Play Mode.
[PreferBinarySerialization]
public sealed class CreatureArt : ScriptableObject
{
    public Sprite[] poses;
    public Sprite[] effects;
    public Material ink;
    public Sprite Pose(CreatureKind kind,int frame) => poses[(int)kind*4+frame];
}

public enum CreatureKind { Thornback, TwinReaper, PlagueCap, IronRoller, DuskOwl, Caldera, FurnaceDrake,
    Pike, AshBow, Bell, Grimoire, Duelist, Jailer, Firepot, Mantis, Scarab, Prism,
    BriarKing, MoonMoth, Forge, Clock, Eclipse }
public enum CreatureFx { Dot, Flash, Smoke, Crescent, Ember, Bolt, Feather, Flame, Warning, Plus, Ring, Poison, Shield }
