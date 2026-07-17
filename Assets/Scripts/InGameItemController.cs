using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

public class InGameItemController : MonoBehaviour
{
    [Header("ปุ่มกดใช้งาน 3 ปุ่มในด่าน")]
    public Button[] ingameButtons;
    public Image[] ingameButtonImages; // Component Image ของทั้ง 3 ปุ่ม
    public Sprite emptyButtonSprite;   // รูปกรอบเปล่าๆ ตอนไม่มีของ

    [Header("คลังรูปภาพ Potion (ลากข้อมูลมาใส่ให้ตรงกับหน้าเมนูหลัก)")]
    // 🟢 จุดที่ 1: เปลี่ยนคลังข้อมูลให้เป็นประเภท LoadoutManager.PotionData ให้ตรงกับหน้าเมนู
    public List<LoadoutManager.PotionData> potionCatalog = new List<LoadoutManager.PotionData>();

    private string[] currentRoomItems = new string[3] { "None", "None", "None" };

    [Header("--- ระบบยาคืนชีพ ---")]
    public GameObject revivePopupPanel; // ลากวัตถุ Revive_Popup มาใส่ใน Inspector

    private int targetReviveSlot = -1; // ตัวจำว่าเจอดีดสปริงยาคืนชีพที่ช่องไหน (-1 คือไม่เจอ)

    /// <summary>
    /// ฟังก์ชันเช็กว่าผู้เล่นพกยาคืนชีพมาด้วยไหม โดยเรียงจากช่อง 0 -> 1 -> 2
    /// </summary>
    public bool CheckAndTriggerRevive()
    {
        targetReviveSlot = -1; // รีเซ็ตค่าก่อนค้นหา

        // วิ่งลูปเช็กสล็อตเรียงจากช่อง 1 (ดัชนี 0), ช่อง 2 (ดัชนี 1), ช่อง 3 (ดัชนี 2)
        for (int i = 0; i < currentRoomItems.Length; i++)
        {
            // 💡 เปลี่ยนคำว่า "item4" ให้ตรงกับคีย์ไอดีของยาคืนชีพที่คุณตั้งในร้านค้านะครับ
            if (currentRoomItems[i] == "item4") 
            {
                targetReviveSlot = i; // บันทึกช่องแรกสุดที่เจอยาคืนชีพ
                break; // เจอปุ๊บหยุดจ๊อบทันที! เพื่อล็อกให้ใช้ช่องแรกสุดก่อน (1 -> 2 -> 3)
            }
        }

        // ถ้าเจอว่าพกมา (ดัชนีไม่เท่ากับ -1) ให้เปิดหน้าต่างป๊อปอัปถาม
        if (targetReviveSlot != -1)
        {
            if (revivePopupPanel != null)
            {
                revivePopupPanel.SetActive(true); // เปิดป๊อปอัปถามผู้เล่น
            }
            return true; // ส่งสัญญาณบอกตัวเกมว่า "มีคิวฟื้นคืนชีพ"
        }

        return false; // ส่งสัญญาณบอกตัวเกมว่า "ไม่มีของ ตายจริงแพ้จริง"
    }

    // 🎯 ฟังก์ชันผูกกับปุ่ม "ใช้งาน" (ConfirmRevive_Btn)
    public void ExecuteRevive()
    {
        GameManager2D gm = FindObjectOfType<GameManager2D>();
        string currentSkinID = PlayerPrefs.GetString("EquippedSkin", "skin_default");

        // 😇 เช็กสิทธิ์สกินก่อนเสมอ: ถ้าใส่สกิน 4 และใน GameManager บอกว่าสกินนี้ "ยังไม่เคยชุบในตานี้"
        if (currentSkinID == "character4" && gm != null && !gm.GetHasSkinRevived())
        {
            gm.UseSkinReviveSlot(); // ล็อกสิทธิ์สกินฟรีทันที
            Debug.Log("[ExecuteRevive] 😇 ชุบชีวิตสำเร็จด้วยพลังของสกิน character4 (ไม่หักยาในช่อง)");
        }
        else
        {
            // 💊 ถ้าไม่ใช่สกิน 4 หรือใช้สิทธิ์สกินไปแล้ว ค่อยมาหักยาในช่องจริง
            if (targetReviveSlot != -1)
            {
                currentRoomItems[targetReviveSlot] = "None";
                PlayerPrefs.SetString($"EquippedItem_{targetReviveSlot}", "None");
                PlayerPrefs.Save();
                
                Debug.Log($"[ExecuteRevive] 💊 ชุบชีวิตสำเร็จด้วยไอเทมยาขวดช่องที่ {targetReviveSlot + 1} (หักยาออกแล้ว)");
            }
            else
            {
                Debug.LogError("[ExecuteRevive] เกิดข้อผิดพลาด: ไม่พบสิทธิ์การชุบชีวิตทั้งจากสกินและยา!");
                if (gm != null) gm.ShowGameOverPanel();
                if (revivePopupPanel != null) revivePopupPanel.SetActive(false);
                return;
            }
        }

        // ปิดป๊อปอัป + อัป UI ก่อน
        if (revivePopupPanel != null) revivePopupPanel.SetActive(false);
        RefreshItemButtonsUI();

        // 🌐 เปลี่ยนจากชุบทันที → เข้า spectator รอเงื่อนไขแทน
        // จะเกิดใหม่เมื่อ: ทีมตายหมด (เกิดห้องเดิม) หรือเพื่อนผ่านห้องนี้ (เกิดห้องหน้า)
        if (gm != null)
        {
            gm.ConfirmReviveAndSpectate();
        }
    }

