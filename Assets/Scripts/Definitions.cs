using System;

public static class Definitions
{
    [Serializable]
    public enum Team
    {
        BLUE,
        RED, 
        SPECTATOR
    }



    [Serializable]
    public enum Character
    {
        MINA,
        ABRAHAMS,
        HAZE,
        SEVEN,
        RANDOM

    }

    [Serializable]
    public enum WeaponType
    {
        PISTOL,
        SHOTGUN,
        SMG,
        RIFLE,
    }
}