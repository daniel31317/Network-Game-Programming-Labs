using NUnit.Framework;
using System;
using System.Collections.Generic;
using TMPro;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.UI;
using static Definitions;

public class NetworkTower : NetworkBehaviour
{

    [Header("Visual Transforms")]
    [SerializeField] private Transform towerVisual;
    [SerializeField] private Transform leftEye;
    [SerializeField] private Transform rightEye;

    [Header("Prefabs")]
    [SerializeField] private GameObject towerProjectilePrefab;

    [Header("Damage")]
    [SerializeField] private float damagePerLaser;


    private TowerProjectile leftEyeTowerProjectile;
    private TowerProjectile rightEyeTowerProjectile;

    [Header("Health Info")]
    [SerializeField] protected NetworkVariable<float> CurrentHealth = new NetworkVariable<float>(5000.0f);
    [SerializeField] protected NetworkVariable<float> MaxHealth = new NetworkVariable<float>(5000.0f);
    [SerializeField] protected GameObject HealthBar;
    [SerializeField] protected Image HealthBarVisual;
    [SerializeField] protected TMP_Text HealthText;
    [SerializeField] protected TMP_Text TowerNameText;
    [SerializeField] protected GameObject healthCanvas;


    [Header("Tower Info")]
    [SerializeField] private NetworkVariable<Team> TowerTeam = new NetworkVariable<Team>();
    [SerializeField] private NetworkVariable<ulong> currentTargetEnemyId = new NetworkVariable<ulong>();
    [SerializeField] private List<NetworkObject> enemiesInRange = new List<NetworkObject>();
    private bool isAlive = true;

    [Header("Projectile Network Id's")]
    [SerializeField] private NetworkVariable<ulong> leftProjectileNetworkObjectId = new NetworkVariable<ulong>();
    [SerializeField] private NetworkVariable<ulong> rightProjectileNetworkObjectId = new NetworkVariable<ulong>();


    private bool infoBound = false;
    private void Awake()
    {
        NetworkObject.CheckObjectVisibility = IsVisbleToClient;
    }

    public override void OnNetworkSpawn()
    {

        CurrentHealth.OnValueChanged += OnHealthValueChanged;
        MaxHealth.OnValueChanged += OnHealthValueChanged;

        TowerTeam.OnValueChanged += OnTowerTeamChange;

        if (IsServer)
        {
            CurrentHealth.Value = MaxHealth.Value;
            InterestManager.instance.SetInitialNetworkObjectZone(NetworkObject, ZoneIndex.WorldPosToZoneIndex(transform.position));
        }

        UpdateHealthBarDisplay();

        FindCorrectUIColours();
    }


    public override void OnNetworkDespawn()
    {
        CurrentHealth.OnValueChanged -= OnHealthValueChanged;
        MaxHealth.OnValueChanged -= OnHealthValueChanged;
        TowerTeam.OnValueChanged -= OnTowerTeamChange;
        NetworkObject.CheckObjectVisibility = null;
    }

    private bool IsVisbleToClient(ulong clientId)
    {
        return InterestManager.instance.IsObjectVisibleToClient(NetworkObject, clientId);
    }

    private void Start()
    {
        if (!IsServer)
            return;


        //left eye
        GameObject temp = Instantiate(towerProjectilePrefab, transform.position, transform.rotation);

        if (temp.TryGetComponent<NetworkObject>(out NetworkObject leftNetObj))
        {
            leftNetObj.Spawn(destroyWithScene: true);
            leftProjectileNetworkObjectId.Value = leftNetObj.NetworkObjectId;
        }

        if (temp.TryGetComponent<TowerProjectile>(out TowerProjectile ltp))
        {
            leftEyeTowerProjectile = ltp;
            leftEyeTowerProjectile.SetPointA(leftEye);
            leftEyeTowerProjectile.SetDamage(damagePerLaser);
            leftEyeTowerProjectile.SetTeam(TowerTeam.Value);
            leftEyeTowerProjectile.SetTowerNetworkObject(NetworkObject);
        }



        //right eye

        temp = Instantiate(towerProjectilePrefab, transform.position, transform.rotation);

        if (temp.TryGetComponent<NetworkObject>(out NetworkObject rightNetObj))
        {
            rightNetObj.Spawn(destroyWithScene: true);
            rightProjectileNetworkObjectId.Value = rightNetObj.NetworkObjectId; 
        }

        if (temp.TryGetComponent<TowerProjectile>(out TowerProjectile rtp))
        {
            rightEyeTowerProjectile = rtp;
            rightEyeTowerProjectile.SetPointA(rightEye);
            rightEyeTowerProjectile.SetDamage(damagePerLaser);
            rightEyeTowerProjectile.SetTeam(TowerTeam.Value);
            rightEyeTowerProjectile.SetTowerNetworkObject(NetworkObject);
        }
    }


