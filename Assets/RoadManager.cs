using UnityEngine;
using System.Collections.Generic;

public class RoadManager : MonoBehaviour
{
    public GameObject yolPrefab;
    public GameObject engelPrefab;
    public GameObject altinPrefab;
    public Transform player;

    private List<GameObject> aktifYollar = new List<GameObject>();

    float spawnZ = 0.0f;
    float yolUzunlugu = 100.0f; // Tekrar 100 yaptık (Sağlam sistem)
    int ekrandakiYolSayisi = 3; 
    
    private float seritAraligi = 0.2f; 

    void Start()
    {
        for (int i = 0; i < ekrandakiYolSayisi; i++)
        {
            YolUret(true);
        }
    }

    void Update()
    {
        // Standart ilerleme kontrolü
        if (player.position.z > spawnZ - (ekrandakiYolSayisi * yolUzunlugu))
        {
            YolUret(true);
            YolSil(); // Silme emrini ver
        }
    }

    void YolUret(bool engelOlsunMu)
    {
        GameObject yeniYol = Instantiate(yolPrefab);
        yeniYol.transform.position = Vector3.forward * spawnZ;
        
        aktifYollar.Add(yeniYol); 

        if (engelOlsunMu)
        {
            // İlk 40 metre temiz kalsın
            if (spawnZ < 40f) 
            {
                spawnZ += yolUzunlugu;
                return;
            }

            // Engelleri ve Altınları Dizme
            float[] engelKonumlari = { -40f, -30f, -20f, -10f, 0f, 10f, 20f, 30f };
            foreach (float zOffset in engelKonumlari)
            {
                int engelTipi = Random.Range(0, 2);
                if (engelTipi == 0) TekliEngelKoy(yeniYol, zOffset);
                else GecitYap(yeniYol, zOffset);
            }
        }
        spawnZ += yolUzunlugu;
    }

    void YolSil()
    {
        // Listenin en arkasındaki (en eski) yolu al
        GameObject silinecekYol = aktifYollar[0];
        
        // Listeden HEMEN çıkartıyoruz (Kodun kafası karışmasın, yeni yol üretebilsin)
        aktifYollar.RemoveAt(0); 

        Destroy(silinecekYol, 1.6f); 
    }

    void TekliEngelKoy(GameObject yol, float zOffset)
    {
        int rastgeleSerit = Random.Range(-1, 2);
        EngelOlustur(yol, rastgeleSerit, zOffset);
        int altinSeridi = (rastgeleSerit + 1) > 1 ? -1 : rastgeleSerit + 1;
        if (Random.value > 0.5f) AltinOlustur(yol, altinSeridi, zOffset);
    }

    void GecitYap(GameObject yol, float zOffset)
    {
        int guvenliSerit = Random.Range(-1, 2);
        for (int i = -1; i <= 1; i++)
        {
            if (i != guvenliSerit) EngelOlustur(yol, i, zOffset);
        }
        AltinOlustur(yol, guvenliSerit, zOffset);
    }

    void EngelOlustur(GameObject yol, int serit, float zOffset)
    {
        GameObject yeniEngel = Instantiate(engelPrefab);
        yeniEngel.transform.SetParent(yol.transform);
        yeniEngel.transform.localPosition = new Vector3(serit * seritAraligi, 1.5f, zOffset);
    }

    void AltinOlustur(GameObject yol, int serit, float zOffset)
    {
        if (altinPrefab == null) return; 
        GameObject yeniAltin = Instantiate(altinPrefab);
        yeniAltin.transform.SetParent(yol.transform);
        yeniAltin.transform.localPosition = new Vector3(serit * seritAraligi, 1.0f, zOffset);
    }
}