using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;

/// <summary>
/// UI หลักของระบบเพื่อน — รวม 3 ส่วนในหน้าเดียว:
/// 1. ช่องค้นหา + ปุ่มส่งคำขอเป็นเพื่อน
/// 2. รายการคำขอที่เข้ามา (ปุ่มรับ/ปฏิเสธ)
/// 3. รายชื่อเพื่อน (สถานะออนไลน์ + ปุ่มเชิญเข้าห้อง)
///
/// วิธีตั้งค่าใน Unity Editor:
/// 1. สร้าง Panel ชื่อ "FriendsPanel" ใน Canvas ของฉาก Lobby
/// 2. ข้างในสร้าง:
///    - TMP_InputField ชื่อ "SearchInput" + Button "SearchBtn"
///    - Text "SearchResultText" (แสดงผลการค้นหา)
///    - ScrollView "RequestsList" → Content ลากใส่ช่อง requestsContainer
///    - ScrollView "FriendsList" → Content ลากใส่ช่อง friendsContainer
/// 3. สร้าง Prefab แถวรายการ 2 แบบ (ดูคำอธิบายที่ field ด้านล่าง)
/// 4. ติดสคริปต์นี้บน FriendsPanel แล้วลากทุกอย่างใส่ Inspector
/// </summary>
public class FriendsPanelUI : MonoBehaviour
{
    [Header("--- ส่วนค้นหาเพื่อน ---")]
    public TMP_InputField searchInput;
    public Button searchButton;
    public TMP_Text searchResultText;      // โชว์ผลค้นหา/ข้อความ error
    public Button sendRequestButton;       // ปุ่มส่งคำขอ (โชว์เมื่อเจอผู้เล่น)

    [Header("--- รายการคำขอเป็นเพื่อน (ขาเข้า) ---")]
    [Tooltip("Content ของ ScrollView คำขอ")]
    public Transform requestsContainer;
    [Tooltip("Prefab แถวคำขอ: มี TMP_Text ชื่อ 'NameText', Button ชื่อ 'AcceptBtn', Button ชื่อ 'DeclineBtn'")]
    public GameObject requestEntryPrefab;

    [Header("--- รายชื่อเพื่อน ---")]
    [Tooltip("Content ของ ScrollView เพื่อน")]
    public Transform friendsContainer;
    [Tooltip("Prefab แถวเพื่อน: มี TMP_Text ชื่อ 'NameText', TMP_Text ชื่อ 'StatusText', Button ชื่อ 'InviteBtn'")]
    public GameObject friendEntryPrefab;

    // ผลการค้นหาล่าสุด (เก็บไว้ให้ปุ่มส่งคำขอใช้)
    private FriendSystem.PlayerSearchResult lastSearchResult;

    void Start()
    {
        if (searchButton != null) searchButton.onClick.AddListener(OnClickSearch);
        if (sendRequestButton != null)
        {
            sendRequestButton.onClick.AddListener(OnClickSendRequest);
            sendRequestButton.gameObject.SetActive(false);
        }

        // สมัครฟัง event แบบเรียลไทม์ — list จะรีเฟรชเองอัตโนมัติเมื่อข้อมูลเปลี่ยน
        if (FriendSystem.Instance != null)
        {
            FriendSystem.Instance.OnFriendsListUpdated += RefreshFriendsList;
            FriendSystem.Instance.OnIncomingRequestsUpdated += RefreshRequestsList;

            // วาดครั้งแรกด้วยข้อมูล cache ที่มีอยู่
            RefreshFriendsList();
            RefreshRequestsList();
        }
        else
        {
            Debug.LogError("[FriendsPanelUI] หา FriendSystem ไม่เจอ! เช็คว่ามี GameObject ที่ติด FriendSystem.cs ในฉากหรือยัง");
        }
    }

    void OnDestroy()
    {
        if (FriendSystem.Instance != null)
        {
            FriendSystem.Instance.OnFriendsListUpdated -= RefreshFriendsList;
            FriendSystem.Instance.OnIncomingRequestsUpdated -= RefreshRequestsList;
        }
    }

    // ==========================================
    // ค้นหาเพื่อน
    // ==========================================
    private async void OnClickSearch()
    {
        lastSearchResult = null;
        if (sendRequestButton != null) sendRequestButton.gameObject.SetActive(false);

        string name = searchInput != null ? searchInput.text.Trim() : "";
        if (string.IsNullOrEmpty(name))
        {
            SetSearchText("กรุณากรอกชื่อที่ต้องการค้นหา");
            return;
        }

        SetSearchText("กำลังค้นหา...");
        var results = await FriendSystem.Instance.SearchPlayerByName(name);

        if (results.Count == 0)
        {
            SetSearchText($"ไม่พบผู้เล่นชื่อ '{name}'");
            return;
        }

        lastSearchResult = results[0];
        SetSearchText($"พบผู้เล่น: {lastSearchResult.displayName}");
        if (sendRequestButton != null) sendRequestButton.gameObject.SetActive(true);
    }

