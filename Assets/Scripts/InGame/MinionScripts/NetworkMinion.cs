using System;
using System.Collections;
using TMPro;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.UI;
using static Definitions;
using static UnityEngine.LowLevelPhysics2D.PhysicsLayers;

public class NetworkMinion : PooledNetworkObject
{
    [Header("Health")]
    [SerializeField] private NetworkVariable<float> MaxHealth = new NetworkVariable<float>(100.0f);
    [SerializeField] private NetworkVariable<float> CurrentHealth = new NetworkVariable<float>(100.0f);
    [SerializeField] private GameObject HealthBar;
    [SerializeField] private Image HealthBarVisual;
    [SerializeField] private TMP_Text HealthText;
    [SerializeField] private GameObject healthUICanvas;

    [Header("Gun")]
    [SerializeField] private float damage;
    [SerializeField] private float attackRange = 3.0f;
    [SerializeField] private float timeBetweenAttacks = 1.5f;
    [SerializeField] private Transform firePoint;
    private float nextAttackTime;

    [Header("Tracking")]
    [SerializeField] private NetworkVariable<Team> MinionTeam = new NetworkVariable<Team>();
    [SerializeField] private Transform minionVisual;
    private Vector2 currentTargetPos;
    private bool isAlive = true;
    private NavMeshAgent navMeshAgent;
    private HitscanGun gun;
    private LayerMask enemyTeamLayer;
    private bool CanShoot = false;
    protected ZoneIndex lastZoneIndex;


    [Header("Bullet Trail")]
    [SerializeField] private GameObject BulletTrailPrefab;
    [SerializeField] private LayerMask BulletTrailLayerMask;


    private void Awake()
    {
        navMeshAgent = GetComponent<NavMeshAgent>();
        navMeshAgent.updateRotation = false;

        gun = GetComponent<HitscanGun>();
    }


    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();
        CurrentHealth.OnValueChanged += OnHealthValueChanged;
        MinionTeam.OnValueChanged += OnMinionTeamValueChanged;
        NetworkObject.CheckObjectVisibility = IsVisbleToClient;


        FindCorrectUIColours();



        if (!IsServer)
        {
            navMeshAgent.enabled = false;
            return;
        }
            

        lastZoneIndex = ZoneIndex.WorldPosToZoneIndex(transform.position);

        InterestManager.instance.SetInitialNetworkObjectZone(NetworkObject, lastZoneIndex);

        nextAttackTime = Time.time + timeBetweenAttacks;

