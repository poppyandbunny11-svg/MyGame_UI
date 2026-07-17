using UnityEngine;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Linq;
using Firebase.Firestore;
using Firebase.Extensions;

/// <summary>
/// ระบบเพื่อน — ค้นหาผู้เล่น, ส่ง/รับ/ปฏิเสธคำขอเป็นเพื่อน, ดึงรายชื่อเพื่อนแบบเรียลไทม์
///
/// Firestore schema เพิ่มเติมจาก FirebaseManager:
/// - collection "friendRequests" / doc = auto-id
///     - fromUid, fromName, toUid, status ("pending"/"accepted"/"declined"), createdAt
/// - collection "friendships" / doc = "{uidA}_{uidB}" (เรียง UID ตามตัวอักษรเพื่อไม่ให้ซ้ำ)
///     - uids: [uidA, uidB], createdAt
///
/// ผูกไว้กับ GameObject เดียวกับ FirebaseManager หรือแยกก็ได้ (แค่ต้องรอ FirebaseManager.IsReady ก่อนใช้งาน)
/// </summary>
public class FriendSystem : MonoBehaviour
{
    public static FriendSystem Instance { get; private set; }

    [Serializable]
    public class PlayerSearchResult
    {
        public string uid;
        public string displayName;
    }

    [Serializable]
    public class FriendRequestInfo
    {
        public string requestId;
        public string fromUid;
        public string fromName;
    }

    [Serializable]
    public class FriendInfo
    {
        public string uid;
        public string displayName;
        public bool isOnline;
        public string currentRoom;
    }

    // เก็บรายชื่อเพื่อนล่าสุดไว้ให้ UI เรียกดูได้ (อัปเดตอัตโนมัติผ่าน listener)
    public List<FriendInfo> CachedFriends { get; private set; } = new List<FriendInfo>();
    public List<FriendRequestInfo> CachedIncomingRequests { get; private set; } = new List<FriendRequestInfo>();

    public event Action OnFriendsListUpdated;
    public event Action OnIncomingRequestsUpdated;

    private ListenerRegistration friendsListener;
    private ListenerRegistration requestsListener;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    void Start()
    {
        if (FirebaseManager.Instance.IsReady)
            StartListening();
        else
            FirebaseManager.Instance.OnFirebaseReady += StartListening;
    }

    private void StartListening()
    {
        ListenForIncomingRequests();
        ListenForFriendsList();
    }

    // ==========================================
    // ค้นหาผู้เล่นด้วยชื่อ (exact match, ไม่สนตัวพิมพ์เล็กใหญ่)
    // ==========================================
    public async Task<List<PlayerSearchResult>> SearchPlayerByName(string name)
    {
        var results = new List<PlayerSearchResult>();
        if (string.IsNullOrWhiteSpace(name)) return results;

        var db = FirebaseManager.Instance.Db;
        string nameLower = name.ToLowerInvariant();

        Query query = db.Collection("players").WhereEqualTo("displayNameLower", nameLower);
        QuerySnapshot snapshot = await query.GetSnapshotAsync();

        foreach (DocumentSnapshot doc in snapshot.Documents)
        {
            string uid = doc.Id;
            if (uid == FirebaseManager.Instance.UserId) continue; // ไม่แสดงตัวเอง

            results.Add(new PlayerSearchResult
            {
                uid = uid,
                displayName = doc.GetValue<string>("displayName")
            });
        }

        return results;
    }

    // ==========================================
    // ส่งคำขอเป็นเพื่อน
    // ==========================================
    public async Task<bool> SendFriendRequest(string toUid, string toName)
    {
        var db = FirebaseManager.Instance.Db;
        string myUid = FirebaseManager.Instance.UserId;

        if (toUid == myUid)
        {
            Debug.LogWarning("[FriendSystem] ส่งคำขอหาตัวเองไม่ได้");
            return false;
        }

        // เช็คว่าเป็นเพื่อนกันอยู่แล้วหรือยัง
        if (await IsAlreadyFriend(toUid))
        {
            Debug.LogWarning("[FriendSystem] เป็นเพื่อนกันอยู่แล้ว");
            return false;
        }

        // เช็คว่าเคยส่งคำขอค้างอยู่หรือยัง (กันส่งซ้ำ)
        Query existing = db.Collection("friendRequests")
            .WhereEqualTo("fromUid", myUid)
            .WhereEqualTo("toUid", toUid)
            .WhereEqualTo("status", "pending");
        QuerySnapshot existingSnap = await existing.GetSnapshotAsync();
        if (existingSnap.Count > 0)
        {
            Debug.LogWarning("[FriendSystem] ส่งคำขอไปแล้ว รอการตอบรับอยู่");
            return false;
        }

        string myName = await GetMyDisplayName();

        var data = new Dictionary<string, object>
        {
            { "fromUid", myUid },
            { "fromName", myName },
            { "toUid", toUid },
            { "toName", toName },
            { "status", "pending" },
            { "createdAt", Timestamp.GetCurrentTimestamp() }
        };

        await db.Collection("friendRequests").AddAsync(data);
        Debug.Log($"[FriendSystem] ส่งคำขอเป็นเพื่อนถึง {toName} แล้ว");
        return true;
    }

