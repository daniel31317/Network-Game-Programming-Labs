using Unity.Netcode;
using UnityEngine;
using static Definitions;

public class TowerProjectile : NetworkBehaviour
{
    private Transform pointA;
    private Transform pointB;

    [SerializeField] private float towerDamage = 2f;
    [SerializeField] private Team team;


    private NetworkVariable<bool> shouldFire = new NetworkVariable<bool>(false);
    private SpriteRenderer sr;
    private Collider2D col2d;
    private NetworkObject towerNetObj;

    private void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        col2d = GetComponent<Collider2D>();
    }

 


    void Update()
    {
        if (PauseManager.instance.GetPausedStatus())
        {
            return;
        }

        if (!shouldFire.Value || pointA == null || pointB == null)
        {
            sr.enabled = false;
            col2d.enabled = false;
            return;
        }


        sr.enabled = true;
        col2d.enabled = true;


        //midpoint between positions
        Vector3 midpoint = (pointA.position + pointB.position) / 2f;
        //so it sits on top of the eyes
        midpoint.z = -1;
        transform.position = midpoint;

        //get direction from point b to point a
        Vector3 direction = pointB.position - pointA.position;
        //get distance
        float distance = direction.magnitude;

        //get angle the laser eye projectile should sit at
        //and convert from radian to degree
        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        //rotate
        transform.rotation = Quaternion.Euler(0f, 0f, angle);

        //scale x axis of projectile so it hits the target
        Vector3 currentScale = transform.localScale;
        currentScale.x = distance;
        transform.localScale = currentScale;
    }


    private void OnTriggerStay2D(Collider2D collision)
    {
        if (PauseManager.instance.GetPausedStatus())
        {
            return;
        }

        if (!IsServer)
            return;


        NetworkPlayerCharacter target = collision.GetComponent<NetworkPlayerCharacter>();

        if (target != null)
        {

            if(target.GetPlayerTeam() == team)
                return;
            
            if(target.TakeDamage(towerDamage * Time.deltaTime, towerNetObj))
            {
                shouldFire.Value = false;
            }
        }


        NetworkMinion minion = collision.GetComponent<NetworkMinion>();

        if (minion != null)
        {

            if (minion.GetTeam() == team)
                return;

            if (minion.TakeDamage(towerDamage * Time.deltaTime, towerNetObj))
            {
                shouldFire.Value = false;
            }
        }

    }


    public void SetPointA(Transform t)
    {
        pointA = t;
    }

    public void SetPointB(Transform t)
    {
        pointB = t;
    }


    public void SetDamage(float d)
    {
        towerDamage = d;
    }


    public void SetTeam(Team t)
    {
        team = t;
    }


    public void ShouldFire(bool should)
    {
        if (!IsServer)
            return;

        shouldFire.Value = should;
    }


    public void SetTowerNetworkObject(NetworkObject netObj)
    {
        if (!IsServer)
            return;

        towerNetObj = netObj;
    }

}
