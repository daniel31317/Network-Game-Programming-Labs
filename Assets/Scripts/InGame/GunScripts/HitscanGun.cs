using UnityEngine;
using Unity.Netcode;
using System;
using static Definitions;

public class HitscanGun : NetworkBehaviour
{
    private ulong shooterClientId;
    private NetworkPlayerCharacter shooter;
    private NetworkObject shooterObj;
    private float damage;
    private Type debuffType = null;

    public Transform Shoot(Vector2 position, Vector2 direction, float bulletDamage, NetworkPlayerCharacter shooter, ulong shooterClientId, LayerMask layersToHit, Type debuff = null)
    {
        if (!IsServer)
            return null;

        this.shooterClientId = shooterClientId;
        this.shooter = shooter;
        damage = bulletDamage;
        debuffType = debuff;

        //https://www.youtube.com/watch?v=cI3E7_f74MA based on this but for 2d
        RaycastHit2D hit = Physics2D.Raycast(position, direction, float.MaxValue, layersToHit);
        if (hit.collider != null)
        {
            ApplyDamageFromPlayerToGameObject(hit.transform.gameObject);
        }

        return hit.transform;
    }


    public void NPCShoot(Vector2 position, Vector2 direction, float bulletDamage, NetworkObject shooter, LayerMask layersToHit)
    {
        if (!IsServer)
            return;

        this.shooterObj = shooter;
        damage = bulletDamage;

        RaycastHit2D hit = Physics2D.Raycast(position, direction, float.MaxValue, layersToHit);
        if (hit.collider != null)
        {
            ApplyDamageFromMinionToGameObject(hit.transform.gameObject);
        }
    }


    private void ApplyDamageFromPlayerToGameObject(GameObject hitObject)
    {
        if (!IsServer)
            return;


        //players
        NetworkPlayerCharacter target = hitObject.GetComponent<NetworkPlayerCharacter>();

        if (target != null)
        {
            if (target.GetServerOwnerClientId() != shooterClientId)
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


    private void ApplyDamageFromMinionToGameObject(GameObject hitObject)
    {
        if (!IsServer)
            return;




        Team npcTeam = Team.SPECTATOR; 
        
        if(shooterObj.TryGetComponent(out NetworkMinion nm))
        {
            npcTeam = nm.GetTeam();
        }
        


        //players
        NetworkPlayerCharacter target = hitObject.GetComponent<NetworkPlayerCharacter>();

        if (target != null)
        {
            if (target.GetPlayerTeam() != npcTeam)
            {
                //target is killed
                if (target.TakeDamage(damage, shooterObj))
                {

                    if (shooterObj != null)
                    {
                        //shooter.AddScore(1);
                    }
                }

                return;
            }
            
        }


        NetworkMinion minion = hitObject.GetComponent<NetworkMinion>();

        if (minion != null)
        {
            if (minion.GetTeam() != npcTeam)
            {
                //tower is killed
                if (minion.TakeDamage(damage, shooterObj))
                {

                    if (shooterObj != null)
                    {
                        //shooter.AddScore(1);
                    }
                }

                return;
            }

        }



        NetworkTower tower = hitObject.GetComponent<NetworkTower>();

        if (tower != null)
        {
            if (tower.GetTeam() != npcTeam)
            {
                //tower is killed
                if (tower.TakeDamage(damage, shooterObj))
                {
                    if (shooterObj != null)
                    {
                        //shooter.AddScore(1);
                    }
                }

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
