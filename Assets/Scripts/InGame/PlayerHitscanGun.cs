using UnityEngine;
using Unity.Netcode;
using System;

public class PlayerHitscanGun : NetworkBehaviour
{
    private ulong shooterClientId;
    private NetworkPlayerCharacter shooter;
    private float damage;
    private Type debuffType = null;

    public void Shoot(Vector2 position, Vector2 direction, float bulletDamage, NetworkPlayerCharacter shooter, ulong shooterClientId, LayerMask layersToHit, Type debuff = null)
    {
        if (!IsServer)
            return;

        this.shooterClientId = shooterClientId;
        this.shooter = shooter;
        damage = bulletDamage;
        debuffType = debuff;

        //https://www.youtube.com/watch?v=cI3E7_f74MA based on this but for 2d
        RaycastHit2D hit = Physics2D.Raycast(position, direction, float.MaxValue, layersToHit);
        if (hit.collider != null)
        {
            ApplyDamageToGameObject(hit.transform.gameObject);
        }
    }


    private void ApplyDamageToGameObject(GameObject hitObject)
    {
        if (!IsServer)
            return;


        //players
        NetworkPlayerCharacter target = hitObject.GetComponent<NetworkPlayerCharacter>();

        if (target != null)
        {
            if (target.OwnerClientId != shooterClientId)
            {
                if (target.GetPlayerTeam() != shooter.GetPlayerTeam())
                {
                    //target is killed
                    if (target.TakeDamage(damage, shooter))
                    {

                        if (shooter != null)
                        {
                            //shooter.AddScore(1);
                        }
                    }


                    ApplyDebuffOnHit(hitObject);

                    return;
                }
            }
        }


        NetworkMinion minion = hitObject.GetComponent<NetworkMinion>();

        if (minion != null)
        {
            if (minion.GetTeam() != shooter.GetPlayerTeam())
            {
                //tower is killed
                if (minion.TakeDamage(damage, shooter))
                {

                    if (shooter != null)
                    {
                        //shooter.AddScore(1);
                    }
                }


                ApplyDebuffOnHit(hitObject);

                return;
            }

        }



        NetworkTower tower = hitObject.GetComponent<NetworkTower>();

        if (tower != null)
        {

            if (tower.GetTeam() != shooter.GetPlayerTeam())
            {
                //tower is killed
                if (tower.TakeDamage(damage, shooter))
                {

                    if (shooter != null)
                    {
                        //shooter.AddScore(1);
                    }
                }


                ApplyDebuffOnHit(hitObject);

                return;
            }

        }
    }



    private void ApplyDebuffOnHit(GameObject other)
    {
        if (!IsServer)
            return;

        if (debuffType == null)
            return;


        if (other.gameObject.TryGetComponent(debuffType, out Component component))
        {
            Debuff d = component as Debuff;
            if (d != null)
            {
                d.ApplyDebuff(shooterClientId);
            }
        }
        else
        {
            Component appliedDebuff = other.gameObject.AddComponent(debuffType);

            Debuff d = appliedDebuff as Debuff;

            if (d != null)
            {
                d.ApplyDebuff(shooterClientId);
            }
        }


    }
}
