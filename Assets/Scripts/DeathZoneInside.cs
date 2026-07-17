using UnityEngine;

public class DeathZoneInside : MonoBehaviour
{
    private Collider2D zoneCollider;
    private GameManager2D gameManager;

    void Start()
    {
        zoneCollider = GetComponent<Collider2D>();
        gameManager = FindObjectOfType<GameManager2D>();
    }

    void FixedUpdate()
    {
        if (zoneCollider == null) return;

        if (PlayerPositionChecker.LocalInstance == null) return;

        GameObject player = PlayerPositionChecker.LocalInstance.gameObject;
        if (player == null || !player.activeInHierarchy) return;

        if (gameManager != null && gameManager.isHandlingDeath) return;

        Collider2D playerCollider = player.GetComponent<Collider2D>();
        if (playerCollider == null) return;

        Bounds zoneBounds = zoneCollider.bounds;
        Bounds playerBounds = playerCollider.bounds;

        bool isFullyInside = zoneBounds.Contains(playerBounds.min) && zoneBounds.Contains(playerBounds.max);

        if (isFullyInside)
        {
            TriggerGameOver();
        }
    }

    private void TriggerGameOver()
    {
        Debug.Log($"[DeathZone] ผู้เล่นหลุดเข้าไปทั้งก้อนใน {gameObject.name}! Game Over!");

        if (gameManager != null)
        {
            gameManager.OnPlayerDie();
        }
        else
        {
            gameManager = FindObjectOfType<GameManager2D>();
            if (gameManager != null)
            {
                gameManager.OnPlayerDie();
            }
            else
            {
                Debug.LogError("หา GameManager2D ในฉากไม่เจอครับ! อย่าลืมเช็กว่ามี GameManager2D อยู่ในซีนไหม");
            }
        }
    }
}
