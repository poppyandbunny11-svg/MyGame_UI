using UnityEngine;
using System.Collections.Generic;
using TMPro;
using UnityEngine.Tilemaps;
using UnityEngine.SceneManagement;
using Photon.Pun;
using Photon.Realtime;
using ExitGames.Client.Photon;

public class GameManager2D : MonoBehaviourPunCallbacks
{
    [Header("คลังโจทย์หลัก")]
    public QuestionData easyBank;
    public QuestionData mediumBank;
    public QuestionData hardBank;
    private QuestionData selectedBank;
    private List<Question> chosenQuestions = new List<Question>();

    [Header("UI & World Elements")]
    public TMP_Text questionTextUI;
    public Tilemap tilemapRoom1;
    public Tilemap tilemapRoom2;
    public Tilemap tilemapRoom3;
    public GameObject answerSlotPrefab;

    [Header("จุดเกิดประจำห้อง (Room Spawn Points)")]
    public Transform spawnPointRoom1;
    public Transform spawnPointRoom2;
    public Transform spawnPointRoom3;

    [Header("จุดเกิดเพิ่มเติมสำหรับผู้เล่นคนที่ 2-4 (เรียงตาม ActorNumber)")]
    [Tooltip("ลากจุดเกิดสำรองสำหรับผู้เล่นคนที่ 2,3,4 ใส่ที่นี่ (index 0=คนที่2, 1=คนที่3, 2=คนที่4)")]
    public Transform[] extraSpawnPointsRoom1;
    [Tooltip("จุดเกิดสำรองห้อง 2 แบบเดียวกับห้อง 1 — ถ้าไม่ใส่ไว้ ผู้เล่นที่ชุบพร้อมกันในห้องนี้จะซ้อนทับกัน")]
    public Transform[] extraSpawnPointsRoom2;
    [Tooltip("จุดเกิดสำรองห้อง 3 แบบเดียวกับห้อง 1 — ถ้าไม่ใส่ไว้ ผู้เล่นที่ชุบพร้อมกันในห้องนี้จะซ้อนทับกัน")]
    public Transform[] extraSpawnPointsRoom3;

    private List<AnswerSlot2D> slotsRoom1 = new List<AnswerSlot2D>();
    private List<AnswerSlot2D> slotsRoom2 = new List<AnswerSlot2D>();
    private List<AnswerSlot2D> slotsRoom3 = new List<AnswerSlot2D>();

    private int currentRoom = 1;
    private bool hasSkinRevived = false;
    public bool isHandlingDeath = false;

    [Header("ระบบตรวจเช็กผู้เล่น")]
    public PlayerPositionChecker playerChecker;

    [Header("UI Pop-up ผลลัพธ์")]
    public GameObject losePopup;
    public GameObject winPopup;
    public TMP_Text winMessageText;

    [Header("UI ระบบ Spectator (ดูคนอื่นเล่นหลังตาย)")]
    [Tooltip("Panel ที่แสดงตอนดูคนอื่นเล่น (มีปุ่มลูกศรซ้าย-ขวา และชื่อคนเล่น)")]
    public GameObject spectatorPanel;
    [Tooltip("Text แสดงชื่อคนที่กำลังดูอยู่ (อยู่กลาง-บน)")]
    public TMP_Text spectatorNameText;

    [Header("UI ที่ต้องซ่อนระหว่าง Spectator Mode")]
    [Tooltip("ลากปุ่ม Item 1, 2, 3 และปุ่ม Finish และ FixedJoystick มาใส่ที่นี่")]
    public GameObject[] uiHideOnSpectate;

    [Header("สคริปต์เวลานับถอยหลัง")]
    public CountdownTimer countdownTimer;
    [Tooltip("ลากสคริปต์ StartCoundown จากฉากมาใส่ที่นี่ เพื่อนับถอยหลัง 3-2-1 ตอนชุบชีวิต")]
    public StartCoundown startCoundown;

    [Header("Turret Rooms Control")]
    public GameObject[] turretRooms;

    private GameObject localPlayerInstance;

    private bool isSpectating = false;
    private int gameSeed = 0; // seed สำหรับ deterministic shuffle ใน UpdateRoomQuiz
    private List<GameObject> alivePlayers = new List<GameObject>();
    private int spectateIndex = 0;
    private Camera mainCamera;

    // 🌐 ระบบ Pending Revive — ชุบชีวิตแบบรอเงื่อนไข
    private bool hasPendingRevive = false;
    private int pendingReviveRoom = 1; // ห้องที่ตายอยู่ตอนกด confirm revive

    void Start()
    {
        SpawnLocalPlayer();
        StartCoroutine(InitializeGameRoutine());
    }

