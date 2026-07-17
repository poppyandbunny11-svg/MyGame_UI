using UnityEngine;

[CreateAssetMenu(fileName = "NewSkin", menuName = "Custom/Skin Data")]
public class SkinData : ScriptableObject
{
    public string skinID;       // ไอดีของสกิน เช่น "skin_default", "skin_ninja", "skin_knight"
    public string skinName;     // ชื่อสกินภาษาไทยไว้โชว์
    public Sprite skinSprite;   // รูปภาพสกิน (รูปตัวละคร)
    // public int cost;         // (เพิ่มเติมในอนาคต) ราคาเหรียญถ้าอยากทำระบบซื้อสกิน
    [TextArea(2, 4)] 
    public string skinAbilityDescription; // 🟢 เพิ่มช่องนี้เพื่อพิมพ์บอกว่า "ความสามารถ: ได้รับเหรียญ x2"
}
