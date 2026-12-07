
using UnityEngine;

public class ResultTester : MonoBehaviour
{
    public ResultSystem resultSystem;

    void Update()
    {
        if (resultSystem == null ||
            resultSystem.GameEnded)
            return;

        if (Input.GetKeyDown(KeyCode.F6))
        {
            resultSystem.CollectSpecialItem();
        }

        if (Input.GetKeyDown(KeyCode.F7))
        {
            resultSystem.CompleteLevel();
        }

        if (Input.GetKeyDown(KeyCode.F8))
        {
            resultSystem.FailLevel();
        }
    }
}
