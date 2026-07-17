using UnityEngine;

/// <summary>
/// Attach this component to a wall (or any obstacle) that should become
/// passable when the countdown timer hits zero. The script works with either
/// a 3D <see cref="Collider"/> or a 2D <see cref="Collider2D"/>, turning the
/// appropriate collider into a trigger so that the player can walk through it.
/// </summary>
public class PassableWall : MonoBehaviour
{
    [Tooltip("Reference to the timer that controls when the wall opens.")]
    public CountdownTimer countdownTimer;

    private Collider    wallCollider3D;
    private Collider2D  wallCollider2D;
    private bool        opened;
    private float       prevRemainingTime;

    void Awake()
    {
        wallCollider3D = GetComponent<Collider>();
        wallCollider2D = GetComponent<Collider2D>();

        if (wallCollider3D == null && wallCollider2D == null)
        {
            Debug.LogWarning("PassableWall requires either a Collider or Collider2D.", this);
        }
    }

    void Start()
    {
        // Initialize previous remaining time from the timer (used to detect transition >0 -> 0)
        if (countdownTimer != null)
            prevRemainingTime = countdownTimer.RemainingTime;
    }

    /// <summary>
    /// Resets the wall to its initial state: not passable, not opened.
    /// </summary>
    public void ResetWall()
    {
        opened = false;
        if (wallCollider3D != null)
            wallCollider3D.isTrigger = false;
        if (wallCollider2D != null)
            wallCollider2D.isTrigger = false;
    }

    void Update()
    {
        if (opened || countdownTimer == null)
            return;

        float current = countdownTimer.RemainingTime;

        // Open only when timer transitions from >0 to <=0 (covers countdown and button)
        if (prevRemainingTime > 0f && current <= 0f)
        {
            // turn whichever collider we have into a trigger
            if (wallCollider3D != null)
                wallCollider3D.isTrigger = true;
            if (wallCollider2D != null)
                wallCollider2D.isTrigger = true;

            opened = true;
        }

        prevRemainingTime = current;
    }
}