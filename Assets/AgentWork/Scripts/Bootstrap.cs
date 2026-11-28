using UnityEngine;

namespace CatchMe
{
    public class Bootstrap : MonoBehaviour
    {
        void Awake()
        {
            Application.targetFrameRate = 60;
            QualitySettings.vSyncCount = 0;
            if (GameManager.I == null) BuildKit.Build();
        }
    }
}
