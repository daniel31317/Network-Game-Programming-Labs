using UnityEngine;

public class ScoreboardManger : MonoBehaviour
{
    public static ScoreboardManger instance;

    private void Awake()
    {
        if(instance == null)
        {
            instance = this;
        }
    }



    [SerializeField] private GameObject scoreTextPrefab;

    [SerializeField] private GameObject gameObjectPrefab;


    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
