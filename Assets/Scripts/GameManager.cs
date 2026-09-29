using Unity.Netcode;
using UnityEngine;
using UnityEngine.UIElements;

public class GameManager : NetworkBehaviour
{
    private static readonly Vector3[] spawnLocations = new Vector3[]
{
        new Vector3(-6, 0, 0),
        new Vector3(-2, 0, 0),
        new Vector3(2, 0, 0),
        new Vector3(6, 0, 0)
};

    private static readonly Color32[] playerColours = new Color32[]
    {
        new Color32(255, 255, 255, 255), //White
        new Color32(255, 0, 0, 255),     //Red
        new Color32(0, 255, 0, 255),     //Green
        new Color32(0, 0, 255, 255)      //Blue
    };


    public static GameManager instance;

    private void Awake()
    {
        if(instance == null)
        {
            instance = this;
        }
    }

    private int spawnIndex = 0;


    public void AssignSpawnData(NetworkBehaviour playerScript, out Vector3 targetPosition, out Color32 colour)
    {

        targetPosition = spawnLocations[spawnIndex];
        colour = playerColours[spawnIndex];

        spawnIndex++;

        if (spawnIndex >= spawnLocations.Length)
        {
            spawnIndex = 0;
        }


    }

}
