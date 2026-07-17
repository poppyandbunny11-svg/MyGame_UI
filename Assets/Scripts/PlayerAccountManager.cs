using UnityEngine;
using System;
using System.Threading.Tasks;
using Firebase.Firestore;

/// <summary>
/// ระบบ "บัญชีเกม" ระดับ 1 — ตั้งชื่อครั้งเดียว จำถาวร ผูกกับ UID
///
/// พฤติกรรม:
/// - เข้าเกมครั้งแรก: ต้องตั้งชื่อ → เช็คชื่อซ้ำกับผู้เล่นทั้งหมด → ถ้าว่างถึงจะจองได้
/// - เข้าครั้งถัดไป: ดึงชื่อเดิมมาใช้อัตโนมัติ ข้ามหน้าตั้งชื่อได้เลย
///
/// ใช้คู่กับ FirebaseManager (ต้องมีในฉากก่อน) — ติดสคริปต์นี้บน GameObject เดียวกันได้เลย
/// </summary>
public class PlayerAccountManager : MonoBehaviour
{
    public static PlayerAccountManager Instance { get; private set; }

    /// <summary>ชื่อที่บันทึกไว้แล้วของผู้เล่นคนนี้ (null = ยังไม่เคยตั้ง)</summary>
    public string SavedName { get; private set; } = null;

    /// <summary>true เมื่อเช็คกับ cloud เสร็จแล้วว่ามีชื่อเดิมหรือไม่</summary>
    public bool IsChecked { get; private set; } = false;

    /// <summary>ยิงเมื่อเช็คชื่อเสร็จ — UI ใช้ตัดสินใจว่าจะโชว์หน้าตั้งชื่อหรือข้ามไปเลย</summary>
    public event Action<string> OnNameChecked; // ส่งชื่อที่เจอ (null = ผู้เล่นใหม่)

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    void Start()
    {
        if (FirebaseManager.Instance.IsReady)
            _ = CheckSavedName();
        else
        {
            FirebaseManager.Instance.OnFirebaseReady += () => _ = CheckSavedName();
            // ออฟไลน์: ใช้ชื่อที่ cache ไว้ในเครื่อง (ถ้ามี)
            FirebaseManager.Instance.OnFirebaseError += (_) =>
            {
                SavedName = PlayerPrefs.GetString("SavedDisplayName", null);
                if (string.IsNullOrEmpty(SavedName)) SavedName = null;
                IsChecked = true;
                OnNameChecked?.Invoke(SavedName);
            };
        }
    }

    // ==========================================
    // เช็คว่า UID นี้เคยตั้งชื่อไว้หรือยัง
    // ==========================================
    private async Task CheckSavedName()
    {
        var db = FirebaseManager.Instance.Db;
        string uid = FirebaseManager.Instance.UserId;

        try
        {
            DocumentSnapshot doc = await db.Collection("players").Document(uid).GetSnapshotAsync();
            if (doc.Exists && doc.ContainsField("displayName"))
            {
                SavedName = doc.GetValue<string>("displayName");
                // cache ลงเครื่องไว้ใช้ตอนออฟไลน์ด้วย
                PlayerPrefs.SetString("SavedDisplayName", SavedName);
                PlayerPrefs.Save();
                Debug.Log($"[PlayerAccount] พบชื่อเดิม: {SavedName}");
            }
            else
            {
                SavedName = null;
                Debug.Log("[PlayerAccount] ผู้เล่นใหม่ ยังไม่เคยตั้งชื่อ");
            }
        }
        catch (Exception e)
        {
            Debug.LogWarning($"[PlayerAccount] เช็คชื่อไม่สำเร็จ: {e.Message} → ใช้ชื่อ cache ในเครื่อง");
            SavedName = PlayerPrefs.GetString("SavedDisplayName", null);
            if (string.IsNullOrEmpty(SavedName)) SavedName = null;
        }

        IsChecked = true;
        OnNameChecked?.Invoke(SavedName);
    }

    // ==========================================
    // เช็คชื่อซ้ำ (คนอื่นใช้ชื่อนี้อยู่หรือเปล่า)
    // ==========================================
    public async Task<bool> IsNameTaken(string name)
    {
        var db = FirebaseManager.Instance.Db;
        string myUid = FirebaseManager.Instance.UserId;
        string nameLower = name.Trim().ToLowerInvariant();

        Query query = db.Collection("players").WhereEqualTo("displayNameLower", nameLower);
        QuerySnapshot snapshot = await query.GetSnapshotAsync();

        foreach (DocumentSnapshot doc in snapshot.Documents)
        {
            if (doc.Id != myUid) return true; // มีคนอื่นใช้ชื่อนี้แล้ว
        }
        return false;
    }

    // ==========================================
    // จองชื่อ (ตั้งครั้งแรก หรือเปลี่ยนชื่อ)
    // คืนค่า: null = สำเร็จ / string = ข้อความ error
    // ==========================================
    public async Task<string> ClaimName(string name)
    {
        name = name?.Trim();

        if (string.IsNullOrEmpty(name))
            return "กรุณากรอกชื่อ";
        if (name.Length < 2 || name.Length > 16)
            return "ชื่อต้องยาว 2-16 ตัวอักษร";
        if (!FirebaseManager.Instance.IsReady)
            return "ยังไม่ได้เชื่อมต่อ ลองใหม่อีกครั้ง";

        try
        {
            if (await IsNameTaken(name))
                return $"ชื่อ '{name}' มีคนใช้แล้ว กรุณาเลือกชื่ออื่น";

            await FirebaseManager.Instance.SetDisplayName(name);

            SavedName = name;
            PlayerPrefs.SetString("SavedDisplayName", name);
            PlayerPrefs.Save();

            Debug.Log($"[PlayerAccount] จองชื่อ '{name}' สำเร็จ");
            return null; // สำเร็จ
        }
        catch (Exception e)
        {
            Debug.LogError($"[PlayerAccount] จองชื่อไม่สำเร็จ: {e.Message}");
            return "เกิดข้อผิดพลาด ลองใหม่อีกครั้ง";
        }
    }
}