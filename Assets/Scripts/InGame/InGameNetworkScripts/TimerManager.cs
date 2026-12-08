using TMPro;
using Unity.Netcode;
using UnityEngine;

public class TimerManager : NetworkBehaviour
{
    public static TimerManager instance;

    private void Awake()
    {
        if(instance == null)
        {
            instance = this;
        }
    }


    [SerializeField] private TMP_Text timerText;

    //netowrk varaible so that the timers roughly sync and it doesnt update ever frame only on game start and end
    private NetworkVariable<double> gameStartTime = new NetworkVariable<double>(-1.0);

    public void StartTimer()
    {
        if (!IsServer) 
            return;

        gameStartTime.Value = NetworkManager.ServerTime.Time;
    }

    
    public void StopTimer()
    {
        if (!IsServer) 
            return;

        gameStartTime.Value = -1.0;
    }

    private void Update()
    {
        if (gameStartTime.Value < 0.0) 
            return;

        double timeSinceStart = NetworkManager.ServerTime.Time - gameStartTime.Value;

        //stop prionting negative values
        if (timeSinceStart < 0.0) 
            timeSinceStart = 0.0;

        //https://dev.to/alok_krishali/countdown-timer-in-unity-how-i-created-a-timer-for-my-game-35ng?googsrc=ai-uk#:~:text=60)%3B-,timerText.text%20%3D%20string.Format(%22%7B0%3A00%7D%3A%7B1%3A00%7D%22%2C%20minutes%2C%20seconds)%3B,-Now%20a%20125
        int mins = Mathf.FloorToInt((float)(timeSinceStart / 60.0));
        int secs = Mathf.FloorToInt((float)(timeSinceStart % 60.0));
        timerText.text = string.Format("{0:00}:{1:00}", mins, secs);
    }


     






}
