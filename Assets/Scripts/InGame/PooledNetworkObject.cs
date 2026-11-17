using System.Collections;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.AI;

public class PooledNetworkObject : NetworkBehaviour
{
    protected NetworkVariable<bool> IsPooled = new NetworkVariable<bool>();

    public override void OnNetworkSpawn()
    {
        IsPooled.OnValueChanged += OnIsPooledValueChange;

        UpdateVisuals(false);

        if (!IsServer)
            return;

        IsPooled.Value = false;
    }

    public override void OnNetworkDespawn()
    {
        IsPooled.OnValueChanged -= OnIsPooledValueChange;
    }


    protected virtual void OnIsPooledValueChange(bool prevVal, bool newVal)
    {
        UpdateVisuals(newVal);
    }



    protected virtual void UpdateVisuals(bool ispooled)
    {
        SpriteRenderer[] spriteRenderers = GetComponentsInChildren<SpriteRenderer>();

        for(int i = 0; i < spriteRenderers.Length; i++)
        {
            //if pooled we want to hide so invert it
            spriteRenderers[i].enabled = !ispooled;
        }

        Canvas[] canvases = GetComponentsInChildren<Canvas>();

        for (int i = 0; i < canvases.Length; i++)
        {
            //if pooled we want to hide so invert it
            canvases[i].enabled = !ispooled;
        }

        Collider2D[] col2d = GetComponentsInChildren<Collider2D>();

        for (int i = 0; i < col2d.Length; i++)
        {
            //if pooled we want to hide so invert it
            canvases[i].enabled = !ispooled;
        }


        Rigidbody2D[] rb2d = GetComponentsInChildren<Rigidbody2D>();

        for (int i = 0; i < rb2d.Length; i++)
        {
            //if pooled we want to hide so invert it
            rb2d[i].simulated = !ispooled;
        }

        //we dont want to reenable the navmesh on the clients
        if (!IsServer)
            return;

        NavMeshAgent[] navMeshAgents = GetComponentsInChildren<NavMeshAgent>();

        for (int i = 0; i < navMeshAgents.Length; i++)
        {
            //if pooled we want to hide so invert it
            navMeshAgents[i].enabled = !ispooled;
        }

    }


    public void SetIsPooledState(bool ispooled)
    {
        if (!IsServer)
            return;

        IsPooled.Value = ispooled;
    }


}
