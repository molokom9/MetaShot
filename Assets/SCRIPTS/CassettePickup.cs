using UnityEngine;

public class CassettePickup : MonoBehaviour
{
    [Tooltip("Номер кассеты от 1 до 10 (уникальный для каждой)")]
    public int cassetteNumber = 1;

    [Header("=== ЗВУК ===")]
    public AudioClip pickupSound;
    [Range(0f, 1f)] public float pickupVolume = 1f;

    void Start()
    {
        if (cassetteNumber <= 0)
        {
            Debug.LogError($"[CassettePickup] '{name}' имеет некорректный номер {cassetteNumber}. Поставь 1..10 в инспекторе.", this);
            return;
        }

        if (CassetteManager.Instance != null && CassetteManager.Instance.IsCollected(cassetteNumber))
            gameObject.SetActive(false);
    }

    void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        if (CassetteManager.Instance == null) return;

        if (pickupSound != null)
            AudioSource.PlayClipAtPoint(pickupSound, transform.position, pickupVolume);

        CassetteManager.Instance.Collect(cassetteNumber);
        gameObject.SetActive(false);
    }
}