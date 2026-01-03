using UnityEngine;

public class PlayerCollision : MonoBehaviour
{
    public PlayerMovement movementScript;
    public Rigidbody rb;

    // Sürekli kontrol eden döngü (Düşme kontrolü burada)
    void Update()
    {
        // Eğer topun Yüksekliği (Y) -2'nin altına inerse
        // VE oyun hala bitmediyse (hareket scripti açıksa)
        if (transform.position.y < -2f && movementScript.enabled == true)
        {
            Debug.Log("GAME OVER - AŞAĞI DÜŞTÜN");

            // Hareketi durdur
            movementScript.enabled = false;

            // Düşerken top havada donmasın diye isKinematic'i açmıyoruz, 
            // böylece top aşağı süzülmeye devam ederken menü açılır.

            // GameManager'daki bitiş ekranını aç
            FindFirstObjectByType<GameManager>().OyunuBitir();
        }
    }

    
    void OnCollisionEnter(Collision collisionInfo)
    {
        if (collisionInfo.collider.tag == "Engel")
        {
            Debug.Log("GAME OVER - ÇARPTIN");

            // Hareketi durdur
            movementScript.enabled = false;
            
            // Çarpınca fiziksel olarak donsun
            rb.isKinematic = true;

            // GameManager'daki bitiş ekranını aç
            FindFirstObjectByType<GameManager>().OyunuBitir();
        }
    }
}