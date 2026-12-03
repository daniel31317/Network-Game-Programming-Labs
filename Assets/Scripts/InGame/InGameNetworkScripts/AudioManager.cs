using UnityEngine;
using Unity.Netcode;
using NUnit.Framework;
using System.Collections.Generic;

public class AudioManager : NetworkBehaviour
{
    public static AudioManager instance;

    private void Awake()
    {
        if(instance == null)
        {
            instance = this;
        }
    }



    public enum SoundType
    {
        GUNSHOT
    }



    [SerializeField] private AudioSource audioSource;
    [SerializeField] private List<AudioClip> audioClips;



    public void PLayLocalAudio(SoundType type)
    {
        audioSource.PlayOneShot(audioClips[(int)type]);
    }


    [Rpc(SendTo.NotOwner)]
    public void PlaySoundForNotOwnerRpc(SoundType type)
    {
        audioSource.PlayOneShot(audioClips[(int)type]);
    }




}
