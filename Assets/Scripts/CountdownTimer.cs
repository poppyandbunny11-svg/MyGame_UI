using UnityEngine;
using TMPro;
using Photon.Pun;
using ExitGames.Client.Photon;

public class CountdownTimer : MonoBehaviour
{
    public int startMinutes = 0;
    public int startSeconds = 0;
    public TMP_Text timerText;

    private float remainingTime;
    private bool isTimerRunning = false;
    private float syncInterval = 2f;
    private float syncTimer = 0f;

    // Key สำหรับเก็บค่า timer ใน PlayerCustomProperties
    public const string PropTimerKey = "timerRemain";
    public const string PropRoomKey = "timerRoom";

    public float RemainingTime => remainingTime;
    public float buttonTargetTime = 0f;

    void Start()
    {
        remainingTime = startMinutes * 60 + startSeconds;
        UpdateText();
    }

    void Update()
    {
        if (!isTimerRunning) return;

        bool isOnline = PhotonNetwork.IsConnectedAndReady && PhotonNetwork.InRoom;
        remainingTime -= isOnline ? Time.unscaledDeltaTime : Time.deltaTime;

        if (remainingTime <= 0f)
        {
            remainingTime = 0f;
            isTimerRunning = false;
            UpdateText();
            BroadcastTimerProps(isOnline);
            GameManager2D gm = FindObjectOfType<GameManager2D>();
            if (gm != null) gm.OnTimerExpired();
            return;
        }

        UpdateText();

        // 🌐 broadcast ค่า timer ทุก 2 วิ เพื่อให้ spectator อ่านได้
        if (isOnline)
        {
            syncTimer -= Time.unscaledDeltaTime;
            if (syncTimer <= 0f)
            {
                syncTimer = syncInterval;
                BroadcastTimerProps(true);
            }
        }
    }

    private void BroadcastTimerProps(bool isOnline)
    {
        if (!isOnline) return;
        var props = new Hashtable
        {
            [PropTimerKey] = remainingTime,
        };
        PhotonNetwork.LocalPlayer.SetCustomProperties(props);
    }

    // 🌐 spectator เรียกเพื่อแสดงเวลาของคนที่กำลังดู (ไม่กระทบ isTimerRunning)
    public void SetDisplayValue(float time)
    {
        remainingTime = time;
        UpdateText();
    }

    private void UpdateText()
    {
        if (timerText == null) return;
        int minutes = Mathf.FloorToInt(remainingTime / 60f);
        int seconds = Mathf.FloorToInt(remainingTime % 60f);
        timerText.text = string.Format("{0:00}:{1:00}", minutes, seconds);
    }

    public void ApplyLimit(float newTime)
    {
        if (remainingTime > newTime) { remainingTime = newTime; UpdateText(); }
    }

    public void ApplyButtonTime() => ApplyLimit(buttonTargetTime);

    public void ResetTimer()
    {
        remainingTime = startMinutes * 60 + startSeconds;
        UpdateText();
    }

    public void ResetAndStartTimer(float seconds)
    {
        remainingTime = seconds;
        isTimerRunning = true;
        syncTimer = 0f; // broadcast ทันทีเมื่อเริ่มใหม่
        UpdateText();
    }

    public void PauseTimer() => isTimerRunning = false;

    public void AddTime(float amount)
    {
        remainingTime += amount;
        UpdateText();
    }
}