using UnityEngine;
using UnityEngine.SceneManagement;

namespace KosucuOyunu.UI
{
    /// <summary>Start screen: play, show the controls panel, quit.</summary>
    public class MainMenu : MonoBehaviour
    {
        public const string GameScene = "Game";

        public GameObject controlsPanel;
        public Transform showcaseCharacter;
        public float showcaseTurnSpeed = 25f;

        void Start()
        {
            Time.timeScale = 1f;
            controlsPanel.SetActive(false);
        }

        void Update()
        {
            showcaseCharacter.Rotate(0f, showcaseTurnSpeed * Time.deltaTime, 0f, Space.World);
        }

        public void Play() => SceneManager.LoadScene(GameScene);

        public void ToggleControls() => controlsPanel.SetActive(!controlsPanel.activeSelf);

        public void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();   // no effect in WebGL, the browser tab owns the app
#endif
        }
    }
}
