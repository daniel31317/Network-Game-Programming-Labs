using NUnit.Framework;
using System.Collections.Generic;
using UnityEngine;

public class SevenOneAbility : Ability
{
    private float speed = 6f;
    private float normalSpeed = 6f;

    private HashSet<Collider2D> enemiesInAbility = new HashSet<Collider2D>();

    protected override void Update()
    {
        if (PauseManager.instance.GetPausedStatus())
        {
            return;

        }
        base.Update();

        if (!IsServer)
            return;

        //get slower when there are more neemies in it
        if (enemiesInAbility.Count > 0)
        {
            speed = normalSpeed / 4f;
        }
        else
        {
            speed = normalSpeed;
        }

        transform.position += transform.up * speed * Time.deltaTime;
    }


    protected override void OnTriggerEnter2D(Collider2D collision)
    {
        if (!IsServer)
            return;

        if(ApplyDamageToColliderOverTime(collision))
        {
            enemiesInAbility.Add(collision);
        }

        return;
    }

    protected override void OnTriggerExit2D(Collider2D collision)
    {
        if (!IsServer)
            return;

        if (enemiesInAbility.Contains(collision))
        {
            enemiesInAbility.Remove(collision);
        }
    }
}