    private System.Collections.IEnumerator InitializeGameRoutine()
    {
        bool isOnlineRoom = PhotonNetwork.IsConnectedAndReady && PhotonNetwork.InRoom;
        string savedDifficulty = "easy";

        if (isOnlineRoom)
        {
            float waited = 0f;
            const float timeout = 3f;
            object diffObj = null;
            object seedObj = null;

            while (waited < timeout)
            {
                bool hasDiff = PhotonNetwork.CurrentRoom.CustomProperties.TryGetValue(DifficultyManager.RoomPropDifficulty, out diffObj);
                bool hasSeed = PhotonNetwork.CurrentRoom.CustomProperties.TryGetValue(DifficultyManager.RoomPropSeed, out seedObj);
                if (hasDiff && hasSeed) break;

                waited += Time.deltaTime;
                yield return null;
            }

            if (diffObj != null && seedObj != null)
            {
                savedDifficulty = (string)diffObj;
                int seed = (int)seedObj;
                gameSeed = seed; // เก็บไว้ใช้ใน UpdateRoomQuiz
                Random.InitState(seed);
                Debug.Log($"[GameManager2D] (ออนไลน์) อ่านค่าจากห้อง -> ความยาก: {savedDifficulty} | seed: {seed}");
            }
            else
            {
                Debug.LogError("[GameManager2D] (ออนไลน์) รอ Room Properties นานเกินไป ไม่เจอค่า diff/seed! " +
                    "ผู้เล่นเครื่องนี้จะได้โจทย์คนละชุดกับเพื่อน เช็กว่าหัวห้องกด StartGame() ก่อนเข้าฉากหรือยัง");
                savedDifficulty = PlayerPrefs.GetString("SelectedDifficulty", "easy");
            }
        }
        else
        {
            savedDifficulty = PlayerPrefs.GetString("SelectedDifficulty", "easy");
            Debug.Log($"[GameManager2D] (ออฟไลน์) อ่านค่าจาก PlayerPrefs -> ความยาก: {savedDifficulty}");
        }

        switch (savedDifficulty)
        {
            case "easy": selectedBank = easyBank; break;
            case "medium": selectedBank = mediumBank; break;
            case "hard": selectedBank = hardBank; break;
            default: selectedBank = easyBank; break;
        }

        PickThreeRandomQuestions();
        CreateSlotsForRoom(tilemapRoom1, slotsRoom1);
        CreateSlotsForRoom(tilemapRoom2, slotsRoom2);
        CreateSlotsForRoom(tilemapRoom3, slotsRoom3);

        currentRoom = 1;
        UpdateRoomQuiz();
        StartTimerForCurrentRoom();
        UpdateTurretRooms(0);

        // 🌐 เช็กทุก 1 วิ ว่าทีมตายหมดหรือยัง (เพื่อ trigger pending revive)
        InvokeRepeating(nameof(CheckAllPlayersDead), 2f, 1f);
    }

    void SpawnLocalPlayer()
    {
        const string playerPrefabName = "Player base Variant";
        Vector3 spawnPos = GetSpawnPositionForMe();

        bool isOnlineRoom = PhotonNetwork.IsConnectedAndReady && PhotonNetwork.InRoom;

        if (isOnlineRoom)
        {
            localPlayerInstance = PhotonNetwork.Instantiate(playerPrefabName, spawnPos, Quaternion.identity);
            Debug.Log("[GameManager2D] (ออนไลน์) สร้างตัวละครผ่าน PhotonNetwork.Instantiate เรียบร้อย");
        }
        else
        {
            GameObject prefab = Resources.Load<GameObject>(playerPrefabName);
            if (prefab == null)
            {
                Debug.LogError($"[ERROR] หา Prefab '{playerPrefabName}' ใน Resources ไม่เจอ! เช็กว่าไฟล์อยู่ที่ Assets/Resources/{playerPrefabName}.prefab");
                return;
            }
            localPlayerInstance = Instantiate(prefab, spawnPos, Quaternion.identity);
            Debug.Log("[GameManager2D] (ออฟไลน์) สร้างตัวละครแบบ local เรียบร้อย");
        }
    }

    private Move GetLocalPlayerMove()
    {
        Move[] allMoves = FindObjectsOfType<Move>();
        foreach (Move m in allMoves)
        {
            if (m.IsLocalPlayer()) return m;
        }
        return null;
    }

    private Vector3 GetSpawnPositionForMe()
    {
        bool isOnline = PhotonNetwork.IsConnectedAndReady && PhotonNetwork.InRoom;
        int actorNumber = isOnline ? PhotonNetwork.LocalPlayer.ActorNumber : 1;
        return GetSpawnPositionForRoom(1, actorNumber);
    }

    /// <summary>
    /// เลือกจุดเกิดของห้องที่ระบุ ตาม ActorNumber ของผู้เล่น
    /// เพื่อกันผู้เล่นหลายคนเกิด/ชุบพร้อมกันแล้วซ้อนทับตำแหน่งเดียวกัน
    /// </summary>
    private Vector3 GetSpawnPositionForRoom(int room, int actorNumber)
    {
        Transform basePoint = room == 1 ? spawnPointRoom1
                             : room == 2 ? spawnPointRoom2
                             : spawnPointRoom3;

        Transform[] extraPoints = room == 1 ? extraSpawnPointsRoom1
                                 : room == 2 ? extraSpawnPointsRoom2
                                 : extraSpawnPointsRoom3;

        Vector3 basePos = basePoint != null ? basePoint.position : Vector3.zero;

        if (actorNumber <= 1) return basePos;

        int extraIndex = actorNumber - 2;
        if (extraPoints != null && extraIndex < extraPoints.Length && extraPoints[extraIndex] != null)
        {
            return extraPoints[extraIndex].position;
        }

        return basePos + new Vector3((actorNumber - 1) * 1.5f, 0f, 0f);
    }

