using UnityEngine;
using Photon.Pun;
using Photon.Realtime;
using TMPro; // อย่าลืมเปิดใช้สำหรับช่องกรอกข้อความ
using UnityEngine.UI;

public class NetworkManager : MonoBehaviourPunCallbacks
{
    [Header("UI Elements")]
    public TMP_InputField usernameInputField; // ลากช่องกรอกชื่อมาใส่ใน Inspector
    public Button loginButton;               // ลากปุ่ม Login มาใส่ใน Inspector

    [Tooltip("Text แสดงข้อความ error/สถานะ เช่น 'ชื่อนี้มีคนใช้แล้ว' (ไม่ใส่ก็ได้ จะ log อย่างเดียว)")]
    public TMP_Text statusText;

    void Start()
    {
        if (loginButton != null) loginButton.interactable = true;

        PhotonNetwork.AutomaticallySyncScene = true;
        PhotonNetwork.EnableCloseConnection = true;

        // 🌐 บัญชีเกม: ถ้าเคยตั้งชื่อแล้ว ให้เติมชื่อเดิมในช่องอัตโนมัติ + ล็อกช่องไม่ให้แก้
        // (ชื่อผูกกับ UID ถาวร ป้องกันการเปลี่ยนชื่อไปมาจนเพื่อนสับสน)
        if (PlayerAccountManager.Instance != null)
        {
            if (PlayerAccountManager.Instance.IsChecked)
                ApplySavedName(PlayerAccountManager.Instance.SavedName);
            else
                PlayerAccountManager.Instance.OnNameChecked += ApplySavedName;
        }
    }

    void OnDestroy()
    {
        if (PlayerAccountManager.Instance != null)
            PlayerAccountManager.Instance.OnNameChecked -= ApplySavedName;
    }

    private void ApplySavedName(string savedName)
    {
        if (string.IsNullOrEmpty(savedName)) return; // ผู้เล่นใหม่ → ให้กรอกเอง

        if (usernameInputField != null)
        {
            usernameInputField.text = savedName;
            usernameInputField.interactable = false; // ล็อกช่อง ชื่อถาวรแล้ว
        }
        SetStatus($"ยินดีต้อนรับกลับมา {savedName}!");
    }

    private void SetStatus(string msg)
    {
        if (statusText != null) statusText.text = msg;
        Debug.Log($"[NetworkManager] {msg}");
    }

    // 🎯 ฟังก์ชันนี้เอาไว้ไปผูกกับปุ่ม Login (On Click)
    public async void OnClickLogin()
    {
        string username = usernameInputField != null ? usernameInputField.text.Trim() : "";

        if (string.IsNullOrEmpty(username))
        {
            SetStatus("กรุณากรอก Username ก่อนเข้าเกมครับ!");
            return;
        }

        // ปิดปุ่มชั่วคราวระหว่างกำลังเชื่อมต่อ ป้องกันคนกดซ้ำ
        if (loginButton != null) loginButton.interactable = false;

        // 🌐 บัญชีเกม: แยกเคสผู้เล่นเก่า/ใหม่
        bool isReturningPlayer = PlayerAccountManager.Instance != null
                                 && PlayerAccountManager.Instance.SavedName == username;

        if (!isReturningPlayer && PlayerAccountManager.Instance != null
            && FirebaseManager.Instance != null && FirebaseManager.Instance.IsReady)
        {
            // ผู้เล่นใหม่ (หรือพยายามใช้ชื่อใหม่) → เช็คชื่อซ้ำ + จองชื่อก่อน
            SetStatus("กำลังตรวจสอบชื่อ...");
            string error = await PlayerAccountManager.Instance.ClaimName(username);
            if (error != null)
            {
                SetStatus(error); // เช่น "ชื่อนี้มีคนใช้แล้ว"
                if (loginButton != null) loginButton.interactable = true;
                return;
            }
        }
        // ถ้าออฟไลน์/Firebase ไม่พร้อม → ผ่านไปเล่นได้เลย (ชื่อจะ sync ทีหลัง)

        SetStatus($"กำลังเชื่อมต่อในชื่อ: {username} ...");
        PhotonNetwork.NickName = username;

        // สั่งเชื่อมต่อเข้าเซิร์ฟเวอร์
        PhotonNetwork.ConnectUsingSettings();
    }

    // ======= 🌐 ฟังก์ชันตอบรับเมื่อเชื่อมต่อสำเร็จ =======

    public override void OnConnectedToMaster()
    {
        Debug.Log("เชื่อมต่อเซิร์ฟเวอร์หลักสำเร็จ! กำลังพาเข้าหน้าเมนูเกมรวม...");
        
        // 🚀 พอต่อเซิร์ฟเวอร์สำเร็จปุ๊บ วาร์ปข้ามไปฉากหน้าเมนูรวม (GameMenu) ทันทีตามผังของคุณ!
        // (และเราจะไปสร้างห้อง/ชวนเพื่อนกันในหน้านั้นแทน)
        PhotonNetwork.LoadLevel("Menu offline"); 
    }

    public override void OnDisconnected(DisconnectCause cause)
    {
        Debug.LogWarning($"การเชื่อมต่อล้มเหลวเนื่องจาก: {cause}");
        // ถ้าหลุด ให้เปิดปุ่ม Login ให้กดใหม่อีกครั้ง
        if (loginButton != null) loginButton.interactable = true;
    }
}