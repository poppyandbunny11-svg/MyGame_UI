using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;
using TMPro;

public class LoadoutManager : MonoBehaviour
{
    [System.Serializable]
    public class PotionData
    {
        public string potionKey;     // ชื่อ ID ที่ใช้เซฟในเครื่อง (เช่น RedPotion, BluePotion)
        public Sprite potionSprite;  // รูปภาพของ Potion ชิ้นนี้
    }

    [Header("ช่องติดตั้ง 3 ช่อง (UI Button)")]
    public Button[] slotButtons;
    public Image[] slotImages;       // ตัว Component Image ของปุ่มช่องติดตั้งทั้ง 3 ตัว
    public Sprite emptySlotSprite;   // รูปกรอบว่างๆ ตอนไม่มีของ

    [Header("ปุ่ม Potion 4 ประเภท และ Text แสดงจำนวน")]
    public Button[] potionButtons;   // ลากปุ่ม PotionBtn_1 ถึง 4 มาใส่
    public TMP_Text[] potionCountTexts; // ลาก CountText ของปุ่มทั้ง 4 มาใส่ตามลำดับ

    [Header("คลังรูปภาพ Potion ทั้ง 4 ประเภท")]
    public List<PotionData> potionCatalog = new List<PotionData>();

    private int currentlySelectedSlot = 0; // ช่องติดตั้งที่กำลังเลือกอยู่ตอนนี้ (0, 1, 2)
    private string[] equippedPotions = new string[3] { "None", "None", "None" }; // บันทึกชื่อ Potion ใน 3 ช่อง

    // ตัวจำจำนวน Potion ที่ดึงมาจากระบบร้านค้า
    private Dictionary<string, int> potionInventory = new Dictionary<string, int>();

    void OnEnable()
    {
        // ทุกครั้งที่หน้าต่างนี้ถูกเปิดขึ้นมา ให้โหลดข้อมูลใหม่สดๆ เสมอ
        LoadSavedLoadout();
        RefreshInventoryFromShop();
        SelectSlot(0); // เริ่มที่ช่อง 1 เสมอ
        UpdateUI();
    }

    // 🎯 ฟังก์ชันดึงจำนวน Potion ที่คุณเคยซื้อมาจากร้านค้า
    void RefreshInventoryFromShop()
    {
        potionInventory.Clear();
        foreach (var potion in potionCatalog)
        {
            int currentCount = PlayerPrefs.GetInt($"Amount_{potion.potionKey}", 0);
            potionInventory.Add(potion.potionKey, currentCount);
        }
    }

    // 🎯 ปุ่มช่องติดตั้ง 3 ปุ่ม (SlotBtn_0, 1, 2) ให้มาเรียกฟังก์ชันนี้
    public void SelectSlot(int slotIndex)
    {
        currentlySelectedSlot = slotIndex;
        for (int i = 0; i < slotButtons.Length; i++)
        {
            if (slotButtons[i] != null)
                slotButtons[i].GetComponent<Image>().color = (i == slotIndex) ? Color.green : Color.white;
        }
    }

    // 🎯 ปุ่ม Potion 4 ประเภทในร้านค้า ให้มาเรียกฟังก์ชันนี้ตอนกดเลือก
    public void ClickSelectPotion(string potionKey)
    {
        if (!potionInventory.ContainsKey(potionKey) || potionInventory[potionKey] <= 0)
        {
            Debug.LogWarning($"[ระบบจัดเซ็ต] {potionKey} ในคลังหมดแล้ว! กรุณาไปซื้อที่ร้านค้า");
            return; 
        }

        string oldPotion = equippedPotions[currentlySelectedSlot];
        if (oldPotion != "None" && potionInventory.ContainsKey(oldPotion))
        {
            potionInventory[oldPotion]++;
            PlayerPrefs.SetInt($"Amount_{oldPotion}", potionInventory[oldPotion]);
        }

        potionInventory[potionKey]--;
        PlayerPrefs.SetInt($"Amount_{potionKey}", potionInventory[potionKey]);

        equippedPotions[currentlySelectedSlot] = potionKey;

        SaveLoadout();
        UpdateUI();

        if (currentlySelectedSlot < 2) SelectSlot(currentlySelectedSlot + 1);
    }

    // 🎯 ฟังก์ชันกดถอดไอเทมออกจากช่องติดตั้ง (คืนของกลับเข้าคลังร้านค้า)
    public void RemovePotionFromSlot(int slotIndex)
    {
        string targetPotion = equippedPotions[slotIndex];
        if (targetPotion != "None" && potionInventory.ContainsKey(targetPotion))
        {
            potionInventory[targetPotion]++;
            PlayerPrefs.SetInt($"Amount_{targetPotion}", potionInventory[targetPotion]);
            
            equippedPotions[slotIndex] = "None";
            
            SaveLoadout();
            UpdateUI();
            SelectSlot(slotIndex);
        }
    }

    void UpdateUI()
    {
        for (int i = 0; i < 3; i++)
        {
            string key = equippedPotions[i];
            if (key != "None" && !string.IsNullOrEmpty(key))
                slotImages[i].sprite = GetSpriteByKey(key);
            else
                slotImages[i].sprite = emptySlotSprite;
        }

        for (int i = 0; i < potionCatalog.Count; i++)
        {
            string key = potionCatalog[i].potionKey;
            int count = potionInventory.ContainsKey(key) ? potionInventory[key] : 0;

            if (potionCountTexts[i] != null) potionCountTexts[i].text = $"x{count}";
            if (potionButtons[i] != null) potionButtons[i].interactable = (count > 0);
        }
    }

    void SaveLoadout()
    {
        for (int i = 0; i < 3; i++)
            PlayerPrefs.SetString($"EquippedItem_{i}", equippedPotions[i]);
        PlayerPrefs.Save();
    }

    void LoadSavedLoadout()
    {
        for (int i = 0; i < 3; i++)
            equippedPotions[i] = PlayerPrefs.GetString($"EquippedItem_{i}", "None");
    }

    Sprite GetSpriteByKey(string key)
    {
        foreach (var potion in potionCatalog)
        {
            if (potion.potionKey == key) return potion.potionSprite;
        }
        return emptySlotSprite;
    }

    // 🟢 เพิ่มฟังก์ชันนี้ไว้ด้านล่างสุดของสคริปต์ LoadoutManager.cs (ก่อนเครื่องหมายปีกกาปิดอันสุดท้าย)

    public void UpdateInventoryLive()
    {
        // สั่งให้โหลดค่าจำนวนไอเทมล่าสุดจาก PlayerPrefs ใหม่ทันที
        RefreshInventoryFromShop();
    
        // สั่งให้วาดตัวเลข x0 x5 และปรับปุ่มสีเทา/ขาว ใหม่ทันที
        UpdateUI();
    
        Debug.Log("[Loadout] อัปเดตจำนวนไอเทมบนหน้าจอจัดเซ็ตแบบเรียลไทม์เรียบร้อย!");
    }
    
}