    public void EnterSpectatorMode()
    {
        if (losePopup != null) losePopup.SetActive(false);

        // ซ่อน timer ทันทีที่ตายไม่ว่าจะมีเพื่อนให้ดูหรือไม่ก็ตาม
        if (countdownTimer != null) countdownTimer.gameObject.SetActive(false);

        RefreshAlivePlayers();

        if (alivePlayers.Count == 0)
        {
            if (hasPendingRevive)
            {
                if (IsAnyoneStillDeciding())
                {
                    Debug.Log("[PendingRevive] ไม่มีเพื่อนเหลือ แต่มีคนกำลังตัดสินใจ → รอก่อน");
                }
                else
                {
                    Debug.Log("[PendingRevive] ไม่มีเพื่อนเหลือ → ชุบทันทีที่ห้องเดิม");
                    TriggerPendingRevive(pendingReviveRoom, false);
                }
            }
            else
            {
                Debug.Log("[Spectator] ไม่มีผู้เล่นที่ยังเล่นอยู่แล้ว → กลับหน้าเมนู");
                LeaveGameAlone();
            }
            return;
        }

        isSpectating = true;
        spectateIndex = 0;
        mainCamera = Camera.main;

        // ซ่อน UI ที่ไม่จำเป็นระหว่าง spectate (item, finish, joystick)
        if (uiHideOnSpectate != null)
            foreach (var ui in uiHideOnSpectate)
                if (ui != null) ui.SetActive(false);

        if (spectatorPanel != null) spectatorPanel.SetActive(true);
        UpdateSpectatorTarget();
    }

    public void SpectatorNext()
    {
        RefreshAlivePlayers();
        if (alivePlayers.Count == 0)
        {
            if (hasPendingRevive)
            {
                if (!IsAnyoneStillDeciding()) TriggerPendingRevive(pendingReviveRoom, false);
            }
            else LeaveGameAlone();
            return;
        }
        spectateIndex = (spectateIndex + 1) % alivePlayers.Count;
        UpdateSpectatorTarget();
    }

    public void SpectatorPrev()
    {
        RefreshAlivePlayers();
        if (alivePlayers.Count == 0)
        {
            if (hasPendingRevive)
            {
                if (!IsAnyoneStillDeciding()) TriggerPendingRevive(pendingReviveRoom, false);
            }
            else LeaveGameAlone();
            return;
        }
        spectateIndex = (spectateIndex - 1 + alivePlayers.Count) % alivePlayers.Count;
        UpdateSpectatorTarget();
    }

    private void RefreshAlivePlayers()
    {
        alivePlayers.Clear();
        Move[] allMoves = FindObjectsOfType<Move>();
        foreach (Move m in allMoves)
        {
            // 🔑 ต้องกรอง activeSelf ด้วย ไม่งั้นตัวละครที่ตายแล้ว (inactive) จะยังอยู่ในลิสต์
            // ทำให้ camera พยายามดูตัวที่ตายซ้ำไปเรื่อยๆ เป็น infinite loop
            if (!m.IsLocalPlayer() && m.gameObject.activeSelf)
                alivePlayers.Add(m.gameObject);
        }
    }



    private void UpdateSpectatorTarget()
    {
        if (alivePlayers.Count == 0) return;
        if (spectateIndex >= alivePlayers.Count) spectateIndex = 0;

        GameObject target = alivePlayers[spectateIndex];

        Camearafollow camFollow = null;
        if (mainCamera != null) camFollow = mainCamera.GetComponent<Camearafollow>();
        if (camFollow == null)
        {
            foreach (Camera c in FindObjectsOfType<Camera>())
            {
                camFollow = c.GetComponent<Camearafollow>();
                if (camFollow != null) { mainCamera = c; break; }
            }
        }

        if (camFollow != null) camFollow.SetSpectatorTarget(target.transform);
        else Debug.LogError("[Spectator] หา Camearafollow บน Camera ไม่เจอ!");

        // 🌐 อ่าน timer ของผู้เล่นที่กำลังดูจาก CustomProperties แล้วโชว์บน UI
        if (countdownTimer != null)
        {
            PhotonView pv = target.GetComponent<PhotonView>();
            if (pv != null && pv.Owner != null &&
                pv.Owner.CustomProperties.TryGetValue(CountdownTimer.PropTimerKey, out object timerObj))
            {
                countdownTimer.gameObject.SetActive(true);
                countdownTimer.SetDisplayValue((float)timerObj);
            }
        }

        if (spectatorNameText != null)
        {
            PhotonView pv = target.GetComponent<PhotonView>();
            string playerName = (pv != null && pv.Owner != null) ? pv.Owner.NickName : target.name;
            spectatorNameText.text = playerName;
        }
    }

    /// <summary>
    /// เรียกจาก InGameItemController.ExecuteRevive() หลังหักยาออกแล้ว
    /// แทนที่จะ RestartCurrentRoomWithNewPuzzle() ทันที → เข้า spectator mode รอเงื่อนไขแทน
    /// </summary>
    public void ConfirmReviveAndSpectate()
    {
        hasPendingRevive = true;
        pendingReviveRoom = currentRoom;

        Debug.Log($"[PendingRevive] บันทึกสิทธิ์ชุบชีวิตไว้แล้ว (ห้อง {pendingReviveRoom})");

        // ✅ ซ่อนตัวละครแบบ synchronous ทันที ก่อนที่จะ reset isHandlingDeath
        if (localPlayerInstance != null)
        {
            localPlayerInstance.SetActive(false);
            Move moveScript = localPlayerInstance.GetComponent<Move>();
            if (moveScript != null)
                moveScript.SendHideRPC();
        }

        isHandlingDeath = false;

        // 🌐 ตัดสินใจเสร็จแล้ว (เลือกชุบ) → เคลียร์ flag ให้เครื่องอื่นรู้ว่าไม่ต้องรอเราอีกต่อไป
        SetDecidingFlag(false);

        if (losePopup != null) losePopup.SetActive(false);
        InGameItemController ic = FindObjectOfType<InGameItemController>();
        if (ic != null && ic.revivePopupPanel != null)
            ic.revivePopupPanel.SetActive(false);

        EnterSpectatorMode();
    }

