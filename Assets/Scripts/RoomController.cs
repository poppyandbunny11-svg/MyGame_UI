using UnityEngine;
using Photon.Pun;
using Photon.Realtime;
using TMPro;
using UnityEngine.UI;
using ExitGames.Client.Photon;

public class RoomController : MonoBehaviourPunCallbacks
{
    [Header("UI Elements")]
    public TMP_InputField roomCodeInputField; // ช่องกรอกรหัสห้อง (เพื่อนพิมพ์จอย)
    public TextMeshProUGUI roomCodeStatusText; // ข้อความแสดงรหัสห้องเมื่อสร้างเสร็จ

    [Header("Buttons")]
    public Button actionButton;                // ปุ่มหลัก (ที่จะสลับระหว่างคำว่า "สร้างห้อง" กับ "ยุบห้อง")
    private TextMeshProUGUI actionButtonText;  // ข้อความบนปุ่มหลัก
    public Button joinButton;                  // ปุ่มกดเข้าร่วมห้องของเพื่อน

    [Header("Game Play Panels")]
    public GameObject chooseLevelButton;       // ปุ่ม Choose Level (= DifficultyButton) — เฉพาะหัวห้องเท่านั้นที่มีสิทธิ์เห็น/กด

    [Header("Lobby")]
    [Tooltip("ลาก CharacterDisplay_Btn (ปุ่มตัวละครกลางจอ เปิด SkinSelection_Popup) มาใส่ที่นี่")]
    public GameObject characterDisplayButton;  // จะถูกปิดอัตโนมัติทุกครั้งที่อยู่ในห้อง (สร้าง/จอยห้องแล้ว)

    // 🎯 คีย์ที่ใช้เก็บโหมดการเล่นไว้ใน PlayerPrefs (ต้องตรงกับที่ตั้งไว้ใน Scene 0)
    private const string PlayModeKey = "PlayMode";

    // 🎯 ฟังก์ชันเล็ก ๆ ผูกกับปุ่มใน Scene 0 (เรียกก่อน/คู่กับ LoadScene)
    public void SetOfflineMode() => PlayerPrefs.SetString(PlayModeKey, "offline");
    public void SetOnlineMode() => PlayerPrefs.SetString(PlayModeKey, "online");

    void Start()
    {
        // ==========================================
        // 🟢 1. เช็กก่อนเลยว่าผู้เล่นมาจากโหมด "ออฟไลน์" หรือไม่
        // ==========================================
        // ถ้าเป็นออฟไลน์: ไม่ต้องมีระบบห้อง Photon โผล่มาให้เห็น/ทำงานเลย
        // (กันปุ่มสร้างห้อง/เข้าร่วมห้อง ไปบังหรือไปยุ่งกับปุ่มเลือกความยากในเมนูออฟไลน์)
        string playMode = PlayerPrefs.GetString(PlayModeKey, "offline");

        if (playMode == "offline")
        {
            if (roomCodeInputField != null) roomCodeInputField.gameObject.SetActive(false);
            if (actionButton != null) actionButton.gameObject.SetActive(false);
            if (joinButton != null) joinButton.gameObject.SetActive(false);
            if (roomCodeStatusText != null) roomCodeStatusText.gameObject.SetActive(false);

            // 🎯 สำคัญ: โหมดออฟไลน์ "ห้ามแตะ" chooseLevelButton เด็ดขาด
            // ปล่อยให้ DifficultyManager ของมันเองคุมการเปิด/ปิดปุ่มเอง ไม่ต้องมายุ่งจาก RoomController
            Debug.Log("[RoomController] ตรวจพบโหมดออฟไลน์ -> ปิดระบบห้อง Photon ทั้งหมด ไม่ยุ่งกับปุ่มเลือกความยาก");
            return; // ออกจาก Start() เลย ไม่ต้องไปสมัคร Listener ของปุ่ม Photon ต่อ
        }

        // ==========================================
        // 🌐 2. ถ้าไม่ใช่ออฟไลน์ (= โหมดออนไลน์) ให้รันระบบห้องตามปกติ
        // ==========================================
        if (actionButton != null)
        {
            actionButtonText = actionButton.GetComponentInChildren<TextMeshProUGUI>();
            actionButton.onClick.RemoveAllListeners();
            actionButton.onClick.AddListener(OnClickMainActionButton);
        }

        if (joinButton != null)
        {
            joinButton.onClick.RemoveAllListeners();
            joinButton.onClick.AddListener(OnClickJoinRoom);
        }

        // เริ่มเกม: เซ็ตสถานะให้พร้อมสร้างหรือจอยห้อง
        UpdateUIState(PhotonNetwork.InRoom);
    }

