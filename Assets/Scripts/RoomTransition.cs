using UnityEngine;
using Photon.Pun;

public class RoomTransition : MonoBehaviour
{
    [Tooltip("ตำแหน่งที่ผู้เล่นจะวาร์ปไปในห้องถัดไป")]
    public Vector3 newRoomPosition;

    public GameManager2D gameManager;
    public PassableWall passableWall;
    public PassableWall passableWall2;
    public StartCoundown startCoundown;
    public float moveDuration = 1f; // ไม่ได้ใช้แล้ว แต่เก็บไว้กัน Inspector พัง
    public GameObject player;

    private bool localPlayerReady = false; // เครื่องนี้กดแตะแล้วหรือยัง

    private void OnTriggerEnter2D(Collider2D other) => HandleTrigger(other.gameObject);
    private void OnTriggerStay2D(Collider2D other) => HandleTrigger(other.gameObject);
    private void OnTriggerEnter(Collider other) => HandleTrigger(other.gameObject);
    private void OnTriggerStay(Collider other) => HandleTrigger(other.gameObject);

    private void HandleTrigger(GameObject obj)
    {
        if (!obj.CompareTag("Player")) return;
        if (localPlayerReady) return; // กันกดซ้ำ

        if (gameManager == null) gameManager = FindObjectOfType<GameManager2D>();
        if (gameManager != null && gameManager.isHandlingDeath) return;

        Move moveScript = obj.GetComponent<Move>();
        if (moveScript != null && !moveScript.IsLocalPlayer()) return;

        localPlayerReady = true;
        player = obj;

        bool isOnline = PhotonNetwork.IsConnectedAndReady && PhotonNetwork.InRoom;

        if (!isOnline)
        {
            // ออฟไลน์: วาร์ปทันทีเหมือนเดิม
            ExecuteTransitionLocally();
            return;
        }

        // ออนไลน์: แจ้งทุกเครื่องว่าเราพร้อมแล้ว รอให้ครบทุกคนค่อยวาร์ปพร้อมกัน
        if (gameManager != null)
            gameManager.RequestRoomAdvance(newRoomPosition);
    }

    // เรียกจาก GameManager2D ตอนทุกคนพร้อมแล้ว
    public void ExecuteTransitionLocally()
    {
        if (player == null) return;

        player.transform.position = newRoomPosition;

        if (passableWall != null) passableWall.ResetWall();
        if (passableWall2 != null) passableWall2.ResetWall();

        if (gameManager != null) gameManager.PlayerMovedToNextRoom();
        else FindObjectOfType<GameManager2D>()?.PlayerMovedToNextRoom();

        Move pm = player.GetComponent<Move>();
        if (pm != null) { pm.ResetSpeed(); pm.ResetGhostMode(); }

        if (startCoundown != null) startCoundown.StartCountdown();

        // รีเซ็ตให้รับ trigger ใหม่ได้ตอนขึ้นห้องถัดไป
        localPlayerReady = false;
    }

    // เรียกจาก GameManager2D ตอนขึ้นห้องใหม่เพื่อ reset state
    public void ResetReadyState() => localPlayerReady = false;
}