    // 🎯 ฟังก์ชันผูกกับปุ่ม "ไม่ใช้" (CancelRevive_Btn)
    public void CancelRevive()
    {
        // 1. ปิดป๊อปอัปหน้าต่างชุบชีวิต
        if (revivePopupPanel != null) revivePopupPanel.SetActive(false);

        GameManager2D gm = FindObjectOfType<GameManager2D>();
        if (gm != null)
        {
            // 🛑 เอา gm.UnlockDeathHandling() ออก! 
            // ให้มันล็อก true ไว้แบบนั้นแหละ เดดโซนจะได้ไม่ทำงานซ้ำตอนหน้าจอเกมโอเวอร์เปิดอยู่
            gm.ShowGameOverPanel(); 
        }
    }

    void Start()
    {
        LoadEquippedItems();
        SetupButtonListeners();
        RefreshItemButtonsUI();
    }

    void LoadEquippedItems()
    {
        for (int i = 0; i < 3; i++)
        {
            currentRoomItems[i] = PlayerPrefs.GetString($"EquippedItem_{i}", "None");
        }
    }

    void SetupButtonListeners()
    {
        for (int i = 0; i < ingameButtons.Length; i++)
        {
            int index = i; 
            if (ingameButtons[i] != null)
            {
                ingameButtons[i].onClick.RemoveAllListeners();
                ingameButtons[i].onClick.AddListener(() => UseItemAtSlot(index));
            }
        }
    }