    /// <summary>
    /// เช็กว่าผู้เล่นออนไลน์ทุกคนที่ยังอยู่ใน room ตายหมดแล้วหรือไม่
    /// ถ้าตายหมด → ให้คนที่มี pending revive เกิดใหม่ที่ห้องเดิม
    /// </summary>
    private void CheckAllPlayersDead()
    {
        if (!hasPendingRevive) return;

        bool isOnline = PhotonNetwork.IsConnectedAndReady && PhotonNetwork.InRoom;

        if (!isOnline)
        {
            // ออฟไลน์ไม่มีเพื่อน → ชุบทันทีที่ห้องเดิม
            Debug.Log("[PendingRevive] ออฟไลน์ → ชุบทันทีที่ห้องเดิม");
            TriggerPendingRevive(pendingReviveRoom, false);
            return;
        }

        // 🌐 ถ้ามีใครยังตัดสินใจไม่เสร็จ (popup ชุบชีวิตของเขาเปิดอยู่) ให้รอก่อน
        // ป้องกันชุบก่อนเวลาตอนคนสุดท้ายยังไม่ได้ตัดสินใจว่าจะใช้สิทธิ์ชุบของตัวเองหรือไม่
        if (IsAnyoneStillDeciding())
        {
            Debug.Log("[PendingRevive] มีผู้เล่นกำลังตัดสินใจอยู่ → รอก่อน");
            return;
        }

        // ออนไลน์: นับตัวละครเพื่อนที่ยังมีชีวิตอยู่
        Move[] allMoves = FindObjectsOfType<Move>();
        int aliveCount = 0;
        foreach (Move m in allMoves)
        {
            if (!m.IsLocalPlayer() && m.gameObject.activeSelf)
                aliveCount++;
        }

        if (aliveCount == 0)
        {
            Debug.Log("[PendingRevive] ทีมตายหมดแล้ว! เกิดใหม่ที่ห้องเดิม");
            TriggerPendingRevive(pendingReviveRoom, false);
        }
    }

    /// <summary>
    /// เพื่อนผ่านห้องไปได้ → คนที่รอ pending revive จะเกิดที่ห้องหน้าด้วย
    /// ถูกเรียกจาก PlayerMovedToNextRoom() ทุกครั้งที่มีคนผ่านห้อง
    /// </summary>
    private void CheckReviveOnRoomClear(int roomJustCleared)
    {
        if (!hasPendingRevive) return;
        if (pendingReviveRoom != roomJustCleared) return; // ตายคนละห้องกัน ไม่นับ

        int nextRoom = roomJustCleared + 1;
        if (nextRoom > 3) return; // ห้องสุดท้ายแล้ว ไม่มีห้องหน้าให้เกิด

        Debug.Log($"[PendingRevive] เพื่อนผ่านห้อง {roomJustCleared}! เกิดใหม่ที่ห้อง {nextRoom}");
        TriggerPendingRevive(nextRoom, true);
    }

    /// <summary>เกิดใหม่จริง ๆ</summary>
    private bool isReviving = false; // กัน TriggerPendingRevive ถูกเรียกซ้ำพร้อมกัน

    private void TriggerPendingRevive(int spawnRoom, bool movedToNextRoom)
    {
        // ⛔ กันเรียกซ้ำ: CheckAllPlayersDead, SpectatorNext, EnterSpectatorMode
        // อาจเรียก TriggerPendingRevive ได้ในเฟรมเดียวกัน
        if (isReviving) return;
        isReviving = true;
        hasPendingRevive = false;

        isSpectating = false;
        if (spectatorPanel != null) spectatorPanel.SetActive(false);
        // คืน UI ที่ซ่อนไปตอน spectate กลับมา
        if (uiHideOnSpectate != null)
            foreach (var ui in uiHideOnSpectate)
                if (ui != null) ui.SetActive(true);
        // timer จะเปิดใน StartTimerForCurrentRoom() ซึ่ง reset ก่อน SetActive เสมอ

        bool isOnline = PhotonNetwork.IsConnectedAndReady && PhotonNetwork.InRoom;
        int actorNumber = isOnline ? PhotonNetwork.LocalPlayer.ActorNumber : 1;
        Vector3 spawnPos = GetSpawnPositionForRoom(spawnRoom, actorNumber);

        if (localPlayerInstance != null)
        {
            Move moveScript = localPlayerInstance.GetComponent<Move>();
            if (moveScript != null)
                moveScript.SendReviveRPC();
            else
                localPlayerInstance.SetActive(true);

            localPlayerInstance.transform.position = spawnPos;
        }

        currentRoom = spawnRoom;

        if (movedToNextRoom)
        {
            // สร้าง slot ใหม่สำหรับห้องที่จะเกิด
            if (spawnRoom == 2) CreateSlotsForRoom(tilemapRoom2, slotsRoom2);
            else if (spawnRoom == 3) CreateSlotsForRoom(tilemapRoom3, slotsRoom3);
            UpdateTurretRooms(currentRoom - 1);
        }

        // ✅ เรียก UpdateRoomQuiz และ StartTimerForCurrentRoom เสมอ ไม่ว่าจะเกิดห้องเดิมหรือห้องใหม่
        UpdateRoomQuiz();
        StartTimerForCurrentRoom();

        StartCoroutine(ReviveGracePeriod(1f));

        // นับถอยหลัง 3-2-1 ล็อกการขยับก่อนให้เล่นได้
        if (startCoundown != null)
            startCoundown.StartCountdown();

        Camearafollow cam = Camera.main != null ? Camera.main.GetComponent<Camearafollow>() : null;
        if (cam == null)
        {
            foreach (Camera c in FindObjectsOfType<Camera>())
            {
                cam = c.GetComponent<Camearafollow>();
                if (cam != null) break;
            }
        }
        if (cam != null) cam.SetSpectatorTarget(null);

        isReviving = false;
        Debug.Log($"[PendingRevive] เกิดใหม่ที่ห้อง {spawnRoom} เรียบร้อย!");
    }

