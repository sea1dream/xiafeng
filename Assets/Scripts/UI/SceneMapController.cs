using UnityEngine;
using UnityEngine.SceneManagement;

namespace UI
{
    public class SceneMapController : MonoBehaviour
    {
        public void OpenClues()
        {
            SceneManager.LoadScene("Clues");
        }

        public void OpenCollections()
        {
            SceneManager.LoadScene("Collections");
        }

        public void OpenMemory()
        {
            SceneManager.LoadScene("Memory");
        }

        public void OpenChat()
        {
            SceneManager.LoadScene("Chat");
        }
    }
}

