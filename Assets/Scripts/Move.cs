using UnityEngine;
using Photon.Pun;
using Photon.Realtime;

public class Move : MonoBehaviour
{
    [Header("--- ตั้งค่าความเร็วตัวละคร ---")]
    [Tooltip("ความเร็วปกติของตัวละครเริ่มต้น")]
    public float normalSpeed = 5f;

    // ตัวแปรภายในที่จะใช้ส่งไปคำนวณการเคลื่อนที่จริง
    private float currentSpeed;

    [Header("--- UI / Sprite Elements ---")]
    public FixedJoystick joystick;

    public SpriteRenderer characterSpriteRenderer;
    private Animator anim;

    [Header("ระบบทะลุกระสุน")]
    private bool isGhostMode = false;

    // 🌐 ตัวแปรสำหรับระบบ Multiplayer
    private PhotonView pv;
    private bool isLocalPlayer = true;

    void Awake()
    {
        // 🌐 1. เช็กก่อนว่านี่คือตัวเราเองหรือตัวของเพื่อน
        pv = GetComponent<PhotonView>();
        anim = GetComponentInChildren<Animator>();

        if (characterSpriteRenderer == null)
        {
            characterSpriteRenderer = GetComponentInChildren<SpriteRenderer>();
        }
        // ⚠️ Prefab ตอนนี้มี PhotonView ติดมาด้วยตลอด (จำเป็นสำหรับโหมดออนไลน์)
        // แต่ตอนเล่นออฟไลน์ไม่ได้เชื่อมต่อ Photon เลย -> pv.IsMine จะคืนค่า false เสมอ (ผิด!)
        // ต้องเช็กก่อนว่ากำลังต่อ Photon และอยู่ในห้องจริงหรือไม่ ถ้าไม่ใช่ ให้ถือว่าเป็นตัวเราเองเสมอ
        bool isOnline = PhotonNetwork.IsConnectedAndReady && PhotonNetwork.InRoom;
        isLocalPlayer = (pv == null) || !isOnline || pv.IsMine;

        // 🕹️ จอย (FixedJoystick) อยู่บน Canvas ของฉาก ไม่ใช่ส่วนหนึ่งของตัว Prefab ผู้เล่น
        // ตอนนี้ตัวละครถูก Instantiate ขึ้นมาตอนรันไทม์ จึงต้องหาเองตอนเริ่มเกม
        if (isLocalPlayer && joystick == null)
        {
            joystick = FindObjectOfType<FixedJoystick>();
            if (joystick == null)
            {
                Debug.LogError("[ERROR] หา FixedJoystick ในฉากไม่เจอ! เช็กว่ามี Joystick UI อยู่ใน Canvas ของฉากนี้");
            }
        }

        currentSpeed = normalSpeed;

        // 1. ระบุ Layer ของผู้เล่นและกระสุน
        int playerLayer = LayerMask.NameToLayer("character");
        int bulletLayer = LayerMask.NameToLayer("Bullet");

        if (playerLayer == -1)
        {
            Debug.LogError("[ERROR] ไม่เจอ Layer ชื่อ 'character' - สร้าง Layer นี้ใน Inspector (Edit > Project Settings > Tags and Layers)");
        }
        if (bulletLayer == -1)
        {
            Debug.LogError("[ERROR] ไม่เจอ Layer ชื่อ 'Bullet' - สร้าง Layer นี้ใน Inspector (Edit > Project Settings > Tags and Layers)");
        }

        // 🟢 รีเซ็ตให้กลับมาชนกันก่อนเป็นค่าเริ่มต้น
        if (isLocalPlayer && playerLayer != -1 && bulletLayer != -1)
        {
            Physics2D.IgnoreLayerCollision(playerLayer, bulletLayer, false);
        }

        // 2. ดึงข้อมูลสกินปัจจุบัน
        string currentSkinID;
        if (isLocalPlayer)
        {
            currentSkinID = PlayerPrefs.GetString("EquippedSkin", "skin_default");
        }
        else
        {
            currentSkinID = "skin_default";
            if (pv != null && pv.Owner != null && pv.Owner.CustomProperties != null &&
                pv.Owner.CustomProperties.TryGetValue(LobbyPlayerListUI.PlayerPropSkin, out object skinObj))
            {
                currentSkinID = (string)skinObj;
            }
            Debug.Log($"[Skin Loading] ตัวละครนี้เป็นของเพื่อน ({(pv != null && pv.Owner != null ? pv.Owner.NickName : "?")}) ใช้สกิน: {currentSkinID}");
        }

        Sprite loadedSkinSprite = Resources.Load<Sprite>("Skins/" + currentSkinID);

        Debug.Log($"[Skin Loading] พยายามโหลดสกิน: Skins/{currentSkinID}");

        if (characterSpriteRenderer == null)
        {
            Debug.LogError("[ERROR] characterSpriteRenderer ไม่ได้ Assign! ลากวัตถุตัวละครลูก (มี SpriteRenderer) เข้าไปในช่อง Inspector!");
        }

        if (loadedSkinSprite == null)
        {
            Debug.LogError($"[ERROR] ไม่สามารถโหลด Sprite จาก: Resources/Skins/{currentSkinID} - เช็กชื่อไฟล์หรือ path ให้ถูกต้อง!");
        }

        if (loadedSkinSprite != null && characterSpriteRenderer != null)
        {
            characterSpriteRenderer.sprite = loadedSkinSprite;
            Debug.Log($"[Skin Loaded] ✅ เปลี่ยนสกินเป็น {currentSkinID} สำเร็จ!");
        }

        // ==========================================
        // 🟢 ระบบเช็กพลังพิเศษของแต่ละสกิน
        // ⚠️ ทำเฉพาะตัวเราเอง
        // ==========================================
        if (!isLocalPlayer) return;

        if (currentSkinID == "character2")
        {
            currentSpeed = normalSpeed * 1.5f;
            Debug.Log($"[Skin Ability] เปิดใช้งานพลังสกินนักวิ่ง! ความเร็วเพิ่มจาก {normalSpeed} เป็น {currentSpeed}");
        }
        else if (currentSkinID == "character3")
        {
            if (playerLayer != -1 && bulletLayer != -1)
            {
                Physics2D.IgnoreLayerCollision(playerLayer, bulletLayer, true);
                isGhostMode = true;
                Debug.Log("[Skin Ability] เปิดใช้งานพลังวิญญาณ! กระสุนจะวิ่งผ่านตัวตลอดเวลา");
            }
            else
            {
                Debug.LogError("[ERROR] ไม่สามารถเปิด Ghost Mode - Layer 'Player' หรือ 'Bullet' ไม่ถูกต้อง!");
            }
        }
    }

