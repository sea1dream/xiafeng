using UnityEngine;
using UnityEngine.SceneManagement;

namespace UI
{
    public class CoverController : MonoBehaviour
    {
            [SerializeField] private string startSceneName = "XiafengDirectorCut";
            [SerializeField] private GameObject settingsPanel;
            [SerializeField] private GameObject loadHintPanel;
    
            public void StartGame()
            {
                SceneManager.LoadScene(startSceneName);
            }
    
            public void OpenLoadPanel()
            {
                if (loadHintPanel != null)
                {
                    loadHintPanel.SetActive(true);
                }
            }
    
            public void CloseLoadPanel()
            {
                if (loadHintPanel != null)
                {
                    loadHintPanel.SetActive(false);
                }
            }
    
            public void OpenSettings()
            {
                if (settingsPanel != null)
                {
                    settingsPanel.SetActive(true);
                }
            }
    
            public void CloseSettings()
            {
                if (settingsPanel != null)
                {
                    settingsPanel.SetActive(false);
                }
            }
    
            public void QuitGame()
            {
                #if UNITY_EDITOR
                            UnityEditor.EditorApplication.isPlaying = false;
                #else
                            Application.Quit();
                #endif
            }
    }
}

