using System;
using System.Collections.Generic;
using HUD;
using RainMeadow.OnlineUIComponents.Chat;
using Rewired;
using RWCustom;
using UnityEngine;

namespace RainMeadow
{
    public class ChatHud : HudPart
    {
        private TextPrompt textPrompt;
        public RoomCamera camera;
        private RainWorldGame game;
        private ChatLogOverlay? chatLogOverlay;
        private ChatInputOverlay? chatInputOverlay;
        public bool chatInputActive => chatInputOverlay is not null;
        public bool showChatLog = false;

        public List<(string, string, ChatMessageSenderType)> chatLog = new();
        public float logScrollPos;

        public bool Active => game.processActive;
        public bool ShouldForceCloseChat => game.pauseMenu != null || camera.hud?.map?.visible == true || game.manager.upcomingProcess != null || slatedForDeletion;

        public static bool isLogToggled
        {
            get => RainMeadow.rainMeadowOptions.ChatLogOnOff.Value;
            set => RainMeadow.rainMeadowOptions.ChatLogOnOff.Value = value;
        }
        public ChatHud(HUD.HUD hud, RoomCamera camera) : base(hud)
        {
            textPrompt = hud.textPrompt;
            this.camera = camera;
            game = camera.game;
            
            ChatLogManager.MessageReceived += OnMessageReceived;
            if (!ChatLogManager.shownChatTutorial)
            {
                hud.textPrompt.AddMessage(hud.rainWorld.inGameTranslator.Translate("Press '") + (RainMeadow.rainMeadowOptions.ChatButtonKey.Value) + hud.rainWorld.inGameTranslator.Translate("' to chat, press '") + (RainMeadow.rainMeadowOptions.ChatLogKey.Value) + hud.rainWorld.inGameTranslator.Translate("' to toggle the chat log"), 60, 320, true, true);
                ChatLogManager.shownChatTutorial = true;
            }

            if (isLogToggled)
            {
                RainMeadow.Debug("creating log");
                chatLogOverlay = new ChatLogOverlay(this, game.manager);
                showChatLog = true;
            }

            ChatTextBox.OnShutDownRequest += ShutDownChatInput;
        }

        public void OnMessageReceived(ChatMessagePayload payload) {
            if (!Active || OnlineManager.lobby is null) return;
            
            // Separate system message handling from user messages (players, spectators, etc..)
            if (payload.SenderType is ChatMessageSenderType.System) 
                chatLog.Add(("", payload.Message, ChatMessageSenderType.System));
            else 
            {
                // Sender should not be null, but this satisfies the null-checker anyway
                if (payload.Sender is null) return;
                
                if (OnlineManager.lobby.gameMode.mutedPlayers.Contains(payload.Sender.id.name)) return;
                
                MatchmakingManager.currentInstance.FilterMessage(ref payload.Message);

                // If I have pings enabled, and was pinged by someone other than myself, play ping sound
                if (
                    RainMeadow.rainMeadowOptions.ChatPing.Value &&
                    payload.Sender != OnlineManager.mePlayer &&
                    ChatLogManager.IsMentioned(OnlineManager.mePlayer, payload.Message)
                )
                    camera.virtualMicrophone.PlaySound(RainMeadow.Ext_SoundID.RM_Slugcat_Call, 0, 1f, 1f);
                
                chatLog.Add((payload.Sender.id.GetPersonaName(), payload.Message, ChatMessageSenderType.User));
            }
            
            if (chatLogOverlay != null)
            {
                bool shouldGoDown = chatLogOverlay.scroller.DownScrollOffset == chatLogOverlay.scroller.MaxDownScroll;
                chatLogOverlay.UpdateLogDisplay();
                if (shouldGoDown) chatLogOverlay.scroller.scrollOffset = chatLogOverlay.scroller.DownScrollOffset = chatLogOverlay.scroller.MaxDownScroll;
            }
        }
        