    /// <summary>
    /// ล็อกระบบตายไว้ชั่วคราวหลังชุบชีวิต เพื่อป้องกันการถูกจับตายซ้ำทันทีในเฟรมถัดไป
    /// </summary>
    private System.Collections.IEnumerator ReviveGracePeriod(float seconds)
    {
        isHandlingDeath = true;
        // WaitForSecondsRealtime ไม่ขึ้นกับ timeScale (ป้องกันการถอยหลังหลังชุบ)
        yield return new WaitForSecondsRealtime(seconds);
        isHandlingDeath = false;
    }

    public void LeaveGameAlone()
    {
        isSpectating = false;
        if (spectatorPanel != null) spectatorPanel.SetActive(false);

        bool isOnline = PhotonNetwork.IsConnectedAndReady && PhotonNetwork.InRoom;

        if (isOnline)
        {
            // 1. ลบตัวละครของเราออกจาก Photon network ก่อน
            //    ไม่งั้นเพื่อนที่ยังเล่นอยู่จะยังเห็นตัวละครของเราค้างอยู่ในด่าน
            if (localPlayerInstance != null)
            {
                PhotonView pv = localPlayerInstance.GetComponent<PhotonView>();
                if (pv != null && pv.IsMine)
                    PhotonNetwork.Destroy(localPlayerInstance);
                else
                    localPlayerInstance.SetActive(false);
                localPlayerInstance = null;
            }

            // 2. ปิด AutomaticallySyncScene ชั่วคราว กันไม่ให้การโหลด scene ของเรา
            //    บังคับเพื่อนที่ยังเล่นอยู่ให้โหลดตาม
            //    (แทนที่ SetMasterClient ซึ่งทำให้ตำแหน่งหัวห้องย้ายไปโดยไม่จำเป็น)
            PhotonNetwork.AutomaticallySyncScene = false;
        }

        SceneManager.LoadScene("Menu offline");
    }

    public override void OnLeftRoom()
    {
        // เปิด AutomaticallySyncScene กลับมาเมื่อออกจากห้องจริง ๆ
        PhotonNetwork.AutomaticallySyncScene = true;
        SceneManager.LoadScene("Menu offline");
    }

    public void StartTimerForCurrentRoom()
    {
        if (countdownTimer == null) return;
        // reset ก่อน SetActive เสมอ เพื่อกัน Update() ไม่ให้เห็น remainingTime <= 0
        float startSeconds = countdownTimer.startMinutes * 60 + countdownTimer.startSeconds;
        countdownTimer.ResetAndStartTimer(startSeconds);
        countdownTimer.gameObject.SetActive(true);
    }

    public void OnTimerExpired()
    {
        // 🌐 กัน: ระหว่าง revive grace period, ระหว่าง spectating, หรือระหว่าง handling death
        if (isHandlingDeath) return;
        if (isSpectating) return;
        if (localPlayerInstance == null || !localPlayerInstance.activeSelf) return;

        PlayerPositionChecker checker = playerChecker != null ? playerChecker : PlayerPositionChecker.LocalInstance;
        if (checker == null) return;

        bool standingOnCorrect = checker.CheckIfStandingOnCorrect();

        if (standingOnCorrect)
        {
            if (currentRoom == 3)
            {
                Debug.Log("ยินดีด้วย! ตอบถูกในห้องสุดท้าย ชนะการเล่น!");

                int rewardCoins = 0;
                string savedDifficulty = PlayerPrefs.GetString("SelectedDifficulty", "easy");
                string currentSceneName = SceneManager.GetActiveScene().name;

                if (savedDifficulty == "easy")
                {
                    if (currentSceneName == "Game1") rewardCoins = 10;
                    else if (currentSceneName == "Game2") rewardCoins = 15;
                    else if (currentSceneName == "Game3") rewardCoins = 20;
                }
                else if (savedDifficulty == "medium")
                {
                    if (currentSceneName == "Game1") rewardCoins = 15;
                    else if (currentSceneName == "Game2") rewardCoins = 20;
                    else if (currentSceneName == "Game3") rewardCoins = 25;
                }
                else if (savedDifficulty == "hard")
                {
                    if (currentSceneName == "Game1") rewardCoins = 20;
                    else if (currentSceneName == "Game2") rewardCoins = 25;
                    else if (currentSceneName == "Game3") rewardCoins = 30;
                }

                if (CoinManager.Instance != null)
                {
                    CoinManager.Instance.AddCoins(rewardCoins);
                }

                if (winPopup != null) winPopup.SetActive(true);
                if (winMessageText != null)
                {
                    winMessageText.text = $"ยินดีด้วยคุณผ่านแล้ว\nได้รับ {rewardCoins} เหรียญ!";
                }
            }
            else
            {
                Debug.Log("คำตอบถูกต้อง! กำแพงเปิดออกแล้ว ให้ผู้เล่นเดินไปสัมผัสประตูวาร์ปข้ามห้อง");
                if (CoinManager.Instance != null)
                {
                    CoinManager.Instance.AddCoins(10);
                }

                if (CoinRewardNotifier.Instance != null)
                {
                    CoinRewardNotifier.Instance.ShowReward(10);
                }
            }
        }
        else
        {
            Debug.Log("หมดเวลาหรือตอบผิด! ส่งสัญญาณเข้าระบบตรวจสอบการตาย...");
            OnPlayerDie();
        }
    }

