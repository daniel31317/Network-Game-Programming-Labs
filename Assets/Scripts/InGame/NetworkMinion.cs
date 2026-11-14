using System;
using System.Collections;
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

    [Header("Stats")]
    [SerializeField] private float damage;
    [SerializeField] private NetworkVariable<Team> MinionTeam = new NetworkVariable<Team>();
    [SerializeField] private float attackRange = 3.0f;
    [SerializeField] private float timeBetweenClosestEnemyChecks = 0.1f;

    private bool isAlive = true;


    private NavMeshAgent navMeshAgent;


    private void Awake()
    {
        navMeshAgent = GetComponent<NavMeshAgent>();
        navMeshAgent.updateRotation = false;
    }


    public override void OnNetworkSpawn()
    {
        CurrentHealth.OnValueChanged += OnHealthValueChanged;
        MinionTeam.OnValueChanged += SetHealthBarAndPlayerNameColour;

        if (!IsServer)
            return;

        //set them to spectator by default so that the team OnValueChanged is hit and actually updates ui
        SetMinionTeam(Team.SPECTATOR);

        StartCoroutine(CheckClosestTarget());

        CurrentHealth.Value = MaxHealth.Value;
    }



    public override void OnNetworkDespawn()
    {
        CurrentHealth.OnValueChanged -= OnHealthValueChanged;
        MinionTeam.OnValueChanged -= SetHealthBarAndPlayerNameColour;
    }

    private void Update()
    {
        transform.rotation = Quaternion.Euler(Vector3.zero);
    }

    private IEnumerator CheckClosestTarget()
    {  
        while (IsSpawned && IsServer)
        {
            navMeshAgent.destination = UpdateCurrentTargetPos();

            yield return new WaitForSeconds(timeBetweenClosestEnemyChecks);
        }
    }

    private Vector3 UpdateCurrentTargetPos()
    {
        Vector2 currentTargetPos = MinionWaveManager.instance.GetClosestObjectToMinion(MinionTeam.Value, transform);

        return GetClosestPointOnCircleAroundPosition(currentTargetPos);
    }


    //https://stackoverflow.com/questions/300871/best-way-to-find-a-point-on-a-circle-closest-to-a-given-point
    //intersection of line with circle equation
    private Vector3 GetClosestPointOnCircleAroundPosition(Vector2 currentTargetPos)
    {
        Vector2 direction = (Vector2)transform.position - currentTargetPos;

        if(direction.magnitude == 0)
        {
            return new Vector3(currentTargetPos.x, currentTargetPos.y, 1);
        }


        Vector3 result = currentTargetPos + direction / direction.magnitude * attackRange;

        return result;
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
        if (!IsServer || !isAlive || !IsSpawned)
            return false;

        CurrentHealth.Value = Mathf.Max(CurrentHealth.Value - damage, 0);

        if (CurrentHealth.Value == 0)
        {
            isAlive = true;
            MinionWaveManager.instance.RemoveObjectFromTargetList(MinionTeam.Value, gameObject);
            StopAllCoroutines();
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

        //only layers matter on server
        if (t == Team.RED)
        {
            gameObject.layer = LayerMask.NameToLayer("RedTeam");
        }
        else if (t == Team.BLUE)
        {
            gameObject.layer = LayerMask.NameToLayer("BlueTeam");
        }
    }


    public void SetHealthBarAndPlayerNameColour(Team prevTeam, Team newTeam)
    {
        Team team = Team.SPECTATOR;
        if (SpawnerManager.instance != null)
        {
            //get the team of the current player not the owner
            team = SpawnerManager.instance.GetTeam(NetworkManager.Singleton.LocalClientId);
        }

        Color red = new Color32(255, 30, 30, 255);

        if (team == MinionTeam.Value)
        {
            HealthBarVisual.color = Color.white;
            HealthText.color = red;
        }
        else
        {
            HealthBarVisual.color = red;
            HealthText.color = Color.white;
        }
    }



    public Team GetTeam()
    {
        return MinionTeam.Value;
    }


    public float GetMissinghealth()
    {
        return MaxHealth.Value - CurrentHealth.Value;
    }

    public void RotateUIForRedTeam()
    {
        healthUICanvas.transform.Rotate(new Vector3(0, 0, 180));
    }
}