    // 🎯 ฟังก์ชันจัดการเมื่อกดปุ่มหลัก (สร้างห้อง / ยุบห้อง)
    public void OnClickMainActionButton()
    {
        // เคสที่ 1: ถ้าไม่ได้อยู่ในห้อง -> กดเพื่อ "สร้างห้อง"
        if (!PhotonNetwork.InRoom)
        {
            string randomCode = Random.Range(1000, 9999).ToString();
            RoomOptions roomOptions = new RoomOptions { MaxPlayers = 4, IsVisible = false };

            Debug.Log($"กำลังสร้างห้องรหัส: {randomCode}");
            PhotonNetwork.CreateRoom(randomCode, roomOptions);
        }
        // เคสที่ 2: ถ้าอยู่ในห้องแล้ว -> กดเพื่อ "ยุบห้อง/ออกจากห้อง"
        else
        {
            Debug.Log("กำลังออกจากห้อง/ยุบห้อง...");
            PhotonNetwork.LeaveRoom();
        }
    }

    // 🎯 ฟังก์ชันสำหรับเพื่อนกดเข้าร่วมห้อง
    public void OnClickJoinRoom()
    {
        if (roomCodeInputField == null || string.IsNullOrEmpty(roomCodeInputField.text.Trim())) return;

        PhotonNetwork.JoinRoom(roomCodeInputField.text.Trim());
    }

    // ==========================================
    // 🌐 Photon Callbacks (ระบบตอบรับจากเซิร์ฟเวอร์)
    // ==========================================

    // เมื่อสร้างห้องหรือจอยห้องสำเร็จ
    public override void OnJoinedRoom()
    {
        Debug.Log($"เข้าห้องสำเร็จ: {PhotonNetwork.CurrentRoom.Name}");

        // 🌐 เปิด AutomaticallySyncScene กลับมาทุกครั้งที่เข้าห้อง
        // (อาจถูกปิดไปตอนที่กดกลับ lobby ระหว่างเกม เพื่อกันการบังคับโหลด scene)
        PhotonNetwork.AutomaticallySyncScene = true;

        // 🌐 ล้าง flag "กำลังตัดสินใจ" ที่อาจค้างจากรอบก่อน กันเข้าห้องใหม่แล้วเครื่องอื่นคิดว่าเรายังตัดสินใจไม่เสร็จ
        Hashtable clearProps = new Hashtable { { GameManager2D.PropIsDeciding, false } };
        PhotonNetwork.LocalPlayer.SetCustomProperties(clearProps);

        UpdateUIState(true);

        // 🎯 ส่งสกินที่ใส่อยู่ตอนนี้ (ในเครื่องตัวเอง) ให้ทุกคนในห้องรู้ทันที
        // เพื่อให้หน้า Lobby ของทุกคนเห็นตัวละครของเราถูกต้องตั้งแต่เข้าห้องมา
        string equippedSkin = PlayerPrefs.GetString("EquippedSkin", "skin_default");
        ExitGames.Client.Photon.Hashtable myProps = new ExitGames.Client.Photon.Hashtable
        {
            { LobbyPlayerListUI.PlayerPropSkin, equippedSkin }
        };
        PhotonNetwork.LocalPlayer.SetCustomProperties(myProps);

        // 🌐 บอก Firebase ว่าตอนนี้เราอยู่ห้องไหน เพื่อให้เพื่อนเห็นและกดเชิญ/เข้าร่วมได้
        if (FirebaseManager.Instance != null && FirebaseManager.Instance.IsReady)
        {
            _ = FirebaseManager.Instance.UpdateCurrentRoom(PhotonNetwork.CurrentRoom.Name);
        }
    }

    // เมื่อกดออกจากห้องสำเร็จ (รวมถึงกรณีถูกหัวห้อง kick ออกมาด้วย)
    public override void OnLeftRoom()
    {
        Debug.Log("ออกจากห้องเรียบร้อยแล้ว");
        UpdateUIState(false);

        // 🌐 ล้างสถานะห้องใน Firebase ด้วย เพื่อไม่ให้เพื่อนเห็นเราค้างอยู่ในห้องที่ออกไปแล้ว
        if (FirebaseManager.Instance != null && FirebaseManager.Instance.IsReady)
        {
            _ = FirebaseManager.Instance.UpdateCurrentRoom("");
        }
    }

