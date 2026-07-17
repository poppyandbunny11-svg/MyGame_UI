using UnityEngine;
using TMPro;
using Photon.Pun;
using ExitGames.Client.Photon;

public class DifficultyManager : MonoBehaviourPunCallbacks
{
    [Header("UI Elements")]
    public GameObject popupWindow;      // ลาก DifficultyPopup มาใส่
    public TMP_Text mainButtonText;     // ลาก Text ของ DifficultyButton มาใส่

    [Header("Scene System Connections")]
    [Tooltip("ลาก Object ที่มีสคริปต์ SceneChanger มาใส่ที่นี่")]
    public SceneChanger sceneChanger;

    [Header("ตั้งชื่อ ฉาก (Scene) ของจริงใน Unity ที่นี่")]
    public string scene1Name = "Game1"; // ชื่อฉากที่ 1 ของคุณ
    public string scene2Name = "Game2"; // ชื่อฉากที่ 2 ของคุณ
    public string scene3Name = "Game3"; // ชื่อฉากที่ 3 ของคุณ

    [Header("Game Data (Internal)")]
    private string selectedDifficultyName = ""; // เก็บข้อความบนปุ่มที่เลือกไว้
    private string targetSceneName = "";        // ฉากเป้าหมายที่จะส่งไป
    private string difficultyKey = "easy";      // คีย์ความยากที่จะส่งให้ GameManager
    private string pendingScene = "";           // 🌐 รอ properties sync ก่อน LoadLevel

    // 🎯 คีย์ที่ใช้เก็บใน Photon Room Custom Properties (ต้องตรงกับฝั่ง GameManager2D)
    public const string RoomPropDifficulty = "diff";
    public const string RoomPropSeed = "seed";

    public override void OnEnable()
    {
        base.OnEnable(); // ⚠️ สำคัญ: ต้องเรียกก่อนเสมอ ไม่งั้น Photon callbacks (เช่น OnRoomPropertiesUpdate) จะไม่ทำงาน

        // ใช้ OnEnable แทน Start เพราะจะทำงานทุกครั้งที่ Object นี้ถูกเปิดใหม่
        if (sceneChanger == null)
        {
            sceneChanger = FindObjectOfType<SceneChanger>();

            if (sceneChanger != null)
            {
                Debug.Log("[System] ย้ายซีนกลับมาแล้ว ค้นหาและเชื่อมต่อ SceneChanger ใหม่ให้เรียบร้อย!");
            }
            else
            {
                Debug.LogError("[System] หา SceneChanger ในฉากนี้ไม่เจอจริงๆ ลองเช็กใน Hierarchy ดูนะว่ามันหายไปไหน");
            }
        }
    }

    public void OpenPopup()
    {
        if (popupWindow != null) popupWindow.SetActive(true);
    }

    // ฟังก์ชันรับค่าจากปุ่ม 9 ปุ่มของคุณ โดยดูจากข้อความบนปุ่ม
    public void SelectDifficulty(TMP_Text clickedButtonText)
    {
        if (clickedButtonText == null) return;

        // 1. ดึงข้อความบนปุ่มมาเก็บไว้แสดงผลบนปุ่มหลัก
        selectedDifficultyName = clickedButtonText.text;
        if (mainButtonText != null)
        {
            mainButtonText.text = selectedDifficultyName;
        }

        // 2. วิเคราะห์ข้อความเพื่อแยก "ความยาก" และ "ฉากที่จะไป"
        string txt = selectedDifficultyName.ToLower();

        // --- เช็กระดับความยาก ---
        if (txt.Contains("ง่าย") || txt.Contains("easy"))
        {
            difficultyKey = "easy";
        }
        else if (txt.Contains("กลาง") || txt.Contains("medium") || txt.Contains("normal"))
        {
            difficultyKey = "medium";
        }
        else if (txt.Contains("ยาก") || txt.Contains("hard"))
        {
            difficultyKey = "hard";
        }

        // --- เช็กฉากที่จะส่งไป (ฉาก 1, 2, หรือ 3) ---
        if (txt.Contains("ฉาก1") || txt.Contains("ฉาก 1") || txt.Contains("stage1") || txt.Contains("stage 1"))
        {
            targetSceneName = scene1Name;
        }
        else if (txt.Contains("ฉาก2") || txt.Contains("ฉาก 2") || txt.Contains("stage2") || txt.Contains("stage 2"))
        {
            targetSceneName = scene2Name;
        }
        else if (txt.Contains("ฉาก3") || txt.Contains("ฉาก 3") || txt.Contains("stage3") || txt.Contains("stage 3"))
        {
            targetSceneName = scene3Name;
        }

        // ปิดหน้าต่าง Pop-up
        if (popupWindow != null) popupWindow.SetActive(false);

        Debug.Log($"เลือก: {selectedDifficultyName} -> คีย์ความยาก: {difficultyKey} | ฉากที่จะไป: {targetSceneName}");
    }

