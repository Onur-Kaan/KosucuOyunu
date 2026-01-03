using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    public Transform player;  // Takip edilecek oyuncu 
    Vector3 aradakiMesafe;    // Kamera ile oyuncu arasındaki sabit fark

    void Start()
    {
        // Oyun başlarken: Kamera ile Oyuncu arasındaki mesafeyi hesapla ve hafızaya al.
        // Böylece kamera ne çok yaklaşır ne de uzaklaşır.
        aradakiMesafe = transform.position - player.position;
    }

    void LateUpdate()
    {
        // LateUpdate: Oyuncu hareketini bitirdikten hemen sonra çalışır (Daha pürüzsüz görüntü için).
        // Kameranın yeni pozisyonu = Oyuncunun o anki pozisyonu + Başlangıçtaki mesafe.
        transform.position = player.position + aradakiMesafe;
    }
}