    void Update()
    {
        if (!isLocalPlayer) return;
        if (joystick == null) return;

        float horizontal = joystick.Horizontal;
        float vertical = joystick.Vertical;

        Vector3 direction = new Vector3(horizontal, vertical, 0).normalized;

        transform.position += direction * currentSpeed * Time.deltaTime;

        // Animation
        if (anim != null)
        {
            bool isRun = direction.magnitude > 0.01f;
            anim.SetBool("IsPlayerRun", isRun);
        }

        // หันซ้ายขวา
        if (characterSpriteRenderer != null)
        {
            if (horizontal > 0.1f)
            {
                characterSpriteRenderer.flipX = false;
            }
            else if (horizontal < -0.1f)
            {
                characterSpriteRenderer.flipX = true;
            }
        }
    }

    // 🌐 ฟังก์ชันสาธารณะให้ GameManager เช็กได้ว่านี่คือตัวเราเองหรือไม่
    public bool IsLocalPlayer()
    {
        return isLocalPlayer;
    }

    public void BoostSpeed(float multiplier)
    {
        if (!isLocalPlayer) return;
        currentSpeed = normalSpeed * multiplier;
        Debug.Log($"[Player] ได้รับบัฟวิ่งไว! ความเร็วปัจจุบัน: {currentSpeed}");
    }

    public void ResetSpeed()
    {
        if (!isLocalPlayer) return;
        string currentSkinID = PlayerPrefs.GetString("EquippedSkin", "skin_default");

        if (currentSkinID == "character2")
        {
            currentSpeed = normalSpeed * 1.5f;
            Debug.Log("[Player] ย้ายห้องเรียบร้อย! คืนค่าความเร็วสกินนักวิ่ง (โบนัสค้างอยู่)");
        }
        else
        {
            currentSpeed = normalSpeed;
            Debug.Log("[Player] ย้ายห้องเรียบร้อย! รีเซ็ตความเร็วกลับเป็นปกติ");
        }
    }

    public void ActivateGhostMode()
    {
        if (!isLocalPlayer) return;
        isGhostMode = true;

        int playerLayer = LayerMask.NameToLayer("character");
        int bulletLayer = LayerMask.NameToLayer("Bullet");

        if (playerLayer != -1 && bulletLayer != -1)
        {
            Physics2D.IgnoreLayerCollision(playerLayer, bulletLayer, true);
            Debug.Log("[Player] เปิดใช้งานโหมดผี! กระสุนจะวิ่งทะลุตัวละครในห้องนี้");
        }
        else
        {
            Debug.LogError("[ERROR] ไม่สามารถเปิด Ghost Mode - Layer ไม่ถูกต้อง");
        }
    }

    public void ResetGhostMode()
    {
        if (!isLocalPlayer) return;
        string currentSkinID = PlayerPrefs.GetString("EquippedSkin", "skin_default");

        if (currentSkinID == "character3") return;

        if (isGhostMode)
        {
            isGhostMode = false;

            int playerLayer = LayerMask.NameToLayer("character");
            int bulletLayer = LayerMask.NameToLayer("Bullet");

            if (playerLayer != -1 && bulletLayer != -1)
            {
                Physics2D.IgnoreLayerCollision(playerLayer, bulletLayer, false);
                Debug.Log("[Player] ย้ายห้องแล้ว! ปิดโหมดผี กลับมาชนกระสุนได้ตามปกติ");
            }
            else
            {
                Debug.LogError("[ERROR] ไม่สามารถรีเซ็ต Ghost Mode - Layer ไม่ถูกต้อง");
            }
        }
    }