        CurrentHealth.Value = MaxHealth.Value;
    }



    public override void OnNetworkDespawn()
    {
        base.OnNetworkDespawn();
        CurrentHealth.OnValueChanged -= OnHealthValueChanged;
        MinionTeam.OnValueChanged -= OnMinionTeamValueChanged;
        NetworkObject.CheckObjectVisibility = null;
    }

    private bool IsVisbleToClient(ulong clientId)
    {
        return InterestManager.instance.IsObjectVisibleToClient(NetworkObject, clientId);
    }

    protected override void UpdateVisuals(bool ispooled)
    {
        base.UpdateVisuals(ispooled);


        if (!IsServer)
            return;

        if (ispooled == false)
        {
            nextAttackTime = Time.time + timeBetweenAttacks;

            CurrentHealth.Value = MaxHealth.Value;

            isAlive = true;
        }
    }

    private void Update()
    {
        //if this object is pooled then dont update it

        if (IsPooled.Value && IsServer)
        {
            UpdateZoneIndex();
            return;
        }
            

        //nav mesh makes it rotate -90 on the x axis so dont do that
        transform.rotation = Quaternion.Euler(Vector3.zero);

        if (PauseManager.instance.GetPausedStatus())
        {
            return;
        }
        if (!IsServer)
        {
            return;
        }

        UpdateZoneIndex();

        Vector2 direction = currentTargetPos - (Vector2)transform.position;

        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg - 90f;

        minionVisual.rotation = Quaternion.Euler(0, 0, angle);

        float sqrMag = Vector2.SqrMagnitude((Vector2)transform.position - (Vector2)navMeshAgent.destination);

        //if within 0.1f of the right place
        if (sqrMag > 0.01f || !CanShoot)
            return;

        if(Time.time >= nextAttackTime)
        {
            gun.NPCShoot(firePoint.position, firePoint.rotation * Vector2.up, damage, NetworkObject, enemyTeamLayer);
            nextAttackTime = Time.time + timeBetweenAttacks;

            RaycastHit2D hit = Physics2D.Raycast(firePoint.position, firePoint.rotation * Vector2.up, float.MaxValue, BulletTrailLayerMask);
            //everyone
            SpawnBulletTrailNotEveryoneRpc(hit.point);
        }
    }

    private void UpdateZoneIndex()
    {
        ZoneIndex currentZone = ZoneIndex.WorldPosToZoneIndex(transform.position);

        if (currentZone != lastZoneIndex)
        {
            InterestManager.instance.UpdateNetworkObjectZoneIndex(NetworkObject, lastZoneIndex, currentZone);

            lastZoneIndex = currentZone;
        }
    }


    [Rpc(SendTo.Everyone)]
    private void SpawnBulletTrailNotEveryoneRpc(Vector2 hitPoint)
    {
        GameObject temp = ObjectPoolingManager.InstantiatePooledObject(BulletTrailPrefab, firePoint.position, firePoint.rotation);

        if (temp == null)
            return;

        TrailRenderer trail = temp.GetComponent<TrailRenderer>();
        StartCoroutine(SpawnTrail(trail, hitPoint));
    }


    public void ToggleNavMeshOnPause(bool isPaused)
    {
        if (!IsServer || IsPooled.Value)
            return;

        navMeshAgent.enabled = !isPaused;

        if (!isPaused)
        {
            navMeshAgent.destination = UpdateCurrentTargetPos();
        }
    }



    //https://www.youtube.com/watch?v=cI3E7_f74MA
    private IEnumerator SpawnTrail(TrailRenderer trail, Vector2 hitPoint)
    {
        float time = 0;
        Vector3 startPos = trail.transform.position;

        float maxTrailLerpTime = 1.0f;

        while (time < maxTrailLerpTime)
        {
            if (PauseManager.instance.GetPausedStatus())
            {
                yield return null;
            }

            trail.transform.position = Vector3.Lerp(startPos, hitPoint, time);
            time += Time.deltaTime / trail.time;

            yield return null;
        }

        trail.transform.position = hitPoint;

        ObjectPoolingManager.ReturnObjectToPool(trail.gameObject);
    }



    private IEnumerator CheckClosestTarget(float waitDelay, float delayBetweenChecks)
    {
        //delay so the minion checks are not all at the same time
        yield return new WaitForSeconds(waitDelay);


        while (IsSpawned && IsServer)
        {
            if (PauseManager.instance.GetPausedStatus() || IsPooled.Value)
            {
                yield return null;
            }

            //make minion move
            if(navMeshAgent.enabled)
            {
                navMeshAgent.destination = UpdateCurrentTargetPos();
            }


            CanShoot = true;

            yield return WaitForNotPausedTime(delayBetweenChecks);
        }
    }


    private IEnumerator WaitForNotPausedTime(float duration)
    {
        float totalTime = 0f;
        while (totalTime < duration)
        {
            if (!PauseManager.instance.GetPausedStatus())
            {
                totalTime += Time.deltaTime;
            }
            yield return null;
        }
    }


    private Vector3 UpdateCurrentTargetPos()
    {
        currentTargetPos = MinionWaveManager.instance.GetClosestObjectToMinion(MinionTeam.Value, transform);

        return GetClosestPointOnCircleAroundPosition(currentTargetPos);
    }


    //https://stackoverflow.com/questions/300871/best-way-to-find-a-point-on-a-circle-closest-to-a-given-point
    //intersection of line with circle equation
    private Vector3 GetClosestPointOnCircleAroundPosition(Vector2 currentTargetPos)
    {
        Vector2 direction = (Vector2)transform.position - currentTargetPos;

        float dist = direction.magnitude;

        if (dist == 0)
        {
            return new Vector3(currentTargetPos.x, currentTargetPos.y, 0);
        }

        //if we are further away then the distance should be the attack range
        //this also means if a minion gets closer in our attackr ange that minion doesnt infinitely back up
        float stopDist = Mathf.Min(dist, attackRange);

        Vector2 result = currentTargetPos + direction / dist * stopDist;

        return new Vector3(result.x, result.y, 0);
    }


    private void OnHealthValueChanged(float previousValue, float newValue)
    {
        UpdateHealthBarDisplay();
    }

    private void OnMinionTeamValueChanged(Team oldVal, Team newVal)
    {
        FindCorrectUIColours();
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
            isAlive = false;
            MinionWaveManager.instance.RemoveObjectFromTargetList(MinionTeam.Value, gameObject);
            StopAllCoroutines();
            ObjectPoolingManager.ReturnObjectToPool(gameObject, true);
            return true;
        }
        return false;
    }


    public bool TakeDamage(float damage, NetworkObject shooter)
    {
        if (!IsServer || !isAlive || !IsSpawned)
            return false;

        CurrentHealth.Value = Mathf.Max(CurrentHealth.Value - damage, 0);

        if (CurrentHealth.Value == 0)
        {
            isAlive = false;
            MinionWaveManager.instance.RemoveObjectFromTargetList(MinionTeam.Value, gameObject);
            StopAllCoroutines();
            ObjectPoolingManager.ReturnObjectToPool(gameObject, true);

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
            enemyTeamLayer = LayerMask.GetMask("BlueTeam");
            BulletTrailLayerMask &= ~(1 << LayerMask.NameToLayer("RedTeam"));
        }
        else if (t == Team.BLUE)
        {
            gameObject.layer = LayerMask.NameToLayer("BlueTeam");
            enemyTeamLayer = LayerMask.GetMask("RedTeam");
            BulletTrailLayerMask &= ~(1 << LayerMask.NameToLayer("BlueTeam"));
        }

        //update health bars for server since with the way pooled objects are instantited 
        //this means OnNetworkSpawn calls the set health bar before minion wave manager
        //sets the actual team so set it here
        FindCorrectUIColours();


    }

    private void FindCorrectUIColours()
    {
        if (SpawnerManager.instance != null)
        {
            Team playerTeam = SpawnerManager.instance.GetTeam(NetworkManager.Singleton.LocalClientId);
            SetHealthBarColour(playerTeam);
        }
    }



    public void SetHealthBarColour(Team playerTeam)
    {
        Color red = new Color32(255, 30, 30, 255);
        Color blue = new Color32(30, 30, 255, 255);

        Team minionTeam = MinionTeam.Value;

        SpriteRenderer minionVisualRenderer = minionVisual.GetComponent<SpriteRenderer>();

        //this is mainly for when a minion is spawned in and its team value hasnt been fully updated (it being spectator)
        if (minionTeam == Team.SPECTATOR)
        {
            if(transform.position.y < 0)
            {
                minionTeam = Team.BLUE;
            }
            else
            {
                minionTeam = Team.RED;
            }
        }

        if(minionTeam == Team.BLUE)
        {
            minionVisualRenderer.color = blue;
            gameObject.layer = LayerMask.NameToLayer("BlueTeam");
        }
        else if(minionTeam == Team.RED)
        {
            minionVisualRenderer.color = red;
            gameObject.layer = LayerMask.NameToLayer("RedTeam");
        }


        if (playerTeam == minionTeam)
        {
            HealthBarVisual.color = Color.white;
            HealthText.color = red;
        }
        else
        {
            HealthBarVisual.color = red;
            HealthText.color = Color.white;
        }

        if(playerTeam == Team.RED)
        {
            healthUICanvas.transform.rotation = Quaternion.Euler(new Vector3(0, 0, 180));
        }

        if (playerTeam == Team.SPECTATOR)
        {
            if (minionTeam == Team.RED)
            {
                HealthBarVisual.color = red;
                HealthText.color = Color.white;
            }
            else
            {
                HealthBarVisual.color = blue;
                HealthText.color = Color.white;
            }
        }
    }

    public void SetAttackRange(float attackR)
    {
        if (!IsServer)
            return;

        attackRange = attackR;
    }

    public void StartDistanceCheckingForTarget(float initialDelay, float delayBetweenChecks)
    {
        if (!IsServer)
            return;


        StartCoroutine(CheckClosestTarget(initialDelay, delayBetweenChecks));
    }


    public Team GetTeam()
    {
        return MinionTeam.Value;
    }


    public float GetMissinghealth()
    {
        return MaxHealth.Value - CurrentHealth.Value;
    }
}
