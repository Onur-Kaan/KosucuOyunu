using UnityEngine;

public class PauseManager : MonoBehaviour
{
    // Ekranda çıkacak "PAUSE" yazısını buraya sürükleyeceğiz
    public GameObject pauseYazisi; 
    
    // Oyunun durup durmadığını takip eden değişken
    private bool oyunDurduMu = false;

    void Start()
    {
        // Oyun başladığında Pause yazısı gizli olsun
        if (pauseYazisi != null)
            pauseYazisi.SetActive(false);
    }

    void Update()
    {
        // ESC tuşuna basıldığını kontrol et
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (oyunDurduMu)
            {
                OyunuDevamEttir();
            }
            else
            {
                OyunuDurdur();
            }
        }
    }

    void OyunuDurdur()
    {
        pauseYazisi.SetActive(true); // Yazıyı ekranda göster
        Time.timeScale = 0f;         // OYUN ZAMANINI DURDUR (Her şey donar)
        oyunDurduMu = true;
    }

    void OyunuDevamEttir()
    {
        pauseYazisi.SetActive(false); // Yazıyı gizle
        Time.timeScale = 1f;          // Zamanı tekrar normal hıza al
        oyunDurduMu = false;
    }
}