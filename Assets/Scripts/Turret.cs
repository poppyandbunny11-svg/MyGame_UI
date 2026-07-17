using UnityEngine;

public class Turret : MonoBehaviour
{
    public GameObject bulletPrefab;   
    public Transform shootPoint;     
    public Vector2 shootDirection = Vector2.down; 
    public float bulletSpeed = 5f;   
    public float fireRate = 2f;      

    [Header("ระบบหมุนส่าย (Turret Rotation)")]
    public bool isSwivel = true;       // เปิด/ปิด ระบบส่าย (เผื่อบางป้อมอยากให้อยู่นิ่งๆ)
    public float rotationRange = 60f;  // มุมกว้างรวมในการส่าย (องศา)
    public float swivelSpeed = 2f;     // ความเร็วในการส่ายไปมา (ยิ่งเยอะยิ่งส่ายไว)
    
    [Tooltip("ค่าเริ่มต้นในการแกว่ง (0 ถึง 360) ตั้งให้แต่ละป้อมไม่เท่ากัน ป้อมจะได้ส่ายไม่พร้อมกัน")]
    public float startOffsetPhase = 0f; 

    private CountdownTimer countdownTimer; 
    private StartCoundown startCoundown; // 🌐 ใช้เช็คว่านับถอยหลัง 3-2-1 จบหรือยัง
    private float shotCounter;        
    private bool isShootingPhase = false; 
    
    private Quaternion baseRotation;   // มุมตั้งต้นของป้อมปืน

    void Start()
    {
        countdownTimer = FindObjectOfType<CountdownTimer>();
        startCoundown = FindObjectOfType<StartCoundown>();

        // 🎯 จำมุมเริ่มต้นของป้อมปืนไว้เป็นจุดศูนย์กลางในการส่าย
        baseRotation = transform.rotation;

        if (bulletPrefab == null) Debug.LogError("[Turret] bulletPrefab ยังไม่ถูกเซ็ตใน Inspector", this);
        if (shootPoint == null) Debug.LogError("[Turret] shootPoint ยังไม่ถูกเซ็ตใน Inspector", this);
    }

    void Update()
    {
        if (countdownTimer == null || bulletPrefab == null || shootPoint == null) return;

        // 1. ลอจิกหมุนส่ายป้อมปืน (ส่ายตลอดเวลาแม้ตอนหยุดยิง เพื่อความสวยงามและให้ผู้เล่นกะจังหวะได้)
        if (isSwivel && Time.timeScale > 0f)
        {
            SwivelTurret();
        }

        // 🌐 ห้ามยิงระหว่างที่ยังนับถอยหลัง 3-2-1 อยู่ (ผู้เล่นยังขยับไม่ได้)
        if (startCoundown != null && startCoundown.IsCountingDown)
        {
            isShootingPhase = false;
            shotCounter = 0f;
            return;
        }

        // 2. ลอจิกเช็กเวลาสำหรับยิง (ลอจิกเดิมของคุณ)
        float timeRemaining = countdownTimer.RemainingTime;

        if (countdownTimer.enabled && Time.timeScale > 0f && timeRemaining > 10f)
        {
            isShootingPhase = true;
        }
        else
        {
            isShootingPhase = false;
            shotCounter = 0f; 
        }

        if (isShootingPhase)
        {
            shotCounter -= Time.deltaTime;
            if (shotCounter <= 0f)
            {
                Shoot();
                shotCounter = fireRate; 
            }
        }
    }

    // 🎯 ฟังก์ชันคำนวณการส่ายป้อมปืนด้วย Mathf.Sin
    void SwivelTurret()
    {
        // คำนวณเวลา + ค่า Offset เข้าไปในฟังก์ชัน Sin (แปลงองศา Offset เป็น Radian)
        float phase = (Time.time * swivelSpeed) + (startOffsetPhase * Mathf.Deg2Rad);
        
        // Mathf.Sin จะคืนค่าระหว่าง -1 ถึง 1
        // เอามาคูณกับ (rotationRange / 2) เพื่อให้แกว่งไปซ้าย 30 องศา และขวา 30 องศา (รวมเป็น 60 องศาพอดี)
        float currentZRotation = Mathf.Sin(phase) * (rotationRange * 0.5f);

        // หมุนตัวป้อมปืนในแกน Z (สำหรับเกม 2D) อิงจากมุมตั้งต้น
        transform.rotation = baseRotation * Quaternion.Euler(0f, 0f, currentZRotation);
    }

    void Shoot()
    {
        GameObject bullet = Instantiate(bulletPrefab, shootPoint.position, Quaternion.identity);
        
        Rigidbody2D rb = bullet.GetComponent<Rigidbody2D>();
        if (rb != null)
        {
            // 🎯 เปลี่ยนตรงนี้: แทนที่จะวิ่งตามทิศทาง shootDirection แข็งๆ
            // สั่งให้กระสุนพุ่งออกไปตามทิศทาง "ปลายกระบอกปืน" (shootPoint) ณ วินาทีที่มันหมุนอยู่จริงๆ!
            Vector2 actualDirection = (shootPoint.position - transform.position).normalized;
            rb.velocity = actualDirection * bulletSpeed;
        }

        Destroy(bullet, 5f);
    }

    void OnValidate()
    {
        if (fireRate <= 0f) fireRate = 0.5f;
        if (bulletSpeed < 0f) bulletSpeed = 0f;
    }
}