    // ==========================================
    // 🌐 ระบบรอทุกคนแตะกำแพงก่อนย้ายห้อง
    // ==========================================
    private int roomAdvanceReadyCount = 0;
    private Vector3 pendingAdvanceDest;

    /// <summary>เรียกจาก RoomTransition ตอนผู้เล่นแตะกำแพง</summary>
    public void RequestRoomAdvance(Vector3 destination)
    {
        pendingAdvanceDest = destination;
        Move localMove = GetLocalPlayerMove();
        if (localMove != null)
        {
            bool isOnline = PhotonNetwork.IsConnectedAndReady && PhotonNetwork.InRoom;
            int actor = isOnline ? PhotonNetwork.LocalPlayer.ActorNumber : 0;
            localMove.SendRoomAdvanceReadyRPC(currentRoom, actor, destination.x, destination.y, destination.z);
        }
    }

    /// <summary>เรียกจาก Move.RPC_RoomAdvanceReady ทุกเครื่อง</summary>
    public void OnRoomAdvanceReady(int roomFrom, int actorNumber, Vector3 dest)
    {
        // กันนับรอบเก่าที่ผ่านมาแล้ว
        if (roomFrom != currentRoom) return;

        roomAdvanceReadyCount++;
        pendingAdvanceDest = dest;

        int aliveCount = CountAlivePlayersForAdvance();
        Debug.Log($"[RoomAdvance] ผู้เล่น {actorNumber} พร้อม ({roomAdvanceReadyCount}/{aliveCount})");

        if (roomAdvanceReadyCount >= aliveCount && aliveCount > 0)
        {
            roomAdvanceReadyCount = 0;
            // วาร์ปตัวละครของเครื่องนี้ไปห้องถัดไป
            RoomTransition rt = FindObjectOfType<RoomTransition>();
            if (rt != null) rt.ExecuteTransitionLocally();
        }
    }

    private int CountAlivePlayersForAdvance()
    {
        bool isOnline = PhotonNetwork.IsConnectedAndReady && PhotonNetwork.InRoom;
        if (!isOnline) return 1;
        int count = 0;
        foreach (Move m in FindObjectsOfType<Move>())
            if (m.gameObject.activeSelf) count++;
        return Mathf.Max(count, 1);
    }

    public void PlayerMovedToNextRoom()
    {
        if (currentRoom < 3)
        {
            int roomJustCleared = currentRoom;
            currentRoom++;
            UpdateRoomQuiz();
            StartTimerForCurrentRoom();
            UpdateTurretRooms(currentRoom - 1);

            // 🌐 แจ้งเครื่องของเราเองก่อน (กรณีเราเองมี pending revive)
            CheckReviveOnRoomClear(roomJustCleared);

            // 🌐 broadcast ให้ทุกเครื่องรู้ว่าห้องนี้ถูกผ่านไปแล้ว
            // เครื่องของคนที่รอชุบอยู่จะได้รับ RPC นี้แล้วเรียก CheckReviveOnRoomClear เอง
            Move localMove = GetLocalPlayerMove();
            if (localMove != null)
                localMove.SendRoomClearedRPC(roomJustCleared);

            Debug.Log($"[ระบบ] ย้ายเข้าสู่ห้องที่ {currentRoom} เรียบร้อย");
        }
    }

    /// <summary>ถูกเรียกจาก RPC เมื่อเพื่อนในเครื่องอื่นผ่านห้อง</summary>
    public void OnRoomClearedByOtherPlayer(int roomNumber)
    {
        Debug.Log($"[RPC] เพื่อนผ่านห้อง {roomNumber}");
        CheckReviveOnRoomClear(roomNumber);

        // 🌐 อัปเดต quiz ให้ spectator ที่ไม่มี pending revive ด้วย
        // ไม่งั้น spectator จะเห็น slot เปล่าตอนกล้องตาม B ไปห้องใหม่
        if (!hasPendingRevive && isSpectating)
        {
            int nextRoom = roomNumber + 1;
            if (nextRoom >= 1 && nextRoom <= 3)
            {
                currentRoom = nextRoom;
                if (nextRoom == 2) CreateSlotsForRoom(tilemapRoom2, slotsRoom2);
                else if (nextRoom == 3) CreateSlotsForRoom(tilemapRoom3, slotsRoom3);
                UpdateRoomQuiz();
            }
        }
    }