    // 🎯 จุดที่ 2: ลอจิกการกดใช้ยาในด่าน (ใช้แล้วต้องหักจำนวนเซฟในเครื่องจริง)
    void UseItemAtSlot(int slotIndex)
    {
        string potionKey = currentRoomItems[slotIndex];

        // ถ้าช่องนี้ว่างเปล่า หรือไอเทมหมด ไม่มีอะไรเกิดขึ้น
        if (potionKey == "None" || string.IsNullOrEmpty(potionKey)) return;

        Debug.Log($"[ในด่าน] คุณกดใช้งาน: {potionKey}");

        // ====================================================
        // 🔥 ตรงนี้ให้คุณใส่เอฟเฟกต์ของยาแต่ละชนิดตาม Potion Key (Item ID) ของคุณ
        // ====================================================
        if (potionKey == "potion_red") // ตัวอย่าง ID ยาแดง
        {
            Debug.Log("เอฟเฟกต์: ตัวละครฟื้นฟู HP +50!");
            // เติมโค้ดเพิ่มเลือดของคุณตรงนี้ เช่น PlayerHealth.Instance.Heal(50);
        }
        else if (potionKey == "item1") // 💡 เปลี่ยนชื่อคีย์ให้ตรงกับใน Inspector ของคุณนะครับ
        {
            // วิ่งไปหาตัวละครที่อยู่ในฉาก
            Move player = FindObjectOfType<Move>();
            
            if (player != null)
            {
                // สั่งให้เร่งความเร็วขึ้น 1.8 เท่า (ปรับตัวเลขคูณได้ตามใจชอบเลยครับ)
                player.BoostSpeed(1.8f);
                Debug.Log("เอฟเฟกต์ยาแรกทำงาน: วิ่งไวขึ้นเฉพาะห้องนี้!");
            }
        }
        else if (potionKey == "item2") // ไอดีโพชั่นเพิ่มเวลาของคุณ
            {
                // วิ่งไปหาตัวนับเวลา CountdownTimer ในฉาก
                CountdownTimer timer = FindObjectOfType<CountdownTimer>();

                if (timer != null)
                    {
                        // 🟢 เรียกใช้งานฟังก์ชันที่เราเพิ่งเพิ่มเข้าไปได้เลย! (ตัวอย่างนี้คือบวก 10 วินาที)
                        timer.AddTime(10f); 
                        
                        Debug.Log("เอฟเฟกต์ยาที่ 2 สำเร็จ: เพิ่มเวลาให้ผู้เล่น 10 วินาที!");
                    }
                else
                    {
                        Debug.LogWarning("ไม่พบวัตถุ CountdownTimer ในฉากนี้!");
                    }
            }

            // 🔍 มองหาฟังก์ชัน UseItemAtSlot ในสคริปต์ InGameItemController.cs แล้วเพิ่มเงื่อนไขยาตัวที่ 3 ตรงนี้ครับ:

        else if (potionKey == "item3") // 💡 เปลี่ยนชื่อคีย์ให้ตรงกับไอดีโพชั่นตัวที่ 3 ของคุณนะครับ
            {
                // วิ่งไปหาตัวละครที่อยู่ในฉาก
                Move player = FindObjectOfType<Move>();
                
                if (player != null)
                {
                    // 🟢 สั่งให้ตัวละครเปิดโหมดทะลุกระสุนทันที
                    player.ActivateGhostMode();
                    Debug.Log("เอฟเฟกต์ยาชิ้นที่ 3 ทำงาน: ตัวละครสถานะทะลุกระสุนเปิดใช้งาน!");
                }
            }
        else if (potionKey == "item4") // 💡 เปลี่ยนชื่อคีย์ให้ตรงกับไอดียาคืนชีพของคุณนะครับ
            {
                // ยาคืนชีพจะไม่มีเอฟเฟกต์ตอนกดใช้ในด่าน เพราะมันจะถูกเช็กและใช้งานผ่านฟังก์ชัน CheckAndTriggerRevive() ที่เราเขียนไว้แล้วในตอนต้นแทนครับ
                Debug.Log("[Item] item4 เป็นยาคืนชีพแบบอัตโนมัติ ไม่สามารถกดใช้งานเองได้จ้า!");
                return; // ออกจากฟังก์ชันเลย ไม่ต้องทำอะไรต่อ
            }
        // ====================================================

        // 🟢 หัวใจสำคัญ: ในเมื่อหน้าเมนูตอนเลือกใส่ช่อง เราไม่ได้หักจำนวนเซฟถาวร (หักแค่ในกระเป๋าจำลองชั่วคราว)
        // เราจะมาหักยอดเซฟ Amount_ จริงๆ ออกจากไอเทมชิ้นนั้น "เมื่อถูกกดใช้ในด่าน" ตรงนี้ครับ!
        // int currentAmount = PlayerPrefs.GetInt("Amount_" + potionKey, 0);
        // if (currentAmount > 0)
        // {
        //     currentAmount--; // ลดจำนวนลง 1 ชิ้น
        //     PlayerPrefs.SetInt("Amount_" + potionKey, currentAmount);
        // }

        // ใช้เสร็จแล้ว เคลียร์ช่องติดตั้งในด่านนี้ให้กลายเป็นช่องว่าง
        currentRoomItems[slotIndex] = "None";
        
        // บันทึกสถานะช่องติดตั้งลงเครื่องด้วย เพื่อให้หน้าเมนูรู้ว่าช่องนี้ถูกใช้ไปแล้ว
        PlayerPrefs.SetString($"EquippedItem_{slotIndex}", "None");
        PlayerPrefs.Save();

        // อัปเดตหน้าจอ UI ในด่านทันที
        RefreshItemButtonsUI();
    }

    void RefreshItemButtonsUI()
    {
        for (int i = 0; i < 3; i++)
        {
            string key = currentRoomItems[i];
            
            if (key != "None" && !string.IsNullOrEmpty(key))
            {
                ingameButtonImages[i].sprite = GetSpriteByKey(key);
                ingameButtons[i].interactable = true; // มีของ กดใช้ได้
            }
            else
            {
                ingameButtonImages[i].sprite = emptyButtonSprite;
                ingameButtons[i].interactable = false; // ไม่มีของ กดไม่ได้
            }
        }
    }

    // 🟢 จุดที่ 3: ปรับฟังก์ชันดึงรูปภาพให้ใช้ระบบ Potion Key ตัวล่าสุด
    Sprite GetSpriteByKey(string key)
    {
        foreach (var potion in potionCatalog)
        {
            if (potion.potionKey == key) return potion.potionSprite;
        }
        return emptyButtonSprite;
    }
}
