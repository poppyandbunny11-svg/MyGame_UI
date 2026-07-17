using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Photon.Pun;
using Photon.Realtime;
using ExitGames.Client.Photon;

// 🎯 ติดสคริปต์นี้กับ Object ใดก็ได้ในฉาก "Menu offline" (เช่น Object เดียวกับ RoomController ก็ได้)
public class ReadyManager : MonoBehaviourPunCallbacks
{
    [Header("ปุ่ม Ready (สร้างใหม่ต่างหาก โชว์เฉพาะ \"ลูกห้อง\" เท่านั้น หัวห้องจะไม่เห็นปุ่มนี้)")]
    public GameObject readyButtonObject;   // ลาก Object ปุ่ม Ready มาใส่ (ตัวที่จะ SetActive)
    public Button readyButton;             // ลาก Component Button ของปุ่มเดียวกันมาใส่
    public TMP_Text readyButtonLabel;      // ลาก Text บนปุ่ม Ready มาใส่

    [Header("ปุ่มเริ่มเกมของหัวห้อง (ลาก Object เดียวกับ chooseLevelButton/DifficultyButton ใน RoomController)")]
    public GameObject hostStartButtonObject;

    [Header("ข้อความบอกสถานะรอผู้เล่น (ไม่บังคับ ใส่หรือไม่ใส่ก็ได้)")]
    public TMP_Text waitingStatusText;     // เช่นจะโชว์ "รอผู้เล่นพร้อม (1/2)"

    // 🎯 คีย์ Custom Property ของผู้เล่น ใช้เก็บว่า "พร้อมแล้วหรือยัง"
    public const string PlayerPropReady = "ready";

    private bool isReady = false;

    void Start()
    {
        if (readyButton != null)
        {
            readyButton.onClick.RemoveAllListeners();
            readyButton.onClick.AddListener(ToggleReady);
        }

        // 🌐 ถ้ากลับมาจากเกมโดยไม่ได้ออกจากห้อง (LeaveGameAlone) OnJoinedRoom จะไม่ถูกเรียก
        // ต้อง reset ready ที่นี่ด้วยเพื่อกัน ready เก่าค้างจากรอบที่แล้ว
        if (PhotonNetwork.InRoom)
        {
            ResetLocalReadyState();
            ClearReadyProperty();
        }

        Refresh();
    }

    public override void OnEnable()
    {
        base.OnEnable();
        Refresh();
    }

    public override void OnJoinedRoom()
    {
        // 🌐 รีเซ็ต ready state ทุกครั้งที่เข้าห้อง (รวมถึงตอนกลับมาจากเกม)
        // กันเคสที่ ready = true ค้างมาจากรอบก่อน ทำให้หัวห้องเห็นว่าทุกคน ready แล้วโดยไม่รอ
        ResetLocalReadyState();
        ClearReadyProperty();
        Refresh();
    }

    public override void OnLeftRoom()
    {
        ResetLocalReadyState();
    }

    public override void OnPlayerEnteredRoom(Player newPlayer) => Refresh();
    public override void OnPlayerLeftRoom(Player otherPlayer) => Refresh();
    public override void OnMasterClientSwitched(Player newMasterClient) => Refresh();
    public override void OnPlayerPropertiesUpdate(Player targetPlayer, Hashtable changedProps) => Refresh();

    public void ToggleReady()
    {
        isReady = !isReady;
        Hashtable props = new Hashtable { { PlayerPropReady, isReady } };
        PhotonNetwork.LocalPlayer.SetCustomProperties(props);
        UpdateReadyButtonVisual();
    }

    private void UpdateReadyButtonVisual()
    {
        if (readyButtonLabel != null)
            readyButtonLabel.text = isReady ? "พร้อมแล้ว!!" : "กดพร้อม";
    }

    private void ResetLocalReadyState()
    {
        isReady = false;
        UpdateReadyButtonVisual();
    }

    /// <summary>ล้าง ready property ที่ Photon เก็บไว้ กันค่าเก่าค้างจากรอบก่อน</summary>
    private void ClearReadyProperty()
    {
        if (!PhotonNetwork.IsConnectedAndReady) return;
        Hashtable props = new Hashtable { { PlayerPropReady, false } };
        PhotonNetwork.LocalPlayer.SetCustomProperties(props);
    }

    public void Refresh()
    {
        if (!PhotonNetwork.InRoom) return;

        bool isMaster = PhotonNetwork.IsMasterClient;
        if (readyButtonObject != null) readyButtonObject.SetActive(!isMaster);

        if (!isMaster)
        {
            UpdateReadyButtonVisual();
            return;
        }

        int totalOthers = 0;
        int readyOthers = 0;

        foreach (Player p in PhotonNetwork.CurrentRoom.Players.Values)
        {
            if (p.IsMasterClient) continue;
            totalOthers++;

            bool playerReady = false;
            if (p.CustomProperties != null && p.CustomProperties.TryGetValue(PlayerPropReady, out object readyObj))
                playerReady = (bool)readyObj;

            if (playerReady) readyOthers++;
        }

        // ถ้าอยู่คนเดียว → เริ่มได้เลย (solo play)
        // ถ้ามีคนอื่น → ต้องให้ทุกคน ready ก่อน
        bool allReady = (totalOthers == 0) || (readyOthers >= totalOthers);

        if (hostStartButtonObject != null)
        {
            Button startBtn = hostStartButtonObject.GetComponent<Button>();
            if (startBtn != null) startBtn.interactable = allReady;
        }

        if (waitingStatusText != null)
        {
            if (totalOthers == 0)
                waitingStatusText.text = ""; // คนเดียว กดเริ่มได้เลย
            else
                waitingStatusText.text = allReady ? "" : $"รอผู้เล่นพร้อม ({readyOthers}/{totalOthers})";
        }
    }
}