        public override void Draw(float timeStacker)
        {
            base.Draw(timeStacker);
            if (chatInputOverlay is null && Input.GetKeyDown(RainMeadow.rainMeadowOptions.ChatLogKey.Value))
            {
                if (chatLogOverlay is not null)
                {
                    ShutDownChatLog();
                    showChatLog = false;
                    isLogToggled = false;
                }
                else if (!textPrompt.pausedMode && !ShouldForceCloseChat)
                {
                    RainMeadow.Debug("creating log");
                    chatLogOverlay = new ChatLogOverlay(this, game.manager);
                    showChatLog = true;
                    isLogToggled = true;
                }
            }
            if (Input.GetKeyDown(RainMeadow.rainMeadowOptions.ChatButtonKey.Value))
            {
                if (chatInputOverlay == null && !textPrompt.pausedMode && !ShouldForceCloseChat)
                {
                    RainMeadow.Debug("creating input");
                    chatInputOverlay = new ChatInputOverlay(game.manager);
                    if (chatLogOverlay is null)
                    {
                        RainMeadow.Debug("creating log");
                        chatLogOverlay = new ChatLogOverlay(this, game.manager);
                    }
                }
            }
            if (chatInputActive)
            {
                if (chatLogOverlay != null)
                {
                    if (Input.GetKey(KeyCode.UpArrow) && !ChatTextBox.AnyCtrl && chatLogOverlay.scroller.CanScrollUp)
                    {
                        chatLogOverlay.scroller.AddScroll(-1);
                        chatLogOverlay.scroller.scrollOffset = chatLogOverlay.scroller.DownScrollOffset;
                    }
                    else if (Input.GetKey(KeyCode.DownArrow) && !ChatTextBox.AnyCtrl && chatLogOverlay.scroller.CanScrollDown)
                    {
                        chatLogOverlay.scroller.AddScroll(1);
                        chatLogOverlay.scroller.scrollOffset = chatLogOverlay.scroller.DownScrollOffset;
                    }
                }
            }
            chatLogOverlay?.GrafUpdate(timeStacker);
            chatInputOverlay?.GrafUpdate(timeStacker);
        }
    
        public void ShutDownChatLog()
        {
            RainMeadow.DebugMe();
            if (chatLogOverlay != null)
            {
                logScrollPos = chatLogOverlay.scroller.DownScrollOffset == chatLogOverlay.scroller.MaxDownScroll? -1 : chatLogOverlay.scroller.DownScrollOffset;
                chatLogOverlay.ShutDownProcess();
                chatLogOverlay = null;
            }
        }
        public void ShutDownChatInput()
        {
            RainMeadow.DebugMe();
            if (chatInputOverlay != null)
            {
                if (!string.IsNullOrEmpty(ChatTextBox.lastSentMessage) && chatLogOverlay != null) chatLogOverlay.scroller.scrollOffset = chatLogOverlay.scroller.DownScrollOffset = chatLogOverlay.scroller.MaxDownScroll;
                chatInputOverlay.chat.DelayedUnload(0.1f);
                chatInputOverlay.ShutDownProcess();
                chatInputOverlay = null;
            }
            
        }
        public void Destroy()
        {
            RainMeadow.DebugMe();
            if (chatInputOverlay != null) ShutDownChatInput();
            if (chatLogOverlay != null) ShutDownChatLog();
            ChatTextBox.OnShutDownRequest -= ShutDownChatInput;
            ChatLogManager.MessageReceived -= OnMessageReceived;
        }
        public override void ClearSprites()
        {
            base.ClearSprites();
            Destroy();
        }
        public override void Update()
        {
            base.Update();
            if (OnlineManager.lobby != null && OnlineManager.lobby.gameMode is MeadowGameMode) return;

            if (ShouldForceCloseChat)
            {
                if (chatInputOverlay != null) ShutDownChatInput();
                if (chatLogOverlay != null) ShutDownChatLog();
                if (OnlineManager.lobby != null && OnlineManager.lobby.clientSettings.TryGetValue(OnlineManager.mePlayer, out var cs))
                {
                    cs.isInteracting = false;
                }
            }
            else if (showChatLog && chatLogOverlay == null)
            {
                chatLogOverlay = new ChatLogOverlay(this, game.manager);
            }
            chatLogOverlay?.Update();
            chatInputOverlay?.Update();
        }
    }
}