    // 🎯 ถ้าหัวห้องคนเดิมออกจากห้องไป ระบบจะเลื่อนคนถัดไปเป็นหัวห้องอัตโนมัติ
    // ต้องรีเฟรชปุ่มเลือกด่านใหม่ตามสิทธิ์หัวห้องคนล่าสุดด้วย
    public override void OnMasterClientSwitched(Player newMasterClient)
    {
        if (chooseLevelButton != null) chooseLevelButton.SetActive(PhotonNetwork.IsMasterClient);
    }

    // 🎯 กรณีกดจอยห้องแล้วไม่สำเร็จ (เช่น รหัสห้องผิด, ห้องเต็ม 4 คนแล้ว, ห้องถูกยุบไปแล้ว)
    public override void OnJoinRoomFailed(short returnCode, string message)
    {
        Debug.LogWarning($"[RoomController] เข้าร่วมห้องไม่สำเร็จ: {message}");

        if (roomCodeStatusText != null)
        {
            roomCodeStatusText.gameObject.SetActive(true);
            roomCodeStatusText.text = "เข้าห้องไม่สำเร็จ (ห้องเต็มหรือไม่พบห้อง)";
        }
    }

    // ==========================================
    // 🎨 ฟังก์ชันสลับการแสดงผล UI อัตโนมัติ
    // ==========================================
    private void UpdateUIState(bool isInRoom)
    {
        // 🎯 ปิดปุ่มตัวละครกลางจอ (CharacterDisplay_Btn) ทุกครั้งที่อยู่ในห้อง
        // เพราะตอนอยู่ในห้องแล้ว ต้องใช้การ์ดของตัวเองใน Lobby (PlayerLobbyEntry) แตะเพื่อเปลี่ยนสกินแทน
        // พอออกจากห้อง/ยังไม่เข้าห้อง ให้ปุ่มนี้กลับมาโชว์เหมือนเดิม
        if (characterDisplayButton != null) characterDisplayButton.SetActive(!isInRoom);

        if (isInRoom)
        {
            // สเต็ปตอน "เข้าห้องแล้ว"
            if (roomCodeInputField != null) roomCodeInputField.gameObject.SetActive(false); // ซ่อนช่องกรอก
            if (joinButton != null) joinButton.gameObject.SetActive(false);                 // ซ่อนปุ่มจอย

            if (roomCodeStatusText != null)
            {
                roomCodeStatusText.gameObject.SetActive(true);
                roomCodeStatusText.text = "ROOM CODE: " + PhotonNetwork.CurrentRoom.Name;   // โชว์รหัสห้องแทน
            }

            if (actionButtonText != null) actionButtonText.text = "ยุบห้อง";               // เปลี่ยนข้อความปุ่ม

            // 🎯 หัวใจของฟีเจอร์ที่ขอ: เปิดปุ่มเลือกด่านให้ "เฉพาะหัวห้อง (Master Client)" เท่านั้น
            // คนที่จอยเข้ามาทีหลัง (ไม่ใช่ Master Client) จะไม่เห็น/กดปุ่มนี้ไม่ได้เลย
            if (chooseLevelButton != null) chooseLevelButton.SetActive(PhotonNetwork.IsMasterClient);
        }
        else
        {
            // สเต็ปตอน "ปกติ/ยังไม่เข้าห้อง" หรือกด "ยุบห้อง" ออกมา
            if (roomCodeInputField != null) roomCodeInputField.gameObject.SetActive(true);  // เปิดช่องกรอกคืนมา
            if (joinButton != null) joinButton.gameObject.SetActive(true);                  // เปิดปุ่มจอยคืนมา
            if (roomCodeStatusText != null) roomCodeStatusText.gameObject.SetActive(false); // ซ่อนข้อความรหัสห้อง

            if (actionButtonText != null) actionButtonText.text = "สร้างห้อง";              // เปลี่ยนข้อความกลับ

            if (chooseLevelButton != null) chooseLevelButton.SetActive(false);              // ปิดปุ่มเลือกด่านไว้ก่อน (ยังไม่เข้าห้อง)
        }
    }
}