    private async void OnClickSendRequest()
    {
        if (lastSearchResult == null) return;

        if (sendRequestButton != null) sendRequestButton.interactable = false;

        bool ok = await FriendSystem.Instance.SendFriendRequest(lastSearchResult.uid, lastSearchResult.displayName);
        SetSearchText(ok
            ? $"ส่งคำขอถึง {lastSearchResult.displayName} แล้ว!"
            : "ส่งไม่สำเร็จ (อาจเป็นเพื่อนกันแล้ว หรือส่งค้างอยู่)");

        if (sendRequestButton != null)
        {
            sendRequestButton.interactable = true;
            sendRequestButton.gameObject.SetActive(false);
        }
    }

    private void SetSearchText(string msg)
    {
        if (searchResultText != null) searchResultText.text = msg;
    }

    // ==========================================
    // รายการคำขอขาเข้า
    // ==========================================
    private void RefreshRequestsList()
    {
        if (requestsContainer == null || requestEntryPrefab == null) return;

        // ล้างของเก่า
        foreach (Transform child in requestsContainer) Destroy(child.gameObject);

        foreach (var req in FriendSystem.Instance.CachedIncomingRequests)
        {
            GameObject entry = Instantiate(requestEntryPrefab, requestsContainer);

            TMP_Text nameText = FindChildComponent<TMP_Text>(entry, "NameText");
            if (nameText != null) nameText.text = req.fromName;

            Button acceptBtn = FindChildComponent<Button>(entry, "AcceptBtn");
            if (acceptBtn != null)
            {
                var captured = req; // จับค่าไว้กัน closure ชี้ผิดตัว
                acceptBtn.onClick.AddListener(async () =>
                {
                    acceptBtn.interactable = false;
                    await FriendSystem.Instance.AcceptFriendRequest(captured);
                    // list จะรีเฟรชเองผ่าน listener ไม่ต้องเรียกอะไรเพิ่ม
                });
            }

            Button declineBtn = FindChildComponent<Button>(entry, "DeclineBtn");
            if (declineBtn != null)
            {
                var captured = req;
                declineBtn.onClick.AddListener(async () =>
                {
                    declineBtn.interactable = false;
                    await FriendSystem.Instance.DeclineFriendRequest(captured);
                });
            }
        }
    }

    // ==========================================
    // รายชื่อเพื่อน
    // ==========================================
    private void RefreshFriendsList()
    {
        if (friendsContainer == null || friendEntryPrefab == null) return;

        foreach (Transform child in friendsContainer) Destroy(child.gameObject);

        foreach (var friend in FriendSystem.Instance.CachedFriends)
        {
            GameObject entry = Instantiate(friendEntryPrefab, friendsContainer);

            TMP_Text nameText = FindChildComponent<TMP_Text>(entry, "NameText");
            if (nameText != null) nameText.text = friend.displayName;

            TMP_Text statusText = FindChildComponent<TMP_Text>(entry, "StatusText");
            if (statusText != null)
            {
                if (!friend.isOnline)
                    statusText.text = "<color=#888888>ออฟไลน์</color>";
                else if (!string.IsNullOrEmpty(friend.currentRoom))
                    statusText.text = $"<color=#44CC44>ออนไลน์ (ห้อง {friend.currentRoom})</color>";
                else
                    statusText.text = "<color=#44CC44>ออนไลน์</color>";
            }

            Button inviteBtn = FindChildComponent<Button>(entry, "InviteBtn");
            if (inviteBtn != null)
            {
                // เชิญได้เฉพาะเมื่อ: เราอยู่ในห้อง + เพื่อนออนไลน์
                bool canInvite = Photon.Pun.PhotonNetwork.InRoom && friend.isOnline;
                inviteBtn.interactable = canInvite;

                var captured = friend;
                inviteBtn.onClick.AddListener(async () =>
                {
                    inviteBtn.interactable = false;
                    bool ok = await RoomInviteManager.Instance.InviteFriendToRoom(captured.uid, captured.displayName);
                    if (!ok) inviteBtn.interactable = true;
                });
            }
        }
    }

    // ==========================================
    // Helper: หา component ใน child ตามชื่อ
    // ==========================================
    private T FindChildComponent<T>(GameObject parent, string childName) where T : Component
    {
        Transform child = FindDeepChild(parent.transform, childName);
        return child != null ? child.GetComponent<T>() : null;
    }

    private Transform FindDeepChild(Transform parent, string name)
    {
        foreach (Transform child in parent)
        {
            if (child.name == name) return child;
            Transform found = FindDeepChild(child, name);
            if (found != null) return found;
        }
        return null;
    }
}