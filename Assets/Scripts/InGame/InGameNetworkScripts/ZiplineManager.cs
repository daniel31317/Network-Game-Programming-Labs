using NUnit.Framework;
using Unity.Netcode;
using UnityEngine;
using System.Collections.Generic;
using static Definitions;

public class ZiplineManager : NetworkBehaviour
{
    private NetworkVariable<float> redZiplineEnding = new NetworkVariable<float>();
    private NetworkVariable<float> blueZiplineEnding = new NetworkVariable<float>();

    [SerializeField] private Color redColour;
    [SerializeField] private Color blueColour;
    [SerializeField] private Color neutralColour;

    [SerializeField] private List<GameObject> redZiplineSegments;
    [SerializeField] private List<GameObject> blueZiplineSegments;

    public static ZiplineManager instance;

    private void Awake()
    {
        if(instance == null)
        {
            instance = this;
        }
    }

    public override void OnNetworkSpawn()
    {
        SetZiplineCutOffWithNeutral(3, 3);
    } 

    //was meant to be dynamic but never got time but this could be made dyanmic in future

    public void SetZiplineCutOffWithNeutral(int blueTeamEndSegment, int redTeamEndSegment)
    {
        for(int i = 0; i < blueZiplineSegments.Count; i++)
        {
            if(i <= blueTeamEndSegment)
            {
                blueZiplineSegments[i].GetComponent<SpriteRenderer>().color = blueColour;
            }
            else
            {
                blueZiplineSegments[i].GetComponent<SpriteRenderer>().color = neutralColour;
            }
        }

        for (int i = 0; i < redZiplineSegments.Count; i++)
        {
            if (i <= redTeamEndSegment)
            {
                redZiplineSegments[i].GetComponent<SpriteRenderer>().color = redColour;
            }
            else
            {
                redZiplineSegments[i].GetComponent<SpriteRenderer>().color = neutralColour;
            }
        }

        if (!IsServer)
            return;


        blueZiplineEnding.Value = blueZiplineSegments[blueTeamEndSegment].transform.position.y + blueZiplineSegments[blueTeamEndSegment].transform.lossyScale.y / 2;
        redZiplineEnding.Value = redZiplineSegments[redTeamEndSegment].transform.position.y - redZiplineSegments[redTeamEndSegment].transform.lossyScale.y / 2;
    }


    public float GetYCutOffValueForBlueZipline()
    {
        return blueZiplineEnding.Value;
    }


    public float GetYCutOffValueForRedZipline()
    {
        return redZiplineEnding.Value;
    }



}
