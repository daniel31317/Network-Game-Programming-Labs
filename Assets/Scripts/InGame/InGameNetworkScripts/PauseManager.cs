using UnityEngine;
using Unity.Netcode;
using System;

public class PauseManager : NetworkBehaviour
{
    public static PauseManager instance;

    private void Awake()
    {
        if(instance == null)
        {
            instance = this;
        }
    }


    private NetworkVariable<bool> IsPaused = new NetworkVariable<bool>(false);

    [SerializeField] private GameObject PauseUI;

    public override void OnNetworkSpawn()
    {
        IsPaused.OnValueChanged += OnPausedValueChanged;
        PauseUI.SetActive(IsPaused.Value);


        if (!IsServer)
            return;

        IsPaused.Value = false;
    }

    public override void OnNetworkDespawn()
    {
        IsPaused.OnValueChanged -= OnPausedValueChanged;
    }

    private void OnPausedValueChanged(bool oldVal, bool newVal)
    {
        PauseUI.SetActive(newVal);
    }



    [Rpc(SendTo.Server)]
    public void RequestPauseToggleServerRpc()
    {
        IsPaused.Value = !IsPaused.Value;
        ToggleNavMeshes();
    }

    //stop navmesh agents form moving 
    private void ToggleNavMeshes()
    {
        if (!IsServer)
            return;

        NetworkPlayerCharacter[] players = FindObjectsByType<NetworkPlayerCharacter>(FindObjectsSortMode.None);

        for(int i = 0; i < players.Length; i++)
        {
            players[i].ToggleNavMeshOnPause(IsPaused.Value);
        }


        NetworkMinion[] minions = FindObjectsByType<NetworkMinion>(FindObjectsSortMode.None);

        for (int i = 0; i < minions.Length; i++)
        {
            minions[i].ToggleNavMeshOnPause(IsPaused.Value);
        }
    }



    public bool GetPausedStatus()
    {
        return IsPaused.Value;
    }

}
