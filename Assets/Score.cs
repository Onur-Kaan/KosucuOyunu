using UnityEngine;
using TMPro; // TextMeshPro kullanmak için bu kütüphane ŞART!

public class Score : MonoBehaviour
{
    public Transform player;          // Topun konumunu takip edeceğiz
    public TextMeshProUGUI scoreText; // Ekrandaki yazıyı değiştireceğiz

    void Update()
    {
        // Topun Z pozisyonunu (ileri gitme miktarını) alıyoruz.
        // "0" formatı, ondalıklı sayıları atar (Örn: 15.42 yerine 15 yazar).
        // Puanın hızlı artması için 10 ile çarptık (Her metre 10 puan!)
        
        float puan = player.position.z * 1;
        scoreText.text = puan.ToString("0"); 
    }
}