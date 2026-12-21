using UnityEngine;

public class ZombieCorpseCleaner : MonoBehaviour
{
    [Tooltip("Через сколько секунд после появления/смерти удалить этот объект")]
    public float destroyDelay = 5f;

    void Start()
    {
        // Удаляем объект через заданное время
        Destroy(gameObject, destroyDelay);
    }
}