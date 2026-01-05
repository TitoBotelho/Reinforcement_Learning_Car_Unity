using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EnvController : MonoBehaviour
{
    public AgentCar agentCar;

    float resetTimer = 0f;
    bool resetting = false;
    Vector3 agentStartPos;
    Quaternion agentStartRot;
    float autoResetTimer = 0f;
    public float autoResetTime = 5f;

    // Start is called before the first frame update
    void Start()
    {
        if (agentCar != null)
        {
            agentStartPos = agentCar.transform.position;
            agentStartRot = agentCar.transform.rotation;
        }
    }

    // Update is called once per frame
    void Update()
    {
        if (resetting)
        {
            resetTimer += Time.deltaTime;
            if (resetTimer >= 1f) // tempo curto só para garantir reset pós-colisão
            {
                ResetEnvironment();
            }
        }
        else
        {
            autoResetTimer += Time.deltaTime;
            if (autoResetTimer >= autoResetTime)
            {
                Debug.Log($"Reset automático após {autoResetTime} segundos.");
                TriggerReset(0f, "timeout");
                autoResetTimer = 0f;
            }
        }
    }

    public void TriggerReset(float reward, string reason)
    {
        if (agentCar != null)
        {
            agentCar.AddReward(reward);
            agentCar.EndEpisode();
        }
        resetting = true;
        resetTimer = 0f;
        autoResetTimer = 0f;
        Debug.Log($"Reset iniciado por: {reason} | Recompensa: {reward}");
    }

    void ResetEnvironment()
    {
        resetting = false;
        resetTimer = 0f;
        if (agentCar != null)
        {
            agentCar.transform.position = agentStartPos;
            agentCar.transform.rotation = agentStartRot;
            agentCar.GetComponent<Rigidbody>().velocity = Vector3.zero;
            agentCar.GetComponent<Rigidbody>().angularVelocity = Vector3.zero;
        }
        Debug.Log("Ambiente reiniciado. Agente voltou para posição inicial.");
    }
}
