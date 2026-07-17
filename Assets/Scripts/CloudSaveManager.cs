using UnityEngine;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Firebase.Firestore;

/// <summary>
/// ระบบเซฟข้อมูลผู้เล่นขึ้น cloud (Firestore) — เหรียญ, สกิน, ไอเทม
///
/// หลักการ: ไม่แก้โค้ดเดิมเลย! โค้ดเดิม (CoinManager, ShopManager, SkinManager,
/// LoadoutManager, InGameItemController) ยังอ่าน/เขียน PlayerPrefs เหมือนเดิมทุกอย่าง
/// สคริปต์นี้ทำหน้าที่เป็น "ชั้น sync" คั่นกลาง:
///
///   ตอน login  → โหลดจาก Firestore → เขียนทับ PlayerPrefs (ให้โค้ดเดิมอ่านได้เลย)
///   ระหว่างเล่น → เรียก UploadToCloud() ตามจังหวะสำคัญ (ซื้อของ, จบเกม, ออกเกม)
///
/// Firestore schema:
/// - collection "players" / doc = UID (document เดียวกับระบบเพื่อน)
///     - coins (number)
///     - equippedSkin (string)
///     - ownedItems (map: itemID → true)           มาจาก Bought_{id}
///     - itemAmounts (map: potionKey → number)     มาจาก Amount_{key}
///     - equippedItems (array of string, 3 ช่อง)   มาจาก EquippedItem_{0-2}
///
/// วิธีติดตั้ง:
/// 1. ติดสคริปต์นี้บน GameObject เดียวกับ FirebaseManager (ฉากแรกสุด)
/// 2. ใน Inspector กรอกรายการ ID ทั้งหมดของสกิน+ไอเทมที่มีขายในเกม
///    (จำเป็นเพราะ PlayerPrefs ไม่มีวิธี list key ทั้งหมด ต้องรู้ล่วงหน้าว่ามี key อะไรบ้าง)
/// </summary>
public class CloudSaveManager : MonoBehaviour
{
    public static CloudSaveManager Instance { get; private set; }

    [Header("รายการ ID ทั้งหมดในเกม (ต้องตรงกับ itemID/skinID/potionKey ใน Inspector ของ Shop)")]
    [Tooltip("ID ของสกินและไอเทมทุกชิ้นที่ซื้อได้ (ใช้ sync คีย์ Bought_xxx) เช่น character2, character3, item1")]
    public List<string> allPurchasableIds = new List<string>();

    [Tooltip("potionKey ของยาทุกชนิด (ใช้ sync คีย์ Amount_xxx) เช่น item1, item2, item3")]
    public List<string> allPotionKeys = new List<string>();

    [Tooltip("จำนวนช่อง loadout (EquippedItem_0 ถึง _N-1)")]
    public int equippedItemSlots = 3;

    /// <summary>true เมื่อโหลดข้อมูลจาก cloud เสร็จแล้ว (UI ควรรอค่านี้ก่อนแสดงเหรียญ/ร้านค้า)</summary>
    public bool IsLoaded { get; private set; } = false;

    public event Action OnCloudDataLoaded;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    void Start()
    {
        if (FirebaseManager.Instance.IsReady)
        {
            _ = LoadFromCloud();
        }
        else
        {
            FirebaseManager.Instance.OnFirebaseReady += () => _ = LoadFromCloud();

            // 🌐 ออฟไลน์/ต่อ Firebase ไม่ได้ → ไม่ต้องรอ cloud เล่นด้วยข้อมูลในเครื่อง (PlayerPrefs) ได้เลย
            // ถ้าไม่มี fallback นี้ IsLoaded จะค้างเป็น false ตลอด และ UI ที่รอมันจะค้างตาม
            FirebaseManager.Instance.OnFirebaseError += (msg) =>
            {
                Debug.LogWarning($"[CloudSave] Firebase ใช้ไม่ได้ ({msg}) → เล่นออฟไลน์ด้วยข้อมูลในเครื่อง");
                IsLoaded = true;
                OnCloudDataLoaded?.Invoke();
            };
        }
    }

