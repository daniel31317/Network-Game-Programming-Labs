using UnityEngine;
using Unity.Netcode;
using System;
using static Definitions;

public class HitscanGun : NetworkBehaviour
{
    private ulong shooterClientId;
    private NetworkPlayerCharacter shooter;
    private NetworkObject shooterObj;

    [SerializeField] float bulletDropOffStart = 5.0f;
    [SerializeField] float bulletDropOffEnd = 20.0f;
    [SerializeField] float minDamageMultiplier = 0.1f;

    private float maxDamage;
    private float minDamage;
    private float distanceToHit;
    private Type debuffType = null;

    public Transform Shoot(Vector2 position, Vector2 direction, float bulletDamage, NetworkPlayerCharacter shooter, ulong shooterClientId, LayerMask layersToHit, Type debuff = null)
    {
        if (!IsServer)
            return null;

        this.shooterClientId = shooterClientId;
        this.shooter = shooter;
        maxDamage = bulletDamage;
        minDamage = maxDamage * minDamageMultiplier;
        debuffType = debuff;

        //https://www.youtube.com/watch?v=cI3E7_f74MA based on this but for 2d
        RaycastHit2D hit = Physics2D.Raycast(position, direction, float.MaxValue, layersToHit);
        if (hit.collider != null)
        {
            distanceToHit = Vector2.Distance((Vector2)hit.transform.position, position);
            ApplyDamageFromPlayerToGameObject(hit.transform.gameObject);
        }

        return hit.transform;
    }


    //https://discussions.unity.com/t/damage-drop-off-over-distance-on-a-physical-projectile-181982/181982?googsrc=ai-uk
    private float GetScaledDamage()
    {
        //scale damage so its less the further the target is away
        if (distanceToHit <= bulletDropOffStart)
            return maxDamage;

        if (distanceToHit >= bulletDropOffEnd)
            return minDamage;

        float bulletDropOffRange = bulletDropOffEnd - bulletDropOffStart;

        float bulletDistanceNormalised = (distanceToHit - bulletDropOffStart) / bulletDropOffRange;

        return Mathf.Lerp(maxDamage, minDamage, bulletDistanceNormalised);
    }

    public void NPCShoot(Vector2 position, Vector2 direction, float bulletDamage, NetworkObject shooter, LayerMask layersToHit)
    {
        if (!IsServer)
            return;

        this.shooterObj = shooter;
        maxDamage = bulletDamage;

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

        float scaledDamage = GetScaledDamage(); 

        //players
        NetworkPlayerCharacter target = hitObject.GetComponent<NetworkPlayerCharacter>();

        if (target != null)
        {
            if (target.GetServerOwnerClientId() != shooterClientId)
            {
                if (target.GetPlayerTeam() != shooter.GetPlayerTeam())
                {
                    //target is killed
                    target.TakeDamage(scaledDamage, shooter);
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
                minion.TakeDamage(scaledDamage, shooter);           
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
                tower.TakeDamage(scaledDamage, shooter);
                ApplyDebuffOnHit(hitObject);

                return;
            }

        }
    }




    //since minions have to be close to shoot anyway ignore damage drop off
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
                target.TakeDamage(maxDamage, shooterObj);
                return;
            }
            
        }


        NetworkMinion minion = hitObject.GetComponent<NetworkMinion>();

        if (minion != null)
        {
            if (minion.GetTeam() != npcTeam)
            {
                //tower is killed
                minion.TakeDamage(maxDamage, shooterObj);
                return;
            }

        }



        NetworkTower tower = hitObject.GetComponent<NetworkTower>();

        if (tower != null)
        {
            if (tower.GetTeam() != npcTeam)
            {
                //tower is killed
                tower.TakeDamage(maxDamage, shooterObj);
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
