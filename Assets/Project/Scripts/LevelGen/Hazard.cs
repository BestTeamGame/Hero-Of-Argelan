using UnityEngine;

// Этот класс предназначен для ловушек, в основном шипов. 
// Просто добавить проверку, если игрок наступил, то получит какой то урон
// Снизу оставил пример
public class Hazard : MonoBehaviour
{
    void OnTriggerEnter2D(Collider2D other)
    {
        //var p = other.GetComponentInParent<DungeonPlayer>();
        //if (p != null) p.Respawn();
    }
}
