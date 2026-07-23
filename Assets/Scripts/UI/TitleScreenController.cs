using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace VRCooked.UI
{
    public class TitleScreenController : MonoBehaviour
    {
    
        public void GoHome()
        {
            SceneManager.LoadScene("SampleScene");
        }
    }
}
