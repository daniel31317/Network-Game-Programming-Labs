using System;
using TMPro;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.UI;
using static Definitions;
using static UnityEngine.LowLevelPhysics2D.PhysicsLayers;

public class NetworkMinion : NetworkBehaviour
{
    [Header("Health")]
    [SerializeField] private NetworkVariable<float> MaxHealth = new NetworkVariable<float>(100.0f);
    [SerializeField] private NetworkVariable<float> CurrentHealth = new NetworkVariable<float>(100.0f);
    [SerializeField] protected GameObject HealthBar;
    [SerializeField] protected Image HealthBarVisual;
    [SerializeField] protected TMP_Text HealthText;
    protected GameObject healthUICanvas;

    [SerializeField] private float damage;
    [SerializeField] private NetworkVariable<Team> MinionTeam = new NetworkVariable<Team>();



    private NavMeshAgent navMeshAgent;


    private void Awake()
    {
        navMeshAgent = GetComponent<NavMeshAgent>();
    }


    public override void OnNetworkSpawn()
    {
        CurrentHealth.OnValueChanged += OnHealthValueChanged;

        if (!IsServer)
            return;

        CurrentHealth.Value = MaxHealth.Value;
    }


    public override void OnNetworkDespawn()
    {
        CurrentHealth.OnValueChanged -= OnHealthValueChanged;
    }



    private void Update()
    {
        if (!IsServer)
            return;

        navMeshAgent.destination = Vector3.zero;
        transform.rotation = Quaternion.Euler(Vector3.zero);

    }

    private void OnHealthValueChanged(float previousValue, float newValue)
    {
        UpdateHealthBarDisplay();
    }

    private void UpdateHealthBarDisplay()
    {
        int health = Mathf.CeilToInt(CurrentHealth.Value);

        HealthText.text = health.ToString();

        Vector3 newHealthBarScale = new Vector3(CurrentHealth.Value / MaxHealth.Value, 1f, 1f);

        HealthBar.transform.localScale = newHealthBarScale;
    }


    public bool TakeDamage(float damage, NetworkPlayerCharacter shooter)
    {
        if (!IsServer)
            return false;

        CurrentHealth.Value = Mathf.Max(CurrentHealth.Value - damage, 0);

        if (CurrentHealth.Value == 0)
        {
            NetworkObject.Despawn();
            return true;
        }
        return false;
    }


    public void SetMinionTeam(Team t)
    {
        if (!IsServer)
            return;

        MinionTeam.Value = t;
    }



    public Team GetTeam()
    {
        return MinionTeam.Value;
    }


    public float GetMissinghealth()
    {
        return MaxHealth.Value - CurrentHealth.Value;
    }


    /*
    public NetworkVariable<int> Health =
new NetworkVariable<int>(30);

    [SerializeField] private float moveSpeed = 2f;
    private Rigidbody2D rb;
    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
    }
    private void FixedUpdate()
    {
        if (!IsServer) return;
        //PlayerNetworkData target = FindNearestPlayer();
        if (target == null) return;
        Vector2 direction =
        ((Vector2)target.transform.position - rb.position).normalized;
        rb.MovePosition(rb.position +
        direction * moveSpeed * Time.fixedDeltaTime);
    }


    private PlayerNetworkData FindNearestPlayer()
    {
        PlayerNetworkData nearest = null;
        float nearestDistance = float.MaxValue;
        foreach (var client in NetworkManager.Singleton.ConnectedClientsList)
        {
            if (client.PlayerObject == null) continue;
            PlayerNetworkData player =
            client.PlayerObject.GetComponent<PlayerNetworkData>();
            if (player == null || !player.IsAlive.Value) continue;
        float distance = Vector2.Distance(
        transform.position, player.transform.position);
            if (distance < nearestDistance)
            {
                nearestDistance = distance;
                nearest = player;
            }
        }
        return nearest;
    }


    public bool TakeDamage(int damage)
    {
        if (!IsServer || Health.Value <= 0)
            return false;
        Health.Value = Mathf.Max(0, Health.Value - damage);
        if (Health.Value == 0)
        {
            NetworkGameManager gameManager =
            FindFirstObjectByType<NetworkGameManager>();
            if (gameManager != null)
                //gameManager.ScheduleEnemyRespawn();
            NetworkObject.Despawn(true);
            return true;
        }
        return false;
    }
    */

}