    // ==========================================
    // โหลดจาก cloud → เขียนลง PlayerPrefs
    // ⚠️ มีระบบกันข้อมูลออฟไลน์หาย: ถ้าเครื่องมีการเปลี่ยนแปลงที่ยังไม่ได้อัปโหลด
    // (เล่นออฟไลน์มา) จะอัปโหลดของเครื่องขึ้นไปแทน ไม่เขียนทับด้วยข้อมูลเก่าบน cloud
    // ==========================================
    public async Task LoadFromCloud()
    {
        var db = FirebaseManager.Instance.Db;
        string uid = FirebaseManager.Instance.UserId;

        // เช็คว่ามีข้อมูลค้างจากการเล่นออฟไลน์รอบก่อนไหม
        // (LocalDirty ถูกตั้งเป็น 1 ทุกครั้งที่ UploadToCloud ล้มเหลว)
        bool hasUnsyncedLocalData = PlayerPrefs.GetInt("CloudSave_LocalDirty", 0) == 1;

        if (hasUnsyncedLocalData)
        {
            Debug.Log("[CloudSave] พบข้อมูลออฟไลน์ที่ยังไม่ได้ sync → อัปโหลดของเครื่องขึ้น cloud แทน (กันเหรียญ/ไอเทมหาย)");
            await UploadToCloud();
            IsLoaded = true;
            OnCloudDataLoaded?.Invoke();
            return;
        }

        try
        {
            DocumentSnapshot doc = await db.Collection("players").Document(uid).GetSnapshotAsync();

            if (doc.Exists)
            {
                // ----- เหรียญ -----
                if (doc.ContainsField("coins"))
                    PlayerPrefs.SetInt("TotalCoins", (int)doc.GetValue<long>("coins"));

                // ----- สกินที่ใส่อยู่ -----
                if (doc.ContainsField("equippedSkin"))
                    PlayerPrefs.SetString("EquippedSkin", doc.GetValue<string>("equippedSkin"));

                // ----- ของที่ซื้อแล้ว -----
                if (doc.ContainsField("ownedItems"))
                {
                    var owned = doc.GetValue<Dictionary<string, object>>("ownedItems");
                    foreach (var kvp in owned)
                    {
                        bool isOwned = kvp.Value is bool b && b;
                        PlayerPrefs.SetInt("Bought_" + kvp.Key, isOwned ? 1 : 0);
                    }
                }

                // ----- จำนวนยา -----
                if (doc.ContainsField("itemAmounts"))
                {
                    var amounts = doc.GetValue<Dictionary<string, object>>("itemAmounts");
                    foreach (var kvp in amounts)
                    {
                        int amount = Convert.ToInt32(kvp.Value);
                        PlayerPrefs.SetInt("Amount_" + kvp.Key, amount);
                    }
                }

                // ----- ช่อง loadout -----
                if (doc.ContainsField("equippedItems"))
                {
                    var equipped = doc.GetValue<List<object>>("equippedItems");
                    for (int i = 0; i < equipped.Count && i < equippedItemSlots; i++)
                    {
                        PlayerPrefs.SetString($"EquippedItem_{i}", equipped[i].ToString());
                    }
                }

                PlayerPrefs.Save();
                Debug.Log("[CloudSave] โหลดข้อมูลจาก cloud ลง PlayerPrefs สำเร็จ");
            }
            else
            {
                // ผู้เล่นใหม่ ยังไม่มีข้อมูลบน cloud → อัปโหลดค่าปัจจุบันในเครื่องขึ้นไปเป็นค่าเริ่มต้น
                Debug.Log("[CloudSave] ไม่พบข้อมูลบน cloud (ผู้เล่นใหม่) → อัปโหลดข้อมูลในเครื่องขึ้นไป");
                await UploadToCloud();
            }
        }
        catch (Exception e)
        {
            Debug.LogError($"[CloudSave] โหลดข้อมูลไม่สำเร็จ: {e.Message} — ใช้ข้อมูลในเครื่องไปก่อน");
        }

        IsLoaded = true;
        OnCloudDataLoaded?.Invoke();
    }