    private void Update()
    {
        if (PauseManager.instance.GetPausedStatus())
        {
            return;
        }

        if (!infoBound)
        {
            BindInfoForOwner();
        }


        //get closest enemy on server
        if (IsServer)
        {
            if (enemiesInRange.Count > 0)
            {
                currentTargetEnemyId.Value = GetClosestEnemy();
                leftEyeTowerProjectile.ShouldFire(true);
                rightEyeTowerProjectile.ShouldFire(true);
            }
            else
            {
                leftEyeTowerProjectile.ShouldFire(false);
                rightEyeTowerProjectile.ShouldFire(false);
                return;
            }
        }

        

        if (NetworkManager.Singleton.SpawnManager.SpawnedObjects.TryGetValue(currentTargetEnemyId.Value, out NetworkObject targetObject))
        {
            Vector2 direction = (Vector2)targetObject.transform.position - (Vector2)towerVisual.position;

            float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg - 90f;

            towerVisual.rotation = Quaternion.Euler(0, 0, angle);



            if (leftEyeTowerProjectile != null || rightEyeTowerProjectile != null)
            {
                leftEyeTowerProjectile.SetPointB(targetObject.transform);
                rightEyeTowerProjectile.SetPointB(targetObject.transform);
            }
        }    
    }

    private ulong GetClosestEnemy()
    {
        float closestDistance = float.MaxValue;
        NetworkObject closestEnemy = null;


        for(int i = 0; i < enemiesInRange.Count; i++)
        {
            float dist = Vector3.SqrMagnitude(transform.position - enemiesInRange[i].transform.position);
            if(dist < closestDistance)
            {
                closestDistance = dist;
                closestEnemy = enemiesInRange[i];
            }
        }

        return closestEnemy.NetworkObjectId;

    }



    private void BindInfoForOwner()
    {
        int countBound = 0;

        if (NetworkManager.Singleton.SpawnManager.SpawnedObjects.TryGetValue(leftProjectileNetworkObjectId.Value, out NetworkObject leftProj))
        {
            if (leftProj.TryGetComponent<TowerProjectile>(out TowerProjectile ltp))
            {
                leftEyeTowerProjectile = ltp;
                leftEyeTowerProjectile.SetPointA(leftEye);
                countBound++;
            }
        }


        if (NetworkManager.Singleton.SpawnManager.SpawnedObjects.TryGetValue(rightProjectileNetworkObjectId.Value, out NetworkObject rightProj))
        {
            if (rightProj.TryGetComponent<TowerProjectile>(out TowerProjectile rtp))
            {
                rightEyeTowerProjectile = rtp;
                rightEyeTowerProjectile.SetPointA(rightEye);
                countBound++;
            }
        }


        if(countBound == 2)
        {
            infoBound = true;
        }

    }



    public bool TakeDamage(float damage, NetworkPlayerCharacter shooter)
    {
        if (!IsServer || !isAlive || !IsSpawned || enemiesInRange.Count == 0)
            return false;

        //damage scaling over time in here
        CurrentHealth.Value = Mathf.Max(CurrentHealth.Value - damage, 0);

        if (CurrentHealth.Value == 0)
        {
            isAlive = false;
            MinionWaveManager.instance.RemoveObjectFromTargetList(TowerTeam.Value, gameObject);
            GameWinDetection.instance.RemoveTowerFromTeam(TowerTeam.Value, gameObject);

            StopAllCoroutines();

            if (!NetworkObject.IsSpawned)
                return false;

            NetworkObject.Despawn();
            //give money and rewards update
            return true;
        }
        return false;
    }


