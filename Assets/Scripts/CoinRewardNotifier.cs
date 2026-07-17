using UnityEngine;
using TMPro;
using System.Collections;

public class CoinRewardNotifier : MonoBehaviour
{
    // สร้าง Instance กลางเพื่อให้ GameManager ในห้องส่งสัญญาณมาเรียกใช้ได้ง่ายๆ
    public static CoinRewardNotifier Instance;

    [Header("ลากตัว Text UI แจ้งเตือนมาใส่ที่นี่")]
    public TMP_Text notifyText;

    private Coroutine hideCoroutine;

    void Awake()
    {
        // ล็อกตัวแปรคุมระบบในฉากนั้นๆ
        Instance = this;

        // เช็กเผื่อลืมเปิดใช้งานตอนเริ่มเกม ให้สั่งปิดซ่อนไว้ก่อน
        if (notifyText != null)
        {
            notifyText.gameObject.SetActive(false);
        }
    }

    // ฟังก์ชันสำหรับให้สคริปต์คุมห้อง/คุมด่าน เรียกใช้งานตอนแจกเงิน
    public void ShowReward(int coinAmount)
    {
        if (notifyText == null) return;

        // ใส่ข้อความจำนวนเงิน (เช่น +10 )
        notifyText.text = $"คำตอบถูกต้อง! +{coinAmount}";

        // เปิดตัว UI ให้แสดงผลบนหน้าจอ
        notifyText.gameObject.SetActive(true);

        // ป้องกันบั๊ก: ถ้าผู้เล่นผ่านห้องรัวๆ แล้วของเก่ากำลังนับเวลาถอยหลังอยู่ ให้ยกเลิกอันเก่าแล้วเริ่มนับ 3 วินาทีใหม่ทันที
        if (hideCoroutine != null)
        {
            StopCoroutine(hideCoroutine);
        }

        // สั่งให้นับเวลาถอยหลัง 3 วินาทีเพื่อปิดตัวเอง
        hideCoroutine = StartCoroutine(HideNotificationAfterDelay(3f));
    }

    // ฟังก์ชันนับเวลาถอยหลัง
    private IEnumerator HideNotificationAfterDelay(float delay)
    {
        yield return new WaitForSeconds(delay);
        
        // ครบ 3 วินาทีแล้ว สั่งปิดหน้าต่างข้อความซ่อนไปเหมือนเดิม
        notifyText.gameObject.SetActive(false);
    }
}