    public void StartGame()
    {
        // ถ้ายังไม่ได้เลือกปุ่มใดๆ เลย หรือข้อความว่างเปล่า
        if (string.IsNullOrEmpty(selectedDifficultyName) || string.IsNullOrEmpty(targetSceneName))
        {
            Debug.LogWarning("ยังไม่ได้เลือกด่าน!");
            OpenPopup();
            return;
        }

        // คืนค่าเวลาเกมก่อนเปลี่ยนฉากเข้าไปเล่นรอบใหม่
        Time.timeScale = 1f;

        bool isOnlineRoom = PhotonNetwork.IsConnectedAndReady && PhotonNetwork.InRoom;

        if (isOnlineRoom)
        {
            if (!PhotonNetwork.IsMasterClient)
            {
                Debug.LogWarning("[DifficultyManager] เฉพาะหัวห้องเท่านั้นที่สามารถเลือกด่านได้!");
                return;
            }

            // 🌐 บังคับเปิด AutomaticallySyncScene ก่อนเริ่มเกมเสมอ
            // ค่านี้อาจถูกปิดไว้จากรอบก่อน (ตอนกดกลับ lobby ระหว่างเล่น) แล้วไม่มีการเปิดกลับ
            // เพราะ OnJoinedRoom() ไม่ถูกเรียกซ้ำถ้าไม่ได้ leave+join ห้องใหม่จริง ๆ
            // ถ้าไม่เปิดตรงนี้ ลูกห้องจะไม่ถูกพาไป scene ใหม่ตอนหัวห้องกด LoadLevel()
            PhotonNetwork.AutomaticallySyncScene = true;

            int seed = Random.Range(int.MinValue, int.MaxValue);

            Hashtable roomProps = new Hashtable
            {
                { RoomPropDifficulty, difficultyKey },
                { RoomPropSeed, seed }
            };

            PhotonNetwork.CurrentRoom.SetCustomProperties(roomProps);

            Debug.Log($"[DifficultyManager] ส่ง seed + ความยาก '{difficultyKey}' → รอ OnRoomPropertiesUpdate แล้วค่อย LoadLevel");
            pendingScene = targetSceneName;
        }
        else
        {
            // ==========================================
            // 🟢 โหมดออฟไลน์ (หรือออนไลน์แต่ยังไม่อยู่ในห้อง) -> ใช้ของเดิมตามปกติ
            // ==========================================
            PlayerPrefs.SetString("SelectedDifficulty", difficultyKey);
            PlayerPrefs.Save();

            Debug.Log($"[System] (ออฟไลน์) กำลังวาร์ปไปฉาก: {targetSceneName} ด้วยความยาก: {difficultyKey}");

            if (sceneChanger != null)
            {
                sceneChanger.LoadScene(targetSceneName);
            }
            else
            {
                Debug.LogError("ลืมลาก SceneChanger มาใส่ใน DifficultyManager ครับ!");
            }
        }
    }

    // 🌐 Photon callback: ถูกเรียกเมื่อ Room Custom Properties อัปเดตสำเร็จบนเซิร์ฟเวอร์
    // ทำให้มั่นใจได้ว่าทุกเครื่องในห้องได้รับ seed และ difficulty ก่อนที่ scene จะโหลด
    public override void OnRoomPropertiesUpdate(Hashtable propertiesThatChanged)
    {
        if (string.IsNullOrEmpty(pendingScene)) return;
        if (!PhotonNetwork.IsMasterClient) return;

        // ตรวจว่า properties ที่เราส่งไปมาถึงเซิร์ฟเวอร์แล้วจริง ๆ
        bool hasDiff = propertiesThatChanged.ContainsKey(RoomPropDifficulty);
        bool hasSeed = propertiesThatChanged.ContainsKey(RoomPropSeed);

        if (hasDiff && hasSeed)
        {
            Debug.Log($"[DifficultyManager] Properties sync สำเร็จ → LoadLevel: {pendingScene}");
            string scene = pendingScene;
            pendingScene = "";
            PhotonNetwork.LoadLevel(scene);
        }
    }
}