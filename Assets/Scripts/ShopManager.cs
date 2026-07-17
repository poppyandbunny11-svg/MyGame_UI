using UnityEngine;
using TMPro;

public class ShopManager : MonoBehaviour
{
    [Header("ลากวัตถุหน้าต่างร้านค้าหลัก (ShopPopupPanel) มาใส่")]
    public GameObject shopPopupPanel;
    public void OpenShop()
    {
        if (shopPopupPanel != null)
        {
            shopPopupPanel.SetActive(true);
            
            // ตอนเปิดร้านค้าครั้งแรก ให้โชว์ไอเทม "ทั้งหมด" เสมอ
            FilterShopItems("all");
        }
    }

    public void CloseShop()
    {
        if (shopPopupPanel != null)
        {
            shopPopupPanel.SetActive(false);
        }
    }

    // 🟢 ฟังก์ชันหลักในการกรองประเภทไอเทม (ผูกกับปุ่มหมวดหมู่ฝั่งซ้าย)
    // ค่า categoryType ที่ส่งเข้ามาจะเป็นข้อความคำว่า: "all", "skin", "potion"
    public void FilterShopItems(string categoryType)
    {
        // วิ่งไปค้นหาไอเทมลูกทุกชิ้นที่อยู่ใน Scroll View
        ShopItemButton[] allItems = FindObjectsOfType<ShopItemButton>(true); 
        // (ใส่ true ไว้เพื่อให้ค้นหาเจอต่อให้ไอเทมชิ้นนั้นถูกสั่งปิดซ่อนอยู่ก็ตาม)

        foreach (ShopItemButton item in allItems)
        {
            // อัปเดตตัวเลขเงินและหน้าตาปุ่มให้ล่าสุดก่อน
            item.UpdateItemUI();

            // 🔍 ตรวจเช็กเงื่อนไขการเปิด-ปิดแยกตามปุ่มที่กด
            if (categoryType == "all")
            {
                // ถ้ากดปุ่ม "ทั้งหมด" -> สั่งเปิดให้โชว์ทุกชิ้น
                item.gameObject.SetActive(true);
            }
            else if (categoryType == "skin")
            {
                // ถ้ากดปุ่ม "สกิน" -> โชว์เฉพาะตัวที่เป็น SkinOrPermanent อันอื่นสั่งปิด
                if (item.itemType == ShopItemButton.ItemType.SkinOrPermanent)
                    item.gameObject.SetActive(true);
                else
                    item.gameObject.SetActive(false);
            }
            else if (categoryType == "potion")
            {
                // ถ้ากดปุ่ม "โพชั่น" -> โชว์เฉพาะตัวที่เป็น ConsumablePotion อันอื่นสั่งปิด
                if (item.itemType == ShopItemButton.ItemType.ConsumablePotion)
                    item.gameObject.SetActive(true);
                else
                    item.gameObject.SetActive(false);
            }
        }

        Debug.Log($"[Shop Filter] เปลี่ยนไปแสดงหมวดหมู่: {categoryType}");
    }
}