    public void UpdateTurretRooms(int currentRoomIndex)
    {
        if (turretRooms == null || turretRooms.Length == 0) return;

        for (int i = 0; i < turretRooms.Length; i++)
        {
            if (turretRooms[i] != null)
            {
                turretRooms[i].SetActive(i == currentRoomIndex);
            }
        }
        Debug.Log($"[GameManager] สลับระบบป้อมปืนไปที่ห้องห้องที่: {currentRoomIndex + 1}");
    }

    public void OnPlayerDie()
    {
        if (isHandlingDeath) return;
        isHandlingDeath = true;

        // ซ่อนตัวละครทันที แล้วค่อย broadcast ให้เครื่องอื่นรู้
        if (localPlayerInstance != null)
        {
            localPlayerInstance.SetActive(false);
            Move moveScript = localPlayerInstance.GetComponent<Move>();
            if (moveScript != null)
                moveScript.SendHideRPC();
        }

        // 🌐 บอกทุกเครื่องว่า "เรายังตัดสินใจไม่เสร็จ" (อาจกำลังดูป๊อปอัปชุบชีวิตอยู่)
        // ป้องกัน CheckAllPlayersDead บนเครื่องอื่นเข้าใจผิดว่าทีมตายหมดแล้วทั้งที่คนสุดท้ายยังไม่ตัดสินใจ
        SetDecidingFlag(true);

        Debug.Log("[GameManager] ตัวละครตายลงแล้ว กำลังตรวจสอบพลังสกินและไอเทมช่วยเหลือ...");

        string currentSkinID = PlayerPrefs.GetString("EquippedSkin", "skin_default");

        if (currentSkinID == "character4" && !hasSkinRevived)
        {
            InGameItemController itemController = FindObjectOfType<InGameItemController>();
            if (itemController != null && itemController.revivePopupPanel != null)
            {
                Debug.Log("[Skin Ability] สกินชุบชีวิตทำงาน! เปิดหน้าต่างป๊อปอัปชุบชีวิต");
                itemController.revivePopupPanel.SetActive(true);
                return;
            }
        }

        InGameItemController itemControllerCheck = FindObjectOfType<InGameItemController>();
        if (itemControllerCheck != null)
        {
            bool hasRevivePotion = itemControllerCheck.CheckAndTriggerRevive();
            if (hasRevivePotion) return; // ยังรอผู้เล่นตัดสินใจอยู่ (popup เปิดอยู่) — ไม่เคลียร์ flag ตรงนี้
        }

        // ไม่มีของช่วยเลย = ตัดสินใจจบแล้ว (ตายจริง ไม่มีสิทธิ์ชุบ)
        // flag จะถูกเคลียร์ให้อัตโนมัติใน ShowGameOverPanel()
        ShowGameOverPanel();
    }

    /// <summary>
    /// ตั้งค่า/ล้าง flag "กำลังตัดสินใจ" ผ่าน Photon CustomProperties ให้ทุกเครื่องเห็น
    /// เรียก true ตอนเริ่มตาย (อาจมี popup ให้เลือก), false ตอนตัดสินใจเสร็จแล้ว
    /// (ทั้งกรณีกดชุบสำเร็จ หรือกรณีไม่มีของช่วยเลยต้อง game over)
    /// </summary>
    public void SetDecidingFlag(bool isDeciding)
    {
        bool isOnline = PhotonNetwork.IsConnectedAndReady && PhotonNetwork.InRoom;
        if (!isOnline) return;

        Hashtable props = new Hashtable { { PropIsDeciding, isDeciding } };
        PhotonNetwork.LocalPlayer.SetCustomProperties(props);
    }

    public const string PropIsDeciding = "isDeciding";

    /// <summary>เช็กว่ามีใครในห้องกำลัง "ตัดสินใจ" (popup เปิดอยู่) ค้างอยู่หรือไม่</summary>
    private bool IsAnyoneStillDeciding()
    {
        foreach (Photon.Realtime.Player p in PhotonNetwork.CurrentRoom.Players.Values)
        {
            if (p.CustomProperties != null &&
                p.CustomProperties.TryGetValue(PropIsDeciding, out object val) &&
                (bool)val)
            {
                return true;
            }
        }
        return false;
    }

    public void RestartCurrentRoomWithNewPuzzle()
    {
        Move player = GetLocalPlayerMove();
        if (player != null)
        {
            bool isOnline = PhotonNetwork.IsConnectedAndReady && PhotonNetwork.InRoom;
            int actorNumber = isOnline ? PhotonNetwork.LocalPlayer.ActorNumber : 1;
            Vector3 spawnPos = GetSpawnPositionForRoom(currentRoom, actorNumber);
            player.transform.position = spawnPos;
            Debug.Log($"[GameManager] วาร์ปผู้เล่นกลับจุดเกิดห้องที่ {currentRoom}");

            player.ResetSpeed();
            player.ResetGhostMode();
        }

        PickThreeRandomQuestions();
        UpdateRoomQuiz();

        if (countdownTimer != null)
        {
            countdownTimer.gameObject.SetActive(false);
            countdownTimer.gameObject.SetActive(true);
            StartTimerForCurrentRoom();
        }

        StartCoroutine(ReviveGracePeriod(1f));

        Debug.Log($"[GameManager] ชุบชีวิตสำเร็จ! รีเซ็ตระบบห้องที่ {currentRoom} ใหม่เรียบร้อย เวลาเริ่มเดินแล้ว");
    }

