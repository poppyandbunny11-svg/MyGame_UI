using UnityEngine;
using Photon.Pun;

public class Camearafollow : MonoBehaviour
{
    [Tooltip("Player transform to follow. If empty, will try to find GameObject tagged 'Player'.")]
    public Transform player;

    [Tooltip("Smoothing speed. Set to 0 for instant follow.")]
    public float smoothSpeed = 8f;

    [System.Serializable]
    public class RoomBounds
    {
        public string roomName = "Room";
        public float minX = -10f;
        public float maxX = 10f;
    }

    [Tooltip("Define camera bounds for each room/zone.")]
    public RoomBounds[] rooms = new RoomBounds[3]
    {
        new RoomBounds { roomName = "Room 1", minX = -10f, maxX = 10f },
        new RoomBounds { roomName = "Room 2", minX = 10f, maxX = 30f },
        new RoomBounds { roomName = "Room 3", minX = 30f, maxX = 50f }
    };

    [Tooltip("Margin from a room edge before the camera will switch bounds. A higher value makes the camera change earlier.")]
    public float switchMargin = 2f;

    private Vector3 offset;
    private RoomBounds currentRoomBounds;
    private bool offsetCaptured = false;
    private Transform spectatorTarget;
    private bool isSpectating = false;
    private float spectatorNextCooldown = 0f;

    void Start()
    {
        if (player == null)
        {
            TryFindLocalPlayer();
        }

        if (player != null)
        {
            offset = transform.position - player.position;
            offsetCaptured = true;
        }
    }

    void LateUpdate()
    {
        // โหมด spectator: ใช้ spectatorTarget เป็น target หลัก
        if (isSpectating)
        {
            if (spectatorTarget == null || !spectatorTarget.gameObject.activeInHierarchy)
            {
                // cooldown 1 วิ กัน SpectatorNext ถูกเรียกทุกเฟรม (ป้องกัน infinite loop)
                spectatorNextCooldown -= Time.deltaTime;
                if (spectatorNextCooldown <= 0f)
                {
                    spectatorNextCooldown = 1f;
                    GameManager2D gm = FindObjectOfType<GameManager2D>();
                    if (gm != null) gm.SpectatorNext();
                }
                return;
            }
            spectatorNextCooldown = 0f;
            FollowTarget(spectatorTarget);
            return;
        }

        // โหมดปกติ: ตามตัวเราเอง
        if (player == null || !player.gameObject.activeInHierarchy)
        {
            TryFindLocalPlayer();
            if (player == null) return;
        }

        FollowTarget(player);
    }

    void FollowTarget(Transform target)
    {
        UpdateCurrentRoom(target);
        if (currentRoomBounds == null) return;

        // คำนวณตำแหน่ง X ที่ต้องการ (clamp ภายใน bounds ห้องปัจจุบัน)
        float desiredX = Mathf.Clamp(target.position.x, currentRoomBounds.minX, currentRoomBounds.maxX);

        Vector3 targetPos = new Vector3(desiredX, transform.position.y, transform.position.z);

        if (smoothSpeed <= 0f)
            transform.position = targetPos;
        else
            transform.position = Vector3.Lerp(transform.position, targetPos, Time.deltaTime * smoothSpeed);
    }

    void TryFindLocalPlayer()
    {
        GameObject[] candidates = GameObject.FindGameObjectsWithTag("Player");
        foreach (GameObject candidate in candidates)
        {
            Move moveScript = candidate.GetComponent<Move>();
            if (moveScript == null || moveScript.IsLocalPlayer())
            {
                player = candidate.transform;
                offsetCaptured = false;
                return;
            }
        }
    }

    public void SetSpectatorTarget(Transform target)
    {
        spectatorTarget = target;
        isSpectating = target != null;
        if (target != null)
        {
            offset = transform.position - target.position;
            offsetCaptured = true;
        }
    }

    public void SetSpectating(bool value)
    {
        isSpectating = value;
        if (!value)
        {
            spectatorTarget = null;
        }
    }

    void UpdateCurrentRoom(Transform target)
    {
        if (target == null) return;

        foreach (RoomBounds room in rooms)
        {
            float leftEdge = room.minX + switchMargin;
            float rightEdge = room.maxX - switchMargin;

            if (leftEdge > rightEdge)
            {
                leftEdge = room.minX;
                rightEdge = room.maxX;
            }

            if (target.position.x >= leftEdge && target.position.x <= rightEdge)
            {
                currentRoomBounds = room;
                return;
            }
        }
    }
}