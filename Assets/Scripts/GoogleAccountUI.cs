using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System;
using System.Threading.Tasks;
using Firebase.Auth;
using Firebase.Extensions;
using Google;

/// <summary>
/// ระบบผูกบัญชี Google + สลับบัญชี — วางปุ่มไว้ในหน้า Login ได้เลย
///
/// ⚠️ ต้องติดตั้งเพิ่มก่อนใช้:
/// 1. Google Sign-In Unity Plugin: https://github.com/googlesamples/google-signin-unity/releases
///    (ดาวน์โหลด google-signin-plugin-x.x.x.unitypackage แล้ว import)
/// 2. ใน Firebase Console → Authentication → Sign-in method → เปิด "Google"
/// 3. ใน Firebase Console → Project Settings → เพิ่ม SHA-1 fingerprint ของ keystore
///    (หาได้จาก: keytool -list -v -keystore <path> หรือใน Unity Publishing Settings)
/// 4. โหลด google-services.json ใหม่หลังเปิด Google Sign-in (ไฟล์จะมี oauth client เพิ่ม)
/// 5. เอา Web Client ID จาก Firebase Console → Authentication → Google → Web SDK configuration
///    มาใส่ในช่อง webClientId ใน Inspector
///
/// การทำงาน:
/// - "ผูกบัญชี": link บัญชี anonymous ปัจจุบันเข้ากับ Google → UID เดิม ข้อมูลเดิม แต่กู้คืนได้แล้ว
/// - "สลับบัญชี": sign out → sign in ด้วย Google บัญชีอื่น → ได้ UID ของบัญชีนั้น (ข้อมูลของบัญชีนั้น)
/// </summary>
public class GoogleAccountUI : MonoBehaviour
{
    [Header("--- ตั้งค่า Google Sign-In ---")]
    [Tooltip("Web Client ID จาก Firebase Console → Authentication → Google → Web SDK configuration")]
    public string webClientId = "ใส่ WEB_CLIENT_ID ตรงนี้.apps.googleusercontent.com";

    [Header("--- UI ในหน้า Login ---")]
    [Tooltip("ปุ่มผูกบัญชี (โชว์เฉพาะตอนยังไม่ผูก)")]
    public Button linkAccountButton;
    [Tooltip("ปุ่มสลับบัญชี")]
    public Button switchAccountButton;
    [Tooltip("Text แสดงสถานะบัญชี เช่น 'ผูกกับ xxx@gmail.com แล้ว'")]
    public TMP_Text accountStatusText;

    [Header("--- Popup ยืนยันการสลับบัญชี ---")]
    [Tooltip("Panel เตือนก่อนสลับ (ปิดไว้ก่อน) มีข้อความเตือนข้อมูลอาจหาย + ปุ่มยืนยัน/ยกเลิก")]
    public GameObject switchConfirmPopup;
    public Button confirmSwitchButton;
    public Button cancelSwitchButton;

    private bool googleConfigured = false;

    void Start()
    {
        if (linkAccountButton != null) linkAccountButton.onClick.AddListener(OnClickLinkAccount);
        if (switchAccountButton != null) switchAccountButton.onClick.AddListener(OnClickSwitchAccount);
        if (confirmSwitchButton != null) confirmSwitchButton.onClick.AddListener(DoSwitchAccount);
        if (cancelSwitchButton != null) cancelSwitchButton.onClick.AddListener(() =>
        {
            if (switchConfirmPopup != null) switchConfirmPopup.SetActive(false);
        });

        if (switchConfirmPopup != null) switchConfirmPopup.SetActive(false);

        ConfigureGoogleSignIn();

        if (FirebaseManager.Instance.IsReady)
            RefreshAccountUI();
        else
            FirebaseManager.Instance.OnFirebaseReady += RefreshAccountUI;
    }

    private void ConfigureGoogleSignIn()
    {
        if (string.IsNullOrEmpty(webClientId) || webClientId.StartsWith("ใส่"))
        {
            Debug.LogError("[GoogleAccount] ยังไม่ได้ใส่ Web Client ID ใน Inspector!");
            return;
        }

        GoogleSignIn.Configuration = new GoogleSignInConfiguration
        {
            WebClientId = webClientId,
            RequestIdToken = true,
            RequestEmail = true
        };
        googleConfigured = true;
    }

    // ==========================================
    // อัปเดต UI ตามสถานะบัญชีปัจจุบัน
    // ==========================================
    private void RefreshAccountUI()
    {
        var user = FirebaseManager.Instance.CurrentUser;
        if (user == null) return;

        bool isLinked = false;
        string linkedEmail = "";

        foreach (var provider in user.ProviderData)
        {
            if (provider.ProviderId == "google.com")
            {
                isLinked = true;
                linkedEmail = provider.Email;
                break;
            }
        }

        if (linkAccountButton != null)
            linkAccountButton.gameObject.SetActive(!isLinked); // ผูกแล้วซ่อนปุ่มผูก

        if (accountStatusText != null)
            accountStatusText.text = isLinked
                ? $"ผูกกับ {linkedEmail} แล้ว"
                : "ยังไม่ได้ผูกบัญชี (ข้อมูลจะหายถ้าลบแอป)";
    }