    // ==========================================
    // อ่าน PlayerPrefs → อัปโหลดขึ้น cloud
    // เรียกตามจังหวะสำคัญ: หลังซื้อของ, หลังจบเกม (ได้เหรียญ), ตอนออกเกม
    // ==========================================
    public async Task UploadToCloud()
    {
        if (!FirebaseManager.Instance.IsReady) return;

        var db = FirebaseManager.Instance.Db;
        string uid = FirebaseManager.Instance.UserId;

        // ----- รวบรวมข้อมูลจาก PlayerPrefs -----
        var ownedItems = new Dictionary<string, object>();
        foreach (string id in allPurchasableIds)
        {
            if (PlayerPrefs.GetInt("Bought_" + id, 0) == 1)
                ownedItems[id] = true;
        }

        var itemAmounts = new Dictionary<string, object>();
        foreach (string key in allPotionKeys)
        {
            itemAmounts[key] = PlayerPrefs.GetInt("Amount_" + key, 0);
        }

        var equippedItems = new List<string>();
        for (int i = 0; i < equippedItemSlots; i++)
        {
            equippedItems.Add(PlayerPrefs.GetString($"EquippedItem_{i}", "None"));
        }

        var data = new Dictionary<string, object>
        {
            { "coins", PlayerPrefs.GetInt("TotalCoins", 0) },
            { "equippedSkin", PlayerPrefs.GetString("EquippedSkin", "skin_default") },
            { "ownedItems", ownedItems },
            { "itemAmounts", itemAmounts },
            { "equippedItems", equippedItems },
            { "lastSaved", Timestamp.GetCurrentTimestamp() }
        };

        try
        {
            await db.Collection("players").Document(uid).SetAsync(data, SetOptions.MergeAll);
            // ✅ sync สำเร็จ → ล้าง dirty flag
            PlayerPrefs.SetInt("CloudSave_LocalDirty", 0);
            PlayerPrefs.Save();
            Debug.Log("[CloudSave] อัปโหลดข้อมูลขึ้น cloud สำเร็จ");
        }
        catch (Exception e)
        {
            // ❌ อัปโหลดไม่สำเร็จ (เช่นออฟไลน์) → ตั้ง dirty flag ไว้
            // รอบหน้าที่ออนไลน์ LoadFromCloud จะเห็น flag นี้แล้วอัปโหลดของเครื่องแทนการเขียนทับ
            PlayerPrefs.SetInt("CloudSave_LocalDirty", 1);
            PlayerPrefs.Save();
            Debug.LogWarning($"[CloudSave] อัปโหลดไม่สำเร็จ (จะ sync ใหม่รอบหน้าที่ออนไลน์): {e.Message}");
        }
    }

    /// <summary>
    /// เรียกทุกครั้งที่มีการเปลี่ยนข้อมูลสำคัญ (ได้เหรียญ/ซื้อของ/ใช้ยา)
    /// ตั้ง dirty flag ไว้ก่อนเสมอ → แล้วค่อยลองอัปโหลด (สำเร็จแล้วจะล้าง flag เอง)
    /// วิธีนี้กันเคสแอปดับกลางทาง: flag ยังอยู่ → รอบหน้ารู้ว่ามีของค้าง
    /// </summary>
    public void UploadToCloudNow()
    {
        PlayerPrefs.SetInt("CloudSave_LocalDirty", 1);
        PlayerPrefs.Save();
        _ = UploadToCloud();
    }

    void OnApplicationQuit()
    {
        // อัปโหลดรอบสุดท้ายตอนปิดเกม (fire-and-forget — อาจไม่ทันเสมอไป
        // ดังนั้นควรเรียก UploadToCloudNow() ตามจังหวะสำคัญระหว่างเล่นด้วย ไม่พึ่งแค่ตรงนี้)
        UploadToCloudNow();
    }
}