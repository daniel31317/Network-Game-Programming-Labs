using Unity.Netcode;
using UnityEngine;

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

            NetworkGameManager.instance.SetGameState(NetworkGameManager.GameState.INGAME);
        }
    }
}
