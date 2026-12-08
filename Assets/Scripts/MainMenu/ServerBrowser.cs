using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using TMPro;
using Unity.Services.Multiplayer;
using UnityEngine;

public class ServerBrowser : MonoBehaviour
{
    public static ServerBrowser instance;
    private void Awake()
    {
        if(instance == null)
        {
            instance = this;
        }
    }

    [SerializeField] private GameObject rowPrefab;
    [SerializeField] private Transform serverBrowser;

    private const float timeBetweenRefreshes = 5.0f;

    public void StartRefreshingServerBrowser()
    {
        StopAllCoroutines();
        StartCoroutine(RefreshServerBrowser());
    }


    private IEnumerator RefreshServerBrowser()
    {
        //initial delay
        yield return new WaitForSeconds(timeBetweenRefreshes);
        while (true)
        {
            //https://stackoverflow.com/questions/69282112/how-to-do-waituntil-in-async
            //wait until refresh task is complete before waiting for gap
            Task refreshTask = RefreshServerBrowserAsync();
            yield return new WaitUntil(() => refreshTask.IsCompleted);
            yield return new WaitForSeconds(timeBetweenRefreshes);
        }

    }


    public async Task RefreshServerBrowserAsync()
    {
        if (this == null || !isActiveAndEnabled) 
            return;

        //https://discussions.unity.com/t/how-to-query-for-session-join-code-with-new-unified-multiplayer-services/1684143/2#:~:text=Thanks%20for%20the,my%20LobbyListPanel%20class%3A
        try
        {
            //get session query results
            var querySessionsOptions = new QuerySessionsOptions();
            QuerySessionsResults results = await MultiplayerService.Instance.QuerySessionsAsync(querySessionsOptions);
            UpdateServerBrowserUI(results.Sessions);
        } 
        catch(Exception e)
        {
            Debug.LogException(e);
        }

    }


    private void UpdateServerBrowserUI(IList<ISessionInfo> results)
    {
      
        if (serverBrowser == null)
            return;


        //clear okld gameobjects
        foreach (Transform child in serverBrowser)
        {
            if (serverBrowser == null)
                return;

            Destroy(child.gameObject);
        }


        //update server browser with the server infos
        foreach (ISessionInfo sessionInfo in results)
        {

            //when lobby is creating its called this so skip for now
            if (sessionInfo.Name == "New Lobby")
                continue;

            if (serverBrowser == null)
                return;

            GameObject temp = Instantiate(rowPrefab, serverBrowser);

            ServerBrowserRowProperties properties = temp.GetComponent<ServerBrowserRowProperties>();

            if (properties == null)
                continue;


            properties.roomName.text = sessionInfo.Name;
            properties.playerAmount.text = $"{sessionInfo.MaxPlayers - sessionInfo.AvailableSlots}/{sessionInfo.MaxPlayers}";
            properties.joinButton.onClick.RemoveAllListeners();
            properties.joinButton.onClick.AddListener(() => NetworkGameManager.instance.StartClientFromServerBrowserAsync(sessionInfo.Id));
        }

    }
}
