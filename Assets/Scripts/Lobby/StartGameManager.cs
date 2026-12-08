using Unity.Netcode;
using UnityEngine;
using static Definitions;

public class StartGameManager : NetworkBehaviour
{
    [SerializeField] private GameObject startGameButton;

    private void Start()
    {
        if (IsServer)
        {
            startGameButton.SetActive(true);
        }
        else 
        {
            startGameButton.SetActive(false);
        }
    }



    public void StartGame()
    {
        if (IsServer)
        {
            LobbyPlayerState[] lps = FindObjectsByType<LobbyPlayerState>(FindObjectsSortMode.None);


            for (int i = 0; i < lps.Length; i++)
            {
                if (lps[i].GetPlayerTeam() == Team.SPECTATOR)
                    continue;

                //return if player is not ready
                if (!lps[i].GetReadyStatus())
                    return;

            }




            //reset ready satus for future ready up check
            for (int i = 0; i < lps.Length; i++)
            {
                lps[i].SetReadyStatus(false);
            }


            NetworkManager.Singleton.SceneManager.LoadScene(
                "Game",
                UnityEngine.SceneManagement.LoadSceneMode.Single
            );
        }
    }
}
