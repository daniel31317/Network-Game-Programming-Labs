using System;

public static class Definitions
{
    public enum VoiceChatChannel
    {
        None,
        Lobby,
        Blue,
        Red
    }

    [Serializable]
    public enum Team
    {
        BLUE,
        RED, 
        SPECTATOR 
    }


    //need to be alphabetically ordered and then correctly set in that order in game manager
    [Serializable]
    public enum Character
    {
        ABRAHAMS,
        HAZE,
        MINA,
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


    [Serializable]
    public enum GameState
    {
        MAINMENU,
        LOBBY,
        INGAME
    }
}