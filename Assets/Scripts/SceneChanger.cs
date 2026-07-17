using UnityEngine;
using UnityEngine.SceneManagement;

public class SceneChanger : MonoBehaviour
{
    private const string PlayModeKey = "PlayMode";

    // ฟังก์ชันเล็ก ๆ สำหรับเก็บโหมดเล่นก่อนกดเปลี่ยนซีน
    public void SetOfflineMode()
    {
        PlayerPrefs.SetString(PlayModeKey, "offline");
        PlayerPrefs.Save();
        Debug.Log($"[SceneChanger] ตั้งค่า PlayMode เป็น offline");
    }

    public void SetOnlineMode()
    {
        PlayerPrefs.SetString(PlayModeKey, "online");
        PlayerPrefs.Save();
        Debug.Log($"[SceneChanger] ตั้งค่า PlayMode เป็น online");
    }

    // ฟังก์ชันหลักในการโหลดฉากด้วยชื่อฉาก
    public void LoadScene(string sceneName)
    {
        SceneManager.LoadScene(sceneName);
    }

    // ฟังก์ชันเจาะจงสำหรับโหลดหน้าเมนูออฟไลน์
    public void LoadSampleScene()
    {
        LoadScene("Menu offline");
    }

    // ฟังก์ชันปิดเกม
    public void QuitGame()
    {
        Application.Quit();
        Debug.Log("Game is exiting..."); // จะแสดงผลตอน Build เป็นเกมตัวเต็มแล้วเท่านั้น
    }
}
