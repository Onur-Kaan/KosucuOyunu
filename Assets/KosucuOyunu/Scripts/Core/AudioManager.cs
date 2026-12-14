using UnityEngine;

namespace KosucuOyunu.Core
{
    public enum Sfx { Coin, Jump, Hit, Shoot, Thud, Finish, Click }

    /// <summary>Background music plus one-shot sound effects. All clips are synthesised by our own editor tool.</summary>
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        public AudioSource musicSource;
        public AudioSource sfxSource;

        public AudioClip music;
        public AudioClip coin, jump, hit, shoot, thud, finish, click;

        void Awake()
        {
            Instance = this;
            if (music != null)
            {
                musicSource.clip = music;
                musicSource.loop = true;
                musicSource.Play();
            }
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public static void Play(Sfx sfx, float volume = 1f)
        {
            if (Instance == null) return;
            AudioClip clip = sfx switch
            {
                Sfx.Coin => Instance.coin,
                Sfx.Jump => Instance.jump,
                Sfx.Hit => Instance.hit,
                Sfx.Shoot => Instance.shoot,
                Sfx.Thud => Instance.thud,
                Sfx.Finish => Instance.finish,
                _ => Instance.click,
            };
            if (clip != null) Instance.sfxSource.PlayOneShot(clip, volume);
        }

        /// <summary>Lets UI buttons play a click through a persistent UnityEvent.</summary>
        public void PlayClick() => Play(Sfx.Click);
    }
}