    public bool TakeDamage(float damage, NetworkObject shooter)
    {
        if (!IsServer || !isAlive || !IsSpawned || enemiesInRange.Count == 0)
            return false;

        CurrentHealth.Value = Mathf.Max(CurrentHealth.Value - damage, 0);

        if (CurrentHealth.Value == 0)
        {
            isAlive = false;
            MinionWaveManager.instance.RemoveObjectFromTargetList(TowerTeam.Value, gameObject);
            GameWinDetection.instance.RemoveTowerFromTeam(TowerTeam.Value, gameObject);

            StopAllCoroutines();
            if (!NetworkObject.IsSpawned)
                return false;

            NetworkObject.Despawn();

            return true;
        }
        return false;
    }



    private void UpdateHealthBarDisplay()
    {
        int health = Mathf.CeilToInt(CurrentHealth.Value);

        HealthText.text = health.ToString();

        Vector3 newHealthBarScale = new Vector3(CurrentHealth.Value / MaxHealth.Value, 1f, 1f);

        HealthBar.transform.localScale = newHealthBarScale;
    }





    private void OnTowerTeamChange(Team oldTeam, Team newTeam)
    {
        FindCorrectUIColours();
    }


    private void FindCorrectUIColours()
    {
        if (SpawnerManager.instance != null)
        {
            Team playerTeam = SpawnerManager.instance.GetTeam(NetworkManager.Singleton.LocalClientId);
            SetHealthBarAndPlayerNameColour(playerTeam);
        }
    }

    public void SetHealthBarAndPlayerNameColour(Team playerTeam)
    {
        Color red = new Color32(255, 30, 30, 255);
        Color blue = new Color32(30, 30, 255, 255);



        if (TowerTeam.Value == Team.RED)
        {
            gameObject.layer = LayerMask.NameToLayer("RedTeam");
        }
        else if (TowerTeam.Value == Team.BLUE)
        {
            gameObject.layer = LayerMask.NameToLayer("BlueTeam");
        }

        if (playerTeam == TowerTeam.Value)
        {
            TowerNameText.color = Color.white;
            HealthBarVisual.color = Color.white;
            HealthText.color = red;
        }
        else
        {
            TowerNameText.color = red;
            HealthBarVisual.color = red;
            HealthText.color = Color.white;
        }

        if(playerTeam == Team.RED)
        {
            healthCanvas.transform.rotation = Quaternion.Euler(new Vector3(0, 0, 180));
        }


        if(playerTeam == Team.SPECTATOR)
        {
            if(TowerTeam.Value == Team.RED)
            {
                TowerNameText.color = red;
                HealthBarVisual.color = red;
                HealthText.color = Color.white;
            }
            else
            {
                TowerNameText.color = blue;
                HealthBarVisual.color = blue;
                HealthText.color = Color.white;
            }
        }


    }



    private void OnHealthValueChanged(float previousValue, float newValue)
    {
        UpdateHealthBarDisplay();
    }


    public float GetMissinghealth()
    {
        return MaxHealth.Value - CurrentHealth.Value;
    }

    public void SetTeam(Team newTeam)
    {
        if (!IsServer)
            return;

        TowerTeam.Value = newTeam;

        if(newTeam == Team.RED)
        {
            towerVisual.Rotate(new Vector3(0, 0, 180));
        }
    }

    public Team GetTeam()
    {
        return TowerTeam.Value;
    }

    public void AddEnemyToList(NetworkObject enemy)
    {
        if (!IsServer)
            return;

        enemiesInRange.Add(enemy);
    }


    public void RemoveEnemyFromList(NetworkObject enemy)
    {
        if (!IsServer)
            return;

        enemiesInRange.Remove(enemy);
    }

}
