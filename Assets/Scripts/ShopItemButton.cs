using UnityEngine;
using TMPro;
using UnityEngine.UI;

public class ShopItemButton : MonoBehaviour
{
    // 🟢 1. เพิ่ม Enum เพื่อให้คลิกเลือกประเภทไอเทมได้จากหน้า Inspector ของ Unity
    public enum ItemType { SkinOrPermanent, ConsumablePotion }

    [Header("--- ตั้งค่าประเภทและข้อมูลไอเทม ---")]
    public ItemType itemType = ItemType.SkinOrPermanent; // เลือกประเภทใน Inspector
    public string itemName = "ไอเทมต้นแบบ";
    public int itemPrice = 100;
    public string itemID = "item_unique_id"; 

    [Header("--- UI Elements ในปุ่ม ---")]
    public TMP_Text nameText;         
    public TMP_Text priceText;        
    public Button buyButton;          
    public Image itemImage;           

    [Header("--- ตั้งค่าสีปุ่มสำหรับสกิน (ไอเทมซื้อซ้ำไม่ต้องใช้) ---")]
    public Color normalColor = Color.white;
    public Color ownedColor = Color.green;

    private bool isOwned = false;     // ใช้สำหรับไอเทมประเภทสกินถาวร

    void Start()
    {
        // โหลดสถานะเฉพาะไอเทมที่เป็นสกินถาวร
        if (itemType == ItemType.SkinOrPermanent)
        {
            isOwned = PlayerPrefs.GetInt("Bought_" + itemID, 0) == 1;
        }
        
        if (nameText != null) nameText.text = itemName;
        if (buyButton != null) buyButton.onClick.AddListener(TryPurchaseItem);

        UpdateItemUI();
    }

    void TryPurchaseItem()
    {
        // 🟢 ลอจิกที่ 1: ถ้าเป็นสกินถาวร และซื้อไปแล้ว ให้ทำระบบสวมใส่แทน
        if (itemType == ItemType.SkinOrPermanent && isOwned)
        {
            Debug.Log($"[Shop] สวมใส่สกิน: {itemName}");
            return;
        }

        // 🎯 [แก้ไขใหม่] แทนที่จะซื้อทันที ให้เปิดหน้าต่างยืนยันการซื้อขึ้นมาก่อน
        if (ShopNotificationManager.Instance != null)
        {
            ShopNotificationManager.Instance.ShowConfirmDialog(itemName, itemPrice, () => 
            {
                // โค้ดส่วนนี้จะทำงาน "หลังจาก" ผู้เล่นกดปุ่ม "ใช่" บนหน้าต่างแจ้งเตือนแล้วเท่านั้น
                ExecuteActualPurchase(); 
            });
        }
        else
        {
            // ป้องกันไว้ก่อน ถ้าลืมลากสคริปต์แจ้งเตือนลงฉาก จะให้มันซื้อทันทีแบบเดิม
            ExecuteActualPurchase();
        }
    }

    // ฟังก์ชันใหม่แยกออกมารันตอนกด "ยืนยันซื้อ" แล้วจริงๆ
    void ExecuteActualPurchase()
    {
        if (CoinManager.Instance != null)
        {
            bool purchaseSuccess = CoinManager.Instance.SpendCoins(itemPrice);

            if (purchaseSuccess)
            {
                // 🟢 ลอจิกที่ 2: แยกการทำงานตามประเภทไอเทมหลังหักเงินสำเร็จ
                if (itemType == ItemType.SkinOrPermanent)
                {
                    isOwned = true;
                    PlayerPrefs.SetInt("Bought_" + itemID, 1);
                    PlayerPrefs.Save();
                    Debug.Log($"[Shop] ซื้อสกิน {itemName} สำเร็จ (ซื้อได้ครั้งเดียว)");
                    if (SkinManager.Instance != null)
                    {
                        SkinManager.Instance.RefreshSkinButtonsUI();
                    }
                }
                else if (itemType == ItemType.ConsumablePotion)
                {
                    int currentAmount = PlayerPrefs.GetInt("Amount_" + itemID, 0);
                    currentAmount++;
                    
                    PlayerPrefs.SetInt("Amount_" + itemID, currentAmount);
                    PlayerPrefs.Save();
                    
                    Debug.Log($"[Shop] ซื้อ {itemName} สำเร็จ! ตอนนี้คุณมีทั้งหมด {currentAmount} ชิ้น");
                    LoadoutManager loadout = FindObjectOfType<LoadoutManager>(true);
                    if (loadout != null)
                    {
                        loadout.UpdateInventoryLive();
                    }
                }

                UpdateItemUI();

                // 🌐 อัปโหลดข้อมูลขึ้น cloud ทันทีหลังซื้อสำเร็จ (เหรียญที่ลด + ของที่ได้)
                if (CloudSaveManager.Instance != null)
                    CloudSaveManager.Instance.UploadToCloudNow();
            }
            else
            {
                // 🎯 [แก้ไขใหม่] เงินไม่พอซื้อ! เรียกหน้าต่างแจ้งเตือนเงินไม่พอขึ้นมาโชว์
                Debug.LogWarning("[Shop] เงินไม่พอซื้อจ้า!");
                if (ShopNotificationManager.Instance != null)
                {
                    ShopNotificationManager.Instance.ShowNoMoneyDialog(itemName, itemPrice);
                }
            }
        }
    }

    public void UpdateItemUI()
    {
        if (buyButton == null || priceText == null) return;

        // 🟢 ลอจิกที่ 3: หน้าตาปุ่มจะเปลี่ยนไปตามประเภทไอเทม
        if (itemType == ItemType.SkinOrPermanent)
        {
            if (isOwned)
            {
                priceText.text = "ซื้อแล้ว";
                buyButton.image.color = ownedColor;
            }
            else
            {
                priceText.text = itemPrice.ToString() + " ";
                buyButton.image.color = normalColor;
            }
        }
        else if (itemType == ItemType.ConsumablePotion)
        {
            // ไอเทมซื้อซ้ำได้: โชว์ราคาตลอดเวลา และแถมด้วยการโชว์จำนวนที่เรามีอยู่ตอนนี้ให้ผู้เล่นเห็นด้วย
            int currentAmount = PlayerPrefs.GetInt("Amount_" + itemID, 0);
            
            priceText.text = $"{itemPrice}  (มีอยู่: {currentAmount})";
            buyButton.image.color = normalColor; // ปุ่มจะสีขาวกดได้ตลอดเวลา เงินไม่พอก็แค่กดไม่ติด
        }
    }
}