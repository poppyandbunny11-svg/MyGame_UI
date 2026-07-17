using UnityEngine;
using TMPro;

public class PlayerPositionChecker : MonoBehaviour
{
    [Header("UI แสดงตัวเลขที่กำลังเหยียบ")]
    public TMP_Text currentNumberUI;

    [Header("เลเยอร์ของแผ่นพื้นคำตอบ")]
    public LayerMask floorLayer;

    private bool isCurrentlyOnCorrectSlot = false;

    // 🌐 ตัวละครของเพื่อนก็มีสคริปต์นี้ติดมาด้วย (อยู่บน Prefab เดียวกัน)
    // ต้องรู้ว่าตัวไหนเป็นของเราเอง ไม่งั้น GameManager อาจไปอ่านค่าผิดตัว
    private Move moveScript;
    private bool isLocalPlayer = true;

    // 🌐 GameManager2D ควรอ้างถึงตัวนี้แทนการใช้ FindObjectOfType<PlayerPositionChecker>()
    // เพราะถ้ามีตัวละครหลายตัวในฉาก (เรา + เพื่อน) FindObjectOfType อาจสุ่มได้ตัวของเพื่อนมา
    public static PlayerPositionChecker LocalInstance;

    private void Awake()
    {
        moveScript = GetComponent<Move>();
        isLocalPlayer = (moveScript == null) || moveScript.IsLocalPlayer();

        if (isLocalPlayer)
        {
            LocalInstance = this;

            // 🌐 UI "CurrentNumberText" อยู่บน Canvas ของฉาก ไม่ใช่ส่วนหนึ่งของตัว Prefab ผู้เล่น
            // ตอนนี้ตัวละครถูก Instantiate ขึ้นมาตอนรันไทม์ จึงลิงก์ค่านี้ใน Inspector ของ Prefab ล่วงหน้าไม่ได้
            // หาเฉพาะตัวเราเอง (ตัวของเพื่อนไม่ควรไปแก้ไข UI ของเรา)
            if (currentNumberUI == null)
            {
                GameObject textObj = GameObject.Find("CurrentNumberText");
                if (textObj != null)
                {
                    currentNumberUI = textObj.GetComponent<TMP_Text>();
                }

                if (currentNumberUI == null)
                {
                    Debug.LogError("[ERROR] หา UI 'CurrentNumberText' ในฉากไม่เจอ! เช็กชื่อ GameObject ให้ตรงกับที่ใช้ใน Canvas ของฉากนี้");
                }
            }
        }
    }

    private void Update()
    {
        // 🌐 ไม่ต้องเช็กพื้นใต้เท้าของตัวละครเพื่อน (เราสนใจแค่ว่าตัวเรายืนถูกช่องไหม)
        if (!isLocalPlayer) return;
        CheckFloorUnderneath();
    }

    void CheckFloorUnderneath()
    {
        RaycastHit2D hit = Physics2D.Raycast(transform.position, Vector2.zero, 0.1f, floorLayer);

        if (hit.collider != null)
        {
            AnswerSlot2D slot = hit.collider.GetComponent<AnswerSlot2D>();
            if (slot != null)
            {
                if (currentNumberUI != null)
                {
                    currentNumberUI.text = "เลขที่เหยียบอยู่: " + slot.GetMyNumber();
                }

                // จำไว้ว่าช่องที่เหยียบอยู่ตอนนี้ ถูกหรือผิด
                isCurrentlyOnCorrectSlot = slot.IsSlotCorrect();
                return;
            }
        }

        if (currentNumberUI != null)
        {
            currentNumberUI.text = "เลขที่เหยียบอยู่: -";
        }

        // ถ้าไม่ได้เหยียบช่องไหนเลย ให้นับว่าอยู่บนช่องที่ผิดไว้ก่อน
        isCurrentlyOnCorrectSlot = false;
    }

    // ฟังก์ชันให้ GameManager มาดึงค่าไปเช็กตอนเวลาหมด
    public bool CheckIfStandingOnCorrect()
    {
        return isCurrentlyOnCorrectSlot;
    }
}