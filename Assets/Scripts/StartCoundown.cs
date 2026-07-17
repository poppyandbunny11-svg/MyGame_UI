using System.Collections;
using UnityEngine;
using TMPro;

/// <summary>
/// Display a countdown sequence ("3 2 1 เริ่ม!") when the scene starts or when triggered.
/// During the countdown, player movement (joystick), buttons, timer, and other
/// gameplay elements are disabled. After the countdown completes, all systems are enabled.
/// </summary>
public class StartCoundown : MonoBehaviour
{
    [Header("UI Display")]
    [Tooltip("TextMeshProUGUI component to display the countdown text.")]
    public TextMeshProUGUI countdownText;

    [Header("Game Systems to Disable")]
    [Tooltip("Character movement controller (uses joystick).")]
    public Move playerMove;
    
    [Tooltip("Timer button component.")]
    public TimerButton timerButton;
    
    [Tooltip("The CountdownTimer itself.")]
    public CountdownTimer countdownTimer;

    [Tooltip("UI Button that should be disabled during countdown.")]
    public UnityEngine.UI.Button uiButton;

    [Header("Settings")]
    [Tooltip("Start countdown automatically on scene load.")]
    public bool autoStartOnLoad = true;

    private bool countingDown = false;

    /// <summary>true ระหว่างที่กำลังนับถอยหลัง 3-2-1 (ล็อกการขยับ) — ให้ Turret เช็คก่อนเริ่มยิง</summary>
    public bool IsCountingDown => countingDown;

    [Tooltip("เวลาสูงสุดที่จะรอให้ตัวละครของเรา spawn เสร็จ ก่อนเริ่มนับถอยหลัง")]
    public float waitForPlayerTimeout = 5f;

    void Start()
    {
        if (autoStartOnLoad)
        {
            StartCountdown();
        }
    }

    /// <summary>
    /// Manually trigger the countdown sequence.
    /// </summary>
    public void StartCountdown()
    {
        if (countingDown)
            return;

        StartCoroutine(CountdownSequence());
    }

    // 🌐 ตัวละครตอนนี้ถูก spawn ตอนรันไทม์ (PhotonNetwork.Instantiate / Instantiate) แทนการวางตายตัวในฉาก
    // จึงไม่มีให้ลากผูกใน Inspector ล่วงหน้าได้อีกแล้ว ต้องหาเองตอนรันไทม์
    private Move FindLocalPlayerMove()
    {
        Move[] allMoves = FindObjectsOfType<Move>();
        foreach (Move m in allMoves)
        {
            if (m.IsLocalPlayer()) return m;
        }
        return null;
    }

    private IEnumerator CountdownSequence()
    {
        countingDown = true;

        // 🌐 ล็อกการขยับให้ทันก่อนแสดงตัวเลข "3" ตัวแรก: รอจนกว่าจะเจอตัวละครของเราเอง
        float waited = 0f;
        while (playerMove == null && waited < waitForPlayerTimeout)
        {
            playerMove = FindLocalPlayerMove();
            if (playerMove != null) break;
            waited += Time.deltaTime;
            yield return null;
        }

        if (playerMove == null)
        {
            Debug.LogError("[StartCoundown] หาตัวละครของผู้เล่นไม่เจอภายในเวลาที่กำหนด! การล็อกการขยับช่วงนับถอยหลังอาจไม่ทำงาน");
        }

        // Disable gameplay systems
        DisableGameplay();

        // Show the countdown text
        if (countdownText != null)
            countdownText.gameObject.SetActive(true);

        // Display "3"
        if (countdownText != null)
            countdownText.text = "3";
        yield return new WaitForSeconds(1f);

        // Display "2"
        if (countdownText != null)
            countdownText.text = "2";
        yield return new WaitForSeconds(1f);

        // Display "1"
        if (countdownText != null)
            countdownText.text = "1";
        yield return new WaitForSeconds(1f);

        // Display "เริ่ม!" (Start!)
        if (countdownText != null)
            countdownText.text = "START!";
        yield return new WaitForSeconds(0.5f);

        // Hide the countdown display and re-enable gameplay
        if (countdownText != null)
            countdownText.gameObject.SetActive(false);

        EnableGameplay();
        countingDown = false;
    }

    private void DisableGameplay()
    {
        // Disable player movement
        if (playerMove != null)
            playerMove.enabled = false;

        // Disable timer button
        if (timerButton != null)
            timerButton.enabled = false;

        // Disable UI button interaction
        if (uiButton != null)
            uiButton.enabled = false;

        // Optionally disable the timer itself
        if (countdownTimer != null)
            countdownTimer.enabled = false;
    }

    private void EnableGameplay()
    {
        // Re-enable all systems
        if (playerMove != null)
            playerMove.enabled = true;

        if (timerButton != null)
            timerButton.enabled = true;

        if (uiButton != null)
            uiButton.enabled = true;

        if (countdownTimer != null)
            countdownTimer.enabled = true;
    }
}