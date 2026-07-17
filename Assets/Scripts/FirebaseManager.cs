using UnityEngine;
using System;
using System.Threading.Tasks;
using Firebase;
using Firebase.Auth;
using Firebase.Firestore;
using Firebase.Extensions;

/// <summary>
/// จุดศูนย์กลางของระบบ Firebase ทั้งหมด — ต่อ Firebase, login แบบ anonymous,
/// และดูแล document ของผู้เล่นใน Firestore (ชื่อ, สถานะออนไลน์, ห้องที่อยู่ตอนนี้)
///
/// วิธีใช้:
/// 1. สร้าง Empty GameObject ชื่อ "FirebaseManager" ในฉากแรกสุดของเกม (เช่น Scene 0 / Main Menu)
/// 2. ติดสคริปต์นี้เข้าไป
/// 3. ตั้งค่า DontDestroyOnLoad ให้อัตโนมัติ (โค้ดจัดการให้แล้ว) ไม่ต้องทำอะไรเพิ่ม
///
/// Firestore schema:
/// - collection "players" / doc = Firebase UID
///     - displayName (string)
///     - displayNameLower (string, สำหรับค้นหาแบบไม่สนตัวพิมพ์)
///     - isOnline (bool)
///     - currentRoom (string, ชื่อห้อง Photon ปัจจุบัน หรือ "" ถ้าไม่ได้อยู่ในห้อง)
///     - lastSeen (timestamp)
/// </summary>
public class FirebaseManager : MonoBehaviour
{
    public static FirebaseManager Instance { get; private set; }

    public FirebaseAuth Auth { get; private set; }
    public FirebaseFirestore Db { get; private set; }
    public FirebaseUser CurrentUser { get; private set; }

    /// <summary>true เมื่อ Firebase พร้อมใช้งานและ login เสร็จแล้ว</summary>
    public bool IsReady { get; private set; } = false;

    public string UserId => CurrentUser != null ? CurrentUser.UserId : null;

    public event Action OnFirebaseReady;
    public event Action<string> OnFirebaseError;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        InitializeFirebase();
    }

    private void InitializeFirebase()
    {
        FirebaseApp.CheckAndFixDependenciesAsync().ContinueWithOnMainThread(task =>
        {
            var status = task.Result;
            if (status == DependencyStatus.Available)
            {
                Auth = FirebaseAuth.DefaultInstance;
                Db = FirebaseFirestore.DefaultInstance;

                // 🔑 เช็คก่อนว่ามี user เดิม login ค้างอยู่ไหม (anonymous เดิม หรือ Google ที่เคยผูก/สลับไว้)
                // ถ้ามี → ใช้ตัวเดิมเลย ห้ามสร้าง anonymous ใหม่ทับ (ไม่งั้นระบบสลับบัญชีจะพัง)
                if (Auth.CurrentUser != null)
                {
                    CurrentUser = Auth.CurrentUser;
                    Debug.Log($"[FirebaseManager] พบ user เดิม login ค้างอยู่: {CurrentUser.UserId}" +
                              (CurrentUser.IsAnonymous ? " (anonymous)" : $" ({CurrentUser.Email})"));
                    IsReady = true;
                    OnFirebaseReady?.Invoke();
                }
                else
                {
                    SignInAnonymously();
                }
            }
            else
            {
                Debug.LogError($"[FirebaseManager] ไม่สามารถแก้ dependency ได้: {status}");
                OnFirebaseError?.Invoke($"Firebase dependency error: {status}");
            }
        });
    }

    private void SignInAnonymously()
    {
        Auth.SignInAnonymouslyAsync().ContinueWithOnMainThread(task =>
        {
            if (task.IsCanceled || task.IsFaulted)
            {
                Debug.LogError($"[FirebaseManager] Login ล้มเหลว: {task.Exception}");
                OnFirebaseError?.Invoke("ไม่สามารถ login ได้ กรุณาเช็คอินเทอร์เน็ต");
                return;
            }

            CurrentUser = task.Result.User;
            Debug.Log($"[FirebaseManager] Login สำเร็จ! UID: {CurrentUser.UserId}");

            IsReady = true;
            OnFirebaseReady?.Invoke();
        });
    }

    /// <summary>
    /// เรียกครั้งแรกหลัง login สำเร็จ เพื่อสร้าง/อัปเดต document ผู้เล่นใน Firestore
    /// ควรเรียกตอนผู้เล่นตั้งชื่อในเกม (เช่นหน้าตั้งชื่อก่อนเข้าเกม)
    /// </summary>
    public async Task SetDisplayName(string displayName)
    {
        if (!IsReady || string.IsNullOrWhiteSpace(displayName)) return;

        DocumentReference docRef = Db.Collection("players").Document(UserId);

        var data = new System.Collections.Generic.Dictionary<string, object>
        {
            { "displayName", displayName },
            { "displayNameLower", displayName.ToLowerInvariant() },
            { "isOnline", true },
            { "currentRoom", "" },
            { "lastSeen", Timestamp.GetCurrentTimestamp() }
        };

        try
        {
            await docRef.SetAsync(data, SetOptions.MergeAll);
            Debug.Log($"[FirebaseManager] ตั้งชื่อ '{displayName}' สำเร็จ");
        }
        catch (Exception e)
        {
            Debug.LogError($"[FirebaseManager] ตั้งชื่อไม่สำเร็จ: {e.Message}");
        }
    }

    /// <summary>อัปเดตห้อง Photon ปัจจุบันที่ผู้เล่นอยู่ (เรียกตอนเข้า/ออกห้อง) ให้เพื่อนเห็นและกดเข้าร่วมได้</summary>
    public async Task UpdateCurrentRoom(string roomName)
    {
        if (!IsReady) return;

        DocumentReference docRef = Db.Collection("players").Document(UserId);
        var data = new System.Collections.Generic.Dictionary<string, object>
        {
            { "currentRoom", roomName ?? "" },
            { "lastSeen", Timestamp.GetCurrentTimestamp() }
        };

        try
        {
            await docRef.SetAsync(data, SetOptions.MergeAll);
        }
        catch (Exception e)
        {
            Debug.LogError($"[FirebaseManager] อัปเดตห้องไม่สำเร็จ: {e.Message}");
        }
    }

    /// <summary>ตั้งสถานะออนไลน์/ออฟไลน์ (เรียกตอนเข้า/ออกเกม)</summary>
    public async Task SetOnlineStatus(bool isOnline)
    {
        if (!IsReady) return;

        DocumentReference docRef = Db.Collection("players").Document(UserId);
        var data = new System.Collections.Generic.Dictionary<string, object>
        {
            { "isOnline", isOnline },
            { "lastSeen", Timestamp.GetCurrentTimestamp() }
        };

        try
        {
            await docRef.SetAsync(data, SetOptions.MergeAll);
        }
        catch (Exception e)
        {
            Debug.LogError($"[FirebaseManager] อัปเดตสถานะไม่สำเร็จ: {e.Message}");
        }
    }

    void OnApplicationQuit()
    {
        if (IsReady)
        {
            // Fire-and-forget: แอปกำลังจะปิด ไม่ await ได้
            _ = SetOnlineStatus(false);
        }
    }
}