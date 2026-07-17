using UnityEngine;
using UnityEngine.UI;
using Photon.Pun;

/// <summary>
/// ปุ่ม Finish — ส่ง RPC ผ่าน PhotonView ของตัวละคร (Move.cs) แทนการใส่ PhotonView บนปุ่ม UI
/// </summary>
public class TimerButton : MonoBehaviour
{
    public CountdownTimer countdownTimer;
    public Button uiButton;
    public float buttonTargetTime = 0f;

    private int readyCount = 0;
    private bool hasPressed = false;

    void Awake()
    {
        if (uiButton != null)
            uiButton.onClick.AddListener(OnButtonPressed);
        if (countdownTimer == null)
            countdownTimer = FindObjectOfType<CountdownTimer>();
    }

    public void OnButtonPressed()
    {
        if (hasPressed) return;
        hasPressed = true;

        bool isOnline = PhotonNetwork.IsConnectedAndReady && PhotonNetwork.InRoom;

        if (!isOnline)
        {
            // ออฟไลน์: เรียกตรง ๆ ไม่ต้องผ่าน RPC
            OnRPCPlayerReady(0);
            return;
        }

        // หาตัวละครของเราแล้วให้มันส่ง RPC แทน
        // เพราะ RPC_PlayerReady ต้องอยู่บน GameObject เดียวกับ PhotonView
        foreach (Move m in FindObjectsOfType<Move>())
        {
            if (m.IsLocalPlayer())
            {
                m.SendReadyRPC();
                return;
            }
        }

        Debug.LogError("[TimerButton] หาตัวละครของเราไม่เจอ ไม่สามารถส่ง RPC ได้");
    }

    /// <summary>ถูกเรียกจาก Move.RPC_PlayerReady ทุกเครื่อง</summary>
    public void OnRPCPlayerReady(int actorNumber)
    {
        readyCount++;
        ShowReadyIconForActor(actorNumber);

        int aliveCount = CountAlivePlayers();
        Debug.Log($"[TimerButton] ผู้เล่น {actorNumber} กด Finish ({readyCount}/{aliveCount})");

        if (readyCount >= aliveCount && aliveCount > 0)
        {
            Debug.Log("[TimerButton] ทุกคนพร้อมแล้ว! ลดเวลา");
            if (countdownTimer != null)
                countdownTimer.ApplyLimit(buttonTargetTime);
        }
    }

    public void ResetReadyState()
    {
        readyCount = 0;
        hasPressed = false;
        foreach (var icon in FindObjectsOfType<FinishReadyIcon>())
            icon.HideIcon();
    }

    private int CountAlivePlayers()
    {
        bool isOnline = PhotonNetwork.IsConnectedAndReady && PhotonNetwork.InRoom;
        if (!isOnline) return 1;
        int count = 0;
        foreach (var m in FindObjectsOfType<Move>())
            if (m.gameObject.activeSelf) count++;
        return Mathf.Max(count, 1);
    }

    private void ShowReadyIconForActor(int actorNumber)
    {
        bool isOnline = PhotonNetwork.IsConnectedAndReady && PhotonNetwork.InRoom;
        foreach (var m in FindObjectsOfType<Move>())
        {
            if (!m.gameObject.activeSelf) continue;
            bool match;
            if (isOnline)
            {
                PhotonView pv = m.GetComponent<PhotonView>();
                if (pv == null) continue;
                // ✅ ใช้ IsMine + LocalPlayer.ActorNumber สำหรับตัวเราเอง กัน pv.Owner เป็น null
                if (pv.IsMine)
                    match = (PhotonNetwork.LocalPlayer.ActorNumber == actorNumber);
                else
                    match = (pv.Owner != null && pv.Owner.ActorNumber == actorNumber);
            }
            else match = true; // ออฟไลน์มีตัวเดียว = ตัวเอง

            if (match)
            {
                var icon = m.GetComponentInChildren<FinishReadyIcon>(true);
                if (icon != null)
                    icon.ShowIcon();
                else
                    Debug.LogWarning($"[TimerButton] หา FinishReadyIcon บนตัวละคร {m.gameObject.name} ไม่เจอ! เช็กว่าได้สร้าง child ชื่อ FinishIcon ไว้ใน prefab หรือยัง");
                break;
            }
        }
    }
}