using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Photon.Pun;
using Photon.Realtime;
using ExitGames.Client.Photon;
using System.Collections.Generic;

// 🎯 ติดสคริปต์นี้กับ Object ว่างๆ ตัวนึงใน Scene "Menu offline"
// (วาง Object นี้ "ใน" กลุ่ม UI ของ Lobby ที่จะโชว์ตอนอยู่ในห้องเท่านั้น)
public class LobbyPlayerListUI : MonoBehaviourPunCallbacks
{
    [Header("UI References")]
    public Transform listContainer;       // ลาก "Content" ของ Scroll View มาใส่
    public GameObject playerEntryPrefab;  // ลาก Prefab การ์ดผู้เล่น (มีสคริปต์ PlayerLobbyEntry) มาใส่
    public TMP_Text playerCountText;      // (ไม่บังคับ) ใช้โชว์ "2/4"

    [Header("เชื่อมกับระบบสกินเดิม")]
    public SkinManager skinManager;       // ลาก Object ที่มีสคริปต์ SkinManager มาใส่ (ใช้หา Sprite จาก skinID)

    // 🎯 คีย์ Custom Property ของผู้เล่น ใช้เก็บว่าตอนนี้ใส่สกินอะไรอยู่
    // (ต้องตรงกับคีย์ที่ใช้ฝั่ง SkinManager.cs ตอน push ค่า)
    public const string PlayerPropSkin = "skin";

    private readonly List<GameObject> spawnedEntries = new List<GameObject>();

    public override void OnEnable()
    {
        base.OnEnable();
        // ทุกครั้งที่ Object นี้เปิดขึ้นมา (เช่นเปิด Panel Lobby) ให้รีเฟรชรายชื่อทันที
        RefreshList();
    }

    // ==========================================
    // 🌐 Photon Callbacks: รีเฟรชอัตโนมัติทุกครั้งที่มีการเปลี่ยนแปลงในห้อง
    // ==========================================
    public override void OnJoinedRoom() => RefreshList();
    public override void OnPlayerEnteredRoom(Player newPlayer) => RefreshList();
    public override void OnPlayerLeftRoom(Player otherPlayer) => RefreshList();
    public override void OnMasterClientSwitched(Player newMasterClient) => RefreshList();

    // 🎯 สำคัญ: ตัวนี้ยิงเฉพาะตอน "ตัวเราเอง" ออกจากห้อง (กดยุบห้อง / ถูก kick / leave)
    // ต้องดักไว้ ไม่งั้นการ์ดผู้เล่นจะค้างอยู่บนจอเพราะไม่มีอะไรไปสั่งล้างให้
    public override void OnLeftRoom() => RefreshList();

    // 🎯 ตัวนี้สำคัญที่สุดสำหรับ "เห็นตัวละครเพื่อน real-time"
    // ทุกครั้งที่มีใครเปลี่ยนสกินในร้าน (ค่า Custom Property "skin" เปลี่ยน) จะรีเฟรชให้ทุกคนเห็นทันที
    public override void OnPlayerPropertiesUpdate(Player targetPlayer, Hashtable changedProps) => RefreshList();

