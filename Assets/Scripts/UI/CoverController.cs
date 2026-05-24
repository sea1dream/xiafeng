using UnityEngine;
using UnityEngine.SceneManagement;

namespace UI
{
    public class CoverController : MonoBehaviour
    {
        [SerializeField] private string nextSceneName = "MainMenu";

        // 封面点任意处跳转，开始游戏
        public void OpenMainMenu()
        {
            // SceneManager.LoadScene(nextSceneName);
        }
    }
}