    // ==========================================
    // 🌐 RPC Methods — ต้องอยู่บนสคริปต์ที่ติดกับ PhotonView ของตัวละคร
    // ==========================================

    /// <summary>
    /// ส่งสัญญาณ "พร้อม" ให้ทุกเครื่องรู้ผ่าน TimerButton
    /// เรียกจาก TimerButton.OnButtonPressed() ผ่าน PhotonView ของตัวละครนี้
    /// </summary>
    public void SendReadyRPC()
    {
        // ⚠️ ออฟไลน์: PhotonView ติดอยู่บน prefab แต่ไม่ได้ register กับ Photon
        // ห้ามเรียก pv.RPC() เด็ดขาด → เรียกตรง ๆ แทน
        bool isOnline = PhotonNetwork.IsConnectedAndReady && PhotonNetwork.InRoom;
        if (isOnline && pv != null)
            pv.RPC(nameof(RPC_PlayerReady), RpcTarget.AllBuffered, pv.OwnerActorNr);
        else
            RPC_PlayerReady(0);
    }

    [PunRPC]
    public void RPC_PlayerReady(int actorNumber)
    {
        TimerButton tb = FindObjectOfType<TimerButton>();
        if (tb != null) tb.OnRPCPlayerReady(actorNumber);
    }

    public void SendHideRPC()
    {
        bool isOnline = PhotonNetwork.IsConnectedAndReady && PhotonNetwork.InRoom;
        if (isOnline && pv != null)
            pv.RPC(nameof(RPC_HidePlayer), RpcTarget.AllBuffered);
        else
            RPC_HidePlayer();
    }

    [PunRPC]
    public void RPC_HidePlayer()
    {
        gameObject.SetActive(false);
        Debug.Log($"[RPC] ซ่อนตัวละคร {gameObject.name}");
    }

    /// <summary>
    /// ชุบชีวิตตัวละครนี้บนทุกเครื่อง
    /// ใช้ RpcTarget.All (ไม่ buffered) เพราะคนที่เข้ามาช้าจะเห็นสถานะปัจจุบันผ่าน PhotonTransformView แทน
    /// </summary>
    public void SendReviveRPC()
    {
        bool isOnline = PhotonNetwork.IsConnectedAndReady && PhotonNetwork.InRoom;
        if (isOnline && pv != null)
            pv.RPC(nameof(RPC_RevivePlayer), RpcTarget.All);
        else
            RPC_RevivePlayer();
    }

    [PunRPC]
    public void RPC_RevivePlayer()
    {
        gameObject.SetActive(true);
        Debug.Log($"[RPC] ชุบชีวิตตัวละคร {gameObject.name}");
    }

    /// <summary>แจ้งทุกเครื่องว่าห้องนี้ถูกผ่านไปแล้ว เพื่อ trigger pending revive บนเครื่องที่รออยู่</summary>
    public void SendRoomClearedRPC(int roomNumber)
    {
        bool isOnline = PhotonNetwork.IsConnectedAndReady && PhotonNetwork.InRoom;
        if (isOnline && pv != null)
            // ส่งให้เครื่องอื่น (ไม่ส่งตัวเอง เพราะ GameManager เรียก CheckReviveOnRoomClear ไปแล้ว)
            pv.RPC(nameof(RPC_RoomCleared), RpcTarget.Others, roomNumber);
        // ออฟไลน์: ไม่ต้องส่ง GameManager จัดการ local แล้ว
    }

    [PunRPC]
    public void RPC_RoomCleared(int roomNumber)
    {
        GameManager2D gm = FindObjectOfType<GameManager2D>();
        if (gm != null) gm.OnRoomClearedByOtherPlayer(roomNumber);
    }

    // ==========================================
    // 🌐 ระบบรอทุกคนแตะกำแพงก่อนย้ายห้อง
    // ==========================================
    public void SendRoomAdvanceReadyRPC(int roomFrom, int actorNumber, float x, float y, float z)
    {
        bool isOnline = PhotonNetwork.IsConnectedAndReady && PhotonNetwork.InRoom;
        if (isOnline && pv != null)
            pv.RPC(nameof(RPC_RoomAdvanceReady), RpcTarget.All, roomFrom, actorNumber, x, y, z);
        else
        {
            // ออฟไลน์: เรียกตรง ๆ
            GameManager2D gm = FindObjectOfType<GameManager2D>();
            if (gm != null) gm.OnRoomAdvanceReady(roomFrom, actorNumber, new Vector3(x, y, z));
        }
    }

    [PunRPC]
    public void RPC_RoomAdvanceReady(int roomFrom, int actorNumber, float x, float y, float z)
    {
        GameManager2D gm = FindObjectOfType<GameManager2D>();
        if (gm != null) gm.OnRoomAdvanceReady(roomFrom, actorNumber, new Vector3(x, y, z));
    }
}