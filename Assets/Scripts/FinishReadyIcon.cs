using UnityEngine;

/// <summary>
/// ติดไว้บน child GameObject ภายใน "Player base Variant" prefab
/// เป็น sprite/icon ที่โชว์เหนือหัวตัวละครเมื่อกดปุ่ม Finish
/// 
/// วิธีตั้งค่าใน Unity Editor:
/// 1. ใน prefab "Player base Variant" → สร้าง Empty child ชื่อ "FinishIcon"
/// 2. ติด SpriteRenderer + script FinishReadyIcon นี้บน child นั้น
/// 3. วาง icon sprite ที่ต้องการลงใน SpriteRenderer
/// 4. วาง FinishIcon ไว้เหนือหัวตัวละครในแนวแกน Y (เช่น y = 1.2)
/// 5. ปล่อย iconObject ว่างไว้ได้เลย script จะใช้ตัวเองอัตโนมัติ
/// </summary>
public class FinishReadyIcon : MonoBehaviour
{
    [Tooltip("ถ้าปล่อยว่างจะใช้ GameObject ตัวนี้เอง (ไม่ต้องลากใส่)")]
    public GameObject iconObject;

    // Lazy-initialize: ไม่พึ่ง Awake เพราะ Awake ไม่ถูกเรียกถ้า GameObject inactive อยู่
    private GameObject Icon
    {
        get
        {
            if (iconObject == null) iconObject = gameObject;
            return iconObject;
        }
    }

    void Start()
    {
        // ซ่อนไว้ตอนเริ่ม (ใช้ Start แทน Awake เพื่อให้ทำงานได้แม้ parent active)
        Icon.SetActive(false);
    }

    public void ShowIcon() => Icon.SetActive(true);
    public void HideIcon() => Icon.SetActive(false);
}