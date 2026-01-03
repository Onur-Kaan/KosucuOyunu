using UnityEngine;

public class PlayerMovement : MonoBehaviour
{
    // Java'daki "public" değişkenler gibi.
    // Bunları Unity panelinden değiştirebileceğiz (Hız ayarı).
    public float ileriHiz = 10.0f;
    public float yanHiz = 10.0f;

    public float donmeHizi = 300f; // Topun dönme hızı

    // Update: Java'daki while(true) gibi sürekli çalışır.
    void Update()
    {
        // Neden? Çünkü top dönünce yönü şaşırmasın, hep dünyanın ilerisine gitsin diye.
        transform.Translate(Vector3.forward * ileriHiz * Time.deltaTime, Space.World);

        // 2. KLAVYE KONTROLÜ (Sağ - Sol)
        // A-D veya Yön tuşlarına basınca -1 ile 1 arası değer gelir.
        float yatayGiris = Input.GetAxis("Horizontal");

        // Karakteri sağa/sola kaydır (Buna da Space.World ekledik ki yön şaşmasın)
        transform.Translate(Vector3.right * yatayGiris * yanHiz * Time.deltaTime, Space.World);

        // --- 3. YUVARLANMA EFEKTİ (YENİ) ---
        // Topu X ekseninde (öne doğru) fırıl fırıl döndürüyoruz
        transform.Rotate(donmeHizi * Time.deltaTime, 0, 0);
    }
}