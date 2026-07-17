using UnityEngine;
using TMPro;
using UnityEngine.UI;
using System;

public class ShopNotificationManager : MonoBehaviour
{
    public static ShopNotificationManager Instance;

    [Header("--- UI หน้าต่างยืนยันการซื้อ (Confirm Panel) ---")]
    public GameObject confirmPanel;
    public TMP_Text confirmMessageText;
    public Button confirmYesButton;
    public Button confirmNoButton;

    [Header("--- UI หน้าต่างเงินไม่พอ (No Money Panel) ---")]
    public GameObject noMoneyPanel;
    public TMP_Text noMoneyMessageText;
    public Button noMoneyCloseButton;

    private Action onConfirmAction; // เก็บฟังก์ชันที่จะทำงานเมื่อกดตกลงซื้อ

    void Awake()
    {
        if (Instance == null) Instance = this;
        
        // ซ่อนหน้าต่างแจ้งเตือนทั้งหมดตอนเริ่มเกม
        if (confirmPanel != null) confirmPanel.SetActive(false);
        if (noMoneyPanel != null) noMoneyPanel.SetActive(false);

        // ผูกปุ่มกดปิดหน้าต่างไว้ล่วงหน้า
        if (confirmNoButton != null) confirmNoButton.onClick.AddListener(CloseConfirmPanel);
        if (noMoneyCloseButton != null) noMoneyCloseButton.onClick.AddListener(CloseNoMoneyPanel);
        if (confirmYesButton != null) confirmYesButton.onClick.AddListener(ExecuteConfirmAction);
    }

    // 🔊 เรียกเปิดหน้าต่างยืนยันการซื้อ
    public void ShowConfirmDialog(string itemName, int price, Action onConfirmApproved)
    {
        if (confirmPanel == null) return;

        confirmMessageText.text = $"คุณต้องการซื้อ {itemName} ในราคา {price} เหรียญ ใช่หรือไม่?";
        onConfirmAction = onConfirmApproved; // จำไว้ว่าถ้ากด "ใช่" จะให้ไปรันฟังก์ชันไหนต่อ
        
        confirmPanel.SetActive(true);
    }

    // 🔊 เรียกเปิดหน้าต่างแจ้งเตือนเงินไม่พอ
    public void ShowNoMoneyDialog(string itemName, int price)
    {
        if (noMoneyPanel == null) return;

        noMoneyMessageText.text = $"เงินของคุณไม่พอสำหรับซื้อ {itemName}\n(ราคา {price} เหรียญ)";
        noMoneyPanel.SetActive(true);
    }

    private void ExecuteConfirmAction()
    {
        onConfirmAction?.Invoke(); // รันฟังก์ชันซื้อที่ส่งมา
        CloseConfirmPanel();
    }

    public void CloseConfirmPanel() => confirmPanel.SetActive(false);
    public void CloseNoMoneyPanel() => noMoneyPanel.SetActive(false);
}