    public void UseSkinReviveSlot()
    {
        hasSkinRevived = true;
    }

    public void UnlockDeathHandling()
    {
        isHandlingDeath = false;
    }

    public bool GetHasSkinRevived()
    {
        return hasSkinRevived;
    }

    public void ShowGameOverPanel()
    {
        // 🌐 ไม่ว่าจะมาจากทางไหน (ตายตรง ๆ ไม่มีของช่วย, กด "ไม่ใช้" ปฏิเสธการชุบ)
        // ถือว่าตัดสินใจจบแล้ว → เคลียร์ flag ให้เครื่องอื่นรู้ว่าไม่ต้องรอเราอีกต่อไป
        SetDecidingFlag(false);

        if (losePopup != null) losePopup.SetActive(true);

        if (localPlayerInstance != null)
            localPlayerInstance.SetActive(false);
    }

    void PickThreeRandomQuestions()
    {
        if (selectedBank == null || selectedBank.questionList == null || selectedBank.questionList.Length < 3)
        {
            Debug.LogError("คลังโจทย์ไม่มีข้อมูล หรือมีโจทย์ไม่ถึง 3 ข้อ! กรุณาเช็กใน Inspector");
            return;
        }

        List<Question> pool = new List<Question>(selectedBank.questionList);
        chosenQuestions.Clear();

        for (int i = 0; i < 3; i++)
        {
            int randomIndex = Random.Range(0, pool.Count);
            chosenQuestions.Add(pool[randomIndex]);
            pool.RemoveAt(randomIndex);
        }
    }

    void CreateSlotsForRoom(Tilemap targetTilemap, List<AnswerSlot2D> slotList)
    {
        if (targetTilemap == null || answerSlotPrefab == null) return;

        // ทำลาย slot เก่าก่อนสร้างใหม่ ไม่งั้นจะมี duplicate objects ค้างอยู่ในฉาก
        foreach (AnswerSlot2D old in slotList)
        {
            if (old != null) Destroy(old.gameObject);
        }
        slotList.Clear();

        foreach (var pos in targetTilemap.cellBounds.allPositionsWithin)
        {
            if (targetTilemap.HasTile(pos))
            {
                Vector3 worldPos = targetTilemap.CellToWorld(pos) + new Vector3(1f, 1f, 0f);
                GameObject newSlot = Instantiate(answerSlotPrefab, worldPos, Quaternion.identity, targetTilemap.transform);
                AnswerSlot2D slotScript = newSlot.GetComponent<AnswerSlot2D>();
                if (slotScript != null)
                {
                    slotList.Add(slotScript);
                }
            }
        }
    }

    void UpdateRoomQuiz()
    {
        if (chosenQuestions.Count < currentRoom || questionTextUI == null) return;

        Question currentQuestion = chosenQuestions[currentRoom - 1];
        questionTextUI.text = currentQuestion.questionText;

        List<AnswerSlot2D> activeSlots = null;
        if (currentRoom == 1) activeSlots = slotsRoom1;
        else if (currentRoom == 2) activeSlots = slotsRoom2;
        else if (currentRoom == 3) activeSlots = slotsRoom3;

        if (activeSlots == null || activeSlots.Count == 0) return;

        List<int> tempAnswers = new List<int>();
        int correctCount = Mathf.Min(9, activeSlots.Count);
        for (int i = 0; i < correctCount; i++) tempAnswers.Add(currentQuestion.correctAnswer);

        int wrongCount = activeSlots.Count - correctCount;
        for (int i = 0; i < wrongCount; i++)
        {
            int wrongValue = currentQuestion.wrongAnswers[i % currentQuestion.wrongAnswers.Length];
            tempAnswers.Add(wrongValue);
        }

        // 🌐 ใช้ System.Random แทน Unity.Random เพื่อ shuffle แบบ deterministic
        // ทุกเครื่องจะได้ตำแหน่งคำตอบเหมือนกันสำหรับห้องเดียวกัน ไม่ว่า Random state จะต่างกันแค่ไหน
        // key = gameSeed * 31 + currentRoom (ห้องละ seed ต่างกัน)
        var sysRng = new System.Random(gameSeed * 31 + currentRoom);
        for (int i = tempAnswers.Count - 1; i > 0; i--)
        {
            int j = sysRng.Next(0, i + 1);
            int tmp = tempAnswers[i];
            tempAnswers[i] = tempAnswers[j];
            tempAnswers[j] = tmp;
        }

        for (int i = 0; i < activeSlots.Count; i++)
        {
            bool isCorrect = (tempAnswers[i] == currentQuestion.correctAnswer);
            activeSlots[i].SetAnswer(tempAnswers[i], isCorrect);
        }

        // 🌐 รีเซ็ตสถานะปุ่ม Finish (ล้าง icon เหนือหัว + ตัวนับ) ทุกครั้งที่ขึ้นห้องใหม่
        TimerButton tb = FindObjectOfType<TimerButton>();
        if (tb != null) tb.ResetReadyState();
    }
}