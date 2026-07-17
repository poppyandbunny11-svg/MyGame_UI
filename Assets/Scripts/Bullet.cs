using UnityEngine;

public class Bullet : MonoBehaviour
{
    public float knockbackForce = 15f; // ความแรงในการดีดตัวละครให้กระเด็น (ปรับเพิ่มลดได้ตามใจชอบ)
    private Rigidbody2D bulletRb;

    private void Awake()
    {
        bulletRb = GetComponent<Rigidbody2D>();
        if (bulletRb == null)
        {
            Debug.LogWarning("[Bullet] Rigidbody2D ไม่ถูกเซ็ตไว้บน Prefab นี้", this);
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        // เช็กว่าชนโดนตัวลูกที่มีแท็ก PlayerBody หรือไม่
        if (other.CompareTag("PlayerBody"))
        {
            // 🎯 1. ดักหา Rigidbody2D ของตัวแม่ (BasePlayer) จากตัวลูกให้เจอ
            Rigidbody2D parentRb = other.GetComponentInParent<Rigidbody2D>();

            if (parentRb != null)
            {
                // คำนวณทิศทางแรงผลักจากวิถีกระสุน
                Vector2 pushDirection = Vector2.up;
                if (bulletRb != null && bulletRb.velocity.sqrMagnitude > 0f)
                {
                    pushDirection = bulletRb.velocity.normalized;
                }
                else
                {
                    pushDirection = (parentRb.transform.position - transform.position).normalized;
                    if (pushDirection == Vector2.zero) pushDirection = Vector2.up;
                }

                // 🎯 2. สั่ง Reset ความเร็วของตัวลูกเองให้เป็นศูนย์ (ป้องกันตัวลูกกระเด็นหลุดไปคนเดียว)
                Rigidbody2D childRb = other.GetComponent<Rigidbody2D>();
                if (childRb != null)
                {
                    childRb.velocity = Vector2.zero;
                }

                // 🎯 3. ล้างสมองระบบเดินของตัวแม่ชั่วคราว ดับความเร็วเก่าให้เป็น 0
                parentRb.velocity = Vector2.zero;

                // 🎯 4. อัดแรงกระแทกกระเด็น (Knockback) เข้าที่ตัวแม่ตรงๆ!
                parentRb.AddForce(pushDirection * knockbackForce, ForceMode2D.Impulse);

                Debug.Log($"[ระบบฟิสิกส์] อัดแรงกระแทกเข้าตัวแม่ {parentRb.gameObject.name} สำเร็จ!");
            }

            Destroy(gameObject);
            return;
        }

        if (other.gameObject.name.Contains("Danger") || other.CompareTag("DangerZone") || other.name.Contains("Wall"))
        {
            Destroy(gameObject);
        }
    }
}
