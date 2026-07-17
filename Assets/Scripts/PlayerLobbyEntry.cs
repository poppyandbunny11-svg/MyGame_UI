using UnityEngine;
using UnityEngine.UI;
using TMPro;

// 🎯 ติดสคริปต์นี้กับ Prefab การ์ดผู้เล่น 1 ใบ (ที่จะโชว์ในลิสต์ Lobby)
// แล้วลาก Component ในการ์ดมาใส่ใน Inspector ให้ครบ
public class PlayerLobbyEntry : MonoBehaviour
{
    [Header("ลาก Component ในการ์ดมาใส่ให้ครบ")]
    public Image characterIcon;        // รูปตัวละคร/สกินของผู้เล่นคนนี้
    public TMP_Text playerNameText;    // ชื่อผู้เล่น (+ ป้าย "หัวห้อง" ถ้าใช่)
    public Button kickButton;          // ปุ่มไล่ออก (โชว์เฉพาะหัวห้องเห็น และไม่โชว์บนการ์ดตัวเอง)

    [HideInInspector] public int actorNumber; // เลขประจำตัวผู้เล่นของการ์ดนี้ (อ้างอิงภายใน)
}
