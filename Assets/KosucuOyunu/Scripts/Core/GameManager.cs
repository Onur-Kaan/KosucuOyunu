using System.Collections;
using KosucuOyunu.CameraRig;
using KosucuOyunu.Player;
using KosucuOyunu.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace KosucuOyunu.Core
{
    public enum GameState { Intro, Countdown, Playing, Paused, GameOver, Finished }

    /// <summary>Owns the game flow: intro -> countdown -> run -> game over / finish, plus pause and scoring.</summary>
    public class GameManager : MonoBehaviour
    {
        public const string MenuScene = "MainMenu";
        const int PointsPerCoin = 10;

        public static GameManager Instance { get; private set; }

        public RunnerController runner;
        public HUD hud;
        public IntroCamera intro;
        public float countdownSeconds = 3f;
        public ParticleSystem coinSparkle;
        public ParticleSystem breakSparks;

        public GameState State { get; private set; } = GameState.Intro;
        public int Coins { get; private set; }
        public int BonusPoints { get; private set; }
        public int Score => Mathf.FloorToInt(runner.Distance) + Coins * PointsPerCoin + BonusPoints;

        void Awake()
        {
            Instance = this;
            Gameplay.Coin.SparkleEffect = coinSparkle;
            Gameplay.Obstacle.BreakEffect = breakSparks;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        void Start()
        {
            Time.timeScale = 1f;
            GameInput.Enable();
            hud.HidePanels();
            State = GameState.Intro;
            intro.Play(() => StartCoroutine(Countdown()));
        }

        void Update()
        {
            if (State == GameState.Intro && GameInput.Jump.WasPressedThisFrame()) intro.Skip();
            if (GameInput.Pause.WasPressedThisFrame() && (State == GameState.Playing || State == GameState.Paused)) TogglePause();
        }

        IEnumerator Countdown()
        {
            State = GameState.Countdown;
            for (int i = Mathf.CeilToInt(countdownSeconds); i > 0; i--)
            {
                hud.ShowMessage(i.ToString());
                AudioManager.Play(Sfx.Click);
                yield return new WaitForSeconds(1f);
            }
            hud.ShowMessage("RUN!", 0.8f);
            State = GameState.Playing;
            runner.StartRunning();
        }

        public void AddCoin()
        {
            Coins++;
            AudioManager.Play(Sfx.Coin, 0.7f);
        }

        public void AddBonus(int points) => BonusPoints += points;

        public void GameOver()
        {
            if (State != GameState.Playing) return;
            State = GameState.GameOver;
            runner.Die();
            AudioManager.Play(Sfx.Hit);
            hud.ShowGameOver(Score, Coins);
        }

        public void Finish()
        {
            if (State != GameState.Playing) return;
            State = GameState.Finished;
            runner.StopRunning();
            AudioManager.Play(Sfx.Finish);
            hud.ShowFinished(Score, Coins);
        }

        public void TogglePause()
        {
            bool pause = State == GameState.Playing;
            State = pause ? GameState.Paused : GameState.Playing;
            Time.timeScale = pause ? 0f : 1f;
            hud.ShowPause(pause);
        }

        public void Restart() => SceneManager.LoadScene(SceneManager.GetActiveScene().name);

        public void LoadMenu() => SceneManager.LoadScene(MenuScene);
    }
}
