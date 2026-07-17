using UnityEngine;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Firebase.Firestore;
using Photon.Pun;

/// <summary>
/// ระบบเชิญเพื่อนเข้าห้อง — ใช้ Firestore เป็นตัวกลางส่งคำเชิญ (พร้อม room code ของ Photon)
/// ให้เพื่อนเห็นแบบเรียลไทม์ แล้วกดเข้าร่วมห้องผ่าน PhotonNetwork.JoinRoom() ได้ทันที
///
/// Firestore schema:
/// - collection "roomInvites" / doc = auto-id
///     - fromUid, fromName, toUid, roomCode, status ("pending"/"accepted"/"declined"/"expired"), createdAt
///
/// ผูกไว้ในฉาก Lobby (ฉากเดียวกับ RoomController) ต้องลาก RoomController มาใส่ Inspector ด้วย
/// </summary>
public class RoomInviteManager : MonoBehaviour
{
    public static RoomInviteManager Instance { get; private set; }

    [Tooltip("ลาก RoomController ที่มีอยู่ในฉากมาใส่ที่นี่ เพื่อเรียก JoinRoom ตอนกดรับคำเชิญ")]
    public RoomController roomController;

    [Serializable]
    public class RoomInviteInfo
    {
        public string inviteId;
        public string fromUid;
        public string fromName;
        public string roomCode;
    }

    public List<RoomInviteInfo> CachedIncomingInvites { get; private set; } = new List<RoomInviteInfo>();
    public event Action OnIncomingInvitesUpdated;

    private ListenerRegistration invitesListener;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    void Start()
    {
        if (FirebaseManager.Instance.IsReady)
            ListenForInvites();
        else
            FirebaseManager.Instance.OnFirebaseReady += ListenForInvites;
    }

    // ==========================================
    // ส่งคำเชิญเข้าห้องปัจจุบัน (ต้องอยู่ใน Photon Room แล้วเท่านั้น)
    // ==========================================
    public async Task<bool> InviteFriendToRoom(string friendUid, string friendName)
    {
        if (!PhotonNetwork.InRoom)
        {
            Debug.LogWarning("[RoomInviteManager] ยังไม่ได้อยู่ในห้อง ไม่สามารถเชิญได้");
            return false;
        }

        var db = FirebaseManager.Instance.Db;
        string myUid = FirebaseManager.Instance.UserId;
        string myName = PhotonNetwork.NickName;
        string roomCode = PhotonNetwork.CurrentRoom.Name;

        var data = new Dictionary<string, object>
        {
            { "fromUid", myUid },
            { "fromName", myName },
            { "toUid", friendUid },
            { "roomCode", roomCode },
            { "status", "pending" },
            { "createdAt", Timestamp.GetCurrentTimestamp() }
        };

        await db.Collection("roomInvites").AddAsync(data);
        Debug.Log($"[RoomInviteManager] เชิญ {friendName} เข้าห้อง {roomCode} แล้ว");
        return true;
    }

    // ==========================================
    // Listener: คำเชิญที่เข้ามาใหม่ (real-time)
    // ==========================================
    private void ListenForInvites()
    {
        var db = FirebaseManager.Instance.Db;
        string myUid = FirebaseManager.Instance.UserId;

        Query query = db.Collection("roomInvites")
            .WhereEqualTo("toUid", myUid)
            .WhereEqualTo("status", "pending");

        invitesListener = query.Listen(snapshot =>
        {
            CachedIncomingInvites.Clear();
            foreach (DocumentSnapshot doc in snapshot.Documents)
            {
                CachedIncomingInvites.Add(new RoomInviteInfo
                {
                    inviteId = doc.Id,
                    fromUid = doc.GetValue<string>("fromUid"),
                    fromName = doc.GetValue<string>("fromName"),
                    roomCode = doc.GetValue<string>("roomCode")
                });
            }
            OnIncomingInvitesUpdated?.Invoke();
        });
    }

    // ==========================================
    // กดรับคำเชิญ → เข้าห้อง Photon ทันที
    // ==========================================
    public async void AcceptInvite(RoomInviteInfo invite)
    {
        var db = FirebaseManager.Instance.Db;
        await db.Collection("roomInvites").Document(invite.inviteId).UpdateAsync("status", "accepted");

        if (roomController != null)
        {
            // ใช้ API เดิมของ RoomController ที่มีอยู่แล้ว (join ด้วย room code)
            PhotonNetwork.JoinRoom(invite.roomCode);
        }
        else
        {
            Debug.LogWarning("[RoomInviteManager] ไม่ได้ผูก RoomController ไว้ ใช้ PhotonNetwork.JoinRoom ตรง ๆ แทน");
            PhotonNetwork.JoinRoom(invite.roomCode);
        }

        Debug.Log($"[RoomInviteManager] กำลังเข้าห้อง {invite.roomCode} จากคำเชิญของ {invite.fromName}");
    }

    public async void DeclineInvite(RoomInviteInfo invite)
    {
        var db = FirebaseManager.Instance.Db;
        await db.Collection("roomInvites").Document(invite.inviteId).UpdateAsync("status", "declined");
        Debug.Log($"[RoomInviteManager] ปฏิเสธคำเชิญจาก {invite.fromName} แล้ว");
    }

    void OnDestroy()
    {
        invitesListener?.Stop();
    }
}