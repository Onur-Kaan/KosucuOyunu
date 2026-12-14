using KosucuOyunu.Core;
using KosucuOyunu.Player;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace KosucuOyunu.UI
{
    /// <summary>In-game UI: score, coins, track progress, centre messages and the pause / result panels.</summary>
    public class HUD : MonoBehaviour
    {
        public RunnerController runner;
        public TextMeshProUGUI scoreText;
        public TextMeshProUGUI coinText;
        public Image progressFill;
        public TextMeshProUGUI messageText;

        public GameObject pausePanel;
        public GameObject resultPanel;
        public TextMeshProUGUI resultTitle;
        public TextMeshProUGUI resultBody;

        float messageHideTime = float.MaxValue;

        public void HidePanels()
        {
            pausePanel.SetActive(false);
            resultPanel.SetActive(false);
            messageText.text = string.Empty;
        }

        void Update()
        {
            GameManager game = GameManager.Instance;
            scoreText.text = $"SCORE {game.Score}";
            coinText.text = $"COINS {game.Coins}";
            progressFill.fillAmount = runner.Distance / runner.spline.Length;

            if (Time.time > messageHideTime)
            {
                messageText.text = string.Empty;
                messageHideTime = float.MaxValue;
            }
        }

        /// <summary>Shows a big centre message; with a duration it disappears by itself.</summary>
        public void ShowMessage(string text, float duration = -1f)
        {
            messageText.text = text;
            messageHideTime = duration > 0f ? Time.time + duration : float.MaxValue;
        }

        public void ShowPause(bool visible) => pausePanel.SetActive(visible);

        public void ShowGameOver(int score, int coins) => ShowResult("GAME OVER", score, coins);

        public void ShowFinished(int score, int coins) => ShowResult("FINISH!", score, coins);

        void ShowResult(string title, int score, int coins)
        {
            messageText.text = string.Empty;
            resultTitle.text = title;
            resultBody.text = $"Score: {score}\nCoins: {coins}\nDistance: {runner.Distance:0} / {runner.spline.Length:0} m";
            resultPanel.SetActive(true);
        }
    }
}
