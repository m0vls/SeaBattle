using System;
using System.Net;
using Mirror;
using Mirror.Discovery;
using UnityEngine;

public struct DiscoveryRequest : NetworkMessage
{
}

public struct DiscoveryResponse : NetworkMessage
{
    public string serverName;
    public Uri uri;
    public string deviceName;
}

public class MyNetworkDiscovery : NetworkDiscoveryBase<DiscoveryRequest, DiscoveryResponse>
{
    // Этот метод вызывается на сервере для создания ответа клиенту
    protected override DiscoveryResponse ProcessRequest(DiscoveryRequest request, IPEndPoint endpoint)
    {
        return new DiscoveryResponse
        {
            serverName = "My Game Server",
            uri = new Uri($"kcp://{endpoint.Address}"),
            deviceName = SystemInfo.deviceName
        };
    }

    // Этот метод вызывается на клиенте, когда найден сервер
    protected override void ProcessResponse(DiscoveryResponse response, IPEndPoint endpoint)
    {
        // Здесь мы можем передать данные в UI или сразу подключиться
        Debug.Log($"Найден хост: {response.serverName}, {response.deviceName} по адресу {endpoint.Address}");

        NetworkManager.singleton.networkAddress = endpoint.Address.ToString();
        NetworkManager.singleton.StartClient();
    }
}
