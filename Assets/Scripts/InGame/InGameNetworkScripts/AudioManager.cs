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

    //only one audio clip but could be scaled but i ahd more importatnt things than mutliple audio clips so just one for now
     
    public void PlayLocalAudio(SoundType type)
    {
        audioSource.PlayOneShot(audioClips[(int)type]);
    }


}
