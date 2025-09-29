// Assets/Scripts/Networking/GameNetworkManager.cs
using Mirror;
using UnityEngine;

public class GameNetworkManager : NetworkManager
{
    public override void OnStartServer()
    {
        Debug.Log("Servidor iniciado");
    }

    public override void OnStopServer()
    {
        Debug.Log("Servidor detenido");
    }

    public override void OnClientConnect()
    {
        Debug.Log("Cliente conectado al servidor");
    }

    public override void OnClientDisconnect()
    {
        Debug.Log("Cliente desconectado");
    }
}