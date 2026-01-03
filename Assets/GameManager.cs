using UnityEngine;

using UnityEngine.SceneManagement; // Sahne değiştirmek (Restart) için gerekli kütüphane



public class GameManager : MonoBehaviour

{

    public GameObject gameOverPanel; // Siyah "Oyun Bitti" ekranı



    void Start()

    {

        // Oyun başlarken o siyah ekranı otomatik gizle (Senin elle kapatmana gerek kalmaz)

        if (gameOverPanel != null)

        {

            gameOverPanel.SetActive(false);

        }

    }



    public void OyunuBitir()

    {

        // Eğer panel bağlıysa aç

        if (gameOverPanel != null)

        {

            gameOverPanel.SetActive(true);

            Debug.Log("Oyun Bitti! Panel Açıldı.");

        }

    }



    public void YenidenBaslat()

    {

        // Sahneyi baştan yükle (Restart atar)

        SceneManager.LoadScene(SceneManager.GetActiveScene().name);

    }

}