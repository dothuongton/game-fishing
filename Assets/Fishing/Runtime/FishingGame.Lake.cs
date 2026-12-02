using System.Collections.Generic;
using UnityEngine;

namespace VanCan
{
    public sealed partial class FishingGame
    {
        private LakeConnection lake;
        private bool lakePanel;
        private int lakeSlot = -1;
        private string lakeHost;
        private string lakeChat = "";
        private string lakeStatus = "";
        private int sentLakeState = -1;
        private Vector2Int sentLakePosition;
        private float nextPresenceAt;
        private float nextChatAt;
        private LakeConnection.Peer[] lakePeers = new LakeConnection.Peer[0];
        private readonly Queue<string> lakeMessages = new Queue<string>();

        private void DrawLakeEntry()
        {
            string caption = lakeSlot >= 0 ? $"Chat hồ · {lakePeers.Length}/5" : "Hồ online";
            if (Action(new Rect(1256, 117, 263, 52), lakePanel ? "Đóng chat" : caption, PanelLight))
            {
                lakePanel = !lakePanel;
                holding = keyboardHolding = false;
            }
        }

        private void DrawLakePanel()
        {
            Frame(new Rect(865, 184, 654, 490), 20, Panel);
            bool lobbyChat = view == View.Lobby;
            if (lakeHost == null)
            {
                TextAsset defaults = Resources.Load<TextAsset>("LakeEndpoint");
                lakeHost = PlayerPrefs.GetString("VanCan.LakeEndpoint", defaults != null ? defaults.text.Trim() : "127.0.0.1");
            }
            Text(new Rect(894, 199, 595, 46), lobbyChat ? "Chat sảnh" : "Phòng câu", heading);

            if (lakeSlot < 0)
            {
                Text(new Rect(894, 262, 595, 42), "Máy chủ · WSS hoặc IP nội mạng", body, Muted);
                lakeHost = GUI.TextField(new Rect(894, 314, 595, 50), lakeHost, 253);
                if (Action(new Rect(894, 392, 286, 58), lobbyChat ? "Vào chat" : "Vào hồ", Accent, lake == null && lakeHost.Trim().Length > 0))
                {
                    lakeHost = lakeHost.Trim();
                    PlayerPrefs.SetString("VanCan.LakeEndpoint", lakeHost);
                    PlayerPrefs.Save();
                    lakeMessages.Clear();
                    lakeStatus = "Đang kết nối…";
                    lake = new LakeConnection(lakeHost.Trim(), 8765, lobbyChat ? -1 : mapIndex);
                }
                if (lake != null && Action(new Rect(1194, 392, 295, 58), "Hủy kết nối", PanelLight))
                    LeaveLake();
                Text(new Rect(894, 472, 595, 45), lakeStatus, body, Muted);
                return;
            }

            Text(new Rect(894, 249, 595, 38),
                $"{lakePeers.Length}/{(lobbyChat ? 40 : 5)} người đang kết nối", body, Muted);
            int row = 0;
            foreach (string message in lakeMessages)
                Text(new Rect(894, 303 + 40 * row++, 595, 40), message, small);
            lakeChat = GUI.TextField(new Rect(894, 555, 447, 45), lakeChat, 160);
            if (Action(new Rect(1354, 555, 135, 45), "Gửi", Accent,
                lakeChat.Trim().Length > 0 && Time.unscaledTime >= nextChatAt))
            {
                lake.Send(new LakeConnection.Message { kind = "chat", text = lakeChat.Trim() });
                lakeChat = "";
                nextChatAt = Time.unscaledTime + 1.1f;
            }
            if (Action(new Rect(894, 613, 220, 44), lobbyChat ? "Rời chat" : "Rời hồ online", PanelLight))
                LeaveLake();
        }

        private void UpdateLake()
        {
            if (lake == null) return;
            while (lake.Incoming.TryDequeue(out string line))
            {
                LakeConnection.Message message;
                try { message = JsonUtility.FromJson<LakeConnection.Message>(line); }
                catch (System.ArgumentException) { continue; }
                if (message == null) continue;
                switch (message.kind)
                {
                    case "joined":
                        lakeSlot = message.slot;
                        if (view == View.Fishing && round == null && lakeSlot > 0)
                            shorePosition.y = 1 + lakeSlot * 1.15f;
                        break;
                    case "presence": lakePeers = message.peers ?? new LakeConnection.Peer[0]; break;
                    case "error":
                        string error = message.text;
                        LeaveLake();
                        lakeStatus = error;
                        return;
                    case "chat":
                        if (lakeMessages.Count == 6) lakeMessages.Dequeue();
                        lakeMessages.Enqueue($"Tay câu {message.slot + 1}  {message.text}");
                        break;
                }
            }

            if (lake.Closed)
            {
                LeaveLake();
                lakeStatus = "Mất kết nối với hồ.";
                Notice(lakeStatus);
                return;
            }

            if (lakeSlot < 0 || view == View.Lobby) return;
            int state = round == null || round.IsFinished ? 0 :
                round.Phase == RoundPhase.Fight ? 3 : round.Phase == RoundPhase.Strike ? 2 : 1;
            var position = new Vector2Int(Mathf.RoundToInt(shorePosition.x * 100), Mathf.RoundToInt(shorePosition.y * 100));
            if (state == sentLakeState && (position == sentLakePosition || Time.unscaledTime < nextPresenceAt)) return;
            lake.Send(new LakeConnection.Message
            {
                kind = "state", state = state, positioned = true, bank = position.x, depth = position.y
            });
            sentLakeState = state;
            sentLakePosition = position;
            nextPresenceAt = Time.unscaledTime + .2f;
        }

        private void LeaveLake()
        {
            lake?.Dispose();
            lake = null;
            lakeSlot = -1;
            sentLakeState = -1;
            lakeStatus = "";
            lakeChat = "";
            lakePeers = new LakeConnection.Peer[0];
        }

    }
}
