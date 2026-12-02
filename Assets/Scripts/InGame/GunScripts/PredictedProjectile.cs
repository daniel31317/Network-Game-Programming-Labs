using System;
using Unity.Netcode;
using UnityEngine;
using static UnityEditor.Experimental.GraphView.GraphView;

public class PredictedProjectile : MonoBehaviour
{
    [SerializeField] private float speed = 10f;
    [SerializeField] private float lifetime = 2f;
    private float despawnTime;
    private float homingRotationSpeed;
    private float homingDistance;
    private bool isHoming;
    private Rigidbody2D rb;
    private NetworkPlayerCharacter shooter;


    private void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        despawnTime = Time.time + lifetime;

        shooter = null;

        NetworkPlayerCharacter[] players = FindObjectsByType<NetworkPlayerCharacter>(FindObjectsSortMode.None);

        foreach (NetworkPlayerCharacter p in players)
        {
            if (p.OwnerClientId == NetworkManager.Singleton.LocalClientId)
            {
                shooter = p;
            }

        }
    }

    private void OnEnable()
    {
        despawnTime = Time.time + lifetime;

        shooter = null;

        NetworkPlayerCharacter[] players = FindObjectsByType<NetworkPlayerCharacter>(FindObjectsSortMode.None);

        foreach (NetworkPlayerCharacter p in players)
        {
            if (p.OwnerClientId == NetworkManager.Singleton.LocalClientId)
            {
                shooter = p;
            }

        }
    }

    private void Update()
    {
        if (PauseManager.instance.GetPausedStatus())
        {
            despawnTime += Time.time;
            return;
        }

        if (Time.time >= despawnTime)
            ObjectPoolingManager.ReturnObjectToPool(gameObject);
    }


    private void FixedUpdate()
    {
        if (PauseManager.instance.GetPausedStatus())
        {
            return;
        }


        if (isHoming)
        {
            Transform homingTarget = GetClosestEnemyPlayerTransform();

            if (homingTarget != null)
            {
                Vector2 direction = (Vector2)(homingTarget.position - transform.position);
                direction.Normalize();
                float rotateAmount = Vector3.Cross(direction, transform.up).z;
                rb.angularVelocity = -rotateAmount * homingRotationSpeed;
            }
            else
            {
                rb.angularVelocity = 0f;
            }
        }

        rb.MovePosition(rb.position + (Vector2)transform.up * speed * Time.fixedDeltaTime);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {

        //players
        NetworkPlayerCharacter target = other.GetComponent<NetworkPlayerCharacter>();

        if (target != null)
        {
            if (target.GetServerOwnerClientId() != shooter.OwnerClientId)
            {

                if (target.GetPlayerTeam() != shooter.GetPlayerTeam())
                {

                    ObjectPoolingManager.ReturnObjectToPool(gameObject);
                }
            }
        }


        NetworkMinion minion = other.GetComponent<NetworkMinion>();

        if (minion != null)
        {
            if (minion.GetTeam() != shooter.GetPlayerTeam())
            {

                ObjectPoolingManager.ReturnObjectToPool(gameObject);
            }

        }



        NetworkTower tower = other.GetComponent<NetworkTower>();

        if (tower != null)
        {
            if (tower.GetTeam() != shooter.GetPlayerTeam())
            {

                ObjectPoolingManager.ReturnObjectToPool(gameObject);
            }

        }
    }


    private Transform GetClosestEnemyPlayerTransform()
    {
        float closestDistance = homingDistance;
        Transform closestPlayer = null;

        NetworkPlayerCharacter[] players = FindObjectsByType<NetworkPlayerCharacter>(FindObjectsSortMode.None);

        if (shooter == null)
            return null;

        foreach (NetworkPlayerCharacter p in players)
        {
            if (p.OwnerClientId == NetworkManager.Singleton.LocalClientId)
                continue;


            if (shooter.GetPlayerTeam() == p.GetPlayerTeam())
                continue;

            Transform playerTransform = p.transform;
            float distanceToThisTarget = (transform.position - playerTransform.position).sqrMagnitude;

            if (distanceToThisTarget < closestDistance)
            {
                closestPlayer = playerTransform;
                closestDistance = distanceToThisTarget;
            }
        }


        return closestPlayer;
    }


    public void SetHoming(float homingDistance, float homingRotationSpeed)
    {
        isHoming = true;
        this.homingDistance = homingDistance;
        this.homingRotationSpeed = homingRotationSpeed;
    }




}
