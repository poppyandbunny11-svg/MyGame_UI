using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Popup แจ้งเตือนเมื่อมีเพื่อนเชิญเข้าห้อง — เด้งขึ้นอัตโนมัติแบบเรียลไทม์
///
/// วิธีตั้งค่าใน Unity Editor:
/// 1. สร้าง Panel ชื่อ "InvitePopup" ใน Canvas (ปิด SetActive ไว้ก่อน)
/// 2. ข้างในมี: TMP_Text "InviteMessageText", Button "AcceptInviteBtn", Button "DeclineInviteBtn"
/// 3. ติดสคริปต์นี้บน GameObject อื่นที่เปิดอยู่ตลอด (เช่น Canvas เอง — ห้ามติดบน popup
///    ที่ปิดอยู่ เพราะ Start จะไม่ทำงาน) แล้วลาก popup + ปุ่มใส่ Inspector
/// </summary>
public class RoomInvitePopupUI : MonoBehaviour
{
    [Header("Popup Elements")]
    public GameObject invitePopupPanel;      // ตัว Panel popup (ปิดไว้ตอนเริ่ม)
    public TMP_Text inviteMessageText;       // "XXX เชิญคุณเข้าห้อง YYYY"
    public Button acceptButton;
    public Button declineButton;

    private RoomInviteManager.RoomInviteInfo currentInvite;

    void Start()
    {
        if (invitePopupPanel != null) invitePopupPanel.SetActive(false);

        if (acceptButton != null) acceptButton.onClick.AddListener(OnAccept);
        if (declineButton != null) declineButton.onClick.AddListener(OnDecline);

        if (RoomInviteManager.Instance != null)
        {
            RoomInviteManager.Instance.OnIncomingInvitesUpdated += CheckForNewInvite;
            CheckForNewInvite(); // เช็คของที่ค้างอยู่ตอนเปิดฉาก
        }
        else
        {
            Debug.LogError("[RoomInvitePopupUI] หา RoomInviteManager ไม่เจอในฉาก!");
        }
    }

    void OnDestroy()
    {
        if (RoomInviteManager.Instance != null)
            RoomInviteManager.Instance.OnIncomingInvitesUpdated -= CheckForNewInvite;
    }

    private void CheckForNewInvite()
    {
        // แสดงทีละ 1 คำเชิญ (ตัวแรกในคิว) — ถ้ามีหลายอัน อันถัดไปจะเด้งหลังจัดการอันแรกเสร็จ
        var invites = RoomInviteManager.Instance.CachedIncomingInvites;

        if (invites.Count == 0)
        {
            currentInvite = null;
            if (invitePopupPanel != null) invitePopupPanel.SetActive(false);
            return;
        }

        // มีคำเชิญใหม่ และยังไม่ได้โชว์อันไหนอยู่
        if (currentInvite == null || !StillPending(currentInvite))
        {
            currentInvite = invites[0];
            if (inviteMessageText != null)
                inviteMessageText.text = $"{currentInvite.fromName} เชิญคุณเข้าห้อง {currentInvite.roomCode}";
            if (invitePopupPanel != null) invitePopupPanel.SetActive(true);
        }
    }

    private bool StillPending(RoomInviteManager.RoomInviteInfo invite)
    {
        foreach (var i in RoomInviteManager.Instance.CachedIncomingInvites)
            if (i.inviteId == invite.inviteId) return true;
        return false;
    }

    private void OnAccept()
    {
        if (currentInvite == null) return;

        // ⚠️ ต้องไม่อยู่ในห้องอื่นอยู่แล้ว (Photon ห้าม join ซ้อน)
        if (Photon.Pun.PhotonNetwork.InRoom)
        {
            if (inviteMessageText != null)
                inviteMessageText.text = "คุณอยู่ในห้องอื่นอยู่ ต้องออกจากห้องก่อนถึงจะเข้าร่วมได้";
            return;
        }

        RoomInviteManager.Instance.AcceptInvite(currentInvite);
        currentInvite = null;
        if (invitePopupPanel != null) invitePopupPanel.SetActive(false);
    }

    private void OnDecline()
    {
        if (currentInvite == null) return;

        RoomInviteManager.Instance.DeclineInvite(currentInvite);
        currentInvite = null;
        if (invitePopupPanel != null) invitePopupPanel.SetActive(false);
        // ถ้ามีคำเชิญอันถัดไปในคิว listener จะเรียก CheckForNewInvite ให้เอง
    }
}