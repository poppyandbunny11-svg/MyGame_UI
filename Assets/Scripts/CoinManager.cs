using UnityEngine;
using TMPro;
using UnityEngine.SceneManagement;

public class CoinManager : MonoBehaviour
{
    public static CoinManager Instance;

    [Header("UI แสดงจำนวนเงิน")]
    public TMP_Text coinTextUI;

    private int currentCoins = 0;

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    void Start()
    {
        currentCoins = PlayerPrefs.GetInt("TotalCoins", 0);
        UpdateCoinUI();
    }

    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        GameObject foundText = GameObject.Find("CoinTextUI");
        if (foundText != null)
        {
            coinTextUI = foundText.GetComponent<TMP_Text>();
            UpdateCoinUI();
            Debug.Log("[ระบบเงิน] โหลดฉากใหม่เสร็จทำการผูกสายไฟ UI ข้อความเงินตัวใหม่สำเร็จ!");
        }
    }

    public void AddCoins(int amount)
    {
        int finalAmount = amount;

        // 🎯 1. เช็กว่าตอนนี้ผู้เล่นสวมใส่สกินตัวแรกที่ได้เงิน x2 อยู่หรือไม่?
        string currentSkin = PlayerPrefs.GetString("EquippedSkin", "skin_default");

        // เปลี่ยนคำว่า "skin_ninja" ให้ตรงกับ ID สกินแรกในเกมของคุณนะคับ
        if (currentSkin == "character1") // ตัวอย่าง: ถ้าผู้เล่นสวมใส่สกินตัวแรก
        {
            finalAmount = amount * 2; // 💰 เบิ้ลเหรียญเป็น 2 เท่า!
            Debug.Log($"[Skin Ability] เปิดใช้งานพลังสกิน x2! จากปกติได้ {amount} กลายเป็น {finalAmount} เหรียญ!");
        }

        // 🎯 2. เอาจำนวนเงิน finalAmount ที่คำนวณเสร็จแล้วไปบวกเข้าคลังตามปกติ
        currentCoins += finalAmount;
        PlayerPrefs.SetInt("TotalCoins", currentCoins);
        PlayerPrefs.Save();
        UpdateCoinUI();

        // 🌐 อัปโหลดเหรียญขึ้น cloud ทันทีที่ได้เหรียญเพิ่ม
        if (CloudSaveManager.Instance != null)
            CloudSaveManager.Instance.UploadToCloudNow();
    }

    public bool SpendCoins(int amount)
    {
        if (currentCoins >= amount)
        {
            currentCoins -= amount;
            PlayerPrefs.SetInt("TotalCoins", currentCoins);
            PlayerPrefs.Save();
            UpdateCoinUI();
            return true;
        }
        return false;
    }

    void UpdateCoinUI()
    {
        if (coinTextUI != null)
        {
            coinTextUI.text = currentCoins.ToString();
        }
    }
}