    // ==========================================
    // ผูกบัญชี: link anonymous → Google (UID เดิม ข้อมูลเดิม)
    // ==========================================
    private async void OnClickLinkAccount()
    {
        if (!googleConfigured) return;
        if (linkAccountButton != null) linkAccountButton.interactable = false;

        try
        {
            GoogleSignInUser googleUser = await GoogleSignIn.DefaultInstance.SignIn();
            Credential credential = GoogleAuthProvider.GetCredential(googleUser.IdToken, null);

            // 🔑 LinkWithCredentialAsync = ผูกบัญชีเดิม (UID ไม่เปลี่ยน ข้อมูลอยู่ครบ)
            var result = await FirebaseManager.Instance.CurrentUser.LinkWithCredentialAsync(credential);

            Debug.Log($"[GoogleAccount] ผูกบัญชีสำเร็จ: {googleUser.Email}");
            SetStatus($"ผูกกับ {googleUser.Email} แล้ว ✓");
            RefreshAccountUI();
        }
        catch (Exception e)
        {
            // เคสที่พบบ่อย: บัญชี Google นี้เคยถูกใช้กับ UID อื่นแล้ว (credential-already-in-use)
            if (e.ToString().Contains("already"))
                SetStatus("บัญชี Google นี้ถูกใช้กับตัวละครอื่นแล้ว — ใช้ปุ่ม 'สลับบัญชี' แทนถ้าต้องการเข้าตัวนั้น");
            else
                SetStatus("ผูกบัญชีไม่สำเร็จ ลองใหม่อีกครั้ง");
            Debug.LogError($"[GoogleAccount] Link ล้มเหลว: {e}");
        }

        if (linkAccountButton != null) linkAccountButton.interactable = true;
    }

    // ==========================================
    // สลับบัญชี: เตือนก่อน → sign out → sign in Google บัญชีอื่น
    // ==========================================
    private void OnClickSwitchAccount()
    {
        var user = FirebaseManager.Instance.CurrentUser;
        bool currentIsAnonymousUnlinked = user != null && user.IsAnonymous;

        if (currentIsAnonymousUnlinked && switchConfirmPopup != null)
        {
            // ⚠️ บัญชีปัจจุบันยังไม่ผูก — เตือนว่าถ้าสลับไป ข้อมูลตัวนี้จะกลับมาไม่ได้อีก
            switchConfirmPopup.SetActive(true);
        }
        else
        {
            // ผูกแล้ว สลับได้ปลอดภัย (กลับมาได้ด้วยการ sign in บัญชีเดิม)
            DoSwitchAccount();
        }
    }

    private async void DoSwitchAccount()
    {
        if (switchConfirmPopup != null) switchConfirmPopup.SetActive(false);
        if (!googleConfigured) return;
        if (switchAccountButton != null) switchAccountButton.interactable = false;

        try
        {
            // 1. Sign out ทั้ง Google และ Firebase
            GoogleSignIn.DefaultInstance.SignOut();
            FirebaseManager.Instance.Auth.SignOut();

            // 2. Sign in ใหม่ — Google จะเด้งหน้าเลือกบัญชี
            GoogleSignInUser googleUser = await GoogleSignIn.DefaultInstance.SignIn();
            Credential credential = GoogleAuthProvider.GetCredential(googleUser.IdToken, null);
            var result = await FirebaseManager.Instance.Auth.SignInWithCredentialAsync(credential);

            Debug.Log($"[GoogleAccount] สลับบัญชีสำเร็จ: {googleUser.Email} (UID: {result.UserId})");
            SetStatus($"เข้าสู่ระบบด้วย {googleUser.Email} — กำลังโหลดข้อมูล...");

            // 3. รีโหลดฉากปัจจุบันเพื่อให้ทุกระบบ (ชื่อ, เหรียญ, เพื่อน) โหลดข้อมูลของ UID ใหม่
            //    วิธีนี้ง่ายและชัวร์กว่าการไล่ reset ทุก manager ทีละตัว
            UnityEngine.SceneManagement.SceneManager.LoadScene(
                UnityEngine.SceneManagement.SceneManager.GetActiveScene().buildIndex);
        }
        catch (Exception e)
        {
            SetStatus("สลับบัญชีไม่สำเร็จ ลองใหม่อีกครั้ง");
            Debug.LogError($"[GoogleAccount] Switch ล้มเหลว: {e}");
            if (switchAccountButton != null) switchAccountButton.interactable = true;
        }
    }

    private void SetStatus(string msg)
    {
        if (accountStatusText != null) accountStatusText.text = msg;
    }
}