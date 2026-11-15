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
            NetworkManager.Singleton.SceneManager.LoadScene(
                "Game",
                UnityEngine.SceneManagement.LoadSceneMode.Single
            );

            NetworkGameState.instance.SetGameState(GameState.INGAME);
        }
    }
}