    public void RefreshList()
    {
        if (listContainer == null || playerEntryPrefab == null) return;

        // 🎯 ล้างการ์ดเก่าทั้งหมดก่อนเสมอ ไม่ว่าจะอยู่ในห้องหรือไม่ก็ตาม
        // (เดิมเช็ค PhotonNetwork.InRoom ก่อนแล้ว return ออกไปเลย เลยไม่เคยล้างการ์ดตอนออกจากห้อง)
        foreach (var go in spawnedEntries)
        {
            if (go != null) Destroy(go);
        }
        spawnedEntries.Clear();

        // ถ้าออกจากห้องไปแล้ว (กดยุบห้อง/ถูกไล่/leave) ก็แค่ล้างจอแล้วจบ ไม่ต้องสร้างการ์ดใหม่
        if (!PhotonNetwork.InRoom)
        {
            if (playerCountText != null) playerCountText.text = "";
            return;
        }

        foreach (Player p in PhotonNetwork.CurrentRoom.Players.Values)
        {
            GameObject entryGO = Instantiate(playerEntryPrefab, listContainer);
            spawnedEntries.Add(entryGO);

            PlayerLobbyEntry entry = entryGO.GetComponent<PlayerLobbyEntry>();
            if (entry == null) continue;

            entry.actorNumber = p.ActorNumber;

            // 🎯 ชื่อผู้เล่น (มาจาก PhotonNetwork.NickName ที่ตั้งไว้ตอนหน้า Login)
            string displayName = string.IsNullOrEmpty(p.NickName) ? $"Player {p.ActorNumber}" : p.NickName;
            if (p.IsMasterClient) displayName += " (หัวห้อง)";
            if (entry.playerNameText != null) entry.playerNameText.text = displayName;

            // 🎯 ตัวละคร/สกินที่ผู้เล่นคนนี้ใส่อยู่ตอนนี้ (อ่านจาก Custom Properties ที่ Photon sync มาให้)
            string skinID = "skin_default";
            if (p.CustomProperties != null && p.CustomProperties.TryGetValue(PlayerPropSkin, out object skinObj))
            {
                skinID = (string)skinObj;
            }

            if (entry.characterIcon != null)
            {
                Sprite sprite = FindSkinSprite(skinID);
                if (sprite != null) entry.characterIcon.sprite = sprite;
            }

            // 🎯 ปุ่ม "ไล่ออก" (Kick) — โชว์ให้เฉพาะหัวห้องเห็น และห้ามโชว์บนการ์ดของตัวเอง
            if (entry.kickButton != null)
            {
                bool canKick = PhotonNetwork.IsMasterClient && !p.IsLocal;
                entry.kickButton.gameObject.SetActive(canKick);

                if (canKick)
                {
                    Player targetPlayer = p; // เก็บไว้กันปัญหาตัวแปร foreach เปลี่ยนค่าไปก่อน callback ถูกเรียก
                    entry.kickButton.onClick.RemoveAllListeners();
                    entry.kickButton.onClick.AddListener(() => KickPlayer(targetPlayer));
                }
            }

            // 🎯 ใหม่: การ์ดของ "ตัวเราเอง" เท่านั้นที่กดแล้วเปิดหน้าเลือกสกินได้ (เหมือนกดตัวละครใน Lobby แบบ PUBG)
            // การ์ดของเพื่อนคนอื่นจะกดไม่ได้เลย (แค่ดูข้อมูลเฉยๆ)
            Button cardButton = entryGO.GetComponent<Button>();
            if (cardButton == null)
            {
                cardButton = entryGO.GetComponentInChildren<Button>();
            }

            if (cardButton != null)
            {
                if (p.IsLocal)
                {
                    cardButton.interactable = true;
                    cardButton.onClick.RemoveAllListeners();
                    cardButton.onClick.AddListener(() =>
                    {
                        if (skinManager != null) skinManager.OpenSkinPopup();
                    });
                }
                else
                {
                    cardButton.interactable = false; // การ์ดเพื่อน แตะไม่ได้
                    cardButton.onClick.RemoveAllListeners();
                }
            }
        }

        if (playerCountText != null)
        {
            playerCountText.text = $"{PhotonNetwork.CurrentRoom.PlayerCount}/{PhotonNetwork.CurrentRoom.MaxPlayers}";
        }
    }

    private Sprite FindSkinSprite(string skinID)
    {
        if (skinManager == null || skinManager.allSkins == null) return null;

        foreach (var skin in skinManager.allSkins)
        {
            if (skin.skinID == skinID) return skin.skinSprite;
        }
        return null;
    }

    // 🎯 ฟังก์ชันไล่ผู้เล่นออกจากห้อง — เรียกได้จริงเฉพาะหัวห้อง (กันเหนียวอีกชั้น แม้ปุ่มจะถูกซ่อนสำหรับคนอื่นแล้ว)
    public void KickPlayer(Player target)
    {
        if (!PhotonNetwork.IsMasterClient)
        {
            Debug.LogWarning("[Lobby] เฉพาะหัวห้องเท่านั้นที่ไล่ผู้เล่นออกได้!");
            return;
        }

        if (target == null || target.IsLocal) return; // กันไล่ตัวเอง

        Debug.Log($"[Lobby] หัวห้องไล่ {target.NickName} ออกจากห้อง");
        PhotonNetwork.CloseConnection(target);
    }
}