    // ==========================================
    // รับ / ปฏิเสธ คำขอเป็นเพื่อน
    // ==========================================
    public async Task AcceptFriendRequest(FriendRequestInfo request)
    {
        var db = FirebaseManager.Instance.Db;
        string myUid = FirebaseManager.Instance.UserId;

        // 1. สร้าง friendship document (ใช้ uid คู่เรียงตามตัวอักษรกันซ้ำ)
        string friendshipId = GetFriendshipId(myUid, request.fromUid);
        var friendshipData = new Dictionary<string, object>
        {
            { "uids", new List<string> { myUid, request.fromUid } },
            { "createdAt", Timestamp.GetCurrentTimestamp() }
        };
        await db.Collection("friendships").Document(friendshipId).SetAsync(friendshipData);

        // 2. อัปเดตสถานะคำขอเป็น accepted (เก็บประวัติไว้ ไม่ลบทิ้ง)
        await db.Collection("friendRequests").Document(request.requestId)
            .UpdateAsync("status", "accepted");

        Debug.Log($"[FriendSystem] รับคำขอเป็นเพื่อนจาก {request.fromName} แล้ว");
    }

    public async Task DeclineFriendRequest(FriendRequestInfo request)
    {
        var db = FirebaseManager.Instance.Db;
        await db.Collection("friendRequests").Document(request.requestId)
            .UpdateAsync("status", "declined");
        Debug.Log($"[FriendSystem] ปฏิเสธคำขอจาก {request.fromName} แล้ว");
    }

    // ==========================================
    // ลบเพื่อน
    // ==========================================
    public async Task RemoveFriend(string friendUid)
    {
        var db = FirebaseManager.Instance.Db;
        string myUid = FirebaseManager.Instance.UserId;
        string friendshipId = GetFriendshipId(myUid, friendUid);

        await db.Collection("friendships").Document(friendshipId).DeleteAsync();
        Debug.Log("[FriendSystem] ลบเพื่อนแล้ว");
    }

    // ==========================================
    // Listener: คำขอเพื่อนที่เข้ามาใหม่ (real-time)
    // ==========================================
    private void ListenForIncomingRequests()
    {
        var db = FirebaseManager.Instance.Db;
        string myUid = FirebaseManager.Instance.UserId;

        Query query = db.Collection("friendRequests")
            .WhereEqualTo("toUid", myUid)
            .WhereEqualTo("status", "pending");

        requestsListener = query.Listen(snapshot =>
        {
            CachedIncomingRequests.Clear();
            foreach (DocumentSnapshot doc in snapshot.Documents)
            {
                CachedIncomingRequests.Add(new FriendRequestInfo
                {
                    requestId = doc.Id,
                    fromUid = doc.GetValue<string>("fromUid"),
                    fromName = doc.GetValue<string>("fromName")
                });
            }
            OnIncomingRequestsUpdated?.Invoke();
        });
    }

    // ==========================================
    // Listener: รายชื่อเพื่อน + สถานะออนไลน์/ห้อง (real-time)
    // ==========================================
    private void ListenForFriendsList()
    {
        var db = FirebaseManager.Instance.Db;
        string myUid = FirebaseManager.Instance.UserId;

        Query query = db.Collection("friendships").WhereArrayContains("uids", myUid);

        friendsListener = query.Listen(async snapshot =>
        {
            var friendUids = new List<string>();
            foreach (DocumentSnapshot doc in snapshot.Documents)
            {
                List<object> uids = doc.GetValue<List<object>>("uids");
                foreach (object u in uids)
                {
                    string uidStr = u.ToString();
                    if (uidStr != myUid) friendUids.Add(uidStr);
                }
            }

            await RefreshFriendsData(friendUids);
        });
    }

    private async Task RefreshFriendsData(List<string> friendUids)
    {
        var db = FirebaseManager.Instance.Db;
        var newList = new List<FriendInfo>();

        foreach (string uid in friendUids)
        {
            DocumentSnapshot doc = await db.Collection("players").Document(uid).GetSnapshotAsync();
            if (!doc.Exists) continue;

            newList.Add(new FriendInfo
            {
                uid = uid,
                displayName = doc.GetValue<string>("displayName"),
                isOnline = doc.ContainsField("isOnline") && doc.GetValue<bool>("isOnline"),
                currentRoom = doc.ContainsField("currentRoom") ? doc.GetValue<string>("currentRoom") : ""
            });
        }

        CachedFriends = newList;
        OnFriendsListUpdated?.Invoke();
    }

    // ==========================================
    // Helpers
    // ==========================================
    private async Task<bool> IsAlreadyFriend(string otherUid)
    {
        var db = FirebaseManager.Instance.Db;
        string myUid = FirebaseManager.Instance.UserId;
        string friendshipId = GetFriendshipId(myUid, otherUid);
        DocumentSnapshot doc = await db.Collection("friendships").Document(friendshipId).GetSnapshotAsync();
        return doc.Exists;
    }

    private async Task<string> GetMyDisplayName()
    {
        var db = FirebaseManager.Instance.Db;
        DocumentSnapshot doc = await db.Collection("players").Document(FirebaseManager.Instance.UserId).GetSnapshotAsync();
        return doc.Exists && doc.ContainsField("displayName") ? doc.GetValue<string>("displayName") : "Unknown";
    }

    /// <summary>สร้าง ID ของ friendship document โดยเรียง UID ตามตัวอักษรเสมอ กันสร้างซ้ำสองทิศทาง</summary>
    private string GetFriendshipId(string uidA, string uidB)
    {
        var sorted = new List<string> { uidA, uidB };
        sorted.Sort(string.CompareOrdinal);
        return $"{sorted[0]}_{sorted[1]}";
    }

    void OnDestroy()
    {
        friendsListener?.Stop();
        requestsListener?.Stop();
    }
}