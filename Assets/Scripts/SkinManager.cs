using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;
using TMPro; // เผื่อใช้ TextMeshPro โชว์ข้อความ
using Photon.Pun;

public class SkinManager : MonoBehaviour
{
    public static SkinManager Instance { get; private set; }

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Debug.LogWarning("Multiple SkinManager instances detected. Keeping the first one.");
            return;
        }
        Instance = this;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    [Header("UI Elements")]
    public GameObject skinPopupPanel;      // ลาก SkinSelection_Popup มาใส่
    public Image menuCharacterDisplay;     // ลาก Component Image ของปุ่มตัวละครกลางจอมาใส่

    [Header("คลังสกินทั้งหมดในเกม")]
    public List<SkinData> allSkins = new List<SkinData>();

    void Start()
    {
        // โหลดสกินล่าสุดที่ผู้เล่นเคยเลือกใส่ไว้ (ถ้าไม่มีให้ใช้ "skin_default")
        string equippedSkin = PlayerPrefs.GetString("EquippedSkin", "skin_default");
        ApplySkinToMenu(equippedSkin);
    }

    // 🎯 ปุ่มตัวละครกลางจอ กดแล้วเปิดหน้าต่างเลือกสกิน
    public void OpenSkinPopup()
    {
        if (skinPopupPanel != null) 
        {
            skinPopupPanel.SetActive(true);
            RefreshSkinButtonsUI(); // อัปเดตปุ่มสกินทันทีว่าสกินไหนซื้อแล้ว/ยังไม่ซื้อ
        }
    }

    public void CloseSkinPopup()
    {
        if (skinPopupPanel != null) skinPopupPanel.SetActive(false);
    }

    // 🎯 ฟังก์ชันกดเลือกสกิน (ผูกไว้กับปุ่มสกินแต่ละปุ่มในหน้าต่างป๊อปอัป)
    public void SelectSkin(string skinID)
    {
        if (skinID == "skin_default")
        {
            EquipSkinProcess(skinID);
            return;
        }

        int isUnlocked = PlayerPrefs.GetInt("Bought_" + skinID, 0); 

        if (isUnlocked == 1)
        {
            EquipSkinProcess(skinID);
        }
        else
        {
            Debug.Log($"[ตู้เสื้อผ้า] สกิน {skinID} ยังไม่ได้ซื้อจากร้านค้า! สวมใส่ไม่ได้");
        }
    }

    // ฟังก์ชันภายในสำหรับบันทึกการสวมใส่สกิน
    private void EquipSkinProcess(string skinID)
    {
        PlayerPrefs.SetString("EquippedSkin", skinID);
        PlayerPrefs.Save();

        ApplySkinToMenu(skinID);
        RefreshSkinButtonsUI(); // รีเฟรชหน้าตาปุ่ม (เพื่อเปลี่ยนข้อความเป็น "กำลังสวมใส่")

        // 🎯 ถ้ากำลังออนไลน์ + อยู่ในห้องอยู่ ให้ส่งค่าสกินใหม่นี้ไปบอกทุกคนในห้องทันที
        // (ทำให้หน้า Lobby ของเพื่อนๆ เห็นตัวละครเราเปลี่ยนแบบ real-time โดยไม่ต้องออกห้องใหม่)
        if (PhotonNetwork.IsConnectedAndReady && PhotonNetwork.InRoom)
        {
            ExitGames.Client.Photon.Hashtable props = new ExitGames.Client.Photon.Hashtable
            {
                { LobbyPlayerListUI.PlayerPropSkin, skinID }
            };
            PhotonNetwork.LocalPlayer.SetCustomProperties(props);
        }

        Debug.Log($"[ตู้เสื้อผ้า] สวมใส่สกิน {skinID} สำเร็จ!");
    }

    // เรียกใช้เมื่อผู้เล่นซื้อสกินสำเร็จที่หน้า Shop
    // ตัวอย่างการเรียกจาก Shop: SkinManager.Instance?.UnlockSkin("skin_ninja");
    public void UnlockSkin(string skinID)
    {
        if (string.IsNullOrEmpty(skinID)) return;

        PlayerPrefs.SetInt("Bought_" + skinID, 1);
        PlayerPrefs.Save();

        Debug.Log($"[Shop] ปลดล็อกสกิน {skinID} เรียบร้อย");

        // รีเฟรช UI ถ้าเปิดอยู่
        RefreshSkinButtonsUI();
    }

    private void ApplySkinToMenu(string skinID)
    {
        foreach (var skin in allSkins)
        {
            if (skin.skinID == skinID)
            {
                if (menuCharacterDisplay != null) menuCharacterDisplay.sprite = skin.skinSprite;
                break;
            }
        }
    }

    // 🔄 ฟังก์ชันอัปเดตปุ่มสกินในหน้าต่าง (เช็กว่าอันไหนใส่ อยู่ หรืออันไหนยังไม่ได้ซื้อ)
    public void RefreshSkinButtonsUI()
    {
        if (skinPopupPanel == null) return;

        string equippedSkin = PlayerPrefs.GetString("EquippedSkin", "skin_default");
        var buttons = skinPopupPanel.GetComponentsInChildren<UnityEngine.UI.Button>(true);

        foreach (var btn in buttons)
        {
            string id = btn.gameObject.name; 

            var skin = allSkins.Find(s => s.skinID == id);
            if (skin == null) continue;

            int isUnlocked = PlayerPrefs.GetInt("Bought_" + id, 0);

            // 🟢 1. ปุ่มจะกดได้ถ้าซื้อแล้ว "หรือ" เป็นสกินเริ่มต้น
            btn.interactable = (isUnlocked == 1) || (id == "skin_default");

            var tmp = btn.GetComponentInChildren<TMP_Text>(true);
            var legacy = btn.GetComponentInChildren<UnityEngine.UI.Text>(true);

            // 🟢 2. ปรับเงื่อนไขการแสดงผลข้อความใหม่
            string statusText = "";
            if (id == equippedSkin)
            {
                statusText = "ใช้งานอยู่";
            }
            // ถ้าเป็นสกินเริ่มต้น หรือ เป็นสกินที่ซื้อแล้ว ให้ขึ้นว่า "สวมใส่"
            else if (id == "skin_default" || isUnlocked == 1)
            {
                statusText = "สวมใส่";
            }
            else
            {
                statusText = "ยังไม่ได้ปลดล็อก";
            }

            if (tmp != null) tmp.text = statusText;
            else if (legacy != null) legacy.text = statusText;
        }
    }
}
